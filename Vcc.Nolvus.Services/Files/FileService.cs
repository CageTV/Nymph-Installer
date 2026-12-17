using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;
using System.Security.Cryptography;
using Vcc.Nolvus.Core.Events;
using Vcc.Nolvus.Core.Misc;
using Vcc.Nolvus.Services.Files.Downloaders;
using Vcc.Nolvus.Services.Files.Extractor;
using Force.Crc32;
using ZetaLongPaths;
using CG.Web.MegaApiClient;

namespace Vcc.Nolvus.Services.Files
{    
    public class FileService : IFileService
    {        
        private MegaApiClient MegaApi = null;
        private readonly object ManifestLock = new object();
        private Dictionary<string, List<ManifestEntry>> ManifestFiles = null;
        private DateTime ManifestLoadedUtc = DateTime.MinValue;

        private class ManifestEntry
        {
            public List<string> Urls { get; set; }
            public long Size { get; set; }
        }

        private MegaApiClient CreateMegaApi()
        {
            if (MegaApi == null)
            {
                MegaApi = new MegaApiClient();                
            }

            return MegaApi;
        }

        public async Task AuthenticateToMegaApi(string Username, string password)
        {
            var Tsk = Task.Run(async () => {
                
                try
                {
                    await CreateMegaApi().LoginAsync(Username, password);
                    await CreateMegaApi().LogoutAsync();
                }
                catch (Exception Ex)
                {
                    throw Ex;
                }
                
            });

            await Tsk;
        }

        public FileService()
        {            
        }

        private BaseFileDownloader CreateDownloader(string Url)
        {
            if (Url.Contains(Strings.GoogleDrive))
            {
                return new GoogleDriveFileDownloader();
            }
            else if (Url.Contains(Strings.Mega))
            {
                return new MegaFileDownloader(CreateMegaApi());
            }
            else
            {
                return new FileDownloader();
            }
        }       

        public string GetManifestDownloadLink(string FileName, long Size)
        {
            var Links = GetManifestDownloadLinks(FileName, Size);

            return Links.Count > 0 ? Links[0] : string.Empty;
        }

        public List<string> GetManifestDownloadLinks(string FileName, long Size)
        {
            var Result = new List<string>();

            if (string.IsNullOrWhiteSpace(FileName))
            {
                return Result;
            }

            try
            {
                lock (ManifestLock)
                {
                    if (ManifestLoadedUtc == DateTime.MinValue)
                    {
                        ManifestLoadedUtc = DateTime.UtcNow;
                        ManifestFiles = LoadManifestFiles();
                    }
                }
            }
            catch (Exception Ex)
            {
                ServiceSingleton.Logger.Log("Unable to read download manifest : " + Ex.Message);
                return Result;
            }

            lock (ManifestLock)
            {
                List<ManifestEntry> Entries;

                if (ManifestFiles == null || !ManifestFiles.TryGetValue(FileName, out Entries) || Entries.Count == 0)
                {
                    return Result;
                }

                ManifestEntry Match = Entries.FirstOrDefault(x => Size > 0 && x.Size == Size) ?? Entries.First();

                if (Match.Urls != null)
                {
                    Result.AddRange(Match.Urls);
                }

                return Result;
            }
        }

        private Dictionary<string, List<ManifestEntry>> LoadManifestFiles()
        {
            var Result = new Dictionary<string, List<ManifestEntry>>(StringComparer.OrdinalIgnoreCase);
            string SiteUrl = "https://nymphnerds.com/";

            try
            {
                if (ServiceSingleton.Globals != null && !string.IsNullOrWhiteSpace(ServiceSingleton.Globals.SiteUrl))
                {
                    SiteUrl = ServiceSingleton.Globals.SiteUrl;
                }
            }
            catch
            {
            }

            if (!SiteUrl.EndsWith("/"))
            {
                SiteUrl += "/";
            }

            string ManifestUrl = SiteUrl + "downloads/manifest.json";

            using (var Client = new HttpClient())
            {
                Client.Timeout = TimeSpan.FromSeconds(15);

                try
                {
                    Client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", ServiceSingleton.Globals.NolvusUserAgent);
                }
                catch
                {
                }

                string Json = Client.GetStringAsync(ManifestUrl).GetAwaiter().GetResult();
                JObject Root = JObject.Parse(Json);

                foreach (JProperty RepoProperty in Root.Properties())
                {
                    JObject Repo = RepoProperty.Value as JObject;

                    if (Repo == null)
                    {
                        continue;
                    }

                    JArray Files = Repo["files"] as JArray;

                    if (Files == null)
                    {
                        continue;
                    }

                    foreach (JObject FileObject in Files.OfType<JObject>())
                    {
                        string Name = (string)FileObject["name"];
                        long Size = 0;

                        if (FileObject["size"] != null)
                        {
                            long.TryParse(FileObject["size"].ToString(), out Size);
                        }

                        var Urls = new List<string>();
                        AddManifestUrl(SiteUrl, Urls, (string)FileObject["url"]);

                        JArray UrlItems = FileObject["urls"] as JArray;

                        if (UrlItems != null)
                        {
                            foreach (JToken UrlItem in UrlItems)
                            {
                                AddManifestUrl(SiteUrl, Urls, UrlItem == null ? null : UrlItem.ToString());
                            }
                        }

                        AddManifestUrl(SiteUrl, Urls, (string)FileObject["mirror"]);
                        AddManifestUrl(SiteUrl, Urls, (string)FileObject["mirrorUrl"]);

                        if (string.IsNullOrWhiteSpace(Name) || Urls.Count == 0)
                        {
                            continue;
                        }

                        List<ManifestEntry> Entries;

                        if (!Result.TryGetValue(Name, out Entries))
                        {
                            Entries = new List<ManifestEntry>();
                            Result[Name] = Entries;
                        }

                        Entries.Add(new ManifestEntry() { Urls = Urls, Size = Size });
                    }
                }
            }

            ServiceSingleton.Logger.Log("Loaded download manifest : " + ManifestUrl + " (" + Result.Count + " files)");

            return Result;
        }

        private static void AddManifestUrl(string SiteUrl, List<string> Urls, string Url)
        {
            string ResolvedUrl = ResolveSiteUrl(SiteUrl, Url);

            if (!string.IsNullOrWhiteSpace(ResolvedUrl) && !Urls.Contains(ResolvedUrl, StringComparer.OrdinalIgnoreCase))
            {
                Urls.Add(ResolvedUrl);
            }
        }

        private static string ResolveSiteUrl(string SiteUrl, string Url)
        {
            if (string.IsNullOrWhiteSpace(Url))
            {
                return string.Empty;
            }

            Uri AbsoluteUri;

            if (Uri.TryCreate(Url, UriKind.Absolute, out AbsoluteUri) &&
                (AbsoluteUri.Scheme == Uri.UriSchemeHttp || AbsoluteUri.Scheme == Uri.UriSchemeHttps))
            {
                return AbsoluteUri.AbsoluteUri;
            }

            try
            {
                return new Uri(new Uri(SiteUrl), Url).AbsoluteUri;
            }
            catch
            {
                return string.Empty;
            }
        }

        public async Task DownloadFile(string UrlAddress, string Location, DownloadProgressChangedHandler OnProgress)
        {
            using (var Downloader = CreateDownloader(UrlAddress))
            {                
                Downloader.DownloadProgressChanged += OnProgress;
                await Downloader.DownloadFile(UrlAddress, Location);               
            }
        }

        public async Task ExtractFile(string File, string Output, ExtractProgressChangedHandler OnProgress)
        {
            await new FileExtractor().ExtractFile(File, Output, OnProgress);
        }

        public void CopyFiles(string SourcePath, string TargetPath, bool IncludeRoot)
        {
            if (IncludeRoot)
            {
                ZlpIOHelper.CreateDirectory(TargetPath);
            }

            foreach (var DirPath in ZlpIOHelper.GetDirectories(SourcePath, "*", SearchOption.AllDirectories))
            {
                ZlpIOHelper.CreateDirectory(DirPath.FullName.Replace(SourcePath, TargetPath));
            }

            foreach (var NewPath in ZlpIOHelper.GetFiles(SourcePath, "*.*", SearchOption.AllDirectories))
            {
                ZlpFileInfo FileSource = new ZlpFileInfo(NewPath.FullName);
                ZlpFileInfo FileDest = new ZlpFileInfo(NewPath.FullName.Replace(SourcePath, TargetPath));
                FileSource.CopyTo(FileDest.FullName, true);
            }
        }       

        public void MoveFiles(string SourcePath, string TargetPath, Action<int> Progress = null, SearchOption SearchOption = SearchOption.AllDirectories)
        {
            if (SearchOption == SearchOption.AllDirectories)
            {
                foreach (var DirPath in ZlpIOHelper.GetDirectories(SourcePath, "*", SearchOption.AllDirectories))
                {
                    ZlpIOHelper.CreateDirectory(DirPath.FullName.Replace(SourcePath, TargetPath));
                }
            }

            var Files = ZlpIOHelper.GetFiles(SourcePath, "*.*", SearchOption);
            var Counter = 0;

            foreach (var SourceFile in Files)
            {
                MoveFile(SourceFile.FullName, SourceFile.FullName.Replace(SourcePath, TargetPath));

                Counter++;

                if (Progress != null)
                {
                    int Percent = System.Convert.ToInt16(Math.Round(((double)Counter / Files.Length * 100)));

                    Progress(Percent);
                }
            }
        }

        public void MoveFile(string SourceFilePath, string TargetFilePath)
        {
            ZlpFileInfo SourceFile = new ZlpFileInfo(SourceFilePath);

            ZlpFileInfo TargetFile = new ZlpFileInfo(TargetFilePath);

            if (!TargetFile.Directory.Exists)
            {
                ZlpIOHelper.CreateDirectory(TargetFile.Directory.FullName);
            }

            SourceFile.MoveTo(new ZlpFileInfo(TargetFilePath));
        }

        private void SetAttributesNormal(ZlpDirectoryInfo Directory)
        {
            foreach(var SubDir in Directory.GetDirectories())
            {
                SetAttributesNormal(SubDir);
            }

            foreach(var File in Directory.GetFiles())
            {
                File.Attributes = ZetaLongPaths.Native.FileAttributes.Normal;
            }

            Directory.Attributes = ZetaLongPaths.Native.FileAttributes.Normal;
        }

        public void RemoveDirectory(string DirectoryPath, bool RemoveDirectory)
        {
            ZlpDirectoryInfo _Directory = new ZlpDirectoryInfo(DirectoryPath);

            if (_Directory.Exists)
            {                
                SetAttributesNormal(_Directory);

                var Files = _Directory.GetFiles("*.*", SearchOption.AllDirectories);             

                foreach (ZlpFileInfo File in Files)
                {
                    File.Delete();
                }

                foreach (ZlpDirectoryInfo Directory in _Directory.GetDirectories())
                {
                    Directory.Delete(true);
                }

                if (RemoveDirectory)
                {
                    _Directory.Delete();
                }
            }            
        }

        public async Task RemoveDirectory(string DirectoryPath, bool RemoveDirectory, Action<string, int> Progress)
        {
            var Tsk = Task.Run(() =>
            {
                ZlpDirectoryInfo _Directory = new ZlpDirectoryInfo(DirectoryPath);

                if (_Directory.Exists)
                {
                    Progress(string.Empty, 0);

                    SetAttributesNormal(_Directory);

                    var Files = _Directory.GetFiles("*.*", SearchOption.AllDirectories);
                    var Counter = 0;

                    foreach (ZlpFileInfo File in Files)
                    {
                        File.Delete();
                        
                        Counter++;

                        if (Progress != null)
                        {
                            int Percent = System.Convert.ToInt16(Math.Round(((double)Counter / Files.Length * 100)));

                            Progress(File.Name, Percent);
                        }
                    }

                    foreach (ZlpDirectoryInfo Directory in _Directory.GetDirectories())
                    {
                        Directory.Delete(true);
                    }

                    if (RemoveDirectory)
                    {
                        _Directory.Delete();
                    }
                }
            });

            await Tsk;            
        }

        public async Task<string> GetCRC32(ZlpFileInfo File, Action<string, int> Progress)
        {
            return await Task.Run(() =>
            {
                uint r = 0;
                using (var s = File.OpenRead())
                {
                    byte[] buff = new byte[1024];
                    int len = s.Read(buff, 0, buff.Length);
                    r = Crc32Algorithm.Compute(buff, 0, len);
                    uint Counter = 0;
                    int Internal = 0;
                    while ((len = s.Read(buff, 0, buff.Length)) > 0)
                    {
                        r = Crc32Algorithm.Append(r, buff, 0, len);

                        if (Progress != null)
                        {
                            Counter = Counter + 1024;

                            int Percent = System.Convert.ToInt16(Math.Round(((double)Counter / s.Length * 100)));

                            if (Percent > Internal)
                            {
                                Internal = Percent;
                                Progress(File.Name, Percent);
                            }
                        }                        
                    }
                }

                return Convert.ToString(r, 16).ToUpper();
            });

        }

        public ZlpFileInfo GetFileFromDirectory(string Directory, string FileName)
        {
            ZlpDirectoryInfo Di = new ZlpDirectoryInfo(Directory);

            return Di.GetFiles("*.*", SearchOption.AllDirectories).Where(x => x.Name == FileName).FirstOrDefault();
        }

        public List<ZlpFileInfo> GetFiles(string Directory)
        {            
            return new ZlpDirectoryInfo(Directory).GetFiles("*.*", SearchOption.AllDirectories).ToList();
        }

        public List<string> GetFilesPath(string Directory)
        {
            return GetFiles(Directory).Select(x=>x.FullName).ToList();
        }

        public bool FileExists(string Directory, string FileName)
        {
            return GetFileFromDirectory(Directory, FileName) != null;
        }

        public bool FileExists(string Directory, string FileName, out string FullPath)
        {
            ZlpFileInfo FileFromDirectory = GetFileFromDirectory(Directory, FileName);

            if (FileFromDirectory != null)
            {
                FullPath = FileFromDirectory.FullName;
                return true;
            }

            FullPath = string.Empty;

            return false;
        }

        public string GetHash(string FileName)
        {
            using (var md5 = MD5.Create())
            {                
                using (var fileHandle = ZlpIOHelper.CreateFileHandle(FileName, ZetaLongPaths.Native.CreationDisposition.OpenExisting, ZetaLongPaths.Native.FileAccess.GenericRead, ZetaLongPaths.Native.FileShare.Read))
                {
                    using (var stream = new System.IO.FileStream(fileHandle, System.IO.FileAccess.Read))
                    {
                        var hash = md5.ComputeHash(stream);
                        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                    }
                }
            }
        }

        public bool IsDirectoryEmpty(string Dir, SearchOption SearchOption = SearchOption.AllDirectories)
        {
            return ZlpIOHelper.GetFiles(Dir, "*.*", SearchOption).Length == 0;            
        }        
    }
}
