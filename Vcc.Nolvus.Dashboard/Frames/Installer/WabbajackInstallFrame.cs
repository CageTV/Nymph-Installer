using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Core.Enums;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Dashboard.Forms;
using Vcc.Nolvus.Dashboard.Frames.Builder;
using Vcc.Nolvus.Dashboard.Frames.Instance;

namespace Vcc.Nolvus.Dashboard.Frames.Installer
{
    public partial class WabbajackInstallFrame : DashboardFrame
    {
        private Process _Process;
        private bool _Building;
        private string _LastInstallDir = string.Empty;
        private string _LastErrorLine = string.Empty;
        private bool _SettingDownloads;
        private string _LastInstall = string.Empty;
        private bool _DownloadsAuto = true;
        private string _LastWabbajack = string.Empty;
        private string _SuggestedInstall = string.Empty;

        public WabbajackInstallFrame()
        {
            InitializeComponent();
        }

        public WabbajackInstallFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)
        {
            InitializeComponent();
            HookInstallEvents();
        }

        private void HookInstallEvents()
        {
            TxtWabbajack.TextChanged += TxtWabbajack_TextChanged;
            TxtInstall.TextChanged += TxtInstall_TextChanged;
            TxtDownloads.TextChanged += TxtDownloads_TextChanged;
            TxtWabbajack.Leave += TxtWabbajack_Leave;
            TxtInstall.Leave += TxtInstall_Leave;
            TxtDownloads.Leave += TxtDownloads_Leave;
        }

        private static string SafeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "WabbajackList";
            }
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, ' ');
            }
            name = name.Trim();
            return name.Length == 0 ? "WabbajackList" : name;
        }

        private static string DefaultInstallFor(string wabbajack)
        {
            string name = string.IsNullOrWhiteSpace(wabbajack)
                ? "WabbajackList"
                : Path.GetFileNameWithoutExtension(wabbajack.Trim());
            string root;
            try
            {
                root = ServiceSingleton.Instances.InstancesDirectory;
            }
            catch
            {
                root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Instances");
            }
            return Path.Combine(root, SafeFolderName(name));
        }

        private void EnsureDownloadsFolder()
        {
            string downloads = TxtDownloads.Text.Trim();
            if (downloads.Length == 0)
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(downloads);
            }
            catch
            {
            }
        }

        private void TxtWabbajack_TextChanged(object sender, EventArgs e)
        {
            if (_Building || _SettingDownloads)
            {
                return;
            }

            string wabbajack = TxtWabbajack.Text.Trim();
            if (string.Equals(wabbajack, _LastWabbajack, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string oldSuggested = _SuggestedInstall;
            _LastWabbajack = wabbajack;
            _SuggestedInstall = DefaultInstallFor(wabbajack);

            if (wabbajack.Length == 0)
            {
                return;
            }

            // Pick the default install folder for the list when the field is empty or
            // still holds the suggestion for the previous list file.
            string currentInstall = TxtInstall.Text.Trim();
            if (currentInstall.Length == 0 ||
                (oldSuggested.Length > 0 && string.Equals(currentInstall, oldSuggested, StringComparison.OrdinalIgnoreCase)))
            {
                _DownloadsAuto = true;
                TxtInstall.Text = _SuggestedInstall;
            }
        }

        private void TxtWabbajack_Leave(object sender, EventArgs e)
        {
            if (!_Building)
            {
                EnsureDownloadsFolder();
            }
        }

        private void TxtInstall_Leave(object sender, EventArgs e)
        {
            if (!_Building)
            {
                EnsureDownloadsFolder();
            }
        }

        private void TxtDownloads_Leave(object sender, EventArgs e)
        {
            if (!_Building)
            {
                EnsureDownloadsFolder();
            }
        }

        private static string ListDownloads(string install)
        {
            if (string.IsNullOrWhiteSpace(install))
            {
                return string.Empty;
            }
            try
            {
                return Path.Combine(install.Trim().TrimEnd('\\', '/'), "downloads");
            }
            catch
            {
                return string.Empty;
            }
        }

        private void TxtInstall_TextChanged(object sender, EventArgs e)
        {
            if (_Building || _SettingDownloads)
            {
                return;
            }

            string install = TxtInstall.Text.Trim();
            string auto = ListDownloads(install);
            if (auto.Length == 0)
            {
                return;
            }

            string current = TxtDownloads.Text.Trim();
            string oldAuto = ListDownloads(_LastInstall);
            bool useAuto = _DownloadsAuto || current.Length == 0 ||
                           (oldAuto.Length > 0 && string.Equals(current, oldAuto, StringComparison.OrdinalIgnoreCase)) ||
                           string.Equals(current, DefaultDownloads, StringComparison.OrdinalIgnoreCase);
            if (useAuto && !string.Equals(current, auto, StringComparison.OrdinalIgnoreCase))
            {
                _SettingDownloads = true;
                try
                {
                    TxtDownloads.Text = auto;
                }
                finally
                {
                    _SettingDownloads = false;
                }
            }

            _LastInstall = install;
        }

        private void TxtDownloads_TextChanged(object sender, EventArgs e)
        {
            if (_Building || _SettingDownloads)
            {
                return;
            }

            // A folder typed or picked by the user is kept as it is.
            _DownloadsAuto = false;
        }

        private string SettingsFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WabbajackInstall.settings"); }
        }

        private string CliPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Tools", "Wabbajack", "cli", "wabbajack-cli.exe"); }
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
                ServiceSingleton.Dashboard.Title("Nymph Installer - [Wabbajack Install]");
                ServiceSingleton.Dashboard.Info("Install a list from a .wabbajack file");

                LblStepText.Text = "Wabbajack Install - Install a list from a .wabbajack file";

                LoadSettings();
            }
            catch (Exception ex)
            {
                AppendLog("Could not load the screen: " + ex.Message);
            }
        }

        private string DefaultDownloads
        {
            get
            {
                try
                {
                    return ServiceSingleton.Instances.ArchivesDirectory;
                }
                catch
                {
                    return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Instances", "ARCHIVE");
                }
            }
        }

        private void LoadSettings()
        {
            _SettingDownloads = true;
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
                            case "wabbajack":
                                TxtWabbajack.Text = value;
                                break;
                            case "url":
                                TxtUrl.Text = value;
                                break;
                            case "install":
                                TxtInstall.Text = value;
                                break;
                            case "downloads":
                                TxtDownloads.Text = value;
                                break;
                        }
                    }
                }
            }
            catch
            {
            }

            _LastInstall = TxtInstall.Text.Trim();
            string auto = ListDownloads(_LastInstall);
            if (auto.Length > 0 &&
                (string.IsNullOrWhiteSpace(TxtDownloads.Text) ||
                 string.Equals(TxtDownloads.Text.Trim(), DefaultDownloads, StringComparison.OrdinalIgnoreCase)))
            {
                TxtDownloads.Text = auto;
                _DownloadsAuto = true;
            }
            else if (string.IsNullOrWhiteSpace(TxtDownloads.Text))
            {
                TxtDownloads.Text = DefaultDownloads;
            }
            else
            {
                _DownloadsAuto = string.Equals(TxtDownloads.Text.Trim(), auto, StringComparison.OrdinalIgnoreCase);
            }
            _SettingDownloads = false;

            _LastWabbajack = TxtWabbajack.Text.Trim();
            _SuggestedInstall = DefaultInstallFor(_LastWabbajack);
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllLines(SettingsFile, new[]
                {
                    "wabbajack=" + TxtWabbajack.Text.Trim(),
                    "url=" + TxtUrl.Text.Trim(),
                    "install=" + TxtInstall.Text.Trim(),
                    "downloads=" + TxtDownloads.Text.Trim()
                });
            }
            catch
            {
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string GuessWabbajackFileName(string url)
        {
            string name = string.Empty;

            try
            {
                name = Path.GetFileName(new Uri(url).LocalPath);
            }
            catch
            {
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return "list.wabbajack";
            }

            if (name.EndsWith(".wabbajack", StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }

            return Path.GetFileNameWithoutExtension(name) + ".wabbajack";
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

        private void SetText(TextBox box, string value)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    Invoke((Action<TextBox, string>)SetText, box, value);
                }
                catch
                {
                }
                return;
            }

            box.Text = value;
        }

        private void BtnBrowseWabbajack_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Select a Wabbajack list file";
                dialog.Filter = "Wabbajack list (*.wabbajack)|*.wabbajack|All files (*.*)|*.*";

                if (TxtWabbajack.Text.Trim().Length > 0)
                {
                    try
                    {
                        string folder = Path.GetDirectoryName(TxtWabbajack.Text.Trim());
                        if (Directory.Exists(folder))
                        {
                            dialog.InitialDirectory = folder;
                        }
                    }
                    catch
                    {
                    }
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    TxtWabbajack.Text = dialog.FileName;
                    TxtUrl.Text = string.Empty;
                    EnsureDownloadsFolder();
                }
            }
        }

        private void BtnBrowseInstall_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the folder where the list will be installed. Wabbajack creates a Mod Organizer 2 instance in this folder.";
                dialog.ShowNewFolderButton = true;

                string existing = TxtInstall.Text.Trim();
                if (Directory.Exists(existing))
                {
                    dialog.SelectedPath = existing;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _DownloadsAuto = true;
                    TxtInstall.Text = dialog.SelectedPath;
                    EnsureDownloadsFolder();
                }
            }
        }

        private void BtnBrowseDownloads_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the folder for downloaded mod archives. You can share it between lists.";
                dialog.ShowNewFolderButton = true;

                string existing = TxtDownloads.Text.Trim();
                if (Directory.Exists(existing))
                {
                    dialog.SelectedPath = existing;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _DownloadsAuto = false;
                    _SettingDownloads = true;
                    try
                    {
                        TxtDownloads.Text = dialog.SelectedPath;
                    }
                    finally
                    {
                        _SettingDownloads = false;
                    }
                    EnsureDownloadsFolder();
                }
            }
        }

        private bool RunWabbajackInstall(string wabbajack, string install, string downloads)
        {
            var args = new StringBuilder();
            args.Append("install -w ").Append(Quote(wabbajack));
            args.Append(" -o ").Append(Quote(install));
            args.Append(" -d ").Append(Quote(downloads));

            var startInfo = new ProcessStartInfo(CliPath, args.ToString())
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(CliPath),
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            startInfo.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

            using (var process = new Process { StartInfo = startInfo })
            {
                process.OutputDataReceived += (sender, e) =>
                {
                    if (e.Data != null)
                    {
                        CaptureLogError(e.Data);
                        AppendLog(e.Data);
                    }
                };
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        CaptureLogError(e.Data);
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
        }

        private void CaptureLogError(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            string trimmed = line.Trim();
            if (trimmed.IndexOf("[FATAL]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                trimmed.IndexOf("[ERROR]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                trimmed.StartsWith("Unhandled exception", StringComparison.OrdinalIgnoreCase) ||
                trimmed.IndexOf("Error while examining the contents", StringComparison.OrdinalIgnoreCase) >= 0 ||
                trimmed.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("STOPPER:", StringComparison.OrdinalIgnoreCase))
            {
                _LastErrorLine = trimmed;
            }
        }

        private void SetBuilding(bool building)
        {
            _Building = building;

            TxtWabbajack.Enabled = !building;
            TxtUrl.Enabled = !building;
            TxtInstall.Enabled = !building;
            TxtDownloads.Enabled = !building;
            BtnBrowseWabbajack.Enabled = !building;
            BtnBrowseInstall.Enabled = !building;
            BtnBrowseDownloads.Enabled = !building;
            BtnInstall.Enabled = !building;
            BtnBack.Enabled = !building;
            BtnPlay.Enabled = !building && _LastInstallDir.Length > 0;
            BtnStop.Enabled = building;
            BtnInstall.Text = building ? "Installing..." : "Install list";

            if (building)
            {
                ServiceSingleton.Dashboard.Status("Installing the Wabbajack list...");
            }
            else
            {
                ServiceSingleton.Dashboard.NoStatus();
            }
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            if (_Building)
            {
                return;
            }

            string wabbajack = TxtWabbajack.Text.Trim();
            string url = TxtUrl.Text.Trim();
            string install = TxtInstall.Text.Trim();
            string downloads = TxtDownloads.Text.Trim();

            if (wabbajack.Length == 0 && url.Length == 0)
            {
                NolvusMessageBox.ShowMessage("Wabbajack Install", "Select a .wabbajack file or enter its URL first.", MessageBoxType.Error);
                return;
            }

            if (install.Length == 0)
            {
                string name = wabbajack.Length > 0 ? Path.GetFileNameWithoutExtension(wabbajack) : "WabbajackList";
                install = Path.Combine(ServiceSingleton.Instances.InstancesDirectory, name);
                TxtInstall.Text = install;
            }

            // The download folder lives inside the list root by default: <install>\downloads.
            string listDownloads = ListDownloads(install);
            if (listDownloads.Length > 0 &&
                (_DownloadsAuto || downloads.Length == 0 ||
                 string.Equals(downloads, DefaultDownloads, StringComparison.OrdinalIgnoreCase)))
            {
                downloads = listDownloads;
            }

            if (downloads.Length == 0)
            {
                downloads = DefaultDownloads;
            }

            _SettingDownloads = true;
            try
            {
                TxtDownloads.Text = downloads;
            }
            finally
            {
                _SettingDownloads = false;
            }
            Directory.CreateDirectory(downloads);

            if (!File.Exists(CliPath))
            {
                NolvusMessageBox.ShowMessage("Wabbajack Install", "Wabbajack files are missing:\n" + CliPath, MessageBoxType.Error);
                return;
            }

            SaveSettings();
            SetBuilding(true);
            TxtLog.Clear();
            _LastErrorLine = string.Empty;
            AppendLog("Starting Wabbajack install...");
            AppendLog("");

            bool ok = false;

            try
            {
                ok = await Task.Run(() =>
                {
                    try
                    {
                        if (url.Length > 0)
                        {
                            Directory.CreateDirectory(downloads);

                            string target = Path.Combine(downloads, GuessWabbajackFileName(url));

                            AppendLog("Downloading the Wabbajack file from " + url + "...");

                            int lastPercent = -10;

                            ServiceSingleton.Files.DownloadFile(url, target, (s, pe) =>
                            {
                                int percent = pe.ProgressPercentage;

                                if (percent >= lastPercent + 10)
                                {
                                    lastPercent = percent;
                                    AppendLog(string.Format("  Download {0}%", percent));
                                }
                            }).GetAwaiter().GetResult();

                            AppendLog("Downloaded: " + target);
                            wabbajack = target;
                            SetText(TxtWabbajack, target);
                        }

                        if (!File.Exists(wabbajack))
                        {
                            AppendLog("ERROR: The Wabbajack file does not exist: " + wabbajack);
                            return false;
                        }

                        Directory.CreateDirectory(downloads);

                        AppendLog("Wabbajack file: " + wabbajack);
                        AppendLog("Install folder: " + install);
                        AppendLog("Downloads folder: " + downloads);
                        AppendLog("");
                        AppendLog("Running the bundled Nymph Wabbajack tool. This can take a long time on big lists.");
                        AppendLog("");

                        return RunWabbajackInstall(wabbajack, install, downloads);
                    }
                    catch (Exception ex)
                    {
                        AppendLog("ERROR: " + ex.Message);
                        return false;
                    }
                });

                AppendLog("");

                if (ok)
                {
                    _LastInstallDir = install;
                    AppendLog("WABBAJACK INSTALL COMPLETE");
                    BtnPlay.Enabled = true;
                    NolvusMessageBox.ShowMessage("Wabbajack Install",
                        "The list is installed in:\n\n" + install +
                        "\n\nUse Play (MO2) to start Mod Organizer.", MessageBoxType.Info);
                }
                else
                {
                    string reason = string.IsNullOrEmpty(_LastErrorLine) ? "Unknown error. See the log." : _LastErrorLine;
                    AppendLog("WABBAJACK INSTALL FAILED: " + reason);
                    NolvusMessageBox.ShowMessage("Wabbajack Install", "The install failed.\r\n\r\n" + reason + "\r\n\r\nSee the log for details.", MessageBoxType.Error);
                }
            }
            catch (Exception ex)
            {
                AppendLog("ERROR: " + ex.Message);
                NolvusMessageBox.ShowMessage("Wabbajack Install", ex.Message, MessageBoxType.Error);
            }
            finally
            {
                SetBuilding(false);
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            try
            {
                if (_Process != null && !_Process.HasExited)
                {
                    AppendLog("Stopping the install...");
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
                AppendLog("Could not stop the install: " + ex.Message);
            }
        }

        private void BtnPlay_Click(object sender, EventArgs e)
        {
            string install = TxtInstall.Text.Trim().Length > 0 ? TxtInstall.Text.Trim() : _LastInstallDir;

            if (install.Length == 0)
            {
                return;
            }

            string exe = Path.Combine(install, "ModOrganizer.exe");
            if (!File.Exists(exe))
            {
                exe = Path.Combine(install, "MO2", "ModOrganizer.exe");
            }

            if (!File.Exists(exe))
            {
                NolvusMessageBox.ShowMessage("Wabbajack Install", "Mod Organizer was not found in:\n" + install, MessageBoxType.Error);
                return;
            }

            if (Process.GetProcessesByName("ModOrganizer").Length != 0)
            {
                NolvusMessageBox.ShowMessage("Mod Organizer 2", "An instance of Mod Organizer 2 is already running!", MessageBoxType.Error);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe) });
            }
            catch (Exception ex)
            {
                NolvusMessageBox.ShowMessage("Wabbajack Install", "Could not start Mod Organizer: " + ex.Message, MessageBoxType.Error);
            }
        }

        private void BtnOpenFolder_Click(object sender, EventArgs e)
        {
            string install = TxtInstall.Text.Trim();

            if (install.Length == 0)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(install);
                Process.Start("explorer.exe", "\"" + install + "\"");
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
