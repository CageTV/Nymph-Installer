using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Events;
using Vcc.Nolvus.Core.Services;

namespace Vcc.Nolvus.Package.Files
{
    /* Files a list author uploaded to the Wabbajack CDN (authored-files.wabbajack.org).
       The link is a folder: definition.json.gz lists the parts, which are fetched from parts/<index>
       and joined in order, the same way Wabbajack does it. */
    public static class WabbajackCdn
    {
        private static readonly Dictionary<string, string> Remaps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "wabbajack.b-cdn.net", "authored-files.wabbajack.org" },
            { "wabbajack-mirror.b-cdn.net", "mirror.wabbajack.org" },
            { "wabbajack-patches.b-cdn.net", "patches.wabbajack.org" },
            { "wabbajacktest.b-cdn.net", "test-files.wabbajack.org" }
        };

        public static bool IsCdnLink(string Link)
        {
            Uri U;

            if (!Uri.TryCreate(Link ?? string.Empty, UriKind.Absolute, out U))
            {
                return false;
            }

            return U.Host.Equals("authored-files.wabbajack.org", StringComparison.OrdinalIgnoreCase) || Remaps.ContainsKey(U.Host);
        }

        private class Part
        {
            public int Index;
            public long Size;
            public long Offset;
        }

        private static string BaseUrl(string Link)
        {
            var U = new Uri(Link);
            var Host = Remaps.ContainsKey(U.Host) ? Remaps[U.Host] : U.Host;
            var Path = Uri.UnescapeDataString(U.AbsolutePath).Trim('/');

            return "https://" + Host + "/" + Uri.EscapeDataString(Path).Replace("%2F", "/");
        }

        private static List<Part> ReadParts(string Json)
        {
            var Parts = new List<Part>();
            var PartsBlock = Regex.Match(Json, "\"Parts\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);

            if (!PartsBlock.Success)
            {
                throw new Exception("Wabbajack CDN definition has no parts");
            }

            foreach (Match M in Regex.Matches(PartsBlock.Groups[1].Value, "\\{[^{}]*\\}"))
            {
                var Obj = M.Value;
                Func<string, long> Num = Key =>
                {
                    var V = Regex.Match(Obj, "\"" + Key + "\"\\s*:\\s*(\\d+)");
                    return V.Success ? long.Parse(V.Groups[1].Value) : 0;
                };

                Parts.Add(new Part { Index = (int)Num("Index"), Size = Num("Size"), Offset = Num("Offset") });
            }

            return Parts.OrderBy(x => x.Offset).ThenBy(x => x.Index).ToList();
        }

        public static async Task Download(string Link, string Location, string FileName, DownloadProgressChangedHandler OnProgress)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var Base = BaseUrl(Link);

            using (var Client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
            {
                Client.DefaultRequestHeaders.UserAgent.ParseAdd("NymphInstaller/1.0 (+https://nymphnerds.com)");

                string Json;

                using (var Def = await Client.GetStreamAsync(Base + "/definition.json.gz"))
                using (var Gz = new GZipStream(Def, CompressionMode.Decompress))
                using (var Reader = new StreamReader(Gz, Encoding.UTF8))
                {
                    Json = await Reader.ReadToEndAsync();
                }

                var Parts = ReadParts(Json);
                var Total = Parts.Sum(x => x.Size);
                long Done = 0;
                var Watch = System.Diagnostics.Stopwatch.StartNew();
                var Temp = Location + ".wjpart";

                ServiceSingleton.Logger.Log(string.Format("Wabbajack CDN file {0}: {1} parts, {2} bytes", FileName, Parts.Count, Total));

                using (var Output = new FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                {
                    var Buffer = new byte[1 << 20];

                    foreach (var P in Parts)
                    {
                        for (var Attempt = 1; ; Attempt++)
                        {
                            var Start = Output.Position;

                            try
                            {
                                using (var Response = await Client.GetAsync(Base + "/parts/" + P.Index, HttpCompletionOption.ResponseHeadersRead))
                                {
                                    Response.EnsureSuccessStatusCode();

                                    using (var Input = await Response.Content.ReadAsStreamAsync())
                                    {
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
                                }

                                break;
                            }
                            catch (Exception ex)
                            {
                                Done -= Output.Position - Start;
                                Output.SetLength(Start);
                                Output.Position = Start;

                                if (Attempt >= 3)
                                {
                                    throw new Exception(string.Format("Wabbajack CDN part {0} of {1} failed: {2}", P.Index, FileName, ex.Message));
                                }
                            }
                        }
                    }
                }

                if (File.Exists(Location))
                {
                    File.Delete(Location);
                }

                File.Move(Temp, Location);
            }
        }
    }
}
