using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;

namespace Vcc.Nolvus.Components.Controls
{
    public partial class FlatButton : Button
    {
        public FlatButton()
        {
            BackColor = NymphTheme.Background;
            ForeColor = NymphTheme.Orange;
            Font = new Font("Segoe UI Semibold", 9);
            CurrentBackColor = BackColor;
            CurrentForeColor = ForeColor;
        }

        private Color CurrentBackColor;
        private Color CurrentForeColor;

        private Color onHoverBackColor = Color.FromArgb(83, 83, 83);
        public Color OnHoverBackColor
        {
            get { return onHoverBackColor; }
            set { onHoverBackColor = value; Invalidate(); }
        }

        private Color _BorderColor = NymphTheme.Orange;
        public Color BorderColor
        {
            get { return _BorderColor; }
            set { _BorderColor = value; Invalidate(); }
        }

        private Color _ForeColor = NymphTheme.Orange;
        public new Color ForeColor
        {
            get { return _ForeColor; }
            set
            {
                _ForeColor = value; 
                CurrentForeColor = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            CurrentBackColor = onHoverBackColor;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            CurrentBackColor = BackColor;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            CurrentBackColor = Color.FromArgb(120, 120, 120);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            CurrentBackColor = BackColor;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {            
            if (!Enabled)
            {
                _ForeColor = Color.Gray;
            }
            else
            {
                _ForeColor = CurrentForeColor;
            }

            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            pevent.Graphics.FillRectangle(new SolidBrush(CurrentBackColor), 0, 0, Width, Height);

            // Gray is the old neutral border. Show the Nymph orange on buttons instead.
            Color borderColor = BorderColor == Color.Gray ? NymphTheme.Orange : BorderColor;
            using (Pen borderPen = new Pen(borderColor, 1))
            {
                Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
                pevent.Graphics.DrawRectangle(borderPen, rect);
            }

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(pevent.Graphics, Text, Font, new Point(Width + 3, Height / 2), ForeColor, flags);
        }
    }
}