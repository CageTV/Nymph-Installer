using System;
using System.IO;
using System.Xml;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.StockGame.Patcher;
using ZetaLongPaths;

namespace Vcc.Nolvus.Package.Rules
{
    /// <summary>
    /// Copies a file from the stock game's Data folder into the mod folder, and when a patch is given,
    /// applies it (xdelta) so the mod gets a modified copy, the way Wabbajack builds cleaned Creation Club
    /// plugins from the player's own game files. Nothing from the game is downloaded: only the patch.
    ///   Source               file name inside STOCK GAME\Data (e.g. ccbgssse001-fish.esm)
    ///   NewFileName          name in the mod folder (optional, default: Source)
    ///   DestinationDirectory folder inside the mod (optional)
    ///   Patch                xdelta file inside the mod's downloaded archive (optional)
    ///   Hash                 md5 of the result (optional, checked when present)
    /// </summary>
    public class GameFileCopy : Rule
    {
        public string Source { get; set; }
        public string NewFileName { get; set; }
        public string DestinationDirectory { get; set; }
        public string Patch { get; set; }
        public string Hash { get; set; }

        public override bool IsPriority
        {
            get
            {
                return true;
            }
        }

        private static string Text(XmlNode Node, string Name)
        {
            return Node[Name] == null ? string.Empty : Node[Name].InnerText.Trim();
        }

        public override void Load(XmlNode Node)
        {
            base.Load(Node);

            Source = Text(Node, "Source").Replace('/', '\\');
            NewFileName = Text(Node, "NewFileName");
            DestinationDirectory = Text(Node, "DestinationDirectory").Replace('/', '\\');
            Patch = Text(Node, "Patch").Replace('/', '\\');
            Hash = Text(Node, "Hash").ToLowerInvariant();
        }

        public override void Execute(string GamePath, string ExtractDir, string ModDir, string InstanceDir)
        {
            if (!CanExecute(GamePath, ModDir))
            {
                return;
            }

            string SourceFile = Path.Combine(GamePath, "Data", Source);

            if (!ZlpIOHelper.FileExists(SourceFile))
            {
                throw new Exception("Game file " + Source + " is missing from " + Path.Combine(GamePath, "Data") + ". It is copied from your Steam Skyrim folder when the stock game is created.");
            }

            string Folder = DestinationDirectory == string.Empty ? ModDir : Path.Combine(ModDir, DestinationDirectory);

            ZlpIOHelper.CreateDirectory(Folder);

            string Target = Path.Combine(Folder, NewFileName == string.Empty ? Path.GetFileName(Source) : NewFileName);

            if (Patch == string.Empty)
            {
                ZlpIOHelper.CopyFile(SourceFile, Target, true);
            }
            else
            {
                string PatchFile = Path.Combine(ExtractDir, Patch);

                if (!ZlpIOHelper.FileExists(PatchFile))
                {
                    throw new Exception("Patch " + Patch + " is missing from the downloaded archive.");
                }

                var Patcher = new PatcherManager(ServiceSingleton.Folders.DownloadDirectory, ServiceSingleton.Folders.LibDirectory, ServiceSingleton.Folders.PatchDirectory);

                Patcher.PatchFile(SourceFile, Target, PatchFile).GetAwaiter().GetResult();
            }

            if (Hash != string.Empty && ServiceSingleton.Files.GetHash(Target) != Hash)
            {
                throw new Exception("The patched file " + Path.GetFileName(Target) + " does not match. Check that your Steam Skyrim files are the right version.");
            }
        }
    }
}
