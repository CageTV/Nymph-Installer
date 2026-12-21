using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Api.Installer.Services;
using Vcc.Nolvus.Api.Installer.Library;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Enums;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Package.Mods;
using Vcc.Nolvus.Dashboard.Core;
using Vcc.Nolvus.Dashboard.Forms;
using Vcc.Nolvus.Dashboard.Frames.Instance;
using Vcc.Nolvus.Dashboard.Frames.Installer;

namespace Vcc.Nolvus.Dashboard.Frames.Manager.ENB.v6
{
    /// <summary>
    /// Visual Preset Manager (was the ENB Manager): changes the list's Community Shaders look ("Effects")
    /// and shader plugin ("Shader") after installation. It adds and removes only the mods that depend on
    /// those two options, the same way the Options Manager does for one option.
    /// </summary>
    public partial class ENBManagerFrame : DashboardFrame
    {
        private const string EffectsOption = "Effects";
        private const string ShaderOption = "Shader";

        private List<INolvusOptionChoiceDTO> Looks = new List<INolvusOptionChoiceDTO>();
        private List<INolvusOptionChoiceDTO> Shaders = new List<INolvusOptionChoiceDTO>();

        private ComboBox CmbShader;
        private ListBox LstLooks;
        private Label LblDesc;
        private PictureBox PicPreview;
        private bool Filling;

        public ENBManagerFrame()
        {
            InitializeComponent();
        }

        public ENBManagerFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)
        {
            InitializeComponent();

            ServiceSingleton.Dashboard.Title("Nymph Installer - [Effects 11 Manager]");
            ServiceSingleton.Dashboard.Info("Change your Effects 11 preset");

            LblStepText.Text = "Effects 11 presets";
            label4.Text = "Pick the shader and the Effects 11 look you want, then click Apply. Only the preset mods are added or removed, so you can switch at any time.";
            BtnInstall.Text = "Apply";

            BuildControls();
        }

        private static Label MakeLabel(string Text, int X, int Y, int W, int H, float Size = 9.75f, bool Bold = false)
        {
            return new Label
            {
                Text = Text,
                Location = new Point(X, Y),
                Size = new Size(W, H),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", Size, Bold ? FontStyle.Bold : FontStyle.Regular)
            };
        }

        private void BuildControls()
        {
            ENBListBox.Visible = false;

            var Back = Color.FromArgb(50, 60, 53);

            var Host = new Panel { Dock = DockStyle.Fill, BackColor = Back };

            Host.Controls.Add(MakeLabel("Shader", 10, 14, 80, 24));

            CmbShader = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(95, 10),
                Size = new Size(260, 28),
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.75f)
            };
            CmbShader.SelectedIndexChanged += (s, e) => { if (!Filling) RefreshLooks(); };
            Host.Controls.Add(CmbShader);

            Host.Controls.Add(MakeLabel("Look", 10, 52, 80, 24));

            LstLooks = new ListBox
            {
                Location = new Point(95, 50),
                Size = new Size(260, 140),
                BackColor = Color.FromArgb(70, 70, 70),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };
            LstLooks.SelectedIndexChanged += (s, e) => ShowLook();
            Host.Controls.Add(LstLooks);

            LblDesc = MakeLabel(string.Empty, 370, 50, 310, 140);
            LblDesc.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Host.Controls.Add(LblDesc);

            PicPreview = new PictureBox
            {
                Location = new Point(10, 205),
                Size = new Size(675, 480),
                SizeMode = PictureBoxSizeMode.Zoom,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Back
            };
            Host.Controls.Add(PicPreview);

            panel3.Controls.Add(Host);
            Host.BringToFront();
        }

        private INolvusInstance Instance
        {
            get { return ServiceSingleton.Instances.WorkingInstance; }
        }

        private string Current(string Option)
        {
            return Instance.OptionsManager.OptionExists(Option) ? Instance.OptionsManager.GetOptionValue(Option, string.Empty) : string.Empty;
        }

        protected override async Task OnLoadedAsync()
        {
            try
            {
                if (Instance.OptionsManager.OptionExists(ShaderOption))
                {
                    Shaders = (await ApiManager.Service.Installer.GetOptionChoices(ShaderOption, Instance.SettingsManager.Variant, Instance.Id))?.ToList() ?? new List<INolvusOptionChoiceDTO>();
                }

                Looks = (await ApiManager.Service.Installer.GetOptionChoices(EffectsOption, Instance.SettingsManager.Variant, Instance.Id))?.ToList() ?? new List<INolvusOptionChoiceDTO>();

                /* A list can get Effects 11 presets after it was installed: the instance then has no preset yet. */
                if (Looks.Count > 0 && !Instance.OptionsManager.OptionExists(EffectsOption))
                {
                    Instance.OptionsManager.AddOption(EffectsOption, "Visual preset", "Graphics", "string", "NONE");
                }
            }
            catch (Exception Ex)
            {
                ServiceSingleton.Logger.Log("Visual Preset Manager could not load the choices: " + Ex.Message);
            }

            PicLoading.Hide();

            if (Looks.Count == 0 && Shaders.Count == 0)
            {
                LblDesc.Text = string.Format("{0} has no Effects 11 presets to choose.", Instance.Name);
                BtnInstall.Enabled = false;
                CmbShader.Enabled = false;
                LstLooks.Enabled = false;
                return;
            }

            Filling = true;

            if (Shaders.Count > 0)
            {
                CmbShader.DataSource = Shaders.Select(x => x.DisplayName).ToList();
                int Index = Shaders.FindIndex(x => x.Value == Current(ShaderOption));
                CmbShader.SelectedIndex = Index == -1 ? 0 : Index;
            }
            else
            {
                CmbShader.DataSource = new List<string> { "Built into this list" };
                CmbShader.Enabled = false;
            }

            Filling = false;

            RefreshLooks();
        }

        private string SelectedShader
        {
            get { return Shaders.Count == 0 || CmbShader.SelectedIndex < 0 ? Current(ShaderOption) : Shaders[CmbShader.SelectedIndex].Value; }
        }

        private List<INolvusOptionChoiceDTO> AllowedLooks()
        {
            return Looks.Where(Choice =>
            {
                if (string.IsNullOrWhiteSpace(Choice.Requires))
                {
                    return true;
                }

                foreach (var Part in Choice.Requires.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int Eq = Part.IndexOf('=');

                    if (Eq <= 0)
                    {
                        continue;
                    }

                    string Name = Part.Substring(0, Eq).Trim();
                    string Value = Part.Substring(Eq + 1).Trim();
                    string Have = Name == ShaderOption ? SelectedShader : Current(Name);

                    if (!string.Equals(Have, Value, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }

                return true;
            }).ToList();
        }

        private List<INolvusOptionChoiceDTO> Shown = new List<INolvusOptionChoiceDTO>();

        private void RefreshLooks()
        {
            string Keep = LstLooks.SelectedIndex >= 0 && LstLooks.SelectedIndex < Shown.Count ? Shown[LstLooks.SelectedIndex].Value : Current(EffectsOption);

            Shown = AllowedLooks();

            LstLooks.Items.Clear();

            foreach (var Look in Shown)
            {
                LstLooks.Items.Add(Look.Value == Current(EffectsOption) ? Look.DisplayName + "  (installed)" : Look.DisplayName);
            }

            if (Shown.Count > 0)
            {
                int Index = Shown.FindIndex(x => x.Value == Keep);
                LstLooks.SelectedIndex = Index == -1 ? 0 : Index;
            }
            else
            {
                LblDesc.Text = "No look works with this shader.";
                PicPreview.Image = null;
            }
        }

        private void ShowLook()
        {
            if (LstLooks.SelectedIndex < 0 || LstLooks.SelectedIndex >= Shown.Count)
            {
                return;
            }

            var Look = Shown[LstLooks.SelectedIndex];

            LblDesc.Text = Look.Description;

            try
            {
                if (!string.IsNullOrWhiteSpace(Look.Image))
                {
                    PicPreview.LoadAsync(Look.Image);
                }
                else
                {
                    PicPreview.Image = Properties.Resources.Cabbage_ENB_01;
                }
            }
            catch (Exception)
            {
                PicPreview.Image = Properties.Resources.Cabbage_ENB_01;
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Instances.UnloadWorkingIntance();
            ServiceSingleton.Dashboard.LoadFrame<InstancesFrame>();
        }

        /* Mods tied to the visual preset options that install with the given values. */
        private List<IMod> InstallableWith(string Shader, string Effects)
        {
            var Options = Instance.OptionsManager;

            if (Options.OptionExists(ShaderOption)) Options.SetOptionValue(ShaderOption, Shader);
            if (Options.OptionExists(EffectsOption)) Options.SetOptionValue(EffectsOption, Effects);

            return ServiceSingleton.Packages.AllMods
                .Where(x => x.Conditions.Any(y => y.DataToCompare == ShaderOption || y.DataToCompare == EffectsOption) && x.IsInstallable())
                .ToList();
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            if (ModOrganizer.IsRunning)
            {
                NolvusMessageBox.ShowMessage("Mod Organizer 2", "An instance of Mod Organizer 2 is running! Please close it first.", MessageBoxType.Error);
                return;
            }

            if (LstLooks.SelectedIndex < 0 || LstLooks.SelectedIndex >= Shown.Count)
            {
                NolvusMessageBox.ShowMessage("Effects 11 Manager", "Pick a look first.", MessageBoxType.Error);
                return;
            }

            string OldShader = Current(ShaderOption);
            string OldEffects = Current(EffectsOption);
            string NewShader = SelectedShader;
            string NewEffects = Shown[LstLooks.SelectedIndex].Value;

            if (NewShader == OldShader && NewEffects == OldEffects)
            {
                NolvusMessageBox.ShowMessage("Effects 11 Manager", "This shader and look are already installed.", MessageBoxType.Info);
                return;
            }

            string From = string.Join(" / ", new[] { OldShader, Looks.FirstOrDefault(x => x.Value == OldEffects)?.DisplayName ?? OldEffects }.Where(x => !string.IsNullOrEmpty(x)));
            string To = string.Join(" / ", new[] { NewShader, Shown[LstLooks.SelectedIndex].DisplayName }.Where(x => !string.IsNullOrEmpty(x)));

            if (NolvusMessageBox.ShowConfirmation("Confirmation", string.Format("You are about to change your visual preset from {0} to {1}.\n\nWarning!!!\n\nIf you customized the list, all added mods will be placed at the end of the loadorder and left unchecked.\n\nAre you sure you want to continue?", From, To)) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                BtnInstall.Enabled = false;
                BtnCancel.Enabled = false;
                ServiceSingleton.Dashboard.DisableSettings();

                var Before = await Task.Run(() => InstallableWith(OldShader, OldEffects));
                var After = await Task.Run(() => InstallableWith(NewShader, NewEffects));

                var ModsToUpdate = After.Except(Before).Select(x => { x.Action = ElementAction.Add; return x; })
                    .Concat(Before.Except(After).Select(x => { x.Action = ElementAction.Remove; return x; }))
                    .ToList();

                ModsToUpdate.ForEach(x => ServiceSingleton.Logger.Log(string.Format("Visual preset: {0} {1}", x.Action == ElementAction.Add ? "add" : "remove", x.Name)));

                if (ModsToUpdate.Count == 0)
                {
                    InstallableWith(OldShader, OldEffects);
                    NolvusMessageBox.ShowMessage("Effects 11 Manager", "Nothing to change: this list has no mods for that choice.", MessageBoxType.Info);
                    return;
                }

                string Option = NewEffects != OldEffects ? EffectsOption : ShaderOption;

                Instance.StatusManager.AddField("Option", Option);
                Instance.StatusManager.AddField("OldOption", Option == EffectsOption ? OldEffects : OldShader);
                Instance.StatusManager.AddField("NewOption", Option == EffectsOption ? NewEffects : NewShader);

                /* The new values stay set (InstallableWith left them), so the instance remembers the new preset. */
                ServiceSingleton.Instances.PrepareInstanceForOption();

                await ServiceSingleton.Dashboard.LoadFrameAsync<InstallFrame>(new FrameParameters(new FrameParameter() { Key = "ModsToInstall", Value = ModsToUpdate.Cast<IInstallableElement>().ToList() }));
            }
            catch (Exception ex)
            {
                InstallableWith(OldShader, OldEffects);
                await ServiceSingleton.Dashboard.Error("Error during visual preset change", ex.Message, ex.StackTrace);
            }
            finally
            {
                BtnInstall.Enabled = true;
                BtnCancel.Enabled = true;
                ServiceSingleton.Dashboard.EnableSettings();
                ServiceSingleton.Dashboard.NoStatus();
                ServiceSingleton.Dashboard.ProgressCompleted();
            }
        }
    }
}
