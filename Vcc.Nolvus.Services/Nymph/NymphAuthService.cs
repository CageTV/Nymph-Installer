using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;

namespace Vcc.Nolvus.Services.Nymph
{
    public class NymphAuthService : INymphAuthService
    {
        private const int LoginRetryDelaySeconds = 30;
        private const string DefaultUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/86.0.4240.75 Safari/537.36 Edge/18.19582";

        private readonly object SyncLock = new object();
        private readonly SemaphoreSlim LoginLock = new SemaphoreSlim(1, 1);
        private string CookieHeader = null;
        private bool SessionChecked = false;
        private DateTime LastLoginUtc = DateTime.MinValue;
        private DateTime LastFailedLoginUtc = DateTime.MinValue;

        private static string SiteUrl
        {
            get
            {
                string Url = "https://nymphnerds.com/";

                try
                {
                    if (ServiceSingleton.Globals != null && !string.IsNullOrWhiteSpace(ServiceSingleton.Globals.SiteUrl))
                    {
                        Url = ServiceSingleton.Globals.SiteUrl;
                    }
                }
                catch
                {
                }

                if (!Url.EndsWith("/"))
                {
                    Url += "/";
                }

                return Url;
            }
        }

        private static string UserAgent
        {
            get
            {
                try
                {
                    string Agent = ServiceSingleton.Globals.NolvusUserAgent;
                    return string.IsNullOrWhiteSpace(Agent) ? DefaultUserAgent : Agent;
                }
                catch
                {
                    return DefaultUserAgent;
                }
            }
        }

        private static void Log(string Message)
        {
            try
            {
                if (ServiceSingleton.Logger != null)
                {
                    ServiceSingleton.Logger.Log(Message);
                }
            }
            catch
            {
            }
        }

        private static string ReadStoredSession()
        {
            try
            {
                return ServiceSingleton.Globals == null ? string.Empty : (ServiceSingleton.Globals.SiteSession ?? string.Empty);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ReadStoredEmail()
        {
            try
            {
                return ServiceSingleton.Globals == null ? string.Empty : (ServiceSingleton.Globals.SiteEmail ?? string.Empty);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ReadStoredPassword()
        {
            try
            {
                return ServiceSingleton.Globals == null ? string.Empty : (ServiceSingleton.Globals.SitePassword ?? string.Empty);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void StoreSession(string Email, string Password, string Cookie)
        {
            try
            {
                ServiceSingleton.Globals.SiteEmail = Email ?? string.Empty;
                ServiceSingleton.Globals.SitePassword = Password ?? string.Empty;
                ServiceSingleton.Globals.SiteSession = Cookie ?? string.Empty;
            }
            catch
            {
                // The INI may not exist yet during first setup. The setup page saves the values after it writes the INI.
            }
        }

        private string CurrentCookie()
        {
            lock (SyncLock)
            {
                if (CookieHeader == null)
                {
                    CookieHeader = ReadStoredSession();
                }

                return CookieHeader ?? string.Empty;
            }
        }

        public bool IsSignedIn
        {
            get
            {
                return !string.IsNullOrWhiteSpace(CurrentCookie());
            }
        }

        public bool CanSignIn
        {
            get
            {
                return !string.IsNullOrWhiteSpace(ReadStoredEmail()) && !string.IsNullOrWhiteSpace(ReadStoredPassword());
            }
        }

        public string SignedInEmail
        {
            get
            {
                return ReadStoredEmail();
            }
        }

        public string Session
        {
            get
            {
                return CurrentCookie();
            }
        }

        private static string ExtractError(string Html)
        {
            try
            {
                Match Match = Regex.Match(Html, "class=\"[^\"]*error[^\"]*\"[^>]*>([^<]+)<", RegexOptions.IgnoreCase);

                if (Match.Success)
                {
                    string Message = WebUtility.HtmlDecode(Match.Groups[1].Value).Trim();

                    if (!string.IsNullOrWhiteSpace(Message))
                    {
                        return Message;
                    }
                }
            }
            catch
            {
            }

            return "Sign in failed. Check your nymphnerds.com email (or username) and password.";
        }

        private async Task<string> DoSignIn(string Email, string Password)
        {
            string BaseUrl = SiteUrl;
            string LoginUrl = BaseUrl + "account/login.php";
            string Agent = UserAgent;

            return await Task.Run(() =>
            {
                var Cookies = new CookieContainer();

                // 1. Read the login page to get the form token and session cookie.
                string Page;

                var Request = (HttpWebRequest)WebRequest.Create(LoginUrl);
                Request.Method = "GET";
                Request.UserAgent = Agent;
                Request.CookieContainer = Cookies;
                Request.Timeout = 20000;

                using (var Response = (HttpWebResponse)Request.GetResponse())
                using (var Reader = new StreamReader(Response.GetResponseStream(), Encoding.UTF8))
                {
                    Page = Reader.ReadToEnd();
                }

                Match CsrfMatch = Regex.Match(Page, "<input[^>]*name=\"csrf\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase);

                if (!CsrfMatch.Success)
                {
                    CsrfMatch = Regex.Match(Page, "<input[^>]*value=\"([^\"]+)\"[^>]*name=\"csrf\"", RegexOptions.IgnoreCase);
                }

                if (!CsrfMatch.Success)
                {
                    throw new Exception("Unable to read the nymphnerds.com login page.");
                }

                string Csrf = WebUtility.HtmlDecode(CsrfMatch.Groups[1].Value);
                string Form = "csrf=" + Uri.EscapeDataString(Csrf) +
                              "&next=" + Uri.EscapeDataString("/account/") +
                              "&ident=" + Uri.EscapeDataString(Email) +
                              "&password=" + Uri.EscapeDataString(Password);

                // 2. Send the login form. Do not follow redirects so success and failure are easy to tell apart.
                int Code;
                string Location = string.Empty;
                string Body = string.Empty;

                var Post = (HttpWebRequest)WebRequest.Create(LoginUrl);
                Post.Method = "POST";
                Post.ContentType = "application/x-www-form-urlencoded";
                Post.UserAgent = Agent;
                Post.Referer = LoginUrl;
                Post.Headers["Origin"] = new Uri(BaseUrl).GetLeftPart(UriPartial.Authority);
                Post.CookieContainer = Cookies;
                Post.AllowAutoRedirect = false;
                Post.Timeout = 20000;

                byte[] Data = Encoding.UTF8.GetBytes(Form);

                using (Stream Stream = Post.GetRequestStream())
                {
                    Stream.Write(Data, 0, Data.Length);
                }

                HttpWebResponse LoginResponse = null;

                try
                {
                    LoginResponse = (HttpWebResponse)Post.GetResponse();
                }
                catch (WebException Ex)
                {
                    LoginResponse = Ex.Response as HttpWebResponse;

                    if (LoginResponse == null)
                    {
                        throw new Exception("Unable to connect to nymphnerds.com : " + Ex.Message);
                    }
                }

                using (LoginResponse)
                {
                    Code = (int)LoginResponse.StatusCode;
                    Location = LoginResponse.Headers["Location"] ?? string.Empty;

                    using (var Reader = new StreamReader(LoginResponse.GetResponseStream(), Encoding.UTF8))
                    {
                        Body = Reader.ReadToEnd();
                    }
                }

                bool Success = Code >= 300 && Code < 400 && Location.IndexOf("login.php", StringComparison.OrdinalIgnoreCase) < 0;

                if (Code == 200)
                {
                    bool HasLoginForm = Regex.IsMatch(Body, "<form[^>]*login\\.php", RegexOptions.IgnoreCase);

                    if (HasLoginForm)
                    {
                        throw new UnauthorizedAccessException(ExtractError(Body));
                    }

                    Success = true;
                }

                if (!Success)
                {
                    throw new UnauthorizedAccessException(ExtractError(Body));
                }

                string Cookie = Cookies.GetCookieHeader(new Uri(BaseUrl));

                if (string.IsNullOrWhiteSpace(Cookie))
                {
                    throw new UnauthorizedAccessException("Sign in failed. nymphnerds.com did not return a login session.");
                }

                // 3. Confirm the session opens the account page.
                if (!ValidateCookie(Cookie, BaseUrl))
                {
                    throw new UnauthorizedAccessException("Sign in failed. Check your nymphnerds.com email (or username) and password.");
                }

                return Cookie;
            });
        }

        private static bool ValidateCookie(string Cookie, string BaseUrl)
        {
            try
            {
                var Request = (HttpWebRequest)WebRequest.Create(BaseUrl + "account/");
                Request.Method = "GET";
                Request.UserAgent = UserAgent;
                Request.AllowAutoRedirect = false;
                Request.Timeout = 20000;

                var Cookies = new CookieContainer();
                Cookies.SetCookies(new Uri(BaseUrl), Cookie);
                Request.CookieContainer = Cookies;

                using (var Response = (HttpWebResponse)Request.GetResponse())
                {
                    return (int)Response.StatusCode == 200;
                }
            }
            catch (WebException Ex)
            {
                var Response = Ex.Response as HttpWebResponse;

                if (Response != null)
                {
                    int Code = (int)Response.StatusCode;
                    Response.Dispose();

                    // A redirect to the login page means the session is not valid.
                    return Code < 300 || Code >= 400;
                }

                // No HTTP response: the site could not be reached. Keep the session and let the download report the network error.
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> SignIn(string Email, string Password)
        {
            Email = (Email ?? string.Empty).Trim();
            Password = Password ?? string.Empty;

            if (Email.Length == 0 || Password.Length == 0)
            {
                throw new ArgumentException("Enter your nymphnerds.com email (or username) and password.");
            }

            await LoginLock.WaitAsync().ConfigureAwait(false);

            try
            {
                string Cookie;

                try
                {
                    Cookie = await DoSignIn(Email, Password).ConfigureAwait(false);
                }
                catch (Exception Ex)
                {
                    LastFailedLoginUtc = DateTime.UtcNow;
                    Log("Sign in to nymphnerds.com failed : " + Ex.Message);
                    throw;
                }

                lock (SyncLock)
                {
                    CookieHeader = Cookie;
                    SessionChecked = true;
                    LastLoginUtc = DateTime.UtcNow;
                    LastFailedLoginUtc = DateTime.MinValue;
                }

                StoreSession(Email, Password, Cookie);
                Log("Signed in to nymphnerds.com as " + Email);

                return true;
            }
            finally
            {
                LoginLock.Release();
            }
        }

        private async Task<string> SignInWithStoredAsync()
        {
            string Email = ReadStoredEmail();
            string Password = ReadStoredPassword();

            if (Email.Length == 0 || Password.Length == 0)
            {
                return string.Empty;
            }

            if ((DateTime.UtcNow - LastFailedLoginUtc).TotalSeconds < LoginRetryDelaySeconds)
            {
                return string.Empty;
            }

            await LoginLock.WaitAsync().ConfigureAwait(false);

            try
            {
                string Cookie = await DoSignIn(Email, Password).ConfigureAwait(false);

                lock (SyncLock)
                {
                    CookieHeader = Cookie;
                    SessionChecked = true;
                    LastLoginUtc = DateTime.UtcNow;
                    LastFailedLoginUtc = DateTime.MinValue;
                }

                StoreSession(Email, Password, Cookie);
                Log("Signed in to nymphnerds.com as " + Email);

                return Cookie;
            }
            catch (Exception Ex)
            {
                LastFailedLoginUtc = DateTime.UtcNow;
                Log("Unable to sign in to nymphnerds.com : " + Ex.Message);
                return string.Empty;
            }
            finally
            {
                LoginLock.Release();
            }
        }

        public async Task<string> GetCookie(bool ForceRefresh = false)
        {
            string Cookie = CurrentCookie();
            bool NeedCheck = false;

            if (!ForceRefresh && !string.IsNullOrWhiteSpace(Cookie))
            {
                lock (SyncLock)
                {
                    NeedCheck = !SessionChecked;
                }

                if (NeedCheck)
                {
                    bool Valid = await Task.Run(() => ValidateCookie(Cookie, SiteUrl)).ConfigureAwait(false);

                    if (Valid)
                    {
                        lock (SyncLock)
                        {
                            SessionChecked = true;
                        }

                        return Cookie;
                    }

                    Cookie = string.Empty;
                }
                else
                {
                    return Cookie;
                }
            }

            if (ForceRefresh || string.IsNullOrWhiteSpace(Cookie))
            {
                lock (SyncLock)
                {
                    CookieHeader = string.Empty;
                    SessionChecked = false;
                }

                try
                {
                    ServiceSingleton.Globals.SiteSession = string.Empty;
                }
                catch
                {
                }
            }

            return await SignInWithStoredAsync().ConfigureAwait(false);
        }

        public void SignOut()
        {
            lock (SyncLock)
            {
                CookieHeader = string.Empty;
                SessionChecked = false;
                LastLoginUtc = DateTime.MinValue;
                LastFailedLoginUtc = DateTime.MinValue;
            }

            try
            {
                ServiceSingleton.Globals.SiteSession = string.Empty;
                ServiceSingleton.Globals.SitePassword = string.Empty;
            }
            catch
            {
            }

            Log("Signed out of nymphnerds.com");
        }
    }
}
