using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Package.Files;
using Vcc.Nolvus.Package.Wabbajack;
using ZetaLongPaths;

namespace Vcc.Nolvus.Package.Mods
{
    /* A mod installed exactly the way Wabbajack installs it: every file of the mod folder comes from a
       Wabbajack directive (copied from an archive, patched from an archive file, stored in the .wabbajack,
       or a BSA built from staged files). */
    public class WabbajackMod : Mod
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        // own work folder per mod (ExtractSubDir is the first file's CRC: shared archives or no files would collide)
        private string WorkDir
        {
            get { return Path.Combine(ServiceSingleton.Folders.ExtractDirectory, "wj" + Index); }
        }

        protected override void CreateElementIni()
        {
            // Wabbajack usually ships the mod's own meta.ini: keep it
            var MetaFile = Path.Combine(MoDirectoryFullName, "meta.ini");

            if (Display && !ZlpIOHelper.FileExists(MetaFile))
            {
                var Install = Files.Count > 0 ? Files.First().FileName : string.Empty;
                WriteAll(MetaFile, Encoding.UTF8.GetBytes(string.Format(MetaIni, "0", Version, Install, "0")));
            }
        }

        private string ArchiveDir(int Index)
        {
            return Path.Combine(WorkDir, "a" + Index);
        }

        private string StageDir
        {
            get { return Path.Combine(WorkDir, "bsa"); }
        }

        protected override async Task DoDownload(Func<IBrowserInstance> Browser)
        {
            foreach (var File in Files)
            {
                // the same archive can feed several mods: never download one file twice at the same time
                var Lock = FileLocks.GetOrAdd(File.FileName, x => new SemaphoreSlim(1));

                await Lock.WaitAsync();

                try
                {
                    await File.Download(DownloadingProgress, HashingProgress, ServiceSingleton.Settings.RetryCount, Browser);
                }
                finally
                {
                    Lock.Release();
                }
            }
        }

        protected override async Task DoExtract()
        {
            await Task.Run(async () =>
            {
                await ServiceSingleton.Files.RemoveDirectory(WorkDir, true, CleaningProgress);

                try
                {
                    var Index = 0;

                    foreach (var File in Files)
                    {
                        ServiceSingleton.Logger.Log(string.Format("Extracting file {0}", File.FileName));
                        await ServiceSingleton.Files.ExtractFile(File.LocationFileName, ArchiveDir(Index++), ExtractingProgress);
                    }
                }
                catch
                {
                    await ServiceSingleton.Files.RemoveDirectory(WorkDir, true, CleaningProgress);
                    throw;
                }
            });
        }

        protected override Task DoUnpack()
        {
            return Task.FromResult(0);
        }

        protected override Task DoPatch()
        {
            return Task.FromResult(0);
        }

        protected override async Task DoArchive()
        {
            await Task.Run(async () =>
            {
                if (ServiceSingleton.Instances.WorkingInstance.SettingsManager.EnableArchiving)
                {
                    foreach (var File in Files)
                    {
                        await File.Archive(ArchiveFolder, ArchivingProgress);
                    }
                }
                else
                {
                    foreach (var File in Files.Where(x => !x.Keep && !x.TakenFromArchive))
                    {
                        File.Delete();
                    }
                }
            });
        }

        #region Long paths

        private static void EnsureDir(string Dir)
        {
            if (string.IsNullOrEmpty(Dir) || ZlpIOHelper.DirectoryExists(Dir)) return;
            EnsureDir(Path.GetDirectoryName(Dir));
            ZlpIOHelper.CreateDirectory(Dir);
        }

        private static FileStream OpenRead(string FilePath)
        {
            var Handle = ZlpIOHelper.CreateFileHandle(FilePath, ZetaLongPaths.Native.CreationDisposition.OpenExisting, ZetaLongPaths.Native.FileAccess.GenericRead, ZetaLongPaths.Native.FileShare.Read);
            return new FileStream(Handle, FileAccess.Read, 1 << 16);
        }

        private static FileStream OpenCreate(string FilePath)
        {
            var Handle = ZlpIOHelper.CreateFileHandle(FilePath, ZetaLongPaths.Native.CreationDisposition.CreateAlways, ZetaLongPaths.Native.FileAccess.GenericWrite, ZetaLongPaths.Native.FileShare.None);
            return new FileStream(Handle, FileAccess.Write, 1 << 16);
        }

        private static void WriteAll(string FilePath, byte[] Data)
        {
            using (var Output = OpenCreate(FilePath))
            {
                Output.Write(Data, 0, Data.Length);
            }
        }

        #endregion

        #region Sources

        private class SourceFinder
        {
            private readonly WabbajackMod Mod;
            private readonly Dictionary<string, string> Roots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, Dictionary<string, string>> Listings = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, string> UnpackedBsas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public SourceFinder(WabbajackMod Mod)
            {
                this.Mod = Mod;

                for (var i = 0; i < Mod.Files.Count; i++)
                {
                    Roots[Mod.Files[i].FileName] = Mod.ArchiveDir(i);
                }
            }

            private Dictionary<string, string> Listing(string Root)
            {
                Dictionary<string, string> Files;

                if (!Listings.TryGetValue(Root, out Files))
                {
                    Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    if (ZlpIOHelper.DirectoryExists(Root))
                    {
                        foreach (var Info in ZlpIOHelper.GetFiles(Root, "*", SearchOption.AllDirectories))
                        {
                            var F = Info.FullName;
                            Files[F.Substring(Root.Length).TrimStart('\\', '/').Replace('/', '\\')] = F;
                        }
                    }

                    Listings[Root] = Files;
                }

                return Files;
            }

            private string Lookup(string Root, string Inner)
            {
                string Found;
                return Listing(Root).TryGetValue(Inner.Replace('/', '\\').TrimStart('\\'), out Found) ? Found : null;
            }

            /* Archive (or @GAME:path) + chain of inner paths (archive -> BSA -> file) -> a file on disk */
            public string Resolve(string Archive, string Chain)
            {
                var Parts = Chain.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);

                if (Archive.StartsWith("@GAME:"))
                {
                    var GameFile = Path.Combine(ServiceSingleton.Instances.WorkingInstance.SettingsManager.StockGame, Archive.Substring(6));

                    if (Parts.Length == 0)
                    {
                        return ZlpIOHelper.FileExists(GameFile) ? GameFile : null;
                    }

                    // a file inside a game BSA
                    return InsideBsa(GameFile, Parts, 0);
                }

                string Root;

                if (!Roots.TryGetValue(Archive, out Root) || Parts.Length == 0)
                {
                    return null;
                }

                var First = Lookup(Root, Parts[0]);

                if (First == null || Parts.Length == 1)
                {
                    return First;
                }

                return InsideBsa(First, Parts, 1);
            }

            private string InsideBsa(string BsaFile, string[] Parts, int Next)
            {
                if (BsaFile == null || !ZlpIOHelper.FileExists(BsaFile)) return null;

                string Folder;

                if (!UnpackedBsas.TryGetValue(BsaFile, out Folder))
                {
                    Folder = Path.Combine(Mod.WorkDir, "u" + UnpackedBsas.Count);
                    UnpackBsa(BsaFile, Folder);
                    UnpackedBsas[BsaFile] = Folder;
                }

                var Found = Lookup(Folder, Parts[Next]);

                if (Found == null || Next == Parts.Length - 1)
                {
                    return Found;
                }

                return InsideBsa(Found, Parts, Next + 1);
            }
        }

        private static string BSArchExe
        {
            get { return Path.Combine(ServiceSingleton.Folders.LibDirectory, "BSArch.exe"); }
        }

        private static void RunBSArch(string Arguments)
        {
            if (!File.Exists(BSArchExe))
            {
                throw new FileNotFoundException("BSArch.exe is missing from the installer lib folder");
            }

            using (var Process = new Process())
            {
                Process.StartInfo.FileName = BSArchExe;
                Process.StartInfo.Arguments = Arguments;
                Process.StartInfo.CreateNoWindow = true;
                Process.StartInfo.UseShellExecute = false;
                Process.StartInfo.RedirectStandardOutput = true;
                Process.StartInfo.RedirectStandardError = true;
                Process.StartInfo.WorkingDirectory = ServiceSingleton.Folders.LibDirectory;

                var Output = new StringBuilder();
                Process.OutputDataReceived += (s, e) => { if (e.Data != null) Output.AppendLine(e.Data); };
                Process.ErrorDataReceived += (s, e) => { if (e.Data != null) Output.AppendLine(e.Data); };
                Process.Start();
                Process.BeginOutputReadLine();
                Process.BeginErrorReadLine();
                Process.WaitForExit();

                if (Process.ExitCode != 0)
                {
                    var Text = Output.ToString();
                    throw new Exception("BSArch failed (" + Process.ExitCode + "): " + (Text.Length > 400 ? Text.Substring(Text.Length - 400) : Text));
                }
            }
        }

        private static void UnpackBsa(string BsaFile, string Folder)
        {
            EnsureDir(Folder);
            RunBSArch(string.Format("unpack \"{0}\" \"{1}\" -q", BsaFile, Folder));
        }

        private static void PackBsa(string Folder, string BsaFile, long ArchiveFlags, long FileFlags)
        {
            EnsureDir(Folder);

            // pack next to the staging folder (short path), then move it into the mod
            var Packed = Folder.TrimEnd('\\') + ".bsa";
            var Args = string.Format("pack \"{0}\" \"{1}\" -sse -af:0x{2:X} -ff:0x{3:X}", Folder, Packed, ArchiveFlags, FileFlags);

            if ((ArchiveFlags & 0x4) != 0)
            {
                Args += " -z";
            }

            RunBSArch(Args + " -q");

            EnsureDir(Path.GetDirectoryName(BsaFile));
            if (ZlpIOHelper.FileExists(BsaFile)) ZlpIOHelper.DeleteFile(BsaFile);
            ZlpIOHelper.MoveFile(Packed, BsaFile);
        }

        #endregion

        private static readonly string[][] PathMagic =
        {
            new[] { "{--||GAME_PATH_MAGIC_BACK||--}", "\\" },
            new[] { "{--||GAME_PATH_MAGIC_DOUBLE_BACK||--}", "\\\\" },
            new[] { "{--||GAME_PATH_MAGIC_FORWARD||--}", "/" },
            new[] { "{--||MO2_PATH_MAGIC_BACK||--}", "\\" },
            new[] { "{--||MO2_PATH_MAGIC_DOUBLE_BACK||--}", "\\\\" },
            new[] { "{--||MO2_PATH_MAGIC_FORWARD||--}", "/" },
            new[] { "{--||DOWNLOAD_PATH_MAGIC_BACK||--}", "\\" },
            new[] { "{--||DOWNLOAD_PATH_MAGIC_DOUBLE_BACK||--}", "\\\\" },
            new[] { "{--||DOWNLOAD_PATH_MAGIC_FORWARD||--}", "/" }
        };

        private static string Remap(string Text)
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance.SettingsManager;
            var Game = Instance.StockGame.TrimEnd('\\');
            var MO2 = Path.Combine(Instance.InstallDir, "MO2").TrimEnd('\\');
            var Downloads = ServiceSingleton.Folders.DownloadDirectory.TrimEnd('\\');

            foreach (var M in PathMagic)
            {
                string Root = M[0].Contains("GAME") ? Game : M[0].Contains("MO2") ? MO2 : Downloads;
                Text = Text.Replace(M[0], Root.Replace("\\", M[1]));
            }

            return Text;
        }

        private string TargetPath(string Target)
        {
            if (Target.StartsWith("?BSA\\"))
            {
                return Path.Combine(StageDir, Target.Substring(5));
            }

            return Path.Combine(MoDirectoryFullName, Target);
        }

        protected override async Task DoCopy()
        {
            await Task.Run(async () =>
            {
                try
                {
                    ServiceSingleton.Logger.Log(string.Format("Installing mod {0} (Wabbajack)", Name));
                    CopyingProgress(0, 0);

                    var Directives = WabbajackData.DirectivesFor(Name);

                    if (Directives.Any(x => x.Kind == 'P' || x.Kind == 'I' || x.Kind == 'R'))
                    {
                        await WabbajackData.EnsureReady();
                    }

                    await PrepareDirectrory();

                    var Sources = new SourceFinder(this);
                    var Failed = new List<string>();
                    var Counter = 0;

                    foreach (var D in Directives.Where(x => x.Kind != 'B'))
                    {
                        try
                        {
                            var Target = TargetPath(D.Target);
                            EnsureDir(Path.GetDirectoryName(Target));

                            switch (D.Kind)
                            {
                                case 'F':
                                    {
                                        var Source = Sources.Resolve(D.A, D.B);
                                        if (Source == null) throw new FileNotFoundException("source not found: " + D.A + " > " + D.B);
                                        ZlpIOHelper.CopyFile(Source, Target, true);
                                        break;
                                    }
                                case 'P':
                                    {
                                        var Source = Sources.Resolve(D.A, D.B);
                                        if (Source == null) throw new FileNotFoundException("patch source not found: " + D.A + " > " + D.B);
                                        var Delta = WabbajackData.ReadEntry(D.C);

                                        using (var Basis = OpenRead(Source))
                                        using (var Output = OpenCreate(Target))
                                        {
                                            OctoDiff.Apply(Basis, Delta, Output);
                                        }
                                        break;
                                    }
                                case 'I':
                                    WriteAll(Target, WabbajackData.ReadEntry(D.A));
                                    break;
                                case 'R':
                                    WriteAll(Target, new UTF8Encoding(false).GetBytes(Remap(Encoding.UTF8.GetString(WabbajackData.ReadEntry(D.A)))));
                                    break;
                            }
                        }
                        catch (Exception ex)
                        {
                            Failed.Add(D.Target + ": " + ex.Message);
                        }

                        CopyingProgress(++Counter, Directives.Count);
                    }

                    foreach (var D in Directives.Where(x => x.Kind == 'B'))
                    {
                        try
                        {
                            PackBsa(Path.Combine(StageDir, D.A), TargetPath(D.Target), long.Parse(D.B), long.Parse(D.C));
                        }
                        catch (Exception ex)
                        {
                            Failed.Add(D.Target + ": " + ex.Message);
                        }

                        CopyingProgress(++Counter, Directives.Count);
                    }

                    CreateElementIni();

                    if (Failed.Count > 0)
                    {
                        foreach (var F in Failed.Take(50))
                        {
                            ServiceSingleton.Logger.Log("Wabbajack file failed in " + Name + ": " + F);
                        }

                        throw new Exception(string.Format("{0} of {1} files could not be installed. First: {2}", Failed.Count, Directives.Count, Failed[0]));
                    }
                }
                finally
                {
                    await ServiceSingleton.Files.RemoveDirectory(WorkDir, true, CleaningProgress);
                }
            });
        }
    }
}
