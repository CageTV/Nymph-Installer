using System;
using System.Drawing;
using System.Windows.Forms;
using Vcc.Nolvus.Components.Controls;

namespace Vcc.Nolvus.Dashboard.Frames
{
    /// <summary>
    /// Small cog button that opens the list-author tools (Wabbajack, List Builder),
    /// so they stay out of the way of players installing a list.
    /// </summary>
    public static class AuthorToolsMenu
    {
        public static FlatButton Attach(Control host, Point location, AnchorStyles anchor, Action openWabbajack, Action openListBuilder)
        {
            var cog = new FlatButton();
            cog.Name = "BtnAuthorTools";
            cog.Text = "\u2699";
            cog.Font = new Font("Segoe UI Symbol", 13F, FontStyle.Regular, GraphicsUnit.Point);
            cog.ForeColor = Color.Gray;
            cog.BackColor = host.BackColor;
            cog.BorderColor = host.BackColor;
            cog.OnHoverBackColor = Color.FromArgb(83, 83, 83);
            cog.Size = new Size(36, 32);
            cog.Location = location;
            cog.Anchor = anchor;
            cog.TabStop = false;
            cog.UseVisualStyleBackColor = false;

            var tip = new ToolTip();
            tip.SetToolTip(cog, "Tools for list authors: Wabbajack and List Builder");

            var menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(45, 45, 45);
            menu.ForeColor = Color.White;
            menu.ShowItemToolTips = true;

            var header = new ToolStripLabel("For list authors");
            header.ForeColor = Color.Gray;
            menu.Items.Add(header);
            menu.Items.Add(new ToolStripSeparator());

            var wj = new ToolStripMenuItem("Wabbajack...");
            wj.ToolTipText = "Install a list from a .wabbajack file";
            wj.Click += (s, e) => openWabbajack();
            menu.Items.Add(wj);

            var lb = new ToolStripMenuItem("List Builder...");
            lb.ToolTipText = "Build a Nymph install package for a list";
            lb.Click += (s, e) => openListBuilder();
            menu.Items.Add(lb);

            cog.Click += (s, e) => menu.Show(cog, new Point(0, cog.Height));

            host.Controls.Add(cog);
            cog.BringToFront();
            return cog;
        }
    }
}
