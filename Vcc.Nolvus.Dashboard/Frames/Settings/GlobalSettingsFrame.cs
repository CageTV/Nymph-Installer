using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Core.Enums;
using Vcc.Nolvus.Dashboard.Core;
using Vcc.Nolvus.Dashboard.Forms;
using Vcc.Nolvus.Services.Globals;
using Vcc.Nolvus.Browser.Forms;
using Vcc.Nolvus.NexusApi;
using Vcc.Nolvus.NexusApi.Responses;
using Vcc.Nolvus.NexusApi.SSO;
using Vcc.Nolvus.NexusApi.SSO.Events;
using Syncfusion.Windows.Forms.Tools;

namespace Vcc.Nolvus.Dashboard.Frames.Settings
{
    public partial class GlobalSettingsFrame : DashboardFrame
    {
        private const string DefaultNexusUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/86.0.4240.75 Safari/537.36";
        private NexusSSOManager NexusSSOManager;
        private bool NexusAuthActive = false;

        public GlobalSettingsFrame()
        {
            InitializeComponent();
        }

        public GlobalSettingsFrame(IDashboard Dashboard, FrameParameters Params)
            :base(Dashboard, Params)
        {
            InitializeComponent();

            TglBtnAnonymous.ActiveState.Text = "ON";
            TglBtnAnonymous.ActiveState.BackColor = Color.Orange;
            TglBtnAnonymous.ActiveState.BorderColor = Color.Orange;
            TglBtnAnonymous.ActiveState.ForeColor = Color.White;
            TglBtnAnonymous.ActiveState.HoverColor = Color.Orange;

            TglBtnAnonymous.InactiveState.Text = "OFF";
            TglBtnAnonymous.InactiveState.BackColor = Color.White;
            TglBtnAnonymous.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnAnonymous.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnAnonymous.InactiveState.HoverColor = Color.White;
        }

        private int CoreIndex(List<int> Cores)
        {
            var Index = Cores.FindIndex(x => x == ServiceSingleton.Settings.ProcessCount);

            return Index == -1 ? 0 : Index;
        }
        
        protected List<int> GetProcessorCores()
        {
            List<int> Result = new List<int>();

            for (var i = 0; i < Environment.ProcessorCount; i++)
            {
                Result.Add(i + 1);
            }

            if (Result.Where(x => x == ServiceSingleton.Settings.ProcessCount).ToList().Count == 0)
            {
                Result.Add(ServiceSingleton.Settings.ProcessCount);
            }
           

            return Result;
        }

        protected override void OnLoad()
        {
            try

            {
                ServiceSingleton.Dashboard.Title("Nymph Installer - [Settings]");
                ServiceSingleton.Dashboard.Info("Global Settings");

                TxtBxUserName.Text = ServiceSingleton.Globals.MegaEmail;
                TxtBxPassword.Text = ServiceSingleton.Globals.MegaPassword;
                TxtBxToken.Text = ServiceSingleton.Globals.InstallerToken;
                TxtBxSiteEmail.Text = ServiceSingleton.Globals.SiteEmail;
                TxtBxSitePassword.Text = ServiceSingleton.Globals.SitePassword;
                UpdateSiteStatus();
                UpdateNexusStatus();

                PnlMessage.BackColor = Color.FromArgb(92, 184, 92);
                PicBox.Image = Properties.Resources.Info;

                TglBtnAnonymous.ToggleState = ToggleButtonState.Active;

                if (!ServiceSingleton.Globals.MegaAnonymousConnection)
                {
                    TglBtnAnonymous.ToggleState = ToggleButtonState.Inactive;
                }

                DrpDwnLstProcessCount.DataSource = GetProcessorCores();
                DrpDwnLstProcessCount.SelectedIndex = CoreIndex(GetProcessorCores());

            }
            catch(Exception ex)
            {
                ServiceSingleton.Dashboard.Error("Error during global settings loading", ex.Message, ex.StackTrace);
            }
        }

        private void UpdateButton(string Text)
        {
            if (InvokeRequired)
            {
                Invoke((Action<string>)UpdateButton, Text);
                return;
            }

            BtnSaveMegaInfo.Text = Text;
        }

        private async void BtnBack_Click(object sender, EventArgs e)
        {
            await ServiceSingleton.Dashboard.LoadFrameAsync<StartFrame>();
        }

        private void LnkLblInfo_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://mega.nz/login");
        }

        private async void BtnSaveMegaInfo_Click(object sender, EventArgs e)
        {
            if (TglBtnAnonymous.ToggleState == ToggleButtonState.Inactive && TxtBxUserName.Text.Trim() == string.Empty && TxtBxPassword.Text.Trim() == string.Empty)
            {
                NolvusMessageBox.ShowMessage("Error", "Please enter your credentials!", MessageBoxType.Error);
            }
            else
            {                
                try
                {
                    if (TglBtnAnonymous.ToggleState == ToggleButtonState.Inactive)
                    {
                        UpdateButton("Validating...");
                        await ServiceSingleton.Files.AuthenticateToMegaApi(TxtBxUserName.Text, TxtBxPassword.Text);                                              
                    }                    
                }
                catch
                {
                    UpdateButton("Save");
                    NolvusMessageBox.ShowMessage("Error", "Unable to connect to mega.nz! Please review your credentials", MessageBoxType.Error);
                    return;
                }

                try
                {
                    ServiceSingleton.Globals.MegaAnonymousConnection = TglBtnAnonymous.ToggleState == ToggleButtonState.Active;

                    if (TxtBxUserName.Text != string.Empty)
                    {
                        ServiceSingleton.Globals.MegaEmail = TxtBxUserName.Text;
                    }
                    
                    if ( TxtBxPassword.Text != string.Empty)
                    {
                        ServiceSingleton.Globals.MegaPassword = TxtBxPassword.Text;
                    }                    

                    NolvusMessageBox.ShowMessage("Information", "Your mega.nz configuration has been valiated and saved", MessageBoxType.Info);

                    UpdateButton("Save");
                }
                catch(Exception ex)
                {
                    UpdateButton("Save");
                    NolvusMessageBox.ShowMessage("Error", string.Format("Unexpected error ocurred with message : {0}", ex.Message), MessageBoxType.Error);                                            
                }                    
            }
        }

        private void UpdateSiteStatus()
        {
            try
            {
                var Auth = ServiceSingleton.GetService<INymphAuthService>();

                if (Auth != null && Auth.IsSignedIn)
                {
                    LblSiteStatus.ForeColor = Color.FromArgb(92, 184, 92);
                    LblSiteStatus.Text = "Signed in as " + Auth.SignedInEmail + ".";
                }
                else
                {
                    LblSiteStatus.ForeColor = Color.Gray;
                    LblSiteStatus.Text = "Not signed in.";
                }
            }
            catch
            {
                LblSiteStatus.ForeColor = Color.Gray;
                LblSiteStatus.Text = "Not signed in.";
            }
        }

        private static string NexusAccountType(Validate Info)
        {
            return Info.IsPremium ? "Premium" : (Info.IsSupporter ? "Supporter" : "Default");
        }

        private void UpdateNexusStatus()
        {
            string Key = string.Empty;

            try
            {
                Key = ServiceSingleton.Globals.NexusApiKey;
            }
            catch
            {
            }

            Validate Info = ApiManager.AccountInfo;

            if (!string.IsNullOrWhiteSpace(Key) && Info != null)
            {
                LblNexusStatus.ForeColor = Color.FromArgb(92, 184, 92);
                LblNexusStatus.Text = "Signed in as " + Info.Name + " (" + NexusAccountType(Info) + ").";
            }
            else
            {
                LblNexusStatus.ForeColor = Color.Gray;
                LblNexusStatus.Text = "Not signed in.";
            }
        }

        private void SetNexusStatus(string Text, bool Error)
        {
            if (InvokeRequired)
            {
                Invoke((Action<string, bool>)SetNexusStatus, Text, Error);
                return;
            }

            LblNexusStatus.ForeColor = Error ? Color.FromArgb(217, 83, 79) : Color.FromArgb(92, 184, 92);
            LblNexusStatus.Text = Text;
        }

        private void ChangeNexusButtonText(string Text)
        {
            if (InvokeRequired)
            {
                Invoke((Action<string>)ChangeNexusButtonText, Text);
                return;
            }

            BtnNexusSignIn.Text = Text;
        }

        private void ToggleNexusAuthButton(bool Active)
        {
            if (InvokeRequired)
            {
                Invoke((Action<bool>)ToggleNexusAuthButton, Active);
                return;
            }

            BtnNexusSignIn.Enabled = Active;
        }

        private void CreateNexusSSOManager()
        {
            NexusSSOManager = new NexusSSOManager(new NexusSSOSettings()
            {
                Browser = () => { return Invoke((Func<IBrowserInstance>)(() => { return new BrowserWindow(); })) as IBrowserInstance; }
            });

            NexusSSOManager.OnAuthenticating += NexusSSOManager_OnAuthenticating;
            NexusSSOManager.OnAuthenticated += NexusSSOManager_OnAuthenticated;
            NexusSSOManager.OnRequestError += NexusSSOManager_OnRequestError;
            NexusSSOManager.OnBrowserClosed += NexusSSOManager_OnBrowserClosed;
        }

        private void NexusSSOManager_OnBrowserClosed(object sender, EventArgs EventArgs)
        {
            if (!NexusAuthActive)
            {
                return;
            }

            NexusAuthActive = false;
            ChangeNexusButtonText("Sign in with Nexus");
            ToggleNexusAuthButton(true);
        }

        private void NexusSSOManager_OnAuthenticating(object sender, AuthenticatingEventArgs EventArgs)
        {
            ChangeNexusButtonText("Authenticating in browser...");
        }

        private void NexusSSOManager_OnRequestError(object sender, RequestErrorEventArgs EventArgs)
        {
            if (!NexusAuthActive)
            {
                return;
            }

            NexusAuthActive = false;
            ChangeNexusButtonText("Sign in with Nexus");
            ToggleNexusAuthButton(true);
            SetNexusStatus("Sign in failed.", true);
            NolvusMessageBox.ShowMessage("Nexus account", "Nexus sign-in failed : " + EventArgs.Message, MessageBoxType.Error);
        }

        private async void NexusSSOManager_OnAuthenticated(object sender, AuthenticationEventArgs EventArgs)
        {
            NexusAuthActive = false;

            string NewKey = EventArgs.ApiKey;
            string OldKey = string.Empty;
            string UserAgent = DefaultNexusUserAgent;

            try
            {
                OldKey = ServiceSingleton.Globals.NexusApiKey;
                string ConfiguredUserAgent = ServiceSingleton.Globals.NexusUserAgent;

                if (!string.IsNullOrWhiteSpace(ConfiguredUserAgent))
                {
                    UserAgent = ConfiguredUserAgent;
                }
                else
                {
                    ServiceSingleton.Settings.StoreIniValue(GlobalsService.NexusSection, GlobalsService.UserAgent, UserAgent);
                }
            }
            catch
            {
            }

            ChangeNexusButtonText("Checking Nexus account...");
            ToggleNexusAuthButton(false);

            try
            {
                Validate Info = await Task.Run(() =>
                {
                    ApiManager.Init(NewKey, UserAgent, ServiceSingleton.Folders.NexusCacheDirectory);
                    return ApiManager.AccountInfo;
                });

                ServiceSingleton.Settings.StoreIniValue(GlobalsService.NexusSection, GlobalsService.ApiKey, NewKey);
                SettingsCache.NexusApiKey = NewKey;

                ServiceSingleton.Dashboard.TitleInfo(Info.Name);
                ServiceSingleton.Dashboard.NexusAccount(Info.Name);
                ServiceSingleton.Dashboard.AccountType("(" + NexusAccountType(Info) + ")");

                SetNexusStatus("Signed in as " + Info.Name + " (" + NexusAccountType(Info) + ").", false);
                NolvusMessageBox.ShowMessage("Nexus account", "Signed in as " + Info.Name + ".", MessageBoxType.Info);
            }
            catch (Exception ex)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(OldKey))
                    {
                        ApiManager.Init(OldKey, UserAgent, ServiceSingleton.Folders.NexusCacheDirectory);
                    }
                    else
                    {
                        ApiManager.Reset();
                    }
                }
                catch
                {
                    ApiManager.Reset();
                }

                SetNexusStatus("Sign in failed.", true);
                NolvusMessageBox.ShowMessage("Nexus account", "Sign in failed : " + ex.Message, MessageBoxType.Error);
            }
            finally
            {
                ChangeNexusButtonText("Sign in with Nexus");
                ToggleNexusAuthButton(true);
            }
        }

        private async void BtnNexusSignIn_Click(object sender, EventArgs e)
        {
            NexusAuthActive = true;
            ChangeNexusButtonText("Opening Nexus sign-in...");
            ToggleNexusAuthButton(false);

            CreateNexusSSOManager();

            await NexusSSOManager.Connect();
            await NexusSSOManager.Authenticate();
        }

        private void BtnNexusSignOut_Click(object sender, EventArgs e)
        {
            string Key = string.Empty;

            try
            {
                Key = ServiceSingleton.Globals.NexusApiKey;
            }
            catch
            {
            }

            if (string.IsNullOrWhiteSpace(Key) && ApiManager.AccountInfo == null)
            {
                UpdateNexusStatus();
                NolvusMessageBox.ShowMessage("Nexus account", "Not signed in.", MessageBoxType.Info);
                return;
            }

            if (NolvusMessageBox.ShowConfirmation("Nexus account", "Sign out of the Nexus account? Lists and downloads that need a Nexus login will stop until you sign in again.") != DialogResult.Yes)
            {
                return;
            }

            try
            {
                ServiceSingleton.Settings.StoreIniValue(GlobalsService.NexusSection, GlobalsService.ApiKey, string.Empty);
                SettingsCache.NexusApiKey = string.Empty;
                ApiManager.Reset();

                ServiceSingleton.Dashboard.TitleInfo("Not logged");
                ServiceSingleton.Dashboard.NexusAccount(string.Empty);
                ServiceSingleton.Dashboard.AccountType(string.Empty);

                UpdateNexusStatus();
                NolvusMessageBox.ShowMessage("Nexus account", "Signed out.", MessageBoxType.Info);
            }
            catch (Exception ex)
            {
                NolvusMessageBox.ShowMessage("Error", "Unable to sign out : " + ex.Message, MessageBoxType.Error);
            }
        }

        private async void BtnSiteSignIn_Click(object sender, EventArgs e)
        {
            string Email = TxtBxSiteEmail.Text.Trim();
            string Password = TxtBxSitePassword.Text;

            if (Email == string.Empty || Password == string.Empty)
            {
                NolvusMessageBox.ShowMessage("Nymphs Nerds account", "Enter your nymphnerds.com email (or username) and password.", MessageBoxType.Error);
                return;
            }

            BtnSiteSignIn.Text = "Signing in...";
            BtnSiteSignIn.Enabled = false;

            try
            {
                await ServiceSingleton.NymphAuth.SignIn(Email, Password);
                UpdateSiteStatus();
                NolvusMessageBox.ShowMessage("Nymphs Nerds account", "Signed in as " + Email + ".", MessageBoxType.Info);
            }
            catch (Exception ex)
            {
                UpdateSiteStatus();
                NolvusMessageBox.ShowMessage("Nymphs Nerds account", "Sign in failed : " + ex.Message, MessageBoxType.Error);
            }
            finally
            {
                BtnSiteSignIn.Text = "Sign in";
                BtnSiteSignIn.Enabled = true;
            }
        }

        private void BtnSiteSignOut_Click(object sender, EventArgs e)
        {
            try
            {
                if (ServiceSingleton.NymphAuth != null)
                {
                    ServiceSingleton.NymphAuth.SignOut();
                }

                TxtBxSitePassword.Text = string.Empty;
                UpdateSiteStatus();
                NolvusMessageBox.ShowMessage("Nymphs Nerds account", "Signed out.", MessageBoxType.Info);
            }
            catch (Exception ex)
            {
                NolvusMessageBox.ShowMessage("Error", "Unable to sign out : " + ex.Message, MessageBoxType.Error);
            }
        }

        private void BtnSaveToken_Click(object sender, EventArgs e)
        {
            try
            {
                ServiceSingleton.Globals.InstallerToken = TxtBxToken.Text;

                if (string.IsNullOrWhiteSpace(TxtBxToken.Text))
                {
                    NolvusMessageBox.ShowMessage("Installer token", "Installer token removed.", MessageBoxType.Info);
                }
                else
                {
                    NolvusMessageBox.ShowMessage("Installer token", "Installer token saved.", MessageBoxType.Info);
                }
            }
            catch (Exception ex)
            {
                NolvusMessageBox.ShowMessage("Error", "Unable to save installer token : " + ex.Message, MessageBoxType.Error);
            }
        }

        private void TglBtnAnonymous_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {                        
            TxtBxUserName.Enabled = e.ToggleState == ToggleButtonState.Inactive;
            TxtBxPassword.Enabled = e.ToggleState == ToggleButtonState.Inactive;

            if (e.ToggleState == ToggleButtonState.Active)
            {
                LblMegaMessage.ForeColor = Color.Gray;
                LblEmail.ForeColor = Color.Gray;
                LblPassword.ForeColor = Color.Gray;
            }
            else
            {
                LblMegaMessage.ForeColor = Color.White;
                LblEmail.ForeColor = Color.White;
                LblPassword.ForeColor = Color.White;
            }                                                                                  
        }

        private void DrpDwnLstProcessCount_SelectedIndexChanged(object sender, EventArgs e)
        {            
            ServiceSingleton.Settings.ProcessCount = (int)DrpDwnLstProcessCount.SelectedItem;
        }

        private void BtnCLearLogs_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Logger.ClearLogs();
            NolvusMessageBox.ShowMessage("Logs", "Logs have been cleaned", MessageBoxType.Info);
        }

        private async void BtnClearCache_Click(object sender, EventArgs e)
        {
            try
            {
                await ServiceSingleton.Folders.ClearDownloadCache((s, p) =>
                {
                    ServiceSingleton.Dashboard.Status(string.Format("Clearing download cache ({0}%)...", p));
                    ServiceSingleton.Dashboard.Progress(p);
                });

                await ServiceSingleton.Folders.ClearExtractCache((s, p) =>
                {
                    ServiceSingleton.Dashboard.Status(string.Format("Clearing extract cache ({0}%)...", p));
                    ServiceSingleton.Dashboard.Progress(p);
                });

                NolvusMessageBox.ShowMessage("Cache", "Cache has been cleaned", MessageBoxType.Info);
            }
            finally
            {
                ServiceSingleton.Dashboard.NoStatus();
                ServiceSingleton.Dashboard.ProgressCompleted();
            }            
        }
    }
}
