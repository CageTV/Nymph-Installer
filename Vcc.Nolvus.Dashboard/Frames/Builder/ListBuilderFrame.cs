using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aspose.Imaging.FileFormats.Webp;
using Newtonsoft.Json.Linq;
using Vcc.Nolvus.Components;
using Vcc.Nolvus.Core.Enums;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Dashboard.Forms;
using Vcc.Nolvus.Dashboard.Frames.Instance;
using Vcc.Nolvus.Dashboard.Frames.Installer;

namespace Vcc.Nolvus.Dashboard.Frames.Builder
{
    public partial class ListBuilderFrame : DashboardFrame
    {
        private const string DummyTag = "__dummy__";
        private static readonly HashSet<string> RootKeep = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "mods", "profiles", "downloads", "categories.dat", "nexuscatmap.dat", "ModOrganizer.ini"
        };
        private static readonly HashSet<string> RootTemp = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "__temp__", "logs", "crashdumps", "overwrite", "webcache"
        };
        private bool _Importing;

        private Process _Process;
        private bool _Building;
        private bool _StopRequested;
        private string _PythonExe;
        private string _PythonPrefix = string.Empty;
        private string _SavedProfile = string.Empty;
        private string _SavedAdditionalProfiles = string.Empty;
        private string _LastInstance = string.Empty;
        private readonly List<string> _WjInclude = new List<string>();
        private readonly List<string> _WjSkip = new List<string>();
        private readonly Dictionary<string, string> _TreeOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string _Stopper = string.Empty;
        private string _LastErrorLine = string.Empty;

        private sealed class WabbajackOptions
        {
            public string Instance;
            public string Profile;
            public string Domain;
            public string Version;
            public string Output;
            public string Name;
            public string Author;
            public string Website;
            public string Readme;
            public string Description;
            public string Image;
            public string Community;
            public string MachineUrl;
            public string AdditionalProfiles;
            public string Downloads;
            public bool Nsfw;
            public bool TextureRecompression;
            public bool AutoReport;
            public string ModOverridesFile;
            public string TreeOverridesFile;
        }

        public ListBuilderFrame()
        {
            InitializeComponent();
            HookEvents();
        }

        public ListBuilderFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)
        {
            InitializeComponent();
            HookEvents();
        }

        private void HookEvents()
        {
            CmbProfile.SelectedIndexChanged += delegate
            {
                if (!_Building && !_Importing)
                {
                    LoadWjMods();
                    LoadTreeOverrides();
                    LoadAdditionalProfiles();
                    RefreshTree();
                }
            };
        }

        private string SettingsFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ListBuilder.settings"); }
        }

        private string ScriptDir
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ListBuilder"); }
        }

        private string ScriptPath
        {
            get { return Path.Combine(ScriptDir, "build_nymph_package.py"); }
        }

        private string ScriptPathWj
        {
            get { return Path.Combine(ScriptDir, "build_wabbajack.py"); }
        }

        private string DefaultOutput
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                    "NymphInstaller", "ListBuilder");
            }
        }

        protected override void OnLoad()
        {
            SetupFrame();
        }

        protected override Task OnLoadedAsync()
        {
            SetupFrame();
            return Task.CompletedTask;
        }

        private void SetupFrame()
        {
            try
            {
                ServiceSingleton.Dashboard.Title("Nymph Installer - [List Builder]");
                ServiceSingleton.Dashboard.Info("Create a list: details, folder modes and compile");

                LblStepText.Text = "List Builder - Create a list";

                LoadSettings();

                if (string.IsNullOrWhiteSpace(TxtDomain.Text))
                {
                    TxtDomain.Text = "skyrimspecialedition";
                }

                if (string.IsNullOrWhiteSpace(TxtVersion.Text))
                {
                    TxtVersion.Text = "1.0.0";
                }

                if (string.IsNullOrWhiteSpace(TxtOutput.Text))
                {
                    TxtOutput.Text = DefaultOutput;
                }

                if (string.IsNullOrWhiteSpace(TxtWjAuthor.Text))
                {
                    TxtWjAuthor.Text = "Nymph Nerds";
                }

                if (string.IsNullOrWhiteSpace(TxtWjWebsite.Text))
                {
                    TxtWjWebsite.Text = "https://nymphnerds.com";
                }

                LoadProfiles();
                ApplyInstanceDownloads();
                LoadWjMods();
                LoadTreeOverrides();
                LoadAdditionalProfiles();
                RefreshTree();
                UpdateImagePreview();
            }
            catch (Exception ex)
            {
                AppendLog("Could not load the screen: " + ex.Message);
            }
        }

        private static string EncodeValue(string value)
        {
            return (value ?? string.Empty)
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n")
                .Replace("\r", "\\n")
                .Trim();
        }

        private static string DecodeValue(string value)
        {
            return (value ?? string.Empty).Replace("\\n", Environment.NewLine);
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    foreach (string line in File.ReadAllLines(SettingsFile))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0)
                        {
                            continue;
                        }

                        string key = line.Substring(0, eq).Trim();
                        string value = line.Substring(eq + 1);

                        switch (key)
                        {
                            case "instance":
                                TxtInstance.Text = value;
                                break;
                            case "profile":
                                _SavedProfile = value;
                                break;
                            case "domain":
                                TxtDomain.Text = value;
                                break;
                            case "version":
                                TxtVersion.Text = value;
                                break;
                            case "output":
                                TxtOutput.Text = value;
                                break;
                            case "downloads":
                                TxtDownloads.Text = value;
                                break;
                            case "wabbajack":
                                ChkWabbajack.Checked = value == "1";
                                break;
                            case "nymphpackage":
                                ChkNymphPackage.Checked = value != "0";
                                break;
                            case "wjname":
                                TxtWjName.Text = value;
                                break;
                            case "wjauthor":
                                TxtWjAuthor.Text = value;
                                break;
                            case "wjwebsite":
                                TxtWjWebsite.Text = value;
                                break;
                            case "image":
                                TxtWjImage.Text = value;
                                break;
                            case "description":
                                TxtWjDescription.Text = DecodeValue(value);
                                break;
                            case "readme":
                                TxtWjReadme.Text = value;
                                break;
                            case "community":
                                TxtWjCommunity.Text = value;
                                break;
                            case "machineurl":
                                TxtWjMachineUrl.Text = value;
                                break;
                            case "nsfw":
                                ChkNsfw.Checked = value == "1";
                                break;
                            case "texture":
                                ChkTextureRecompression.Checked = value == "1";
                                break;
                            case "autoreport":
                                ChkAutoReport.Checked = value == "1";
                                break;
                            case "additionalprofiles":
                                _SavedAdditionalProfiles = value;
                                break;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private string GetAdditionalProfiles()
        {
            var names = new List<string>();
            foreach (object item in ClbAdditionalProfiles.CheckedItems)
            {
                if (item != null)
                {
                    names.Add(item.ToString());
                }
            }
            return string.Join(";", names.ToArray());
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllLines(SettingsFile, new[]
                {
                    "instance=" + TxtInstance.Text.Trim(),
                    "profile=" + CmbProfile.Text.Trim(),
                    "domain=" + TxtDomain.Text.Trim(),
                    "version=" + TxtVersion.Text.Trim(),
                    "output=" + TxtOutput.Text.Trim(),
                    "downloads=" + TxtDownloads.Text.Trim(),
                    "wabbajack=" + (ChkWabbajack.Checked ? "1" : "0"),
                    "nymphpackage=" + (ChkNymphPackage.Checked ? "1" : "0"),
                    "wjname=" + TxtWjName.Text.Trim(),
                    "wjauthor=" + TxtWjAuthor.Text.Trim(),
                    "wjwebsite=" + TxtWjWebsite.Text.Trim(),
                    "image=" + TxtWjImage.Text.Trim(),
                    "description=" + EncodeValue(TxtWjDescription.Text),
                    "readme=" + TxtWjReadme.Text.Trim(),
                    "community=" + TxtWjCommunity.Text.Trim(),
                    "machineurl=" + TxtWjMachineUrl.Text.Trim(),
                    "nsfw=" + (ChkNsfw.Checked ? "1" : "0"),
                    "texture=" + (ChkTextureRecompression.Checked ? "1" : "0"),
                    "autoreport=" + (ChkAutoReport.Checked ? "1" : "0"),
                    "additionalprofiles=" + GetAdditionalProfiles()
                });
            }
            catch
            {
            }
        }

        private void LoadProfiles()
        {
            string current = !string.IsNullOrEmpty(_SavedProfile) ? _SavedProfile : CmbProfile.Text;
            _SavedProfile = string.Empty;

            CmbProfile.Items.Clear();

            string instance = TxtInstance.Text.Trim();
            if (instance.Length == 0)
            {
                return;
            }

            string profilesDir = Path.Combine(instance, "profiles");
            if (!Directory.Exists(profilesDir))
            {
                return;
            }

            try
            {
                var names = Directory.GetDirectories(profilesDir)
                    .Where(d => File.Exists(Path.Combine(d, "modlist.txt")))
                    .Select(d => Path.GetFileName(d))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (string name in names)
                {
                    CmbProfile.Items.Add(name);
                }

                if (current.Length > 0 && names.Contains(current, StringComparer.OrdinalIgnoreCase))
                {
                    CmbProfile.SelectedItem = names.First(n => string.Equals(n, current, StringComparison.OrdinalIgnoreCase));
                }
                else if (names.Count == 1)
                {
                    CmbProfile.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not list profiles: " + ex.Message);
            }
        }

        private void ApplyInstanceDownloads()
        {
            string instance = TxtInstance.Text.Trim();
            if (instance.Length == 0)
            {
                return;
            }

            string previousDefault = _LastInstance.Length > 0 ? Path.Combine(_LastInstance, "downloads") : string.Empty;
            string currentDownloads = TxtDownloads.Text.Trim();
            if (currentDownloads.Length == 0 ||
                (previousDefault.Length > 0 && string.Equals(currentDownloads, previousDefault, StringComparison.OrdinalIgnoreCase)))
            {
                string candidate = Path.Combine(instance, "downloads");
                TxtDownloads.Text = Directory.Exists(candidate) ? candidate : string.Empty;
            }

            _LastInstance = instance;
        }

        private void LoadAdditionalProfiles()
        {
            if (ClbAdditionalProfiles == null)
            {
                return;
            }

            var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object item in ClbAdditionalProfiles.CheckedItems)
            {
                if (item != null)
                {
                    wanted.Add(item.ToString());
                }
            }

            if (_SavedAdditionalProfiles.Length > 0)
            {
                foreach (string part in _SavedAdditionalProfiles.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string name = part.Trim();
                    if (name.Length > 0)
                    {
                        wanted.Add(name);
                    }
                }
                _SavedAdditionalProfiles = string.Empty;
            }

            string currentProfile = CmbProfile.Text.Trim();
            ClbAdditionalProfiles.Items.Clear();

            string instance = TxtInstance.Text.Trim();
            if (instance.Length == 0)
            {
                return;
            }

            string profilesDir = Path.Combine(instance, "profiles");
            if (!Directory.Exists(profilesDir))
            {
                return;
            }

            try
            {
                IEnumerable<string> dirs = Directory.GetDirectories(profilesDir)
                    .Where(d => File.Exists(Path.Combine(d, "modlist.txt")))
                    .OrderBy(d => d, StringComparer.OrdinalIgnoreCase);

                foreach (string dir in dirs)
                {
                    string name = Path.GetFileName(dir);
                    if (string.Equals(name, currentProfile, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    int index = ClbAdditionalProfiles.Items.Add(name);
                    if (wanted.Contains(name))
                    {
                        ClbAdditionalProfiles.SetItemChecked(index, true);
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not list profiles: " + ex.Message);
            }
        }

        private string WjModsFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ListBuilder.wjmods.txt"); }
        }

        private string TreeOverridesFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ListBuilder.wjtree.txt"); }
        }

        private string CurrentKey
        {
            get
            {
                string instance = TxtInstance.Text.Trim().TrimEnd('\\', '/').ToLowerInvariant();
                return instance + "|" + CmbProfile.Text.Trim();
            }
        }

        private void LoadWjMods()
        {
            _WjInclude.Clear();
            _WjSkip.Clear();

            string key = CurrentKey;
            try
            {
                if (File.Exists(WjModsFile))
                {
                    string section = null;
                    foreach (string raw in File.ReadAllLines(WjModsFile))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0)
                        {
                            continue;
                        }
                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            section = line.Substring(1, line.Length - 2);
                            continue;
                        }
                        if (section == null || !string.Equals(section, key, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        if (line.StartsWith("include=", StringComparison.OrdinalIgnoreCase))
                        {
                            string name = line.Substring("include=".Length).Trim();
                            if (name.Length > 0)
                            {
                                _WjInclude.Add(name);
                            }
                        }
                        else if (line.StartsWith("skip=", StringComparison.OrdinalIgnoreCase))
                        {
                            string name = line.Substring("skip=".Length).Trim();
                            if (name.Length > 0)
                            {
                                _WjSkip.Add(name);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not read the mod Include / Skip file: " + ex.Message);
            }

            UpdateWjModsLabel();
        }

        private void SaveWjMods()
        {
            string key = CurrentKey;
            var blocks = new List<KeyValuePair<string, List<string>>>();

            try
            {
                if (File.Exists(WjModsFile))
                {
                    List<string> body = null;
                    foreach (string raw in File.ReadAllLines(WjModsFile))
                    {
                        string line = raw.Trim();
                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            body = new List<string>();
                            blocks.Add(new KeyValuePair<string, List<string>>(line.Substring(1, line.Length - 2), body));
                            continue;
                        }
                        if (body != null && line.Length > 0)
                        {
                            body.Add(line);
                        }
                    }
                }

                blocks.RemoveAll(b => string.Equals(b.Key, key, StringComparison.OrdinalIgnoreCase));

                var newBody = new List<string>();
                foreach (string name in _WjInclude)
                {
                    newBody.Add("include=" + name);
                }
                foreach (string name in _WjSkip)
                {
                    newBody.Add("skip=" + name);
                }
                if (newBody.Count > 0)
                {
                    blocks.Add(new KeyValuePair<string, List<string>>(key, newBody));
                }

                var lines = new List<string>();
                foreach (var block in blocks)
                {
                    lines.Add("[" + block.Key + "]");
                    lines.AddRange(block.Value);
                }
                File.WriteAllLines(WjModsFile, lines.ToArray());
            }
            catch (Exception ex)
            {
                AppendLog("Could not save the mod Include / Skip file: " + ex.Message);
            }
        }

        private void UpdateWjModsLabel()
        {
            if (LblWjMods == null)
            {
                return;
            }

            if (_WjInclude.Count == 0 && _WjSkip.Count == 0)
            {
                LblWjMods.Text = "No mod Include / Skip overrides";
            }
            else
            {
                LblWjMods.Text = string.Format("Wabbajack overrides: {0} Include, {1} Skip", _WjInclude.Count, _WjSkip.Count);
            }
        }

        private static string TreeModeToKey(string mode)
        {
            if (string.Equals(mode, "NoMatchInclude", StringComparison.OrdinalIgnoreCase))
            {
                return "nomatchinclude";
            }
            return (mode ?? string.Empty).ToLowerInvariant();
        }

        private static string TreeKeyToMode(string key)
        {
            switch ((key ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "ignore":
                    return "Ignore";
                case "nomatchinclude":
                    return "NoMatchInclude";
                case "include":
                    return "Include";
                default:
                    return string.Empty;
            }
        }

        private void LoadTreeOverrides()
        {
            _TreeOverrides.Clear();

            string key = CurrentKey;
            try
            {
                if (File.Exists(TreeOverridesFile))
                {
                    string section = null;
                    foreach (string raw in File.ReadAllLines(TreeOverridesFile))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0)
                        {
                            continue;
                        }
                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            section = line.Substring(1, line.Length - 2);
                            continue;
                        }
                        if (section == null || !string.Equals(section, key, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        int eq = line.IndexOf('=');
                        if (eq <= 0)
                        {
                            continue;
                        }
                        string mode = TreeKeyToMode(line.Substring(0, eq));
                        string rel = line.Substring(eq + 1).Trim().Replace('/', '\\').Trim('\\');
                        if (mode.Length > 0 && rel.Length > 0)
                        {
                            _TreeOverrides[rel] = mode;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not read the folder mode file: " + ex.Message);
            }

            if (TreeRoot != null)
            {
                TreeRoot.Invalidate();
            }
        }

        private void SaveTreeOverrides()
        {
            string key = CurrentKey;
            var blocks = new List<KeyValuePair<string, List<string>>>();

            try
            {
                if (File.Exists(TreeOverridesFile))
                {
                    List<string> body = null;
                    foreach (string raw in File.ReadAllLines(TreeOverridesFile))
                    {
                        string line = raw.Trim();
                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            body = new List<string>();
                            blocks.Add(new KeyValuePair<string, List<string>>(line.Substring(1, line.Length - 2), body));
                            continue;
                        }
                        if (body != null && line.Length > 0)
                        {
                            body.Add(line);
                        }
                    }
                }

                blocks.RemoveAll(b => string.Equals(b.Key, key, StringComparison.OrdinalIgnoreCase));

                var newBody = new List<string>();
                foreach (KeyValuePair<string, string> pair in _TreeOverrides.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
                {
                    newBody.Add(TreeModeToKey(pair.Value) + "=" + pair.Key);
                }
                if (newBody.Count > 0)
                {
                    blocks.Add(new KeyValuePair<string, List<string>>(key, newBody));
                }

                var lines = new List<string>();
                foreach (var block in blocks)
                {
                    lines.Add("[" + block.Key + "]");
                    lines.AddRange(block.Value);
                }
                File.WriteAllLines(TreeOverridesFile, lines.ToArray());
            }
            catch (Exception ex)
            {
                AppendLog("Could not save the folder mode file: " + ex.Message);
            }
        }

        private static bool IsModChild(string rel)
        {
            return rel.StartsWith("mods\\", StringComparison.OrdinalIgnoreCase) && rel.IndexOf('\\', 5) < 0;
        }

        private static bool IsBackupFolder(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            string low = name.Trim().ToLowerInvariant();
            return low.EndsWith("backup") || (low.StartsWith("_") && low.Contains("backup"));
        }

        private static string DefaultRootMode(string name, bool isDir)
        {
            if (RootKeep.Contains(name))
            {
                return string.Empty;
            }
            if (RootTemp.Contains(name))
            {
                return "Ignore";
            }
            if (isDir && IsBackupFolder(name))
            {
                return "Ignore";
            }
            if (!isDir)
            {
                string ext = Path.GetExtension(name).ToLowerInvariant();
                if (ext == ".bat" || ext == ".png" || ext == ".txt")
                {
                    return string.Empty;
                }
            }
            // MO2 runtime files and folders are inlined so the installed list is a
            // complete MO2 setup (ModOrganizer.exe, tools, plugins, Stock Game, ...).
            return "NoMatchInclude";
        }

        private string GetTreeMode(string rel)
        {
            if (string.IsNullOrEmpty(rel) || string.Equals(rel, DummyTag, StringComparison.Ordinal))
            {
                return string.Empty;
            }
            if (string.Equals(rel, "mods", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            if (IsModChild(rel))
            {
                string modName = rel.Substring(5);
                if (_WjInclude.Any(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase)))
                {
                    return "Include";
                }
                if (_WjSkip.Any(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase)))
                {
                    return "Ignore";
                }
                return string.Empty;
            }

            string explicitMode;
            if (_TreeOverrides.TryGetValue(rel, out explicitMode))
            {
                return explicitMode;
            }

            if (rel.IndexOf('\\') < 0)
            {
                string instance = TxtInstance.Text.Trim();
                if (instance.Length > 0)
                {
                    bool isDir = Directory.Exists(Path.Combine(instance, rel));
                    string defaultMode = DefaultRootMode(rel, isDir);
                    if (defaultMode.Length > 0)
                    {
                        return defaultMode;
                    }
                }
            }

            return string.Empty;
        }

        private static string ModeDisplay(string mode)
        {
            return mode == "NoMatchInclude" ? "No Match Include" : mode;
        }

        private void RefreshTree()
        {
            if (TreeRoot == null)
            {
                return;
            }

            TreeRoot.BeginUpdate();
            try
            {
                TreeRoot.Nodes.Clear();
                string instance = TxtInstance.Text.Trim();
                if (instance.Length == 0 || !Directory.Exists(instance))
                {
                    return;
                }

                var root = new DirectoryInfo(instance);
                foreach (DirectoryInfo dir in root.GetDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                {
                    TreeRoot.Nodes.Add(MakeTreeNode(dir.Name, dir.Name, true));
                }
                foreach (FileInfo file in root.GetFiles().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                {
                    TreeRoot.Nodes.Add(MakeTreeNode(file.Name, file.Name, false));
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not read the MO2 instance folder: " + ex.Message);
            }
            finally
            {
                TreeRoot.EndUpdate();
            }
        }

        private TreeNode MakeTreeNode(string relPath, string name, bool isDir)
        {
            var node = new TreeNode(name);
            node.Tag = relPath;
            if (isDir)
            {
                bool hasChild = false;
                try
                {
                    hasChild = Directory.EnumerateFileSystemEntries(Path.Combine(TxtInstance.Text.Trim(), relPath)).Any();
                }
                catch
                {
                }
                if (hasChild)
                {
                    var dummy = new TreeNode("...");
                    dummy.Tag = DummyTag;
                    node.Nodes.Add(dummy);
                }
            }
            return node;
        }

        private void PopulateChildren(TreeNode parent, string relPath)
        {
            parent.Nodes.Clear();
            string instance = TxtInstance.Text.Trim();
            if (instance.Length == 0 || relPath.Length == 0)
            {
                return;
            }

            string full = Path.Combine(instance, relPath);
            var dir = new DirectoryInfo(full);
            if (!dir.Exists)
            {
                return;
            }

            try
            {
                parent.Nodes.AddRange(dir.GetDirectories()
                    .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(d => MakeTreeNode(relPath + "\\" + d.Name, d.Name, true))
                    .ToArray());
                parent.Nodes.AddRange(dir.GetFiles()
                    .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(f => MakeTreeNode(relPath + "\\" + f.Name, f.Name, false))
                    .ToArray());
            }
            catch (Exception ex)
            {
                AppendLog("Could not read folder " + relPath + ": " + ex.Message);
            }
        }

        private void TreeRoot_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node == null || e.Node.Nodes.Count != 1)
            {
                return;
            }
            string childTag = e.Node.Nodes[0].Tag as string;
            if (!string.Equals(childTag, DummyTag, StringComparison.Ordinal))
            {
                return;
            }
            PopulateChildren(e.Node, e.Node.Tag as string ?? string.Empty);
        }

        private void TreeRoot_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (_Building || e.Node == null)
            {
                return;
            }

            if (e.Button == MouseButtons.Right || e.X >= TreeRoot.ClientSize.Width - ModeColumnWidth - 12)
            {
                TreeRoot.SelectedNode = e.Node;
                ShowModeMenu(e.Node, e.Location);
            }
        }

        private void ShowModeMenu(TreeNode node, Point location)
        {
            string rel = node.Tag as string ?? string.Empty;
            if (rel.Length == 0 || string.Equals(rel, DummyTag, StringComparison.Ordinal))
            {
                return;
            }
            if (string.Equals(rel, "mods", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool modChild = IsModChild(rel);
            string current = GetTreeMode(rel);
            string explicitMode;
            bool hasExplicit = !modChild && _TreeOverrides.TryGetValue(rel, out explicitMode);

            var menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(45, 45, 45);
            menu.ForeColor = Color.White;
            menu.ShowItemToolTips = true;

            AddModeMenuItem(menu, "Ignore", rel, "Ignore",
                modChild ? current == "Ignore" : (hasExplicit && current == "Ignore"),
                modChild ? "Leave this mod out of the .wabbajack" : "Skip this path when compiling");
            AddModeMenuItem(menu, "No Match Include", rel, modChild ? string.Empty : "NoMatchInclude",
                modChild ? current.Length == 0 : (hasExplicit && current == "NoMatchInclude"),
                modChild ? "Default rule: keep the mod when its archive has a download source; inline files with no match"
                         : "Inline files in this path that match no archive");
            AddModeMenuItem(menu, "Include", rel, "Include",
                modChild ? current == "Include" : (hasExplicit && current == "Include"),
                modChild ? "Inline all files of this mod" : "Inline all files in this path");

            if (!modChild)
            {
                menu.Items.Add(new ToolStripSeparator());
                AddModeMenuItem(menu, "Use default", rel, string.Empty, !hasExplicit,
                    "Clear the mode set for this path");
            }

            menu.ItemClicked += delegate(object s, ToolStripItemClickedEventArgs args)
            {
                string tag = args.ClickedItem.Tag as string ?? string.Empty;
                int bar = tag.IndexOf('|');
                if (bar <= 0)
                {
                    return;
                }
                string targetRel = tag.Substring(0, bar);
                string mode = tag.Substring(bar + 1);
                SetTreeMode(targetRel, mode.Length == 0 ? null : mode);
            };

            menu.Show(TreeRoot, location);
        }

        private void AddModeMenuItem(ContextMenuStrip menu, string text, string rel, string mode, bool isChecked, string tip)
        {
            var item = new ToolStripMenuItem(text);
            item.ForeColor = Color.White;
            item.BackColor = Color.FromArgb(45, 45, 45);
            item.Checked = isChecked;
            item.ToolTipText = tip ?? string.Empty;
            item.Tag = rel + "|" + (mode ?? string.Empty);
            menu.Items.Add(item);
        }

        private void SetTreeMode(string rel, string mode)
        {
            if (_Building || string.IsNullOrEmpty(rel))
            {
                return;
            }

            if (IsModChild(rel))
            {
                string modName = rel.Substring(5);
                for (int i = _WjInclude.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(_WjInclude[i], modName, StringComparison.OrdinalIgnoreCase))
                    {
                        _WjInclude.RemoveAt(i);
                    }
                }
                for (int i = _WjSkip.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(_WjSkip[i], modName, StringComparison.OrdinalIgnoreCase))
                    {
                        _WjSkip.RemoveAt(i);
                    }
                }

                if (mode == "Include")
                {
                    _WjInclude.Add(modName);
                }
                else if (mode == "Ignore")
                {
                    _WjSkip.Add(modName);
                }

                SaveWjMods();
                UpdateWjModsLabel();
                TreeRoot.Invalidate();
                return;
            }

            _TreeOverrides.Remove(rel);
            if (!string.IsNullOrEmpty(mode))
            {
                _TreeOverrides[rel] = mode;
            }
            SaveTreeOverrides();
            TreeRoot.Invalidate();
        }

        private const int ModeColumnWidth = 132;
        private const int ModeColumnMargin = 6;

        private void TreeRoot_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null)
            {
                return;
            }

            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            int width = TreeRoot.ClientSize.Width;
            Rectangle row = new Rectangle(0, e.Bounds.Top, width, e.Bounds.Height);
            using (var back = new SolidBrush(selected ? Color.FromArgb(80, 80, 80) : Color.FromArgb(35, 35, 35)))
            {
                e.Graphics.FillRectangle(back, row);
            }

            string rel = e.Node.Tag as string ?? string.Empty;
            string name = e.Node.Text;
            int nameWidth = Math.Max(20, width - ModeColumnWidth - 16 - e.Bounds.Left);
            var nameRect = new Rectangle(e.Bounds.Left + 2, e.Bounds.Top, nameWidth, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, name, TreeRoot.Font, nameRect, Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (string.Equals(rel, DummyTag, StringComparison.Ordinal))
            {
                return;
            }

            string mode = GetTreeMode(rel);
            if (mode.Length == 0)
            {
                return;
            }

            var modeRect = new Rectangle(width - ModeColumnWidth - ModeColumnMargin, e.Bounds.Top + 1, ModeColumnWidth, e.Bounds.Height - 2);
            using (var modeBack = new SolidBrush(Color.FromArgb(60, 60, 60)))
            {
                e.Graphics.FillRectangle(modeBack, modeRect);
            }
            using (var modeBorder = new Pen(string.Equals(mode, "Ignore", StringComparison.OrdinalIgnoreCase) ? Color.FromArgb(110, 110, 110) : NymphTheme.Orange))
            {
                e.Graphics.DrawRectangle(modeBorder, modeRect.X, modeRect.Y, modeRect.Width - 1, modeRect.Height - 1);
            }
            TextRenderer.DrawText(e.Graphics, ModeDisplay(mode), TreeRoot.Font, modeRect, Color.FromArgb(230, 230, 230),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void TabMain_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= TabMain.TabPages.Count)
            {
                return;
            }

            Rectangle bounds = e.Bounds;
            bool selected = TabMain.SelectedIndex == e.Index;
            using (var back = new SolidBrush(selected ? Color.FromArgb(72, 72, 72) : Color.FromArgb(38, 38, 38)))
            {
                e.Graphics.FillRectangle(back, bounds);
            }

            var textRect = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height - 3);
            TextRenderer.DrawText(e.Graphics, TabMain.TabPages[e.Index].Text, TabMain.Font, textRect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            if (selected)
            {
                using (var accent = new SolidBrush(NymphTheme.Orange))
                {
                    e.Graphics.FillRectangle(accent, bounds.X + 2, bounds.Bottom - 3, bounds.Width - 4, 3);
                }
            }
        }

        private void UpdateImagePreview()
        {
            string path = TxtWjImage.Text.Trim();
            Image old = PicCover.Image;
            PicCover.Image = null;
            if (old != null)
            {
                old.Dispose();
            }

            if (path.Length == 0 || !File.Exists(path))
            {
                return;
            }

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var image = Image.FromStream(stream))
                {
                    PicCover.Image = new Bitmap(image);
                }
            }
            catch
            {
                // GDI+ cannot read WebP. Use Aspose.Imaging for the cover preview.
                try
                {
                    using (WebPImage image = (WebPImage)Aspose.Imaging.Image.Load(path))
                    {
                        using (Image bitmap = image.ToBitmap())
                        {
                            PicCover.Image = new Bitmap(bitmap);
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private void TxtWjImage_Leave(object sender, EventArgs e)
        {
            if (!_Building)
            {
                UpdateImagePreview();
            }
        }

        private void BtnBrowseImage_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Select the cover image";
                dialog.Filter = "Image files (*.webp;*.png;*.jpg;*.jpeg)|*.webp;*.png;*.jpg;*.jpeg|All files (*.*)|*.*";

                string existing = TxtWjImage.Text.Trim();
                if (existing.Length > 0)
                {
                    try
                    {
                        string dir = Path.GetDirectoryName(existing);
                        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                        {
                            dialog.InitialDirectory = dir;
                        }
                    }
                    catch
                    {
                    }
                }

                if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    TxtWjImage.Text = dialog.FileName;
                    UpdateImagePreview();
                }
            }
        }

        private void BtnBrowseDownloads_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the folder that holds the downloaded mod archives.";
                dialog.ShowNewFolderButton = false;

                string existing = TxtDownloads.Text.Trim();
                if (Directory.Exists(existing))
                {
                    dialog.SelectedPath = existing;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    TxtDownloads.Text = dialog.SelectedPath;
                }
            }
        }

        private static List<string> ReadEnabledMods(string instance, string profile)
        {
            var result = new List<string>();
            string modList = Path.Combine(instance, "profiles", profile, "modlist.txt");
            if (!File.Exists(modList))
            {
                return result;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in File.ReadAllLines(modList))
            {
                string line = raw.Trim();
                if (line.Length < 2 || line[0] != '+')
                {
                    continue;
                }
                string name = line.Substring(1);
                if (name.EndsWith("_separator", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (name.Length > 0 && seen.Add(name))
                {
                    result.Add(name);
                }
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private void BtnWjMods_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            string instance = TxtInstance.Text.Trim();
            string profile = CmbProfile.Text.Trim();

            if (instance.Length == 0 || !Directory.Exists(instance))
            {
                NolvusMessageBox.ShowMessage("List Builder", "Select an MO2 instance folder first.", MessageBoxType.Error);
                return;
            }

            if (profile.Length == 0)
            {
                NolvusMessageBox.ShowMessage("List Builder", "Select a profile.", MessageBoxType.Error);
                return;
            }

            LoadWjMods();
            List<string> mods = ReadEnabledMods(instance, profile);
            if (mods.Count == 0)
            {
                NolvusMessageBox.ShowMessage("List Builder", "No enabled mods were found in profile '" + profile + "'.", MessageBoxType.Error);
                return;
            }

            using (var dialog = new WabbajackModsDialog(mods, _WjInclude, _WjSkip))
            {
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _WjInclude.Clear();
                    _WjSkip.Clear();
                    _WjInclude.AddRange(dialog.IncludeMods);
                    _WjSkip.AddRange(dialog.SkipMods);
                    SaveWjMods();
                    UpdateWjModsLabel();
                    TreeRoot.Invalidate();
                }
            }
        }

        private void ReloadForInstance()
        {
            LoadProfiles();
            ApplyInstanceDownloads();
            LoadWjMods();
            LoadTreeOverrides();
            LoadAdditionalProfiles();
            RefreshTree();
        }

        private void TxtInstance_Leave(object sender, EventArgs e)
        {
            if (!_Building && !_Importing)
            {
                ReloadForInstance();
            }
        }

        private void BtnBrowseInstance_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the MO2 instance folder (contains mods, profiles and downloads).";
                dialog.ShowNewFolderButton = false;

                if (Directory.Exists(TxtInstance.Text.Trim()))
                {
                    dialog.SelectedPath = TxtInstance.Text.Trim();
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    TxtInstance.Text = dialog.SelectedPath;
                    ReloadForInstance();
                }
            }
        }

        private void BtnBrowseOutput_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the folder for InstallPackage.xml, InstallPackage.zip and the .wabbajack file.";
                dialog.ShowNewFolderButton = true;

                string existing = TxtOutput.Text.Trim();
                if (Directory.Exists(existing))
                {
                    dialog.SelectedPath = existing;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    TxtOutput.Text = dialog.SelectedPath;
                }
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private void ResolvePython()
        {
            if (!string.IsNullOrEmpty(_PythonExe))
            {
                return;
            }

            string[][] candidates =
            {
                new[] { "python", "" },
                new[] { "py", "-3 " }
            };

            foreach (string[] candidate in candidates)
            {
                try
                {
                    var startInfo = new ProcessStartInfo(candidate[0], candidate[1] + "--version")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using (var process = Process.Start(startInfo))
                    {
                        string output = process.StandardOutput.ReadToEnd();
                        string error = process.StandardError.ReadToEnd();
                        process.WaitForExit(10000);

                        if (process.ExitCode == 0 && (output + error).IndexOf("Python 3", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _PythonExe = candidate[0];
                            _PythonPrefix = candidate[1];
                            return;
                        }
                    }
                }
                catch
                {
                }
            }

            throw new Exception("Python 3 was not found. Install Python 3 (python.org) and make sure the 'python' command works in a terminal. The List Builder uses the MO2 Vault recipe engine, which needs Python 3.");
        }

        private bool RunBuilder(string instance, string profile, string domain, string version, string output)
        {
            ResolvePython();

            var args = new StringBuilder();
            args.Append(_PythonPrefix);
            args.Append("-u ").Append(Quote(ScriptPath));
            args.Append(" --instance ").Append(Quote(instance));
            args.Append(" --profile ").Append(Quote(profile));
            args.Append(" --domain ").Append(Quote(domain));
            args.Append(" --version ").Append(Quote(version));
            args.Append(" --output ").Append(Quote(output));

            string sevenZip = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lib", "7z.exe");
            if (File.Exists(sevenZip))
            {
                args.Append(" --sevenzip ").Append(Quote(sevenZip));
            }

            return RunPythonScript(args.ToString());
        }

        private bool RunWabbajack(WabbajackOptions options)
        {
            ResolvePython();

            var args = new StringBuilder();
            args.Append(_PythonPrefix);
            args.Append("-u ").Append(Quote(ScriptPathWj));
            args.Append(" --instance ").Append(Quote(options.Instance));
            args.Append(" --profile ").Append(Quote(options.Profile));
            args.Append(" --domain ").Append(Quote(options.Domain));
            args.Append(" --version ").Append(Quote(options.Version));
            args.Append(" --output ").Append(Quote(options.Output));

            AppendOption(args, "--name", options.Name);
            AppendOption(args, "--author", options.Author);
            AppendOption(args, "--website", options.Website);
            AppendOption(args, "--readme", options.Readme);
            AppendOption(args, "--description", options.Description);
            AppendOption(args, "--image", options.Image);
            AppendOption(args, "--community", options.Community);
            AppendOption(args, "--machine-url", options.MachineUrl);
            AppendOption(args, "--additional-profiles", options.AdditionalProfiles);

            string instanceDownloads = string.Empty;
            try
            {
                instanceDownloads = Path.Combine(options.Instance, "downloads");
            }
            catch
            {
            }
            if (options.Downloads.Length > 0 &&
                !string.Equals(options.Downloads.TrimEnd('\\', '/'), instanceDownloads.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
            {
                AppendOption(args, "--downloads", options.Downloads);
            }

            if (options.Nsfw)
            {
                args.Append(" --nsfw");
            }
            if (options.TextureRecompression)
            {
                args.Append(" --texture-recompression");
            }
            if (options.AutoReport)
            {
                args.Append(" --auto-report");
            }

            if (!string.IsNullOrEmpty(options.ModOverridesFile))
            {
                args.Append(" --mod-overrides ").Append(Quote(options.ModOverridesFile));
            }
            if (!string.IsNullOrEmpty(options.TreeOverridesFile))
            {
                args.Append(" --tree-overrides ").Append(Quote(options.TreeOverridesFile));
            }

            return RunPythonScript(args.ToString());
        }

        private static void AppendOption(StringBuilder args, string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                args.Append(" ").Append(name).Append(" ").Append(Quote(value));
            }
        }

        private bool RunPythonScript(string arguments)
        {
            ResolvePython();

            var startInfo = new ProcessStartInfo(_PythonExe, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = ScriptDir,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            startInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            startInfo.EnvironmentVariables["PYTHONUTF8"] = "1";

            var process = new Process { StartInfo = startInfo };
            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                {
                    CaptureFailureLine(e.Data);
                    AppendLog(e.Data);
                }
            };
            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    CaptureFailureLine(e.Data);
                    AppendLog("[error] " + e.Data);
                }
            };

            _Process = process;

            try
            {
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();

                return process.ExitCode == 0;
            }
            finally
            {
                _Process = null;
            }
        }

        private void CaptureFailureLine(string line)
        {
            if (line == null)
            {
                return;
            }

            string trimmed = line.Trim();
            if (trimmed.StartsWith("STOPPER:", StringComparison.OrdinalIgnoreCase))
            {
                _Stopper = trimmed.Substring("STOPPER:".Length).Trim();
            }
            else if (trimmed.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
            {
                _LastErrorLine = trimmed.Substring("ERROR:".Length).Trim();
            }
        }

        private string FailureReason()
        {
            if (!string.IsNullOrEmpty(_Stopper))
            {
                return _Stopper;
            }
            if (!string.IsNullOrEmpty(_LastErrorLine))
            {
                return _LastErrorLine;
            }
            return "Unknown error. See the log.";
        }

        private void AppendLog(string line)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    Invoke((Action<string>)AppendLog, line);
                }
                catch
                {
                }
                return;
            }

            TxtLog.AppendText(line + Environment.NewLine);
        }

        private void SetStatus(string text)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    Invoke((Action<string>)SetStatus, text);
                }
                catch
                {
                }
                return;
            }
            LblCompileStatus.Text = text;
        }

        private void SetBuilding(bool building)
        {
            _Building = building;

            PnlDetails.Enabled = !building;
            PnlTree.Enabled = !building;
            BtnBuild.Enabled = !building;
            BtnOpenOutput.Enabled = !building;
            BtnBack.Enabled = !building;
            BtnStop.Enabled = building;
            BtnBuild.Text = building ? "Compiling..." : "Compile List";

            if (building)
            {
                ServiceSingleton.Dashboard.Status("Compiling the list...");
            }
            else
            {
                ServiceSingleton.Dashboard.NoStatus();
            }
        }

        private async void BtnBuild_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            string instance = TxtInstance.Text.Trim();
            string profile = CmbProfile.Text.Trim();
            string domain = TxtDomain.Text.Trim();
            string version = TxtVersion.Text.Trim();
            string output = TxtOutput.Text.Trim();

            if (instance.Length == 0 || !Directory.Exists(instance))
            {
                NolvusMessageBox.ShowMessage("List Builder", "Select an MO2 instance folder first.", MessageBoxType.Error);
                return;
            }

            if (profile.Length == 0)
            {
                NolvusMessageBox.ShowMessage("List Builder", "Select a profile.", MessageBoxType.Error);
                return;
            }

            if (domain.Length == 0)
            {
                domain = "skyrimspecialedition";
                TxtDomain.Text = domain;
            }

            if (version.Length == 0)
            {
                version = "1.0.0";
                TxtVersion.Text = version;
            }

            if (output.Length == 0)
            {
                output = DefaultOutput;
                TxtOutput.Text = output;
            }

            bool buildWabbajack = ChkWabbajack.Checked;
            bool buildNymphPkg = ChkNymphPackage.Checked;

            if (!buildWabbajack && !buildNymphPkg)
            {
                NolvusMessageBox.ShowMessage("List Builder", "Tick a build option in Modlist Details:\n'Also build Nymph InstallPackage.zip' or 'Build a Wabbajack file'.", MessageBoxType.Error);
                return;
            }

            if (buildNymphPkg && !File.Exists(ScriptPath))
            {
                NolvusMessageBox.ShowMessage("List Builder", "List Builder files are missing:\n" + ScriptPath, MessageBoxType.Error);
                return;
            }

            if (buildWabbajack && !File.Exists(ScriptPathWj))
            {
                NolvusMessageBox.ShowMessage("List Builder", "Wabbajack builder file is missing:\n" + ScriptPathWj, MessageBoxType.Error);
                return;
            }

            string overridesFile = string.Empty;
            string treeOverridesFile = string.Empty;

            if (buildWabbajack)
            {
                try
                {
                    if (_WjInclude.Count > 0 || _WjSkip.Count > 0)
                    {
                        var overrideLines = new List<string>();
                        foreach (string name in _WjInclude)
                        {
                            overrideLines.Add("include|" + name);
                        }
                        foreach (string name in _WjSkip)
                        {
                            overrideLines.Add("skip|" + name);
                        }
                        overridesFile = Path.Combine(Path.GetTempPath(), "nymph_wj_mods_" + Guid.NewGuid().ToString("N") + ".txt");
                        File.WriteAllLines(overridesFile, overrideLines.ToArray(), new UTF8Encoding(false));
                    }

                    if (_TreeOverrides.Count > 0)
                    {
                        var treeLines = new List<string>();
                        foreach (KeyValuePair<string, string> pair in _TreeOverrides)
                        {
                            if (IsModChild(pair.Key))
                            {
                                continue;
                            }
                            treeLines.Add(TreeModeToKey(pair.Value) + "|" + pair.Key);
                        }
                        if (treeLines.Count > 0)
                        {
                            treeOverridesFile = Path.Combine(Path.GetTempPath(), "nymph_wj_tree_" + Guid.NewGuid().ToString("N") + ".txt");
                            File.WriteAllLines(treeOverridesFile, treeLines.ToArray(), new UTF8Encoding(false));
                        }
                    }
                }
                catch (Exception ex)
                {
                    NolvusMessageBox.ShowMessage("List Builder", "Could not write the folder mode list:\n" + ex.Message, MessageBoxType.Error);
                    return;
                }
            }

            string wjName = TxtWjName.Text.Trim();
            string wjAuthor = TxtWjAuthor.Text.Trim();
            string wjWebsite = TxtWjWebsite.Text.Trim();
            string downloads = TxtDownloads.Text.Trim();

            var options = new WabbajackOptions
            {
                Instance = instance,
                Profile = profile,
                Domain = domain,
                Version = version,
                Output = output,
                Name = wjName,
                Author = wjAuthor,
                Website = wjWebsite,
                Readme = TxtWjReadme.Text.Trim(),
                Description = TxtWjDescription.Text.Trim(),
                Image = TxtWjImage.Text.Trim(),
                Community = TxtWjCommunity.Text.Trim(),
                MachineUrl = TxtWjMachineUrl.Text.Trim(),
                AdditionalProfiles = GetAdditionalProfiles(),
                Downloads = downloads,
                Nsfw = ChkNsfw.Checked,
                TextureRecompression = ChkTextureRecompression.Checked,
                AutoReport = ChkAutoReport.Checked,
                ModOverridesFile = overridesFile,
                TreeOverridesFile = treeOverridesFile
            };

            _StopRequested = false;
            SaveSettings();
            TabMain.SelectedTab = TabCompile;
            SetBuilding(true);
            TxtLog.Clear();
            LblCompileStatus.Text = "Compiling the list...";
            AppendLog("Starting compile...");
            AppendLog("");

            try
            {
                bool ok = true;
                string nymphReason = string.Empty;

                if (buildNymphPkg)
                {
                    _Stopper = string.Empty;
                    _LastErrorLine = string.Empty;
                    ok = await Task.Run(() => RunBuilder(instance, profile, domain, version, output));
                    if (_StopRequested)
                    {
                        AppendLog("");
                        AppendLog("Compile stopped.");
                        SetStatus("Stopped.");
                        return;
                    }
                    nymphReason = ok ? string.Empty : FailureReason();
                    AppendLog("");
                    AppendLog(ok ? "Nymph package finished." : "The Nymph package build failed: " + nymphReason);
                }

                bool wjOk = true;
                string wjReason = string.Empty;
                if (buildWabbajack)
                {
                    AppendLog("");
                    AppendLog("Starting Wabbajack build...");
                    AppendLog("");
                    SetStatus("Compiling the Wabbajack list...");
                    _Stopper = string.Empty;
                    _LastErrorLine = string.Empty;
                    wjOk = await Task.Run(() => RunWabbajack(options));
                    if (_StopRequested)
                    {
                        AppendLog("");
                        AppendLog("Compile stopped.");
                        SetStatus("Stopped.");
                        return;
                    }
                    wjReason = wjOk ? string.Empty : FailureReason();
                    AppendLog("");
                    AppendLog(wjOk ? "Wabbajack file finished." : "The Wabbajack build failed: " + wjReason);
                }

                if (ok && wjOk)
                {
                    SetStatus("Compile finished.");
                    AppendLog("Compile finished. Output: " + output);
                    string title = wjName.Length > 0 ? wjName : profile;
                    string message;
                    if (buildWabbajack && buildNymphPkg)
                    {
                        message = "InstallPackage.zip and " + title + ".wabbajack are ready in:\n\n" + output +
                                  "\n\nUpload InstallPackage.zip to the site for this list version.\n\n" +
                                  "Install the .wabbajack with the Wabbajack screen (Instances screen or list selection screen).";
                    }
                    else if (buildWabbajack)
                    {
                        message = title + ".wabbajack is ready in:\n\n" + output +
                                  "\n\nInstall it with the Wabbajack screen (Instances screen or list selection screen).";
                    }
                    else
                    {
                        message = "InstallPackage.zip is ready in:\n\n" + output +
                                  "\n\nUpload InstallPackage.zip to the site for this list version.";
                    }
                    NolvusMessageBox.ShowMessage("List Builder", message, MessageBoxType.Info);
                }
                else
                {
                    SetStatus("Compile failed.");
                    string details = string.Empty;
                    if (!ok)
                    {
                        details += "Nymph package: " + nymphReason + "\r\n\r\n";
                    }
                    if (!wjOk)
                    {
                        details += "Wabbajack: " + wjReason + "\r\n\r\n";
                    }

                    AppendLog("The compile failed. See the log above for the details.");
                    NolvusMessageBox.ShowMessage("List Builder", "The compile failed.\r\n\r\n" + details + "See the Compilation tab for details.", MessageBoxType.Error);
                }
            }
            catch (Exception ex)
            {
                AppendLog("ERROR: " + ex.Message);
                SetStatus("Compile failed.");
                NolvusMessageBox.ShowMessage("List Builder", ex.Message, MessageBoxType.Error);
            }
            finally
            {
                SetBuilding(false);

                foreach (string temp in new[] { overridesFile, treeOverridesFile })
                {
                    if (!string.IsNullOrEmpty(temp))
                    {
                        try
                        {
                            File.Delete(temp);
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            try
            {
                if (_Process != null && !_Process.HasExited)
                {
                    _StopRequested = true;
                    AppendLog("Stopping the compile...");
                    var kill = Process.Start(new ProcessStartInfo("taskkill", "/PID " + _Process.Id + " /T /F")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    if (kill != null)
                    {
                        kill.WaitForExit(5000);
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog("Could not stop the compile: " + ex.Message);
            }
        }

        private static string JsonText(JObject root, string key)
        {
            JToken token = root[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return string.Empty;
            }
            return token.ToString().Trim();
        }

        private static bool JsonFlag(JObject root, string key)
        {
            JToken token = root[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return false;
            }
            bool value;
            return bool.TryParse(token.ToString(), out value) && value;
        }

        private static List<string> JsonList(JObject root, string key)
        {
            var result = new List<string>();
            JArray array = root[key] as JArray;
            if (array == null)
            {
                return result;
            }
            foreach (JToken item in array)
            {
                string value = (item == null ? string.Empty : item.ToString()).Trim().Replace('/', '\\').Trim('\\');
                if (value.Length > 0 && !result.Contains(value, StringComparer.OrdinalIgnoreCase))
                {
                    result.Add(value);
                }
            }
            return result;
        }

        private static string DomainFromGame(string game)
        {
            string value = (game ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return string.Empty;
            }
            if (string.Equals(value, "SkyrimSpecialEdition", StringComparison.OrdinalIgnoreCase))
            {
                return "skyrimspecialedition";
            }
            return value.ToLowerInvariant();
        }

        private void BtnImportWj_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Import Wabbajack compiler settings";
                dialog.Filter = "Wabbajack compiler settings (*.compiler_settings)|*.compiler_settings|All files (*.*)|*.*";

                string existing = TxtInstance.Text.Trim();
                if (existing.Length > 0 && Directory.Exists(existing))
                {
                    dialog.InitialDirectory = existing;
                }

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    ImportWabbajackSettings(dialog.FileName);
                }
                catch (Exception ex)
                {
                    AppendLog("ERROR: could not import " + dialog.FileName + ": " + ex.Message);
                    NolvusMessageBox.ShowMessage("List Builder", "Could not import the Wabbajack settings file.\r\n\r\n" + ex.Message, MessageBoxType.Error);
                }
            }
        }

        private void ImportWabbajackSettings(string path)
        {
            JObject root = JObject.Parse(File.ReadAllText(path));
            string instance = JsonText(root, "Source");
            string profile = JsonText(root, "Profile");
            string game = JsonText(root, "Game");
            string outputFile = JsonText(root, "OutputFile");
            string downloads = JsonText(root, "Downloads");
            string version = JsonText(root, "ModlistVersion");
            if (version.Length == 0)
            {
                version = JsonText(root, "Version");
            }

            _Importing = true;
            try
            {
                if (instance.Length > 0)
                {
                    TxtInstance.Text = instance;
                }

                LoadProfiles();
                if (profile.Length > 0)
                {
                    int index = -1;
                    for (int i = 0; i < CmbProfile.Items.Count; i++)
                    {
                        if (string.Equals(CmbProfile.Items[i].ToString(), profile, StringComparison.OrdinalIgnoreCase))
                        {
                            index = i;
                            break;
                        }
                    }
                    if (index < 0)
                    {
                        CmbProfile.Items.Add(profile);
                        index = CmbProfile.Items.Count - 1;
                    }
                    CmbProfile.SelectedIndex = index;
                }

                ApplyInstanceDownloads();
                if (downloads.Length > 0)
                {
                    TxtDownloads.Text = downloads;
                }

                string domain = DomainFromGame(game);
                if (domain.Length > 0)
                {
                    TxtDomain.Text = domain;
                }
                if (version.Length > 0)
                {
                    TxtVersion.Text = version;
                }
                if (outputFile.Length > 0)
                {
                    string outDir = Path.GetDirectoryName(outputFile);
                    if (!string.IsNullOrEmpty(outDir))
                    {
                        TxtOutput.Text = outDir;
                    }
                }

                string name = JsonText(root, "ModListName");
                if (name.Length > 0)
                {
                    TxtWjName.Text = name;
                }
                TxtWjAuthor.Text = JsonText(root, "ModListAuthor");
                string website = JsonText(root, "ModListWebsite");
                TxtWjWebsite.Text = website;
                string readme = JsonText(root, "ModListReadme");
                TxtWjReadme.Text = readme.Length > 0 ? readme : website;
                string description = JsonText(root, "ModListDescription");
                TxtWjDescription.Text = description.Replace("\\n", Environment.NewLine);
                TxtWjCommunity.Text = JsonText(root, "ModListCommunity");
                TxtWjMachineUrl.Text = JsonText(root, "MachineUrl");
                string image = JsonText(root, "ModListImage");
                if (image.Length > 0)
                {
                    TxtWjImage.Text = image;
                }
                ChkNsfw.Checked = JsonFlag(root, "ModlistIsNSFW");
                ChkTextureRecompression.Checked = JsonFlag(root, "UseTextureRecompression");
                ChkAutoReport.Checked = JsonFlag(root, "AutoGenerateReport");
                ChkWabbajack.Checked = true;

                List<string> additional = JsonList(root, "AdditionalProfiles");
                _SavedAdditionalProfiles = string.Join(";", additional.ToArray());

                _WjInclude.Clear();
                _WjSkip.Clear();
                _TreeOverrides.Clear();

                // Include first, then NoMatchInclude, then Ignore, so Ignore wins if a path is in two lists.
                List<string> includeEntries = JsonList(root, "Include");
                List<string> noMatchEntries = JsonList(root, "NoMatchInclude");
                List<string> ignoreEntries = JsonList(root, "Ignore");
                foreach (string rel in includeEntries)
                {
                    ApplyImportedPath(rel, "Include");
                }
                foreach (string rel in noMatchEntries)
                {
                    ApplyImportedPath(rel, "NoMatchInclude");
                }
                foreach (string rel in ignoreEntries)
                {
                    ApplyImportedPath(rel, "Ignore");
                }
            }
            finally
            {
                _Importing = false;
            }

            SaveSettings();
            SaveWjMods();
            SaveTreeOverrides();
            UpdateWjModsLabel();
            LoadAdditionalProfiles();
            RefreshTree();
            UpdateImagePreview();

            AppendLog("Imported Wabbajack settings: " + path);
            AppendLog(string.Format("  mods: {0} Include, {1} Skip; folder modes: {2}", _WjInclude.Count, _WjSkip.Count, _TreeOverrides.Count));
        }

        private void ApplyImportedPath(string rel, string mode)
        {
            string normalized = (rel ?? string.Empty).Trim().Replace('/', '\\').Trim('\\');
            if (normalized.Length == 0)
            {
                return;
            }

            if (IsModChild(normalized))
            {
                string modName = normalized.Substring(5);
                if (mode == "Include")
                {
                    if (!_WjSkip.Any(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase)) &&
                        !_WjInclude.Any(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase)))
                    {
                        _WjInclude.Add(modName);
                    }
                }
                else if (mode == "Ignore")
                {
                    _WjInclude.RemoveAll(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase));
                    if (!_WjSkip.Any(n => string.Equals(n, modName, StringComparison.OrdinalIgnoreCase)))
                    {
                        _WjSkip.Add(modName);
                    }
                }
                // NoMatchInclude on a mod is the default rule (keep archive matches, inline the rest).
                return;
            }

            // Ignore is applied before Include / NoMatchInclude by Wabbajack, so Ignore is stored last.
            if (mode == "Include" && _TreeOverrides.TryGetValue(normalized, out string existing) && existing == "Ignore")
            {
                return;
            }
            _TreeOverrides[normalized] = mode;
        }

        private void BtnOpenOutput_Click(object sender, EventArgs e)
        {
            string output = TxtOutput.Text.Trim();
            if (output.Length == 0)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(output);
                Process.Start("explorer.exe", "\"" + output + "\"");
            }
            catch (Exception ex)
            {
                AppendLog("Could not open the folder: " + ex.Message);
            }
        }

        private async void BtnBack_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            if (ServiceSingleton.Instances != null && !ServiceSingleton.Instances.Empty)
            {
                await ServiceSingleton.Dashboard.LoadFrameAsync<InstancesFrame>();
            }
            else
            {
                await ServiceSingleton.Dashboard.LoadFrameAsync<SelectInstanceFrame>();
            }
        }
    }
}
