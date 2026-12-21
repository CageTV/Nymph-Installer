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
using Vcc.Nolvus.Dashboard.Frames.Installer;

namespace Vcc.Nolvus.Dashboard.Frames.Instance.v6
{
    public partial class KeysBindingFrame : DashboardFrame
    {        
        public KeysBindingFrame()
        {
            InitializeComponent();
        }

        public KeysBindingFrame(IDashboard Dashboard, FrameParameters Params)
            : base(Dashboard, Params)            
        {
            InitializeComponent();            
        }

        protected override void OnLoad()
        {
            /* The old Nolvus mod hotkey notes do not apply to our lists. */
            foreach (var Lbl in new Control[] { label2, label3, label4, label5, label6, label7, label8, label9, label10, label11, label12, label13, label14, label15, label16, label17 })
            {
                Lbl.Visible = false;
            }

            label1.Size = new System.Drawing.Size(label1.Parent.Width - 2 * label1.Left, 120);
            label1.Text = "These are the list's keyboard controls (its controlmap.txt). Change them in the game's Settings > Controls menu. Mod hotkeys are set in each mod's MCM menu.";
        }

        private void BtnBack_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<InstancesFrame>();
        }

        private void BtnController_Click(object sender, EventArgs e)
        {
            ServiceSingleton.Dashboard.LoadFrame<ControllerBindingFrame>();
        }

        private void BtnFullGuide_Click(object sender, EventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/guides/controller");
        }

        private void LnkLblFullGuide_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            
        }

        private void LnkLblFullGuide_LinkClicked_1(object sender, LinkLabelLinkClickedEventArgs e)
        {
            System.Diagnostics.Process.Start("https://nymphnerds.com/guides/controller");
        }
    }
}
