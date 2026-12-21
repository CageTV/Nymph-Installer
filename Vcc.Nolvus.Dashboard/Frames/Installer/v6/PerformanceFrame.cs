using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Enums;
using Vcc.Nolvus.Core.Misc;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Instance.Core;
using Vcc.Nolvus.Dashboard.Core;
using Vcc.Nolvus.Dashboard.Forms;
using Vcc.Nolvus.Api.Installer.Services;
using Vcc.Nolvus.Api.Installer.Library;
using Syncfusion.Windows.Forms.Tools;

namespace Vcc.Nolvus.Dashboard.Frames.Installer.v6
{
    public partial class PerformanceFrame : DashboardFrame
    {        
        private List<string> IniSettings = new List<string>();

        private IEnumerable<INolvusVariantRequirementDTO> MinRequirements;
        private IEnumerable<INolvusVariantRequirementDTO> RecRequirements;

        public PerformanceFrame()
        {
            InitializeComponent();                      
        }
        public PerformanceFrame(IDashboard Dashboard, FrameParameters Params)
            :base(Dashboard, Params)
        {
            InitializeComponent();

            #region Toggle Buttons

            TglBtnDownScale.ActiveState.Text = "ON";
            TglBtnDownScale.ActiveState.BackColor = Color.Orange;
            TglBtnDownScale.ActiveState.BorderColor = Color.Orange;
            TglBtnDownScale.ActiveState.ForeColor = Color.White;
            TglBtnDownScale.ActiveState.HoverColor = Color.Orange;

            TglBtnDownScale.InactiveState.Text = "OFF";
            TglBtnDownScale.InactiveState.BackColor = Color.White;
            TglBtnDownScale.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnDownScale.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnDownScale.InactiveState.HoverColor = Color.White;

            TglBtnSREX.ActiveState.Text = "ON";
            TglBtnSREX.ActiveState.BackColor = Color.Orange;
            TglBtnSREX.ActiveState.BorderColor = Color.Orange;
            TglBtnSREX.ActiveState.ForeColor = Color.White;
            TglBtnSREX.ActiveState.HoverColor = Color.Orange;

            TglBtnSREX.InactiveState.Text = "OFF";
            TglBtnSREX.InactiveState.BackColor = Color.White;
            TglBtnSREX.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnSREX.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnSREX.InactiveState.HoverColor = Color.White;

            TglBtnFrameGen.ActiveState.Text = "ON";
            TglBtnFrameGen.ActiveState.BackColor = Color.Orange;
            TglBtnFrameGen.ActiveState.BorderColor = Color.Orange;
            TglBtnFrameGen.ActiveState.ForeColor = Color.White;
            TglBtnFrameGen.ActiveState.HoverColor = Color.Orange;

            TglBtnFrameGen.InactiveState.Text = "OFF";
            TglBtnFrameGen.InactiveState.BackColor = Color.White;
            TglBtnFrameGen.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnFrameGen.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnFrameGen.InactiveState.HoverColor = Color.White;

            TglBtnNeuralRendering.ActiveState.Text = "ON";
            TglBtnNeuralRendering.ActiveState.BackColor = Color.Orange;
            TglBtnNeuralRendering.ActiveState.BorderColor = Color.Orange;
            TglBtnNeuralRendering.ActiveState.ForeColor = Color.White;
            TglBtnNeuralRendering.ActiveState.HoverColor = Color.Orange;

            TglBtnNeuralRendering.InactiveState.Text = "OFF";
            TglBtnNeuralRendering.InactiveState.BackColor = Color.White;
            TglBtnNeuralRendering.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnNeuralRendering.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnNeuralRendering.InactiveState.HoverColor = Color.White;

            #endregion

        }

        private static int DataSourceCount(object DataSource)
        {
            var Collection = DataSource as System.Collections.ICollection;

            return Collection == null ? 0 : Collection.Count;
        }

        private int RatioIndex(IEnumerable<INolvusOptionChoiceDTO> Ratios)
        {
            var Index = Ratios.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Ratio", string.Empty));

            return Index == -1 ? 0 : Index;
        }

        private int ResolutionIndex(List<string> Resolutions)
        {
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;

            var Index = Resolutions.FindIndex(x => x == WorkingInstance.SettingsManager.Width + "x" + WorkingInstance.SettingsManager.Height);

            return Index == -1 ? 0 : Index;
        }

        private int DownscalingResolutionIndex(List<string> Resolutions)
        {
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;

            var Index = Resolutions.FindIndex(x => x == WorkingInstance.SettingsManager.DownWidth + "x" + WorkingInstance.SettingsManager.DownHeight);

            return Index == -1 ? 0 : Index;
        }

        private int VariantIndex(IEnumerable<INolvusVariantDTO> Variants)
        {
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;

            var Index = Variants.ToList().FindIndex(x => x.Name == WorkingInstance.SettingsManager.Variant);

            return Index == -1 ? 0 : Index;
        }

        private int AntiAliasingIndex(IEnumerable<INolvusOptionChoiceDTO> AntiAliasing)
        {
            var Index = AntiAliasing.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("AntiAliasing", string.Empty));
            return Index == -1 ? 0 : Index;
        }

        private int LODsIndex(IEnumerable<INolvusOptionChoiceDTO> LODs)
        {
            var Index = LODs.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty));
            return Index == -1 ? 0 : Index;
        }

        private async Task LoadLODs()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;

            if (!Instance.OptionsManager.OptionExists("LODs"))
            {
                DrpDwnLstLODs.Enabled = false;
                var NoLODs = new List<string>();
                NoLODs.Add("Not used");
                DrpDwnLstLODs.DataSource = NoLODs;
                DrpDwnLstLODs.SelectedIndex = 0;
                return;
            }

            var LODs = await ApiManager.Service.Installer.GetOptionChoices("LODs", Instance.SettingsManager.Variant, Instance.Id);

            if (LODs == null || !LODs.Any())
            {
                DrpDwnLstLODs.Enabled = false;
                var NoLODs = new List<string>();
                NoLODs.Add("Not used");
                DrpDwnLstLODs.DataSource = NoLODs;
                DrpDwnLstLODs.SelectedIndex = 0;
                return;
            }

            DrpDwnLstLODs.DataSource = null;
            DrpDwnLstLODs.DataSource = LODs;
            DrpDwnLstLODs.DisplayMember = "Value";
            DrpDwnLstLODs.ValueMember = "Id";

            DrpDwnLstLODs.SelectedIndex = LODsIndex(LODs);
        }

        private bool IsNvidiaRTX()
        {
            return ServiceSingleton.Globals.GetVideoAdapters().Where(x => x.Contains("NVIDIA") && x.Contains("RTX")).FirstOrDefault() != null;
        }

        protected override async Task OnLoadAsync()
        {
            try
            {
                var Instance = ServiceSingleton.Instances.WorkingInstance;

                #region Resolution                

                if (Instance.OptionsManager.OptionExists("Ratio"))
                {
                    var Ratios = await ApiManager.Service.Installer.GetOptionChoices("Ratio", Instance.SettingsManager.Variant, Instance.Id);

                    if (Ratios != null && Ratios.Any())
                    {
                        DrpDwnLstRatios.DataSource = Ratios;
                        DrpDwnLstRatios.DisplayMember = "Value";
                        DrpDwnLstRatios.ValueMember = "Id";

                        DrpDwnLstRatios.SelectedIndex = RatioIndex(Ratios);
                    }
                    else
                    {
                        DrpDwnLstRatios.Enabled = false;
                        var NoRatios = new List<string>();
                        NoRatios.Add("Not used");
                        DrpDwnLstRatios.DataSource = NoRatios;
                        DrpDwnLstRatios.SelectedIndex = 0;
                    }
                }
                else
                {
                    DrpDwnLstRatios.Enabled = false;
                    var NoRatios = new List<string>();
                    NoRatios.Add("Not used");
                    DrpDwnLstRatios.DataSource = NoRatios;
                    DrpDwnLstRatios.SelectedIndex = 0;
                }

                Instance.SettingsManager.Height = Screen.PrimaryScreen.Bounds.Height.ToString();
                Instance.SettingsManager.Width = Screen.PrimaryScreen.Bounds.Width.ToString();

                DrpDwnLstScreenRes.DataSource = ServiceSingleton.Globals.WindowsResolutions;                

                DrpDwnLstScreenRes.SelectedIndex = ResolutionIndex(ServiceSingleton.Globals.WindowsResolutions);

                DrpDwnLstDownscalingScreenRes.Enabled = false;

                DrpDwnLstDownscalingScreenRes.DataSource = ServiceSingleton.Globals.WindowsResolutions;

                DrpDwnLstDownscalingScreenRes.SelectedIndex = DownscalingResolutionIndex(ServiceSingleton.Globals.WindowsResolutions);

                TglBtnDownScale.Enabled = Instance.OptionsManager.OptionExists("DownScaling");
                TglBtnDownScale.ToggleState = ToggleButtonState.Inactive;

                if (Instance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
                {
                    TglBtnDownScale.ToggleState = ToggleButtonState.Active;
                }

                #endregion                

                #region Graphics                               

                IniSettings.Add("Low");
                IniSettings.Add("Medium");
                IniSettings.Add("High");

                DrpDwnLstIni.DataSource = IniSettings;
                DrpDwnLstIni.SelectedIndex = System.Convert.ToInt16(Instance.SettingsManager.IniSettings);

                if (Instance.OptionsManager.OptionExists("AntiAliasing"))
                {
                    var AAs = await ApiManager.Service.Installer.GetOptionChoices("Antialiasing", Instance.SettingsManager.Variant, Instance.Id);

                    if (AAs != null && AAs.Any())
                    {
                        DrpDwnLstAntiAliasing.DataSource = AAs;
                        DrpDwnLstAntiAliasing.DisplayMember = "Value";
                        DrpDwnLstAntiAliasing.ValueMember = "Id";

                        DrpDwnLstAntiAliasing.SelectedIndex = AntiAliasingIndex(AAs);
                    }
                    else
                    {
                        DrpDwnLstAntiAliasing.Enabled = false;
                        var NoAAs = new List<string>();
                        NoAAs.Add("Not used");
                        DrpDwnLstAntiAliasing.DataSource = NoAAs;
                        DrpDwnLstAntiAliasing.SelectedIndex = 0;
                    }
                }
                else
                {
                    DrpDwnLstAntiAliasing.Enabled = false;
                    var NoAAs = new List<string>();
                    NoAAs.Add("Not used");
                    DrpDwnLstAntiAliasing.DataSource = NoAAs;
                    DrpDwnLstAntiAliasing.SelectedIndex = 0;
                }

                await LoadLODs();

                LblCPU.Text = await ServiceSingleton.Globals.GetCPUInfo();

                var Ram = await ServiceSingleton.Globals.GetRamCount();

                if (Ram != "RAM count not found")
                {
                    LblRAM.Text = Ram + " GB";
                }
                else
                {
                    LblRAM.Text = Ram;
                }

                var GPU = string.Join(Environment.NewLine, ServiceSingleton.Globals.GetVideoAdapters().ToArray());

                LblGPUs.Text = GPU;

                if (ServiceSingleton.Settings.ForceAA)
                {
                    LblGPUs.Text = GPU + " (CHECK BYPASSED)";
                }

                TglBtnFrameGen.ToggleStateChanged -= TglBtnFrameGen_ToggleStateChanged;
                TglBtnNeuralRendering.ToggleStateChanged -= TglBtnNeuralRendering_ToggleStateChanged;

                TglBtnFrameGen.Enabled = Instance.OptionsManager.OptionExists("FrameGeneration");
                TglBtnFrameGen.ToggleState = ToggleButtonState.Inactive;

                if (Instance.OptionsManager.GetOptionValue("FrameGeneration", "FALSE") == "TRUE")
                {
                    TglBtnFrameGen.ToggleState = ToggleButtonState.Active;
                }

                TglBtnNeuralRendering.Enabled = Instance.OptionsManager.OptionExists("NR");
                TglBtnNeuralRendering.ToggleState = ToggleButtonState.Inactive;

                if (Instance.OptionsManager.GetOptionValue("NR", "FALSE") == "TRUE")
                {
                    TglBtnNeuralRendering.ToggleState = ToggleButtonState.Active;
                }

                if (TglBtnDownScale.ToggleState == ToggleButtonState.Active)
                {
                    TglBtnFrameGen.Enabled = false;
                    TglBtnNeuralRendering.Enabled = false;
                }

                TglBtnFrameGen.ToggleStateChanged += TglBtnFrameGen_ToggleStateChanged;
                TglBtnNeuralRendering.ToggleStateChanged += TglBtnNeuralRendering_ToggleStateChanged;

                #endregion

                #region Variants

                var Variants = await ApiManager.Service.Installer.GetNolvusVariants(Instance.Id);                

                if (Variants != null && Variants.Any())
                {
                    DrpDwnLstVariant.DataSource = Variants;
                    DrpDwnLstVariant.DisplayMember = "FullName";
                    DrpDwnLstVariant.ValueMember = "Id";

                    DrpDwnLstVariant.SelectedIndex = VariantIndex(Variants);
                }
                else
                {
                    DrpDwnLstVariant.Enabled = false;
                }

                TglBtnSREX.ToggleStateChanging -= TglBtnSREX_ToggleStateChanging;

                TglBtnSREX.Enabled = Instance.OptionsManager.OptionExists("SREX");
                TglBtnSREX.ToggleState = ToggleButtonState.Inactive;

                if (Instance.OptionsManager.GetOptionValue("SREX", "FALSE") == "TRUE")
                {
                    TglBtnSREX.ToggleState = ToggleButtonState.Active;
                }

                TglBtnSREX.ToggleStateChanging += TglBtnSREX_ToggleStateChanging;

                               

                #endregion

                ServiceSingleton.Dashboard.Info("Graphics and Performance Settings");
            }
            catch (Exception ex)
            {
                await ServiceSingleton.Dashboard.Error("Error during performance options loading", ex.Message, ex.StackTrace);
            }
        }        
        
        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<PathFrame>();
        }

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;
            var SettingsManager = Instance.SettingsManager;            

            if (Instance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE" && ((SettingsManager.Height == SettingsManager.DownHeight || System.Convert.ToInt32(SettingsManager.DownHeight) > System.Convert.ToInt32(SettingsManager.Height)) && (SettingsManager.Width == SettingsManager.DownWidth || System.Convert.ToInt32(SettingsManager.DownWidth) > System.Convert.ToInt32(SettingsManager.Width))))
            {
                NolvusMessageBox.ShowMessage("Invalid Downscaling setting", "If downscaling is enabled, the downscaled resolution must be less than the monitor resolution!", MessageBoxType.Error);
            }
            else
            {
                if (NolvusMessageBox.ShowConfirmation("Confirmation", "Remember, running the list without the right hardware requirement for the variant you choose can make the game unstable.\n\nVariant can be changed after installation but it will require to create a new game.\n\nAre you sure you want to continue?") == DialogResult.Yes)
                {                    
                    InstallerFlow.Next(InstallerFlow.Step.Performance);
                }                
            }
        }

        private void TglBtnDownScale_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            var OptionsManager = ServiceSingleton.Instances.WorkingInstance.OptionsManager;

            if (OptionsManager.GetOptionValue("AntiAliasing", string.Empty) != "DLAA" && OptionsManager.GetOptionValue("AntiAliasing", string.Empty) != "DLSS" && OptionsManager.GetOptionValue("AntiAliasing", string.Empty) != "FSR" && OptionsManager.GetOptionValue("FrameGeneration", "FALSE") != "TRUE" && OptionsManager.GetOptionValue("NR", "FALSE") != "TRUE")
            {
                if (e.ToggleState == ToggleButtonState.Active)
                {
                    DrpDwnLstDownscalingScreenRes.Enabled = e.ToggleState == ToggleButtonState.Active;
                    OptionsManager.TrySetOptionValue("DownScaling", "TRUE");
                    DrpDwnLstDownscalingScreenRes.SelectedIndex = DownscalingResolutionIndex(ServiceSingleton.Globals.WindowsResolutions);
                }
                else
                {
                    DrpDwnLstDownscalingScreenRes.Enabled = e.ToggleState == ToggleButtonState.Active;
                    OptionsManager.TrySetOptionValue("DownScaling", "FALSE");
                    DrpDwnLstAntiAliasing.Enabled = OptionsManager.OptionExists("AntiAliasing");
                    TglBtnFrameGen.Enabled = OptionsManager.OptionExists("FrameGeneration");
                    TglBtnNeuralRendering.Enabled = OptionsManager.OptionExists("NR");
                }
            }
            else
            {
                DrpDwnLstAntiAliasing.SelectedIndexChanged -= DrpDwnLstAntiAliasing_SelectedIndexChanged; 
                DrpDwnLstAntiAliasing.SelectedIndex = 0;
                DrpDwnLstAntiAliasing.SelectedIndexChanged += DrpDwnLstAntiAliasing_SelectedIndexChanged;

                DrpDwnLstAntiAliasing.Enabled = false;

                TglBtnFrameGen.ToggleState = ToggleButtonState.Inactive;
                TglBtnFrameGen.Enabled = false;

                TglBtnNeuralRendering.ToggleState = ToggleButtonState.Inactive;
                TglBtnNeuralRendering.Enabled = false;

                NolvusMessageBox.ShowMessage("Downscaling", "This option is not compatible with DLAA/FSR/DLSS/Neural Rendering/Frame Generation. Antialiasing has been forced to TAA and Frame Generation/Neural Rendering has been disabled.", MessageBoxType.Info);
                DrpDwnLstDownscalingScreenRes.Enabled = true;

                OptionsManager.TrySetOptionValue("DownScaling", "TRUE");
                OptionsManager.TrySetOptionValue("AntiAliasing", "TAA");
                DrpDwnLstDownscalingScreenRes.SelectedIndex = DownscalingResolutionIndex(ServiceSingleton.Globals.WindowsResolutions);
            }

            UpdateHardwareConfiguration();
        }

        private void TglBtnSREX_ToggleStateChanging(object sender, CancelEventArgs e)
        {
            if (TglBtnSREX.ToggleState == ToggleButtonState.Inactive)
            {
                e.Cancel = NolvusMessageBox.ShowConfirmation("Warning", "The SR Exterior Cities option is very performance heavy Don't try to run it at 4K without any tools like Framegen or Loseless Scaling. Are you sure?") == DialogResult.No;
            }            
        }

        private void TglBtnSREX_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("SREX", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");

            UpdateHardwareConfiguration();
        }

        private void TglBtnFrameGen_ToggleStateChanging(object sender, CancelEventArgs e)
        {
            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
            {
                NolvusMessageBox.ShowMessage("Frame Generation", "Frame Generation is not compatible with downscaling, Frame Generation has been disabled.", MessageBoxType.Info);
                e.Cancel = true;
            }
        }

        private void TglBtnFrameGen_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            if (e.ToggleState == ToggleButtonState.Active)
            {
                NolvusMessageBox.ShowMessage("Frame Generation", "Warning, the ENB FPS counter will still show the normal FPS, to see the interpolated FPS, please use the NVIDIA or AMD integrated overlay.\n\nFramegen will not work out of the box if your monitor doesn't handle 120hz minimum.\n\nTo bypass that in game, open the ENB ui (shift+enter), on the left panel go under performance and check Force Framegen. Hit apply settings then save settings and restart the game.", MessageBoxType.Info);
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("FrameGeneration", "TRUE");
            }
            else
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("FrameGeneration", "FALSE");
            }
        }
        
        private void TglBtnNeuralRendering_ToggleStateChanging(object sender, CancelEventArgs e)
        {
            var ev = e as ToggleStateChangingEventArgs;

            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
            {
                NolvusMessageBox.ShowMessage("Neural Rendering", "Neural Rendering is not compatible with downscaling, Neutal Rendering has been disabled.", MessageBoxType.Info);
                e.Cancel = true;
            }
            else if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("AntiAliasing", string.Empty) == "TAA" && ev.NewValue == ToggleButtonState.Active)
            {
                NolvusMessageBox.ShowMessage("Neural Rendering", "Neural Rendering can not enabled with TAA.", MessageBoxType.Info);
                e.Cancel = true;
            }
        }

        private void TglBtnNeuralRendering_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            if (e.ToggleState == ToggleButtonState.Active)
            {
                NolvusMessageBox.ShowMessage("Neural Rendering", "Warning, for Neural Rendering to work, you need to enable Hardware Accelerated GPU scheduling in Windows Advanced Graphics Settings.", MessageBoxType.Info);
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("NR", "TRUE");
            }
            else
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("NR", "FALSE");
            }
        }

        /* A variant can stand for another list on nymphnerds.com (Tabula Rasa Legacy for Skyrim 1.6.1170).
           The instance then installs that list: its package, its stock game and its options. */
        private async Task SwitchList(INolvusInstance Instance, string ListId)
        {
            var Target = (await ApiManager.Service.Installer.GetDebugNolvusVersions())?.FirstOrDefault(x => string.Equals(x.Id, ListId, StringComparison.OrdinalIgnoreCase));

            if (Target == null)
            {
                ServiceSingleton.Logger.Log("Variant list " + ListId + " was not found, keeping " + Instance.Id);
                await Instance.OptionsManager.SynchronizeOptions(Instance);
                return;
            }

            string OldName = Instance.Name;

            Instance.Id = Target.Id;
            Instance.Name = Target.Name;
            Instance.SettingsManager.InstallDir = RenameLastFolder(Instance.SettingsManager.InstallDir, OldName, Target.Name);
            Instance.SettingsManager.StockGame = Path.Combine(Instance.SettingsManager.InstallDir, "STOCK GAME");

            await Instance.OptionsManager.ReloadFromServer(Instance);

            ServiceSingleton.Logger.Log("Variant switched the install to " + Target.Name + " (" + Target.Id + ")");
        }

        /* Keeps a folder the user picked; only follows the default "<instances>\<list name>" folder to the new name. */
        private static string RenameLastFolder(string Dir, string OldName, string NewName)
        {
            if (string.IsNullOrWhiteSpace(Dir))
            {
                return Dir;
            }

            string Trimmed = Dir.TrimEnd('\\', '/');

            if (string.Equals(Path.GetFileName(Trimmed), OldName, StringComparison.OrdinalIgnoreCase))
            {
                return Path.Combine(Path.GetDirectoryName(Trimmed), NewName);
            }

            return Dir;
        }

        private async void DrpDwnLstVariant_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                var Instance = ServiceSingleton.Instances.WorkingInstance;
                INolvusVariantDTO Variant = DrpDwnLstVariant.SelectedItem as INolvusVariantDTO;

                if (Variant == null)
                {
                    return;
                }

                Instance.SettingsManager.Variant = Variant.Name;

                if (!string.IsNullOrWhiteSpace(Variant.ListId) && !string.Equals(Variant.ListId, Instance.Id, StringComparison.OrdinalIgnoreCase))
                {
                    await SwitchList(Instance, Variant.ListId);
                }
                else
                {
                    await Instance.OptionsManager.SynchronizeOptions(Instance);
                }

                await LoadLODs();

                LblTextures.Text = Variant.Textures;
                LblTrees.Text = Variant.Trees;
                LblCities.Text = Variant.Cities;
            
                if (ServiceSingleton.Instances.WorkingInstance.SettingsManager.Variant == "Ultra")
                {
                    LblLods.ForeColor = Color.White;
                    DrpDwnLstLODs.Enabled = Instance.OptionsManager.OptionExists("LODs");
                }
                else if(ServiceSingleton.Instances.WorkingInstance.SettingsManager.Variant == "Ultimate" || ServiceSingleton.Instances.WorkingInstance.SettingsManager.Variant == Strings.GO)
                {
                    LblLods.ForeColor = Color.Gray;
                    if (DataSourceCount(DrpDwnLstLODs.DataSource) > 0) DrpDwnLstLODs.SelectedIndex = 0;
                    DrpDwnLstLODs.Enabled = false;
                }
                else
                {
                    LblLods.ForeColor = Color.Gray;                
                    if (DataSourceCount(DrpDwnLstLODs.DataSource) > 0) DrpDwnLstLODs.SelectedIndex = 0;
                    DrpDwnLstLODs.Enabled = false;                
                }

                MinRequirements = await ApiManager.Service.Installer.GetNolvusVariantMinimumRequirements(DrpDwnLstVariant.SelectedValue.ToString());
                RecRequirements = await ApiManager.Service.Installer.GetNolvusVariantRecommendedRequirements(DrpDwnLstVariant.SelectedValue.ToString());

                LblNote.Text = Variant.Note;

                UpdateHardwareConfiguration();
            }
            catch (Exception ex)
            {
                await ServiceSingleton.Dashboard.Error("Error during variant loading", ex.Message, ex.StackTrace);
            }
        }

        private void ForceTAA(string Message)
        {
            NolvusMessageBox.ShowMessage("Anti Alisasing", Message, MessageBoxType.Error);
            DrpDwnLstAntiAliasing.SelectedIndexChanged -= DrpDwnLstAntiAliasing_SelectedIndexChanged;
            if (DataSourceCount(DrpDwnLstAntiAliasing.DataSource) > 0) DrpDwnLstAntiAliasing.SelectedIndex = 0;
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("AntiAliasing", "TAA");
            DrpDwnLstAntiAliasing.SelectedIndexChanged += DrpDwnLstAntiAliasing_SelectedIndexChanged;
        }

        private void DrpDwnLstAntiAliasing_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstAntiAliasing.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                var AAValue = Choice.Value;

                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("AntiAliasing", AAValue);

                if (AAValue == "DLAA")
                {
                    if (!IsNvidiaRTX() && !ServiceSingleton.Settings.ForceAA)
                    {
                        ForceTAA("DLAA is only compatible with NVIDIA graphics cards!");                        
                    }
                    else if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
                    {
                        ForceTAA("DLAA is not compatible with downscaling");
                    }                  
                }
                else if (AAValue == "DLSS")
                {
                    if (!IsNvidiaRTX() && !ServiceSingleton.Settings.ForceAA)
                    {
                        ForceTAA("DLSS is only compatible with NVIDIA graphics cards!");
                    }
                    else if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
                    {
                        ForceTAA("DLSS is not compatible with downscaling");
                    }
                }
                else if (AAValue == "FSR")
                {
                    if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("DownScaling", "FALSE") == "TRUE")
                    {
                        ForceTAA("FSR is not compatible with downscaling");
                    }                    
                }
                else if (AAValue == "TAA")
                {
                    if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NR", "FALSE") == "TRUE")
                    {
                        NolvusMessageBox.ShowMessage("Anti Alisasing", "TAA can not be selected when Neural Rendering is enabled. Neural rendering will be disabled.", MessageBoxType.Error);                        
                        TglBtnNeuralRendering.ToggleState = ToggleButtonState.Inactive;                        
                    }
                }                
            }
        }        

        private void DrpDwnLstScreenRes_SelectedIndexChanged(object sender, EventArgs e)
        {
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;            

            string Resolution = DrpDwnLstScreenRes.SelectedValue.ToString();

            string[] Reso = Resolution.Split(new char[] { 'x' });

            WorkingInstance.SettingsManager.Width = Reso[0];
            WorkingInstance.SettingsManager.Height = Reso[1];

            if (
                    (WorkingInstance.SettingsManager.Width == "2560" && WorkingInstance.SettingsManager.Height == "1080") ||
                    (WorkingInstance.SettingsManager.Width == "3440" && WorkingInstance.SettingsManager.Height == "1440") ||
                    (WorkingInstance.SettingsManager.Width == "5120" && WorkingInstance.SettingsManager.Height == "2160")
                )
            {
                if (DataSourceCount(DrpDwnLstRatios.DataSource) > 1) DrpDwnLstRatios.SelectedIndex = 1;
            }
            else if (
                        (WorkingInstance.SettingsManager.Width == "3840" && WorkingInstance.SettingsManager.Height == "1080") ||
                        (WorkingInstance.SettingsManager.Width == "5120" && WorkingInstance.SettingsManager.Height == "1440") ||
                        (WorkingInstance.SettingsManager.Width == "7680" && WorkingInstance.SettingsManager.Height == "2160")
                    )
            {
                if (DataSourceCount(DrpDwnLstRatios.DataSource) > 2) DrpDwnLstRatios.SelectedIndex = 2;
            }

            UpdateHardwareConfiguration();
        }

        private void DrpDwnLstDownscalingScreenRes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (DrpDwnLstDownscalingScreenRes.SelectedValue != null)
            {
                string Resolution = DrpDwnLstDownscalingScreenRes.SelectedValue.ToString();

                string[] Reso = Resolution.Split(new char[] { 'x' });

                ServiceSingleton.Instances.WorkingInstance.SettingsManager.DownWidth = Reso[0];
                ServiceSingleton.Instances.WorkingInstance.SettingsManager.DownHeight = Reso[1];                

                UpdateHardwareConfiguration();
            }
        }

        private void DrpDwnLstRatios_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstRatios.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Ratio", Choice.Value);
            }
        }        

        private void DrpDwnLstIni_SelectedIndexChanged(object sender, EventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.SettingsManager.IniSettings = DrpDwnLstIni.SelectedIndex.ToString();
        }

        private void DrpDwnLstLODs_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstLODs.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("LODs", Choice.Value);
            }

            UpdateHardwareConfiguration();
        }

        private void UpdateHardwareConfiguration()
        {            
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;            

            LblSelRes.Text = WorkingInstance.SettingsManager.GetSelectedResolution();

            if (MinRequirements != null)
            {

                INolvusVariantRequirementDTO MinRequirement = MinRequirements.Where(x => x.Height.ToString() == WorkingInstance.SettingsManager.GetSelectedHeight() &&
                                                                                         x.Width.ToString() == WorkingInstance.SettingsManager.GetSelectedWidth() &&
                                                                                         x.SREX.ToString().ToUpper() == WorkingInstance.OptionsManager.GetOptionValue("SREX", "FALSE") &&
                                                                                         x.Lods == WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty)).FirstOrDefault();                

                if (MinRequirement != null)
                {
                    LblMinCPU.Text = MinRequirement.CPU;
                    LblMinGPU.Text = string.Format("{0} {1}", MinRequirement.GPUVendor, MinRequirement.GPUName);
                    LblMinVRAM.Text = string.Format("{0} GB", MinRequirement.VRAM.ToString());
                    LblMinInstallSize.Text = string.Format("{0} GB", MinRequirement.InstallationSize.ToString());
                    LblMinDownloadSize.Text = string.Format("{0} GB (Optional, if you don't want to keep archives, disable them in the previous screen)", MinRequirement.DownloadSize.ToString());
                }
                else
                {

                    MinRequirement = MinRequirements.Where(x => x.SREX.ToString().ToUpper() == WorkingInstance.OptionsManager.GetOptionValue("SREX", "FALSE") && x.Lods == WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty)).OrderBy(x => Math.Abs(System.Convert.ToInt32(WorkingInstance.SettingsManager.GetSelectedWidth()) - x.Width)).FirstOrDefault();

                    if ( MinRequirement != null)
                    {
                        LblMinCPU.Text = MinRequirement.CPU;
                        LblMinGPU.Text = string.Format("{0} {1}", MinRequirement.GPUVendor, MinRequirement.GPUName);
                        LblMinVRAM.Text = string.Format("{0} GB", MinRequirement.VRAM.ToString());
                        LblMinInstallSize.Text = string.Format("{0} GB", MinRequirement.InstallationSize.ToString());
                        LblMinDownloadSize.Text = string.Format("{0} GB (Optional, if you don't want to keep archives, disable them in the previous screen)", MinRequirement.DownloadSize.ToString());
                    }
                    else
                    {
                        LblMinCPU.Text = "NA";
                        LblMinGPU.Text = "NA";
                        LblMinVRAM.Text = "NA";
                        LblMinInstallSize.Text = "NA";
                        LblMinDownloadSize.Text = "NA";
                    }                    
                }
            }

            if (RecRequirements != null)
            {
                INolvusVariantRequirementDTO RecRequirement = RecRequirements.Where(x => x.Height.ToString() == WorkingInstance.SettingsManager.GetSelectedHeight() &&
                                                                                         x.Width.ToString() == WorkingInstance.SettingsManager.GetSelectedWidth() &&
                                                                                         x.SREX.ToString().ToUpper() == WorkingInstance.OptionsManager.GetOptionValue("SREX", "FALSE") &&
                                                                                         x.Lods == WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty)).FirstOrDefault();

                if (RecRequirement != null)
                {
                    LblMaxCPU.Text = RecRequirement.CPU;
                    LblMaxGPU.Text = string.Format("{0} {1}", RecRequirement.GPUVendor, RecRequirement.GPUName);
                    LblMaxVRAM.Text = string.Format("{0} GB", RecRequirement.VRAM.ToString());
                    LblMinInstallSize.Text = string.Format("{0} GB", RecRequirement.InstallationSize.ToString());
                    LblMinDownloadSize.Text = string.Format("{0} GB (Optional, if you don't want to keep archives, disable them in the previous screen)", RecRequirement.DownloadSize.ToString());
                }
                else
                {
                    RecRequirement = RecRequirements.Where(x => x.SREX.ToString().ToUpper() == WorkingInstance.OptionsManager.GetOptionValue("SREX", "FALSE") && x.Lods == WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty)).OrderBy(x => Math.Abs(System.Convert.ToInt32(WorkingInstance.SettingsManager.GetSelectedWidth()) - x.Width)).FirstOrDefault();

                    if (RecRequirement != null)
                    {
                        LblMaxCPU.Text = RecRequirement.CPU;
                        LblMaxGPU.Text = string.Format("{0} {1}", RecRequirement.GPUVendor, RecRequirement.GPUName);
                        LblMaxVRAM.Text = string.Format("{0} GB", RecRequirement.VRAM.ToString());
                        LblMinInstallSize.Text = string.Format("{0} GB", RecRequirement.InstallationSize.ToString());
                        LblMinDownloadSize.Text = string.Format("{0} GB (Optional, if you don't want to keep archives, disable them in the previous screen)", RecRequirement.DownloadSize.ToString());
                    }
                    else
                    {
                        LblMaxCPU.Text = "NA";
                        LblMaxGPU.Text = "NA";
                        LblMaxVRAM.Text = "NA";
                        LblMinInstallSize.Text = "NA";
                        LblMinDownloadSize.Text = "NA";
                    }                    
                }
            }
        }

        private void BtnVerifyGPU_Click(object sender, EventArgs e)
        {
            INolvusInstance WorkingInstance = ServiceSingleton.Instances.WorkingInstance;

            INolvusVariantRequirementDTO Requirement = null;

            if (MinRequirements != null)
            {
                Requirement = MinRequirements.Where(x => x.SREX.ToString().ToUpper() == WorkingInstance.OptionsManager.GetOptionValue("SREX", "FALSE") &&
                                                  x.Lods == WorkingInstance.OptionsManager.GetOptionValue("LODs", string.Empty)
                                                 ).OrderBy(x => Math.Abs(System.Convert.ToInt32(WorkingInstance.SettingsManager.GetSelectedWidth()) - x.Width)).FirstOrDefault();
            }

            ServiceSingleton.Dashboard.LoadFrameAsync<v6.GPUFrame>(
                new FrameParameters(new FrameParameter()
                {
                    Key = "VariantRequirement",
                    Value = Requirement
                })
            );
        }

        private void LnkLblInfo_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnVariantPreview_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://www.youtube.com/watch?v=y-Xis9XuETk");
        }        
    }
}
