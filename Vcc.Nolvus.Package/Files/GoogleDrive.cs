using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.IO;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Events;

namespace Vcc.Nolvus.Package.Files
{
    /* Google Drive links: large files answer with a "can't scan for viruses" page holding a form
       (id, export, confirm, uuid) that leads to the real download, the same way Wabbajack does it. */
    public static class GoogleDrive
    {
        public static bool IsDriveLink(string Link)
        {
            return Link != null && (Link.Contains("drive.google.com") || Link.Contains("drive.usercontent.google.com"));
        }

        private static string FileId(string Link)
        {
            var M = Regex.Match(Link, @"[?&]id=([A-Za-z0-9_-]+)");
            if (M.Success) return M.Groups[1].Value;
            M = Regex.Match(Link, @"/d/([A-Za-z0-9_-]+)");
            return M.Success ? M.Groups[1].Value : null;
        }

        /* The confirm form carries a token ("at") that only works with the cookies of the same session,
           so the confirm page and the download go through one HttpClient. */
        public static async Task Download(string Link, string Location, string FileName, DownloadProgressChangedHandler OnProgress)
        {
            var Id = FileId(Link);
            if (Id == null) throw new Exception("Not a Google Drive file link: " + Link);

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var Handler = new HttpClientHandler { AllowAutoRedirect = true, UseCookies = true, CookieContainer = new CookieContainer() };

            using (var Client = new HttpClient(Handler) { Timeout = TimeSpan.FromHours(2) })
            {
                Client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36");

                var Url = "https://drive.google.com/uc?export=download&id=" + Id;

                for (var Step = 0; Step < 3; Step++)
                {
                    using (var Response = await Client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead))
                    {
                        Response.EnsureSuccessStatusCode();
                        var Type = Response.Content.Headers.ContentType != null ? Response.Content.Headers.ContentType.MediaType : string.Empty;

                        if (!Type.Contains("html"))
                        {
                            await Save(Response, Location, FileName, OnProgress);
                            return;
                        }

                        var Html = await Response.Content.ReadAsStringAsync();
                        var Next = FormUrl(Html);

                        if (Next == null)
                        {
                            throw new Exception("Google Drive did not offer a download for " + FileName);
                        }

                        Url = Next;
                    }
                }

                throw new Exception("Google Drive kept asking for confirmation for " + FileName);
            }
        }

        private static string FormUrl(string Html)
        {
            var Form = Regex.Match(Html, "<form[^>]*id=\"download-form\"[^>]*>(.*?)</form>", RegexOptions.Singleline);
            if (!Form.Success) return null;

            var Action = Regex.Match(Form.Value, "action=\"([^\"]+)\"");
            if (!Action.Success) return null;

            var Query = new List<string>();

            foreach (Match Input in Regex.Matches(Form.Groups[1].Value, "<input[^>]*>"))
            {
                var Name = Regex.Match(Input.Value, "name=\"([^\"]+)\"");
                var Value = Regex.Match(Input.Value, "value=\"([^\"]*)\"");
                if (!Name.Success) continue;
                Query.Add(Uri.EscapeDataString(Name.Groups[1].Value) + "=" + Uri.EscapeDataString(WebUtility.HtmlDecode(Value.Success ? Value.Groups[1].Value : string.Empty)));
            }

            return WebUtility.HtmlDecode(Action.Groups[1].Value) + "?" + string.Join("&", Query);
        }

        private static async Task Save(HttpResponseMessage Response, string Location, string FileName, DownloadProgressChangedHandler OnProgress)
        {
            var Total = Response.Content.Headers.ContentLength ?? 0;
            var Temp = Location + ".part";
            long Done = 0;
            var Watch = System.Diagnostics.Stopwatch.StartNew();

            using (var Input = await Response.Content.ReadAsStreamAsync())
            using (var Output = new FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                var Buffer = new byte[1 << 20];
                int Read;

                while ((Read = await Input.ReadAsync(Buffer, 0, Buffer.Length)) > 0)
                {
                    await Output.WriteAsync(Buffer, 0, Read);
                    Done += Read;

                    if (OnProgress != null)
                    {
                        var Seconds = Math.Max(Watch.Elapsed.TotalSeconds, 0.001);
                        OnProgress(null, new DownloadProgress
                        {
                            FileName = FileName,
                            BytesReceived = Done,
                            TotalBytesToReceive = Total,
                            Speed = Done / 1024d / 1024d / Seconds,
                            BytesReceivedAsString = (Done / 1024d / 1024d).ToString("0.00") + " MB",
                            TotalBytesToReceiveAsString = (Total / 1024d / 1024d).ToString("0.00") + " MB",
                            ProgressPercentage = Total > 0 ? (int)(Done * 100 / Total) : 0
                        });
                    }
                }
            }

            if (File.Exists(Location)) File.Delete(Location);
            File.Move(Temp, Location);
        }
    }
}
