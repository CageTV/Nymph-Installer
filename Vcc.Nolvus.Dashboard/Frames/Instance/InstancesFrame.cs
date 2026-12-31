using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Net;
using System.Threading;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vcc.Nolvus.Core.Interfaces;
using Vcc.Nolvus.Core.Frames;
using Vcc.Nolvus.Core.Services;
using Vcc.Nolvus.Dashboard.Controls;
using Vcc.Nolvus.Dashboard.Frames.Builder;
using Vcc.Nolvus.Dashboard.Frames.Installer;

namespace Vcc.Nolvus.Dashboard.Frames.Instance
{
    public partial class InstancesFrame : DashboardFrame
    {        
        public InstancesFrame()
        {
            InitializeComponent();
        }

        public InstancesFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)            
        {
            InitializeComponent();
            BtnAuthorTools = AuthorToolsMenu.Attach(this, new Point(17, 353), AnchorStyles.Bottom | AnchorStyles.Left,
                () => BtnWabbajack_Click(this, EventArgs.Empty), () => BtnListBuilder_Click(this, EventArgs.Empty));
        }

        private Vcc.Nolvus.Components.Controls.FlatButton BtnAuthorTools;

        public void LockButtons()
        {
            BtnDiscord.Enabled = false;
            BtnDonate.Enabled = false;            
            BtnNewInstance.Enabled = false;
            BtnPatreon.Enabled = false;
            BtnListBuilder.Enabled = false;
            BtnWabbajack.Enabled = false;
            if (BtnAuthorTools != null) BtnAuthorTools.Enabled = false;
        }

        public void UnLockButtons()
        {
            BtnDiscord.Enabled = true;
            BtnDonate.Enabled = true;            
            BtnNewInstance.Enabled = true;
            BtnPatreon.Enabled = true;
            BtnListBuilder.Enabled = true;
            BtnWabbajack.Enabled = true;
            if (BtnAuthorTools != null) BtnAuthorTools.Enabled = true;
        }

        protected override void OnLoad()
        {            
            ServiceSingleton.Dashboard.Title("Nymph Installer");
            ServiceSingleton.Dashboard.Info("Manage your Nymph instances");

            InstancesPanel.ContainerFrame = this;
            InstancesPanel.LoadInstances(ServiceSingleton.Instances.InstanceList);
        }

        private async void BtnNewInstance_Click(object sender, EventArgs e)
        {
            await ServiceSingleton.Dashboard.LoadFrameAsync<SelectInstanceFrame>(new FrameParameters(new FrameParameter() { Key = "Cancel", Value = true }));
        }

        private async void BtnListBuilder_Click(object sender, EventArgs e)
        {
            await ServiceSingleton.Dashboard.LoadFrameAsync<ListBuilderFrame>();
        }

        private async void BtnWabbajack_Click(object sender, EventArgs e)
        {
            await ServiceSingleton.Dashboard.LoadFrameAsync<WabbajackInstallFrame>();
        }

        private void BtnDiscord_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://discord.gg/SYVgG8Cj2");
        }

        private void BtnDonate_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://ko-fi.com/nymphnerds");
        }

        private void BtnPatreon_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://ko-fi.com/nymphnerds");
        }        
    }
}
