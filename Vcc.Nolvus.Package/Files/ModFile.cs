using System;
using System.Collections.Generic;
using System.Xml;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Events;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Package.Mods;
using ZetaLongPaths;

namespace Vcc.Nolvus.Package.Files
{
    public class ModFile
    {
        #region Properties

        public string Name { get; set; }
        public string FileName { get; set; }
        public bool TakenFromArchive
        {
            get
            {
                return Found(ServiceSingleton.Instances.WorkingInstance.SettingsManager.ArchiveDir);
            }
        }
        public string LocationFileName
        {
            get
            {
                if (TakenFromArchive)
                {
                    string Path;

                    Found(ServiceSingleton.Instances.WorkingInstance.SettingsManager.ArchiveDir, out Path);

                    return Path;
                }
                else
                {
                    return Path.Combine(ServiceSingleton.Folders.DownloadDirectory, FileName);
                }
            }
        }
        public long Size { get; set; }
        public string DownloadLink { get; set; }
        public string MirrorDownloadLink { get; set; }
        public string CRC32 { get; set; }
        public bool ExtractInSubdirectory { get; set; }
        public InstallableElement Element { get; set; }
        public bool RequireManualDownload { get; set; }
        /* xxHash64 (Wabbajack hash), used when the package has no CRC32 for the file */
        public string XXHash { get; set; }
        /* the archive is shared with other mods: keep it after install */
        public bool Keep { get; set; }
        public List<string> ManifestDownloadLinks { get; private set; }
        public bool HasDirectDownload
        {
            get
            {
                return (ManifestDownloadLinks != null && ManifestDownloadLinks.Count > 0) || IsSiteUrl(DownloadLink);
            }
        }
        public string VersionedFileName
        {
            get
            {
                return (Element.Name + "-v" + Element.Version + new FileInfo(FileName).Extension);
            }
        }              

        #endregion

        #region Methods

        public virtual void Load(XmlNode Node, InstallableElement InstallableElement)
        {
            Name = Node["Name"].InnerText;
            FileName = Node["FileName"].InnerText;
            Size = System.Convert.ToInt64(Node["Size"].InnerText);
            Element = InstallableElement;            
            CRC32 = Node["CRC32"].InnerText;
            DownloadLink = ResolveDownloadLink(Node["DownloadLink"].InnerText);

            XXHash = Node["XXHash"] != null ? Node["XXHash"].InnerText.Trim() : string.Empty;
            Keep = Node["Keep"] != null && System.Convert.ToBoolean(Node["Keep"].InnerText);

            if (Node["RequireManualDownload"] != null)
            {
                RequireManualDownload = System.Convert.ToBoolean(Node["RequireManualDownload"].InnerText);
            }

            if (Node["MirrorDownloadLink"] != null)
            {
                MirrorDownloadLink = ResolveDownloadLink(Node["MirrorDownloadLink"].InnerText);
            }
            else
            {
                MirrorDownloadLink = string.Empty;
            }

            try
            {
                ManifestDownloadLinks = ServiceSingleton.Files.GetManifestDownloadLinks(FileName, Size) ?? new List<string>();
            }
            catch
            {
                ManifestDownloadLinks = new List<string>();
            }
        }

        protected static bool IsSiteUrl(string Link)
        {
            if (string.IsNullOrWhiteSpace(Link))
            {
                return false;
            }

            try
            {
                var SiteHost = new Uri(ServiceSingleton.Globals.SiteUrl).Host;
                var LinkHost = new Uri(Link).Host;

                return string.Equals(LinkHost, SiteHost, StringComparison.OrdinalIgnoreCase) ||
                       LinkHost.EndsWith("." + SiteHost, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string ResolveDownloadLink(string Link)
        {
            if (string.IsNullOrWhiteSpace(Link))
            {
                return string.Empty;
            }

            Uri ParsedLink;

            if (Uri.TryCreate(Link, UriKind.Absolute, out ParsedLink) &&
                (ParsedLink.Scheme == Uri.UriSchemeHttp || ParsedLink.Scheme == Uri.UriSchemeHttps))
            {
                return Link;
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

            return new Uri(new Uri(BaseUrl), Link).AbsoluteUri;
        }

        public override string ToString()
        {
            return FileName;
        }

        private bool Found(string Dir, out string FullPath)
        {
            FullPath = string.Empty;

            if (!(Dir != string.Empty))
            {
                return false;
            }

            if (!ServiceSingleton.Files.FileExists(Dir, FileName, out FullPath) && !ServiceSingleton.Files.FileExists(Dir, VersionedFileName, out FullPath))
            {
                return false;
            }

            return true;
        }

        private bool Found(string Dir)
        {
            string FullPath = string.Empty;

            if (!(Dir != string.Empty))
            {
                return false;
            }

            if (!ServiceSingleton.Files.FileExists(Dir, FileName, out FullPath) && !ServiceSingleton.Files.FileExists(Dir, VersionedFileName, out FullPath))
            {
                return false;
            }

            return true;
        }

        public bool Exist()
        {
            return Found(ServiceSingleton.Folders.DownloadDirectory) || Found(ServiceSingleton.Instances.WorkingInstance.SettingsManager.ArchiveDir);
        }

        public ZlpFileInfo GetFileInfo()
        {
            return new ZlpFileInfo(LocationFileName);
        }

        public void Delete()
        {
            var FileInfo = GetFileInfo();

            if (FileInfo.Exists)
            {
                FileInfo.Delete();
            }
        }

        public async Task Move(string DestinationDirectory, Action<string, int> Progress)
        {
            var Tsk = Task.Run(() => 
            {
                var SourceFile = GetFileInfo();
                var ArchivedFile = new ZlpFileInfo(Path.Combine(DestinationDirectory, SourceFile.Name));

                if (!ZlpIOHelper.FileExists(ArchivedFile.FullName))
                {
                    SourceFile.CopyTo(ArchivedFile, Progress);
                }

                SourceFile.Delete();
            });

            await Tsk;          
        }

        protected async Task DownloadFileDirect(string Link, DownloadProgressChangedHandler OnProgress)
        {
            try
            {
                ServiceSingleton.Logger.Log(string.Format("Downloading file {0}", FileName));

                if (GoogleDrive.IsDriveLink(Link))
                {
                    Link = await GoogleDrive.Resolve(Link);
                    ServiceSingleton.Logger.Log(string.Format("Google Drive link for {0}: {1}", FileName, Link));
                }

                if (WabbajackCdn.IsCdnLink(Link))
                {
                    await WabbajackCdn.Download(Link, Path.Combine(ServiceSingleton.Folders.DownloadDirectory, FileName), FileName, OnProgress);
                    return;
                }

                await ServiceSingleton.Files.DownloadFile(Link, Path.Combine(ServiceSingleton.Folders.DownloadDirectory, FileName), OnProgress);
            }
            catch (Exception ex)
            {                
                throw ex;
            }
        }

        protected virtual async Task DoDownload(string Link, DownloadProgressChangedHandler OnProgress)
        {
            await DownloadFileDirect(Link, OnProgress);
        }

        /* The installer writes CRC32 without leading zeros ("19A6F8D"); packages may hold them ("019A6F8D"). */
        private static bool SameCRC(string Expected, string Actual)
        {
            string A = (Expected ?? string.Empty).Trim().TrimStart('0');
            string B = (Actual ?? string.Empty).Trim().TrimStart('0');

            return string.Equals(A, B, StringComparison.OrdinalIgnoreCase);
        }

        public async Task<bool> CRCCheck(Action<string, int> HashProgress = null)
        {
            return await Task.Run(async () =>
            {
                try
                {
                    var FileInfo = GetFileInfo();

                    ServiceSingleton.Logger.Log(string.Format("Checking CRC for file {0}", FileName));

                    if ((CRC32 ?? string.Empty).Trim() == string.Empty && !string.IsNullOrEmpty(XXHash))
                    {
                        if (!FileInfo.Exists)
                        {
                            return false;
                        }

                        var Good = FileInfo.Length > 0 && (Size <= 0 || FileInfo.Length == Size);

                        if (Good)
                        {
                            var Hash = Vcc.Nolvus.Package.Wabbajack.XXHash64.HashFile(FileInfo.FullName, Pct => { if (HashProgress != null) HashProgress(FileName, Pct); });
                            ServiceSingleton.Logger.Log(string.Format("xxHash for file {0}: {1} (expected {2})", FileName, Hash, XXHash));
                            Good = Hash == XXHash;
                        }

                        if (!Good)
                        {
                            ServiceSingleton.Logger.Log(string.Format("Deleting bad file {0}", FileName));
                            Delete();
                        }

                        return Good;
                    }

                    var FileCRC32 = await ServiceSingleton.Files.GetCRC32(FileInfo, HashProgress);

                    if (CRC32 == string.Empty || !FileInfo.Exists || FileInfo.Length == 0 || !SameCRC(CRC32, FileCRC32))
                    {
                        ServiceSingleton.Logger.Log(string.Format("CRC check failed for file {0} ==> {1} should be {2} ", FileName, FileCRC32, CRC32));
                        ServiceSingleton.Logger.Log(string.Format("Deleting bad file {0}", FileName));

                        Delete();

                        return false;
                    }

                    ServiceSingleton.Logger.Log(string.Format("CRC validated for file {0}", FileName));

                    return true;
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            });
        }
        
        public async Task Download(DownloadProgressChangedHandler OnProgress, Action<string, int> HashProgress, int RetryCount, Func<IBrowserInstance> Browser)
        {
            var Tsk = Task.Run(async () =>
            {
                var Links = new List<Tuple<string, bool>>();

                if (ManifestDownloadLinks != null)
                {
                    foreach (string ManifestLink in ManifestDownloadLinks)
                    {
                        if (!string.IsNullOrWhiteSpace(ManifestLink))
                        {
                            Links.Add(Tuple.Create(ManifestLink, true));
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(DownloadLink))
                {
                    Links.Add(Tuple.Create(DownloadLink, false));
                }

                if (!string.IsNullOrWhiteSpace(MirrorDownloadLink))
                {
                    Links.Add(Tuple.Create(MirrorDownloadLink, false));
                }

                Links = Links
                    .GroupBy(x => x.Item1, StringComparer.OrdinalIgnoreCase)
                    .Select(x => x.First())
                    .ToList();

                if (Links.Count == 0)
                {
                    throw new Exception(string.Format("No download link found for file {0}!", FileName));
                }

                Exception LastException = null;

                foreach (var Link in Links)
                {
                    try
                    {
                        await InternalDownload(Link.Item1, OnProgress, HashProgress, RetryCount, Browser, Link.Item2);
                        return;
                    }
                    catch (Exception ex)
                    {
                        LastException = ex;

                        if (Link != Links.Last())
                        {
                            ServiceSingleton.Logger.Log(string.Format("Download failed for {0}, trying next link : {1}", FileName, ex.Message));
                        }
                    }
                }

                if (LastException != null)
                {
                    throw LastException;
                }
            });

            await Tsk;
        }

        private async Task InternalDownload(string Link, DownloadProgressChangedHandler OnProgress, Action<string, int> HashProgress, int RetryCount, Func<IBrowserInstance> Browser, bool IsDirectLink = false)
        {
            var Tsk = Task.Run(async () =>
            {
                var Tries = 0;
                Exception CaughtException = null;

                while (true)
                {
                    ServiceSingleton.Logger.Log(string.Format("Checking file {0}", FileName));

                    if (!Exist())
                    {
                        ServiceSingleton.Logger.Log(string.Format("File {0} not found!", FileName));
                        ServiceSingleton.Logger.Log(string.Format("Trying to download file {0} ({1}/{2})", FileName, Tries.ToString(), RetryCount.ToString()));

                        try
                        {
                            if (RequireManualDownload && !IsDirectLink)
                            {
                                await Browser().AwaitUserDownload(Link, FileName, OnProgress);
                            }
                            else if (IsDirectLink)
                            {
                                await DownloadFileDirect(Link, OnProgress);
                            }
                            else
                            {
                                await DoDownload(Link, OnProgress);
                            }
                        }
                        catch (Exception ex)
                        {
                            CaughtException = ex;

                            if (ex.InnerException != null) CaughtException = ex.InnerException;

                            ServiceSingleton.Logger.Log(string.Format("Error during file download {0} with error {1}", FileName, CaughtException.Message));

                            if (CaughtException is UnauthorizedAccessException)
                            {
                                throw new Exception(string.Format("Download refused for file {0} : {1}", FileName, CaughtException.Message));
                            }
                        }
                    }
                    else
                    {
                        ServiceSingleton.Logger.Log(string.Format("File exists ({0}), about to check crc", LocationFileName));
                    }

                    if (await CRCCheck(HashProgress))
                    {
                        break;
                    }
                    else if (Tries == RetryCount)
                    {
                        ServiceSingleton.Logger.Log(string.Format("Download retry count reached for file {0}", FileName));

                        if (CaughtException != null)
                        {
                            throw new Exception(string.Format("Unable to download file {0} after {1} retries with error {2}!", FileName, RetryCount.ToString(), CaughtException.Message));
                        }
                        else
                        {
                            throw new Exception(string.Format("Unable to download file {0} after {1} retries!", FileName, RetryCount.ToString()));
                        }

                    }

                    Tries++;
                }
            });

            await Tsk;
        }       

        public async Task Extract(ExtractProgressChangedHandler OnProgress)
        {
            var Tsk = Task.Run(async() => 
            {
                try
                {
                    ServiceSingleton.Logger.Log(string.Format("Extracting file {0}", FileName));
                    await ServiceSingleton.Files.ExtractFile(LocationFileName, Path.Combine(ServiceSingleton.Folders.ExtractDirectory, Element.ExtractSubDir), OnProgress);
                }
                catch(Exception ex)
                {
                    ServiceSingleton.Logger.Log(string.Format("Error during file extract {0} with error {1}", FileName, ex.Message));
                    throw ex;
                }
            });

            await Tsk;
        }

        public async Task Archive(string ArchivePath, Action<string, int> Progress)
        {
            var Tsk = Task.Run(async () => 
            {
                if (!ZlpIOHelper.DirectoryExists(ArchivePath))
                {
                    ZlpIOHelper.CreateDirectory(ArchivePath);
                }                

                if (!TakenFromArchive)
                {                
                    await Move(ArchivePath, Progress);                                   
                }                
            });

            await Tsk;
        }

        #endregion        
    }
}
