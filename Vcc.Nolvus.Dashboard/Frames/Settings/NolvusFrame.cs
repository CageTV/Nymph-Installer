using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Dashboard.Core;
using Vcc.Nolvus.Dashboard.Frames;
using Vcc.Nolvus.Services.Settings;

namespace Vcc.Nolvus.Dashboard.Frames.Settings
{
    public partial class NolvusFrame : DashboardFrame
    {
        public NolvusFrame()
        {
            InitializeComponent();
        }

        public NolvusFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)
        {
            InitializeComponent();
        }

        protected override void OnLoad()
        {
            LblCheck.Visible = false;

            try
            {
                TxtBxUserName.Text = ServiceSingleton.Globals.SiteEmail;
                TxtBxPassword.Text = ServiceSingleton.Globals.SitePassword;
                TxtBxToken.Text = ServiceSingleton.Globals.InstallerToken;
            }
            catch
            {
            }

            UpdateSignStatus();
        }

        private void UpdateSignStatus()
        {
            try
            {
                var Auth = ServiceSingleton.GetService<INymphAuthService>();

                if (Auth != null && Auth.IsSignedIn)
                {
                    LblSignStatus.ForeColor = Color.FromArgb(92, 184, 92);
                    LblSignStatus.Text = "Signed in as " + Auth.SignedInEmail + ".";
                }
                else
                {
                    LblSignStatus.ForeColor = Color.Gray;
                    LblSignStatus.Text = "Not signed in.";
                }
            }
            catch
            {
                LblSignStatus.ForeColor = Color.Gray;
                LblSignStatus.Text = "Not signed in.";
            }
        }

        private void SetSignStatus(string Value, bool Error)
        {
            if (InvokeRequired)
            {
                Invoke((System.Action<string, bool>)SetSignStatus, Value, Error);
                return;
            }

            LblSignStatus.ForeColor = Error ? Color.FromArgb(217, 83, 79) : Color.FromArgb(92, 184, 92);
            LblSignStatus.Text = Value;
        }

        public void SetCheck(string Value, bool Error)
        {
            if (InvokeRequired)
            {
                Invoke((System.Action<string, bool>)SetCheck, Value, Error);
                return;
            }

            if (Error)
            {
                LblCheck.ForeColor = Color.FromArgb(217, 83, 79);
            }
            else
            {
                LblCheck.ForeColor = Color.White;
            }

            LblCheck.Text = Value;
            LblCheck.Visible = true;
        }

        public void ShowLoading()
        {
            if (InvokeRequired)
            {
                Invoke((System.Action)ShowLoading);
                return;
            }

            BtnContinue.Text = "Starting...";
            BtnContinue.Enabled = false;
        }

        public void HideLoading()
        {
            if (InvokeRequired)
            {
                Invoke((System.Action)HideLoading);
                return;
            }

            BtnContinue.Text = "Next";
            BtnContinue.Enabled = true;
        }

        private async void BtnSignIn_Click(object sender, EventArgs e)
        {
            string Email = TxtBxUserName.Text.Trim();
            string Password = TxtBxPassword.Text;

            if (Email == string.Empty || Password == string.Empty)
            {
                SetSignStatus("Enter your nymphnerds.com email (or username) and password.", true);
                return;
            }

            BtnSignIn.Text = "Signing in...";
            BtnSignIn.Enabled = false;

            try
            {
                await ServiceSingleton.NymphAuth.SignIn(Email, Password);
                SetSignStatus("Signed in as " + Email + ".", false);
            }
            catch (Exception ex)
            {
                SetSignStatus(ex.Message, true);
            }
            finally
            {
                BtnSignIn.Text = "Sign in";
                BtnSignIn.Enabled = true;
            }
        }

        private async void BtnContinue_Click(object sender, EventArgs e)
        {
            string Email = TxtBxUserName.Text.Trim();
            string Password = TxtBxPassword.Text;
            string Token = TxtBxToken.Text.Trim();

            if (Email == string.Empty && Password == string.Empty && Token == string.Empty)
            {
                bool AlreadySignedIn = false;

                try
                {
                    AlreadySignedIn = ServiceSingleton.NymphAuth != null && ServiceSingleton.NymphAuth.IsSignedIn;
                }
                catch
                {
                }

                if (!AlreadySignedIn)
                {
                    SetCheck("Sign in with your nymphnerds.com account, or enter an installer token.", true);
                    return;
                }
            }

            ShowLoading();

            try
            {
                if (Email != string.Empty && Password != string.Empty)
                {
                    try
                    {
                        await ServiceSingleton.NymphAuth.SignIn(Email, Password);
                    }
                    catch (Exception ex)
                    {
                        if (Token == string.Empty)
                        {
                            HideLoading();
                            SetCheck("Sign in failed : " + ex.Message, true);
                            return;
                        }
                    }
                }

                File.WriteAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SettingsService.IniFile),
                    string.Format(
                        SettingsService.DefaultIniTemplate,
                        SettingsCache.GameDirectory,
                        SettingsCache.NexusApiKey,
                        Environment.ProcessorCount));

                if (Email != string.Empty)
                {
                    ServiceSingleton.Globals.SiteEmail = Email;
                }

                if (Password != string.Empty)
                {
                    ServiceSingleton.Globals.SitePassword = Password;
                }

                if (ServiceSingleton.NymphAuth != null && ServiceSingleton.NymphAuth.Session != string.Empty)
                {
                    ServiceSingleton.Globals.SiteSession = ServiceSingleton.NymphAuth.Session;
                }

                ServiceSingleton.Globals.InstallerToken = Token;

                SetCheck("Starting Nymph Installer...", false);

                await ServiceSingleton.Dashboard.LoadFrameAsync<StartFrame>();
            }
            catch (Exception ex)
            {
                HideLoading();
                SetCheck("Unable to write settings : " + ex.Message, true);
            }
        }

        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<NexusFrame>();
        }
    }
}
