using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Events;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;

namespace Vcc.Nolvus.Services.Files.Downloaders
{
    public class FileDownloader : BaseFileDownloader
    {
        private static string ResolveUrl(string UrlAddress)
        {
            Uri ParsedUri;

            if (Uri.TryCreate(UrlAddress, UriKind.Absolute, out ParsedUri) &&
                (ParsedUri.Scheme == Uri.UriSchemeHttp || ParsedUri.Scheme == Uri.UriSchemeHttps))
            {
                return UrlAddress;
            }

            string BaseUrl = "https://nymphnerds.com/";

            try
            {
                if (ServiceSingleton.Globals != null && !string.IsNullOrWhiteSpace(ServiceSingleton.Globals.SiteUrl))
                {
                    BaseUrl = ServiceSingleton.Globals.SiteUrl;
                }
            }
            catch
            {
            }

            if (!BaseUrl.EndsWith("/"))
            {
                BaseUrl += "/";
            }

            return new Uri(new Uri(BaseUrl), UrlAddress).AbsoluteUri;
        }

        private static bool IsSiteUrl(string TargetUrl)
        {
            try
            {
                string SiteUrl = ServiceSingleton.Globals != null && !string.IsNullOrWhiteSpace(ServiceSingleton.Globals.SiteUrl)
                    ? ServiceSingleton.Globals.SiteUrl
                    : "https://nymphnerds.com/";

                var SiteHost = new Uri(SiteUrl).Host;
                var TargetHost = new Uri(TargetUrl).Host;

                return string.Equals(TargetHost, SiteHost, StringComparison.OrdinalIgnoreCase) ||
                       TargetHost.EndsWith("." + SiteHost, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string GetStoredToken()
        {
            try
            {
                string Token = ServiceSingleton.Globals.InstallerToken;

                return string.IsNullOrWhiteSpace(Token) ? string.Empty : Token.Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static async Task<string> GetSiteCookieAsync(bool ForceRefresh)
        {
            try
            {
                var Auth = ServiceSingleton.GetService<INymphAuthService>();

                if (Auth == null)
                {
                    return string.Empty;
                }

                string Cookie = await Auth.GetCookie(ForceRefresh);

                return Cookie ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static bool CanRefreshSession()
        {
            try
            {
                var Auth = ServiceSingleton.GetService<INymphAuthService>();

                return Auth != null && Auth.CanSignIn;
            }
            catch
            {
                return false;
            }
        }

        private static void TryDelete(string Location)
        {
            try
            {
                if (File.Exists(Location))
                {
                    File.Delete(Location);
                }
            }
            catch
            {
            }
        }

        private static bool IsLoginResponse(WebClient Client, string Location)
        {
            try
            {
                if (Client.ResponseHeaders != null)
                {
                    string ContentType = Client.ResponseHeaders["Content-Type"];

                    if (!string.IsNullOrEmpty(ContentType) && ContentType.IndexOf("text/html", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }

                if (File.Exists(Location))
                {
                    using (var Stream = File.OpenRead(Location))
                    {
                        byte[] Buffer = new byte[32];
                        int Read = Stream.Read(Buffer, 0, Buffer.Length);

                        if (Read > 0)
                        {
                            string Start = Encoding.UTF8.GetString(Buffer, 0, Read).TrimStart('\uFEFF', '\r', '\n', ' ', '\t');

                            return Start.StartsWith("<");
                        }
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private static bool IsAuthFailure(HttpWebResponse Response)
        {
            if (Response == null)
            {
                return false;
            }

            int Code = (int)Response.StatusCode;

            if (Code == 401)
            {
                return true;
            }

            if (Code >= 300 && Code < 400)
            {
                string Location = Response.Headers["Location"] ?? string.Empty;

                if (Location.IndexOf("login", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private const string NotSignedInMessage = "Not signed in to nymphnerds.com. Sign in on the setup page or in Settings with your nymphnerds.com account.";
        private const string RefusedMessage = "Download refused by nymphnerds.com. Sign in again in Settings with your nymphnerds.com account.";

        public override async Task DownloadFile(string UrlAddress, string Location)
        {
            FileName = new FileInfo(Location).Name;
            string TargetUrl = ResolveUrl(UrlAddress);
            bool IsSite = IsSiteUrl(TargetUrl);

            for (int Attempt = 0; Attempt < 2; Attempt++)
            {
                string Token = IsSite ? GetStoredToken() : string.Empty;
                string Cookie = IsSite ? await GetSiteCookieAsync(Attempt > 0) : string.Empty;

                if (IsSite && string.IsNullOrEmpty(Token) && string.IsNullOrEmpty(Cookie))
                {
                    throw new UnauthorizedAccessException(NotSignedInMessage);
                }

                if (string.IsNullOrEmpty(Token))
                {
                    Client.Headers.Remove(HttpRequestHeader.Authorization);
                }
                else
                {
                    Client.Headers[HttpRequestHeader.Authorization] = "Bearer " + Token;
                }

                if (string.IsNullOrEmpty(Cookie))
                {
                    Client.Headers.Remove(HttpRequestHeader.Cookie);
                }
                else
                {
                    Client.Headers[HttpRequestHeader.Cookie] = Cookie;
                }

                bool Retry = false;

                SW.Start();

                try
                {
                    await Client.DownloadFileTaskAsync(new Uri(TargetUrl), Location);

                    if (IsSite && IsLoginResponse(Client, Location))
                    {
                        TryDelete(Location);

                        if (Attempt == 0 && CanRefreshSession())
                        {
                            Retry = true;
                        }
                        else
                        {
                            throw new UnauthorizedAccessException(RefusedMessage);
                        }
                    }
                }
                catch (WebException ex)
                {
                    var Response = ex.Response as HttpWebResponse;

                    if (IsSite && IsAuthFailure(Response))
                    {
                        TryDelete(Location);

                        if (Attempt == 0 && CanRefreshSession())
                        {
                            Retry = true;
                        }
                        else
                        {
                            throw new UnauthorizedAccessException(RefusedMessage);
                        }
                    }
                    else
                    {
                        throw;
                    }
                }
                finally
                {
                    SW.Stop();
                }

                if (!Retry)
                {
                    return;
                }
            }
        }
    }
}
