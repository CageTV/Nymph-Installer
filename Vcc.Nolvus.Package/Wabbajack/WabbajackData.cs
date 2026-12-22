using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Package.Files;

namespace Vcc.Nolvus.Package.Wabbajack
{
    public class WabbajackDirective
    {
        public char Kind;
        public string Target;
        public long Size;
        public string Hash;
        public string A;
        public string B;
        public string C;
    }

    /* The .wabbajack a package is built from: it holds the patches and the stored files of the list.
       The package carries the per-file directives (WabbajackDirectives.tsv), grouped by mod. */
    public static class WabbajackData
    {
        private static readonly object Sync = new object();
        private static readonly SemaphoreSlim DownloadLock = new SemaphoreSlim(1);
        private static readonly Dictionary<string, KeyValuePair<long, long>> Index = new Dictionary<string, KeyValuePair<long, long>>(StringComparer.OrdinalIgnoreCase);
        private static ZipArchive Archive;
        private static Dictionary<string, ZipArchiveEntry> Entries;
        private static bool Ready;

        public static bool Enabled { get; private set; }
        public static string FileName { get; private set; }
        public static long Size { get; private set; }
        public static string CRC32 { get; private set; }
        public static string XXHash { get; private set; }
        public static string DownloadLink { get; private set; }
        public static string DirectivesFile { get; private set; }

        public static string LocalFile
        {
            get { return Path.Combine(ServiceSingleton.Folders.DownloadDirectory, FileName); }
        }

        /* Called when a package is loaded. Node is the package's <Wabbajack> element (null when it has none). */
        public static void Load(XmlNode Node, string ExtractDirectory)
        {
            lock (Sync)
            {
                Close();
                Index.Clear();
                Enabled = false;

                if (Node == null)
                {
                    return;
                }

                FileName = Node["FileName"].InnerText;
                Size = Convert.ToInt64(Node["Size"].InnerText);
                CRC32 = Node["CRC32"] != null ? Node["CRC32"].InnerText : string.Empty;
                XXHash = Node["XXHash"] != null ? Node["XXHash"].InnerText : string.Empty;
                DownloadLink = Node["DownloadLink"].InnerText;

                var Source = Path.Combine(ExtractDirectory, "WabbajackDirectives.tsv");

                if (!File.Exists(Source))
                {
                    throw new Exception("The package has no WabbajackDirectives.tsv");
                }

                Directory.CreateDirectory(ServiceSingleton.Folders.DownloadDirectory);
                DirectivesFile = Path.Combine(ServiceSingleton.Folders.DownloadDirectory, Path.GetFileNameWithoutExtension(FileName) + ".directives.tsv");
                File.Copy(Source, DirectivesFile, true);
                BuildIndex();
                Enabled = true;
            }
        }

        private static void BuildIndex()
        {
            using (var Stream = new FileStream(DirectivesFile, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                var Line = new List<byte>(512);
                long LineStart = 0, Pos = 0;
                string CurrentMod = null;
                long ModStart = 0;
                int B;

                Action<long> Finish = (End) =>
                {
                    if (CurrentMod != null && !Index.ContainsKey(CurrentMod))
                    {
                        Index[CurrentMod] = new KeyValuePair<long, long>(ModStart, End - ModStart);
                    }
                };

                while ((B = Stream.ReadByte()) != -1)
                {
                    Pos++;

                    if (B == '\n')
                    {
                        var Bytes = Line.ToArray();
                        var Tab = Array.IndexOf(Bytes, (byte)'\t');

                        if (Tab > 0)
                        {
                            var Mod = Encoding.UTF8.GetString(Bytes, 0, Tab);

                            if (!string.Equals(Mod, CurrentMod, StringComparison.OrdinalIgnoreCase))
                            {
                                Finish(LineStart);
                                CurrentMod = Mod;
                                ModStart = LineStart;
                            }
                        }

                        Line.Clear();
                        LineStart = Pos;
                    }
                    else
                    {
                        Line.Add((byte)B);
                    }
                }

                Finish(LineStart);
            }
        }

        public static List<WabbajackDirective> DirectivesFor(string ModName)
        {
            var Result = new List<WabbajackDirective>();
            KeyValuePair<long, long> Range;

            lock (Sync)
            {
                if (!Index.TryGetValue(ModName, out Range))
                {
                    return Result;
                }
            }

            using (var Stream = new FileStream(DirectivesFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Stream.Seek(Range.Key, SeekOrigin.Begin);
                var Bytes = new byte[Range.Value];
                var Read = 0;

                while (Read < Bytes.Length)
                {
                    var N = Stream.Read(Bytes, Read, Bytes.Length - Read);
                    if (N <= 0) break;
                    Read += N;
                }

                foreach (var Line in Encoding.UTF8.GetString(Bytes, 0, Read).Split('\n'))
                {
                    if (Line.Length == 0) continue;

                    var F = Line.Split('\t');
                    if (F.Length < 8) continue;

                    Result.Add(new WabbajackDirective
                    {
                        Kind = F[1][0],
                        Target = F[2],
                        Size = long.Parse(F[3]),
                        Hash = F[4],
                        A = F[5],
                        B = F[6],
                        C = F[7]
                    });
                }
            }

            return Result;
        }

        /* Downloads and checks the .wabbajack once, then opens it. Safe to call from several mods at once. */
        public static async Task EnsureReady()
        {
            if (Ready) return;

            await DownloadLock.WaitAsync();

            try
            {
                if (Ready) return;

                var Target = LocalFile;

                if (!IsValid(Target))
                {
                    ServiceSingleton.Logger.Log("Downloading " + FileName + " (" + Size + " bytes)");

                    for (var Attempt = 1; ; Attempt++)
                    {
                        try
                        {
                            if (WabbajackCdn.IsCdnLink(DownloadLink))
                            {
                                await WabbajackCdn.Download(DownloadLink, Target, FileName, null);
                            }
                            else
                            {
                                await ServiceSingleton.Files.DownloadFile(DownloadLink, Target, (s, e) => { });
                            }

                            if (IsValid(Target)) break;

                            throw new Exception("checksum does not match");
                        }
                        catch (Exception ex)
                        {
                            ServiceSingleton.Logger.Log("Download of " + FileName + " failed (" + Attempt + "/3): " + ex.Message);

                            if (Attempt >= 3)
                            {
                                throw new Exception("Unable to download " + FileName + ": " + ex.Message);
                            }
                        }
                    }
                }

                lock (Sync)
                {
                    Archive = new ZipArchive(new FileStream(Target, FileMode.Open, FileAccess.Read, FileShare.Read), ZipArchiveMode.Read);
                    Entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);

                    foreach (var Entry in Archive.Entries)
                    {
                        Entries[Entry.FullName] = Entry;
                    }
                }

                Ready = true;
            }
            finally
            {
                DownloadLock.Release();
            }
        }

        private static bool IsValid(string Target)
        {
            var Info = new FileInfo(Target);

            if (!Info.Exists || Info.Length != Size)
            {
                return false;
            }

            if (XXHash != string.Empty)
            {
                return XXHash64.HashFile(Target) == XXHash;
            }

            return true;
        }

        public static byte[] ReadEntry(string Name)
        {
            lock (Sync)
            {
                ZipArchiveEntry Entry;

                if (Entries == null || !Entries.TryGetValue(Name, out Entry))
                {
                    throw new FileNotFoundException("Not in " + FileName + ": " + Name);
                }

                using (var Input = Entry.Open())
                using (var Output = new MemoryStream())
                {
                    Input.CopyTo(Output);
                    return Output.ToArray();
                }
            }
        }

        public static void Close()
        {
            lock (Sync)
            {
                if (Archive != null)
                {
                    Archive.Dispose();
                    Archive = null;
                    Entries = null;
                }

                Ready = false;
            }
        }
    }
}
