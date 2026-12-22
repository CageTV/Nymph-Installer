using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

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

        public static async Task<string> Resolve(string Link)
        {
            var Id = FileId(Link);
            if (Id == null) return Link;

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            using (var Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }))
            {
                Client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) NymphInstaller");

                var First = "https://drive.google.com/uc?export=download&id=" + Id;

                using (var Response = await Client.GetAsync(First, HttpCompletionOption.ResponseHeadersRead))
                {
                    var Type = Response.Content.Headers.ContentType != null ? Response.Content.Headers.ContentType.MediaType : string.Empty;

                    if (!Type.Contains("html"))
                    {
                        return Response.RequestMessage.RequestUri.ToString();
                    }

                    var Html = await Response.Content.ReadAsStringAsync();
                    var Action = Regex.Match(Html, "<form[^>]*id=\"download-form\"[^>]*action=\"([^\"]+)\"");

                    if (!Action.Success)
                    {
                        return "https://drive.usercontent.google.com/download?id=" + Id + "&export=download&confirm=t";
                    }

                    var Query = new List<string>();

                    foreach (Match Input in Regex.Matches(Html, "<input[^>]*type=\"hidden\"[^>]*name=\"([^\"]+)\"[^>]*value=\"([^\"]*)\""))
                    {
                        Query.Add(Uri.EscapeDataString(Input.Groups[1].Value) + "=" + Uri.EscapeDataString(WebUtility.HtmlDecode(Input.Groups[2].Value)));
                    }

                    return WebUtility.HtmlDecode(Action.Groups[1].Value) + "?" + string.Join("&", Query);
                }
            }
        }
    }
}
