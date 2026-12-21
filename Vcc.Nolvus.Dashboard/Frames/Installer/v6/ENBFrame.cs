﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;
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
    /// <summary>
    /// Visual preset step (was the ENB step). The Nymphs lists use Community Shaders style
    /// presets instead of ENB, so the choices come from nymphnerds.com: the list's "Effects"
    /// option, where each choice carries a Name, Description and preview Image URL. Mods in the
    /// install package are tied to the choice with an EnvironmentCondition on "Effects".
    /// </summary>
    public partial class ENBFrame : DashboardFrame
    {
        public const string EffectsOption = "Effects";
        public const string ShaderOption = "Shader";

        private List<INolvusOptionChoiceDTO> Choices = new List<INolvusOptionChoiceDTO>();
        private List<INolvusOptionChoiceDTO> Shaders = new List<INolvusOptionChoiceDTO>();
        private bool Loading;

        public ENBFrame()
        {
            InitializeComponent();
        }

        public ENBFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)
        {
            InitializeComponent();
        }

        protected override async Task OnLoadAsync()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;

            ServiceSingleton.Dashboard.Info("Visual Preset Selection");

            Loading = true;

            try
            {
                if (Instance.OptionsManager.OptionExists(EffectsOption))
                {
                    var FromServer = await ApiManager.Service.Installer.GetOptionChoices(EffectsOption, Instance.SettingsManager.Variant, Instance.Id);

                    if (FromServer != null)
                    {
                        Choices = FromServer.ToList();
                    }
                }
            }
            catch (Exception Ex)
            {
                ServiceSingleton.Logger.Log("Could not load the visual presets: " + Ex.Message);
                Choices = new List<INolvusOptionChoiceDTO>();
            }

            if (Choices.Count == 0)
            {
                DrpDwnLstENB.DataSource = new List<string> { "Built into this list" };
                DrpDwnLstENB.Enabled = false;
                LblENBDesc.Text = "This list installs its own visual preset. There is nothing to choose here.";
                ShowDefaultImage();
            }
            else
            {
                DrpDwnLstENB.DisplayMember = "DisplayName";
                DrpDwnLstENB.ValueMember = "Value";
                DrpDwnLstENB.DataSource = Choices;
                DrpDwnLstENB.Enabled = Choices.Count > 1;

                string Current = Instance.OptionsManager.GetOptionValue(EffectsOption, string.Empty);
                int Index = Choices.FindIndex(x => x.Value == Current);

                Loading = false;
                DrpDwnLstENB.SelectedIndex = Index == -1 ? 0 : Index;
                ShowChoice(Choices[DrpDwnLstENB.SelectedIndex]);
            }

            await LoadShadersAsync();

            Loading = false;
        }

        /* Optional second choice: which shader plugin the list installs (e.g. Open Shaders or Nymphs Shader). */
        private async Task LoadShadersAsync()
        {
            var Instance = ServiceSingleton.Instances.WorkingInstance;

            if (!Instance.OptionsManager.OptionExists(ShaderOption))
            {
                return;
            }

            try
            {
                var FromServer = await ApiManager.Service.Installer.GetOptionChoices(ShaderOption, Instance.SettingsManager.Variant, Instance.Id);
                Shaders = FromServer == null ? new List<INolvusOptionChoiceDTO>() : FromServer.ToList();
            }
            catch (Exception Ex)
            {
                ServiceSingleton.Logger.Log("Could not load the shader choices: " + Ex.Message);
                Shaders = new List<INolvusOptionChoiceDTO>();
            }

            if (Shaders.Count == 0)
            {
                return;
            }

            bool WasLoading = Loading;
            Loading = true;

            DrpDwnLstShader.DisplayMember = "DisplayName";
            DrpDwnLstShader.ValueMember = "Value";
            DrpDwnLstShader.DataSource = Shaders;
            DrpDwnLstShader.Enabled = Shaders.Count > 1;
            DrpDwnLstShader.Visible = true;
            LblShader.Visible = true;

            string Current = Instance.OptionsManager.GetOptionValue(ShaderOption, string.Empty);
            int Index = Shaders.FindIndex(x => x.Value == Current);
            DrpDwnLstShader.SelectedIndex = Index == -1 ? 0 : Index;
            Instance.OptionsManager.TrySetOptionValue(ShaderOption, Shaders[DrpDwnLstShader.SelectedIndex].Value);

            Loading = WasLoading;
        }

        private void DrpDwnLstShader_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Loading || Shaders.Count == 0 || DrpDwnLstShader.SelectedIndex < 0 || DrpDwnLstShader.SelectedIndex >= Shaders.Count)
            {
                return;
            }

            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue(ShaderOption, Shaders[DrpDwnLstShader.SelectedIndex].Value);
        }

        private void ShowDefaultImage()
        {
            PicBoxENB.Image = Properties.Resources.Cabbage_ENB_01;
        }

        private void ShowChoice(INolvusOptionChoiceDTO Choice)
        {
            ServiceSingleton.Instances.WorkingInstance.OptionsManager.TrySetOptionValue(EffectsOption, Choice.Value);

            LblENBDesc.Text = Choice.Description ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(Choice.Image))
            {
                try
                {
                    PicBoxENB.LoadAsync(Choice.Image);
                    return;
                }
                catch (Exception Ex)
                {
                    ServiceSingleton.Logger.Log("Could not load preset preview " + Choice.Image + ": " + Ex.Message);
                }
            }

            ShowDefaultImage();
        }

        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            if (ServiceSingleton.Instances.WorkingInstance.SettingsManager.Variant != Strings.GO)
            {
                ServiceSingleton.Dashboard.LoadFrameAsync<v6.DifficultyFrame>();
            }
            else
            {
                ServiceSingleton.Dashboard.LoadFrameAsync<v6.OptionsFrame>();
            }
        }

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<PageFileFrame>();
        }

        private void DrpDwnLstENB_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Loading || Choices.Count == 0 || DrpDwnLstENB.SelectedIndex < 0 || DrpDwnLstENB.SelectedIndex >= Choices.Count)
            {
                return;
            }

            ShowChoice(Choices[DrpDwnLstENB.SelectedIndex]);
        }
    }
}
