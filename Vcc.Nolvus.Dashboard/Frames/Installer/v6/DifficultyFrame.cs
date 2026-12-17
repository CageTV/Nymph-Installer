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
    public partial class DifficultyFrame : DashboardFrame
    {
        public DifficultyFrame()
        {
            InitializeComponent();
        }
        public DifficultyFrame(IDashboard Dashboard, FrameParameters Params) 
            : base(Dashboard, Params)
        {
            InitializeComponent();

            #region Toggle Buttons            

            TglBtnExhaustion.ActiveState.Text = "ON";
            TglBtnExhaustion.ActiveState.BackColor = Color.Orange;
            TglBtnExhaustion.ActiveState.BorderColor = Color.Orange;
            TglBtnExhaustion.ActiveState.ForeColor = Color.White;
            TglBtnExhaustion.ActiveState.HoverColor = Color.Orange;

            TglBtnExhaustion.InactiveState.Text = "OFF";
            TglBtnExhaustion.InactiveState.BackColor = Color.White;
            TglBtnExhaustion.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnExhaustion.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnExhaustion.InactiveState.HoverColor = Color.White;                        

            TglBtnBoss.ActiveState.Text = "ON";
            TglBtnBoss.ActiveState.BackColor = Color.Orange;
            TglBtnBoss.ActiveState.BorderColor = Color.Orange;
            TglBtnBoss.ActiveState.ForeColor = Color.White;
            TglBtnBoss.ActiveState.HoverColor = Color.Orange;

            TglBtnBoss.InactiveState.Text = "OFF";
            TglBtnBoss.InactiveState.BackColor = Color.White;
            TglBtnBoss.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnBoss.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnBoss.InactiveState.HoverColor = Color.White;

            TglBtnZoneLevel.ActiveState.Text = "ON";
            TglBtnZoneLevel.ActiveState.BackColor = Color.Orange;
            TglBtnZoneLevel.ActiveState.BorderColor = Color.Orange;
            TglBtnZoneLevel.ActiveState.ForeColor = Color.White;
            TglBtnZoneLevel.ActiveState.HoverColor = Color.Orange;

            TglBtnZoneLevel.InactiveState.Text = "OFF";
            TglBtnZoneLevel.InactiveState.BackColor = Color.White;
            TglBtnZoneLevel.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnZoneLevel.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnZoneLevel.InactiveState.HoverColor = Color.White;

            #endregion
        }

        private static int DataSourceCount(object DataSource)
        {
            var Collection = DataSource as System.Collections.ICollection;

            return Collection == null ? 0 : Collection.Count;
        }

        private int ScalingsIndex(IEnumerable<INolvusOptionChoiceDTO> Scalings)
        {            
            var Index = Scalings.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatScaling", string.Empty));

            return Index == -1 ? 0 : Index;                            
        }

        private int NerfPAIndex(IEnumerable<INolvusOptionChoiceDTO> NerfPAs)
        {
            var Index = NerfPAs.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NerfPA", string.Empty));

            return Index == -1 ? 0 : Index;
        }


        private bool CheckIfPrepareToDie()
        {            
            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatScaling", string.Empty) == "Hard" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Exhaustion", "FALSE") == "TRUE" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NerfPA", string.Empty) == "Player Only" &&                
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Boss", "FALSE") == "TRUE")                
            {

                return true;
            }

            return false;
        }

        private bool CheckIfHackAndSash()
        {
            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatScaling", string.Empty) == "Easy" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Exhaustion", "FALSE") == "FALSE" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NerfPA", string.Empty) == "NPCs Only" &&                
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Boss", "FALSE") == "FALSE")                
            {

                return true;
            }

            return false;
        }

        private bool CheckIfHMilkDrinker()
        {
            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatScaling", string.Empty) == "Very Easy" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Exhaustion", "FALSE") == "FALSE" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NerfPA", string.Empty) == "NPCs Only" &&                
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Boss", "FALSE") == "FALSE")                
            {

                return true;
            }

            return false;
        }

        private bool CheckIfTrueNord()
        {

            if (ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatScaling", string.Empty) == "Medium" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Exhaustion", "FALSE") == "TRUE" &&
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("NerfPA", string.Empty) == "Both" &&                
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("Boss", "FALSE") == "TRUE")                              
            {

                return true;
            }

            return false;
        }

        protected override async Task OnLoadAsync()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;
                        
            TglBtnBoss.ToggleState = ToggleButtonState.Inactive;
            TglBtnExhaustion.ToggleState = ToggleButtonState.Inactive;
            TglBtnZoneLevel.ToggleState = ToggleButtonState.Inactive;
                               
            List<string> Presets = new List<string>();

            Presets.Add("Milk Drinker");
            Presets.Add("Hack and Slash");
            Presets.Add("True Nord");
            Presets.Add("Prepare to Die");

            DrpDwnLstPreset.SelectedIndexChanged -= DrpDwnLstPreset_SelectedIndexChanged;

            if (CheckIfPrepareToDie())
            {
                DrpDwnLstPreset.DataSource = Presets;
                DrpDwnLstPreset.SelectedIndex = 3;
            }
            else if (CheckIfTrueNord())
            {
                DrpDwnLstPreset.DataSource = Presets;
                DrpDwnLstPreset.SelectedIndex = 2;
            }
            else if (CheckIfHackAndSash())
            {
                DrpDwnLstPreset.DataSource = Presets;
                DrpDwnLstPreset.SelectedIndex = 1;
            }
            else if (CheckIfHMilkDrinker())
            {
                DrpDwnLstPreset.DataSource = Presets;
                DrpDwnLstPreset.SelectedIndex = 0;
            }
            else
            {
                Presets.Add("Customized");
                DrpDwnLstPreset.DataSource = Presets;
                DrpDwnLstPreset.SelectedIndex = 4;
            }

            DrpDwnLstPreset.SelectedIndexChanged += DrpDwnLstPreset_SelectedIndexChanged;

            bool HasCombatScaling = Instance.OptionsManager.OptionExists("CombatScaling");
            bool HasNerfPA = Instance.OptionsManager.OptionExists("NerfPA");
            bool HasBoss = Instance.OptionsManager.OptionExists("Boss");
            bool HasExhaustion = Instance.OptionsManager.OptionExists("Exhaustion");
            bool HasZoneLevel = Instance.OptionsManager.OptionExists("ZoneLevelIndicator");

            DrpDwnLstCombatScaling.Enabled = HasCombatScaling;
            DrpDwnLstNerfPA.Enabled = HasNerfPA;
            TglBtnBoss.Enabled = HasBoss;
            TglBtnExhaustion.Enabled = HasExhaustion;
            TglBtnZoneLevel.Enabled = HasZoneLevel;

            if (HasCombatScaling)
            {
                var CombatScalings = await ApiManager.Service.Installer.GetOptionChoices("CombatScaling", Instance.SettingsManager.Variant, Instance.Id);

                if (CombatScalings != null && CombatScalings.Any())
                {
                    DrpDwnLstCombatScaling.DataSource = CombatScalings;
                    DrpDwnLstCombatScaling.DisplayMember = "Value";
                    DrpDwnLstCombatScaling.ValueMember = "Id";

                    DrpDwnLstCombatScaling.SelectedIndex = ScalingsIndex(CombatScalings);
                }
                else
                {
                    DrpDwnLstCombatScaling.Enabled = false;
                    var NoScalings = new List<string>();
                    NoScalings.Add("Not used");
                    DrpDwnLstCombatScaling.DataSource = NoScalings;
                    DrpDwnLstCombatScaling.SelectedIndex = 0;
                }
            }
            else
            {
                var NoScalings = new List<string>();
                NoScalings.Add("Not used");
                DrpDwnLstCombatScaling.DataSource = NoScalings;
                DrpDwnLstCombatScaling.SelectedIndex = 0;
            }

            if (HasNerfPA)
            {
                var NerfPAs = await ApiManager.Service.Installer.GetOptionChoices("NerfPA", Instance.SettingsManager.Variant, Instance.Id);

                if (NerfPAs != null && NerfPAs.Any())
                {
                    DrpDwnLstNerfPA.DataSource = NerfPAs;
                    DrpDwnLstNerfPA.DisplayMember = "Value";
                    DrpDwnLstNerfPA.ValueMember = "Id";

                    DrpDwnLstNerfPA.SelectedIndex = NerfPAIndex(NerfPAs);
                }
                else
                {
                    DrpDwnLstNerfPA.Enabled = false;
                    var NoNerfPAs = new List<string>();
                    NoNerfPAs.Add("Not used");
                    DrpDwnLstNerfPA.DataSource = NoNerfPAs;
                    DrpDwnLstNerfPA.SelectedIndex = 0;
                }
            }
            else
            {
                var NoNerfPAs = new List<string>();
                NoNerfPAs.Add("Not used");
                DrpDwnLstNerfPA.DataSource = NoNerfPAs;
                DrpDwnLstNerfPA.SelectedIndex = 0;
            }

            if (Instance.OptionsManager.GetOptionValue("Boss", "FALSE") == "TRUE")
            {
                TglBtnBoss.ToggleState = ToggleButtonState.Active;
            }

            if (Instance.OptionsManager.GetOptionValue("Exhaustion", "FALSE") == "TRUE")
            {
                TglBtnExhaustion.ToggleState = ToggleButtonState.Active;
            }

            if (Instance.OptionsManager.GetOptionValue("ZoneLevelIndicator", "FALSE") == "TRUE")
            {
                TglBtnZoneLevel.ToggleState = ToggleButtonState.Active;
            }            

            ServiceSingleton.Dashboard.Info("Difficulty options");
        }
        
        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrameAsync<v6.OptionsFrame>();
        }

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<v6.ENBFrame>();            
        }       

        private void DrpDwnLstPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            var OptionsManager = ServiceSingleton.Instances.WorkingInstance.OptionsManager;

            TglBtnBoss.Enabled = OptionsManager.OptionExists("Boss");

            if (DrpDwnLstPreset.SelectedIndex == 3)
            {                
                //P2D
                if (DataSourceCount(DrpDwnLstCombatScaling.DataSource) > 3) DrpDwnLstCombatScaling.SelectedIndex = 3;
                TglBtnExhaustion.ToggleState = ToggleButtonState.Active;                
                if (DataSourceCount(DrpDwnLstNerfPA.DataSource) > 1) DrpDwnLstNerfPA.SelectedIndex = 1;                
                TglBtnBoss.ToggleState = ToggleButtonState.Active;                
            }
            else if (DrpDwnLstPreset.SelectedIndex == 2)
            {
                //True Nord
                if (DataSourceCount(DrpDwnLstCombatScaling.DataSource) > 2) DrpDwnLstCombatScaling.SelectedIndex = 2;
                TglBtnExhaustion.ToggleState = ToggleButtonState.Active;                
                if (DataSourceCount(DrpDwnLstNerfPA.DataSource) > 3) DrpDwnLstNerfPA.SelectedIndex = 3;                
                TglBtnBoss.ToggleState = ToggleButtonState.Active;                
            }
            else if (DrpDwnLstPreset.SelectedIndex == 1)
            {
                //Hack & Slash
                if (DataSourceCount(DrpDwnLstCombatScaling.DataSource) > 1) DrpDwnLstCombatScaling.SelectedIndex = 1;
                TglBtnExhaustion.ToggleState = ToggleButtonState.Inactive;                
                if (DataSourceCount(DrpDwnLstNerfPA.DataSource) > 2) DrpDwnLstNerfPA.SelectedIndex = 2;                
                TglBtnBoss.ToggleState = ToggleButtonState.Inactive;                
            }
            else
            {
                //Milk Drinker
                if (DataSourceCount(DrpDwnLstCombatScaling.DataSource) > 0) DrpDwnLstCombatScaling.SelectedIndex = 0;
                TglBtnExhaustion.ToggleState = ToggleButtonState.Inactive;
                if (DataSourceCount(DrpDwnLstNerfPA.DataSource) > 2) DrpDwnLstNerfPA.SelectedIndex = 2;                
                TglBtnBoss.ToggleState = ToggleButtonState.Inactive;
                TglBtnBoss.Enabled = false;              
            }

        }

        private void TglBtnBoss_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Boss", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void TglBtnExhaustion_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Exhaustion", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void TglBtnZoneLevel_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("ZoneLevelIndicator", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void DrpDwnLstPreset_DropDownOpening(object sender, Syncfusion.WinForms.ListView.Events.DropDownOpeningEventArgs e)
        {
            List<string> Presets = new List<string>();

            Presets.Add("Milk Drinker");
            Presets.Add("Hack and Slash");
            Presets.Add("True Nord");
            Presets.Add("Prepare to Die");

            DrpDwnLstPreset.DataSource = Presets;
        }

        private void DrpDwnLstCombatScaling_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstCombatScaling.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("CombatScaling", Choice.Value);
            }
        }

        private void DrpDwnLstNerfPA_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstNerfPA.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("NerfPA", Choice.Value);
            }
        }

        private void BtnPresetsExplained_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnScalingExplained_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnZoneLevelExplained_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }
        
    }
}
