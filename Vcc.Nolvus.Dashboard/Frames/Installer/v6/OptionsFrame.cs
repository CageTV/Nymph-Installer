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
    public partial class OptionsFrame : DashboardFrame
    {
        public OptionsFrame()
        {
            InitializeComponent();
        }
        public OptionsFrame(IDashboard Dashboard, FrameParameters Params) 
            : base(Dashboard, Params)
        {
            InitializeComponent();

            #region Toggle Buttons

            TglBtnNudity.ActiveState.Text = "ON";
            TglBtnNudity.ActiveState.BackColor = Color.Orange;
            TglBtnNudity.ActiveState.BorderColor = Color.Orange;
            TglBtnNudity.ActiveState.ForeColor = Color.White;
            TglBtnNudity.ActiveState.HoverColor = Color.Orange;

            TglBtnNudity.InactiveState.Text = "OFF";
            TglBtnNudity.InactiveState.BackColor = Color.White;
            TglBtnNudity.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnNudity.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnNudity.InactiveState.HoverColor = Color.White;

            TglBtnLeveling.ActiveState.Text = "ON";
            TglBtnLeveling.ActiveState.BackColor = Color.Orange;
            TglBtnLeveling.ActiveState.BorderColor = Color.Orange;
            TglBtnLeveling.ActiveState.ForeColor = Color.White;
            TglBtnLeveling.ActiveState.HoverColor = Color.Orange;

            TglBtnLeveling.InactiveState.Text = "OFF";
            TglBtnLeveling.InactiveState.BackColor = Color.White;
            TglBtnLeveling.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnLeveling.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnLeveling.InactiveState.HoverColor = Color.White;          

            TglBtnGore.ActiveState.Text = "ON";
            TglBtnGore.ActiveState.BackColor = Color.Orange;
            TglBtnGore.ActiveState.BorderColor = Color.Orange;
            TglBtnGore.ActiveState.ForeColor = Color.White;
            TglBtnGore.ActiveState.HoverColor = Color.Orange;

            TglBtnGore.InactiveState.Text = "OFF";
            TglBtnGore.InactiveState.BackColor = Color.White;
            TglBtnGore.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnGore.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnGore.InactiveState.HoverColor = Color.White;

            TglBtnController.ActiveState.Text = "ON";
            TglBtnController.ActiveState.BackColor = Color.Orange;
            TglBtnController.ActiveState.BorderColor = Color.Orange;
            TglBtnController.ActiveState.ForeColor = Color.White;
            TglBtnController.ActiveState.HoverColor = Color.Orange;

            TglBtnController.InactiveState.Text = "OFF";
            TglBtnController.InactiveState.BackColor = Color.White;
            TglBtnController.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnController.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnController.InactiveState.HoverColor = Color.White;

            TglBtnWeaponTrails.ActiveState.Text = "ON";
            TglBtnWeaponTrails.ActiveState.BackColor = Color.Orange;
            TglBtnWeaponTrails.ActiveState.BorderColor = Color.Orange;
            TglBtnWeaponTrails.ActiveState.ForeColor = Color.White;
            TglBtnWeaponTrails.ActiveState.HoverColor = Color.Orange;

            TglBtnWeaponTrails.InactiveState.Text = "OFF";
            TglBtnWeaponTrails.InactiveState.BackColor = Color.White;
            TglBtnWeaponTrails.InactiveState.BorderColor = Color.FromArgb(150, 150, 150);
            TglBtnWeaponTrails.InactiveState.ForeColor = Color.FromArgb(80, 80, 80);
            TglBtnWeaponTrails.InactiveState.HoverColor = Color.White;

            #endregion
        }

        private int AnimsIndex(IEnumerable<INolvusOptionChoiceDTO> Anims)
        {            
            var Index = Anims.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("CombatAnimation", string.Empty));

            return Index == -1 ? 0 : Index;                            
        }

        private int UIsIndex(IEnumerable<INolvusOptionChoiceDTO> UIs)
        {
            var Index = UIs.ToList().FindIndex(x => x.Value == ServiceSingleton.Instances.WorkingInstance.OptionsManager.GetOptionValue("UI", string.Empty));

            return Index == -1 ? 0 : Index;
        }

        protected override async Task OnLoadAsync()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;

            LblGOWarning.Visible = Instance.SettingsManager.Variant == Strings.GO;

            TglBtnNudity.ToggleState = ToggleButtonState.Inactive;

            TglBtnLeveling.ToggleState = ToggleButtonState.Inactive;
            TglBtnGore.ToggleState = ToggleButtonState.Inactive;
            TglBtnController.ToggleState = ToggleButtonState.Inactive;
            TglBtnWeaponTrails.ToggleState = ToggleButtonState.Inactive;

            TglBtnLeveling.Enabled = Instance.SettingsManager.Variant != Strings.GO;
            TglBtnGore.Enabled = Instance.SettingsManager.Variant != Strings.GO;
            TglBtnController.Enabled = Instance.SettingsManager.Variant != Strings.GO;            

            LblALNotUsed.Visible = Instance.SettingsManager.Variant == Strings.GO;
            LblCANotUsed.Visible = Instance.SettingsManager.Variant == Strings.GO;
            LblGoreNotUsed.Visible = Instance.SettingsManager.Variant == Strings.GO;
            LblCSNotUsed.Visible = Instance.SettingsManager.Variant == Strings.GO;            

            DrpDwnLstCombatAnims.Enabled = Instance.SettingsManager.Variant != Strings.GO;

            bool HasNudity = Instance.OptionsManager.OptionExists("Nudity");
            bool HasLeveling = Instance.OptionsManager.OptionExists("AlternateLeveling");
            bool HasGore = Instance.OptionsManager.OptionExists("Gore");
            bool HasController = Instance.OptionsManager.OptionExists("Controller");
            bool HasCombatAnim = Instance.OptionsManager.OptionExists("CombatAnimation");
            bool HasWeaponTrail = Instance.OptionsManager.OptionExists("WeaponTrail");
            bool HasUI = Instance.OptionsManager.OptionExists("UI");

            TglBtnNudity.Enabled = HasNudity;
            TglBtnLeveling.Enabled = HasLeveling && Instance.SettingsManager.Variant != Strings.GO;
            TglBtnGore.Enabled = HasGore && Instance.SettingsManager.Variant != Strings.GO;
            TglBtnController.Enabled = HasController && Instance.SettingsManager.Variant != Strings.GO;
            TglBtnWeaponTrails.Enabled = HasWeaponTrail;
            DrpDwnLstCombatAnims.Enabled = HasCombatAnim && Instance.SettingsManager.Variant != Strings.GO;
            DrpDwnLstUI.Enabled = HasUI;

            if (Instance.OptionsManager.GetOptionValue("Nudity", "FALSE") == "TRUE")
            {
                TglBtnNudity.ToggleState = ToggleButtonState.Active;                
            }            

            if (Instance.SettingsManager.Variant != Strings.GO)
            {
                if (Instance.OptionsManager.GetOptionValue("AlternateLeveling", "FALSE") == "TRUE")
                {
                    TglBtnLeveling.ToggleState = ToggleButtonState.Active;
                }

                if (Instance.OptionsManager.GetOptionValue("Gore", "FALSE") == "TRUE")
                {
                    TglBtnGore.ToggleState = ToggleButtonState.Active;
                }

                if (Instance.OptionsManager.GetOptionValue("Controller", "FALSE") == "TRUE")
                {
                    TglBtnController.ToggleState = ToggleButtonState.Active;
                }

                if (HasCombatAnim)
                {
                    var CombatAnims = await ApiManager.Service.Installer.GetOptionChoices("CombatAnimation", Instance.SettingsManager.Variant, Instance.Id);

                    if (CombatAnims != null && CombatAnims.Any())
                    {
                        DrpDwnLstCombatAnims.DataSource = CombatAnims;
                        DrpDwnLstCombatAnims.DisplayMember = "Value";
                        DrpDwnLstCombatAnims.ValueMember = "Id";

                        DrpDwnLstCombatAnims.SelectedIndex = AnimsIndex(CombatAnims);
                    }
                    else
                    {
                        DrpDwnLstCombatAnims.Enabled = false;
                        var NoCombatAnims = new List<string>();
                        NoCombatAnims.Add("Not used");
                        DrpDwnLstCombatAnims.DataSource = NoCombatAnims;
                        DrpDwnLstCombatAnims.SelectedIndex = 0;
                    }
                }
                else
                {
                    var NoCombatAnims = new List<string>();
                    NoCombatAnims.Add("Not used");
                    DrpDwnLstCombatAnims.DataSource = NoCombatAnims;
                    DrpDwnLstCombatAnims.SelectedIndex = 0;
                }
            }
            else
            {
                var GOCombatAnims = new List<string>();
                GOCombatAnims.Add("Not used");
                DrpDwnLstCombatAnims.DataSource = GOCombatAnims;
                DrpDwnLstCombatAnims.SelectedIndex = 0;                
            }

            if (Instance.OptionsManager.GetOptionValue("WeaponTrail", "FALSE") == "TRUE")
            {
                TglBtnWeaponTrails.ToggleState = ToggleButtonState.Active;
            }

            if (HasUI)
            {
                var UIs = await ApiManager.Service.Installer.GetOptionChoices("UI", Instance.SettingsManager.Variant, Instance.Id);

                if (UIs != null && UIs.Any())
                {
                    DrpDwnLstUI.DataSource = UIs;
                    DrpDwnLstUI.DisplayMember = "Value";
                    DrpDwnLstUI.ValueMember = "Id";

                    DrpDwnLstUI.SelectedIndex = UIsIndex(UIs);
                }
                else
                {
                    DrpDwnLstUI.Enabled = false;
                    var NoUIs = new List<string>();
                    NoUIs.Add("Not used");
                    DrpDwnLstUI.DataSource = NoUIs;
                    DrpDwnLstUI.SelectedIndex = 0;
                }
            }
            else
            {
                var NoUIs = new List<string>();
                NoUIs.Add("Not used");
                DrpDwnLstUI.DataSource = NoUIs;
                DrpDwnLstUI.SelectedIndex = 0;
            }

            HideUnusedOptions();

            ServiceSingleton.Dashboard.Info("Options");
        }

        /* Hide the rows of options this list doesn't define (instead of showing them greyed out)
           and move the remaining rows up so there are no gaps. */
        private void HideUnusedOptions()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;

            var Rows = new List<Tuple<string, Control[]>>
            {
                Tuple.Create("Nudity", new Control[] { TglBtnNudity, label1, label2 }),
                Tuple.Create("AlternateLeveling", new Control[] { TglBtnLeveling, label9, label8, BtnShowAlternateLeveling, LblALNotUsed }),
                Tuple.Create("Gore", new Control[] { TglBtnGore, label13, label14, BtnShowGore, LblGoreNotUsed }),
                Tuple.Create("Controller", new Control[] { TglBtnController, label16, label15, BtnShowController, LblCSNotUsed }),
                Tuple.Create("CombatAnimation", new Control[] { DrpDwnLstCombatAnims, label3, label5, LblCANotUsed }),
                Tuple.Create("WeaponTrail", new Control[] { TglBtnWeaponTrails, label6, label7 }),
                Tuple.Create("UI", new Control[] { DrpDwnLstUI, label18, label17, BtnShowUI })
            };

            var Tops = Rows.Select(r => r.Item2.Min(c => c.Top)).ToList();
            int Y = Tops[0];

            for (int i = 0; i < Rows.Count; i++)
            {
                int Height = i + 1 < Rows.Count ? Tops[i + 1] - Tops[i] : 80;

                if (!Instance.OptionsManager.OptionExists(Rows[i].Item1))
                {
                    foreach (var C in Rows[i].Item2)
                    {
                        C.Visible = false;
                    }

                    continue;
                }

                int Delta = Y - Tops[i];

                foreach (var C in Rows[i].Item2)
                {
                    C.Top += Delta;
                }

                Y += Height;
            }
        }
        
        private async void BtnPrevious_Click(object sender, EventArgs e)
        {
            await InstallerFlow.Previous(InstallerFlow.Step.Options);
        }

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            InstallerFlow.Next(InstallerFlow.Step.Options);
        }

        private void TglBtnNudity_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Nudity", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }       


        private void TglBtnLeveling_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("AlternateLeveling", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }       

        private void TglBtnGore_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Gore", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void DrpDwnLstCombatAnims_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstCombatAnims.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null && ServiceSingleton.Instances.WorkingInstance.SettingsManager.Variant != Strings.GO)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("CombatAnimation", Choice.Value);
            }                    
        }

        private void TglBtnController_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("Controller", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void TglBtnWeaponTrails_ToggleStateChanged(object sender, ToggleStateChangedEventArgs e)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("WeaponTrail", e.ToggleState == ToggleButtonState.Active ? "TRUE" : "FALSE");
        }

        private void DrpDwnLstUI_SelectedIndexChanged(object sender, EventArgs e)
        {
            var Choice = DrpDwnLstUI.SelectedItem as INolvusOptionChoiceDTO;

            if (Choice != null)
            {
                ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue("UI", Choice.Value);
            }
        }

        private void BtnShowUI_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnShowAlternateLeveling_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnShowGore_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/");
        }

        private void BtnShowController_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/guides/controller");
        }
        
    }
}
