using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SimpleAutoClicker
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(22, 22, 27);
        public static readonly Color Surface = Color.FromArgb(34, 34, 42);
        public static readonly Color SurfaceHover = Color.FromArgb(46, 46, 57);
        public static readonly Color Accent = Color.FromArgb(94, 129, 244);
        public static readonly Color AccentHover = Color.FromArgb(116, 148, 255);
        public static readonly Color Text = Color.FromArgb(236, 236, 242);
        public static readonly Color Muted = Color.FromArgb(135, 135, 150);
        public static readonly Color Good = Color.FromArgb(66, 196, 122);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color color)
        {
            using (GraphicsPath path = Round(r, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }
    }

    internal class DarkControl : Control
    {
        public DarkControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9.5f);
            Cursor = Cursors.Hand;
        }

        protected void Prepare(Graphics g)
        {
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        protected void DrawCentered(Graphics g, string text, Rectangle bounds, Color color)
        {
            TextRenderer.DrawText(g, text, Font, bounds, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class FlatButton : DarkControl
    {
        private Color fill = Theme.Surface;
        private Color fillHover = Theme.SurfaceHover;
        private Color textColor = Theme.Text;
        private bool hover;

        public Color Fill
        {
            get { return fill; }
            set { fill = value; Invalidate(); }
        }

        public Color FillHover
        {
            get { return fillHover; }
            set { fillHover = value; Invalidate(); }
        }

        public Color TextColor
        {
            get { return textColor; }
            set { textColor = value; Invalidate(); }
        }

        public override string Text
        {
            get { return base.Text; }
            set { base.Text = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Prepare(e.Graphics);
            Theme.FillRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 8, hover ? fillHover : fill);
            DrawCentered(e.Graphics, Text, new Rectangle(8, 0, Width - 16, Height), textColor);
        }
    }

    internal sealed class SegmentedControl : DarkControl
    {
        private readonly string[] items;
        private int selected;

        public event EventHandler SelectedChanged;

        public SegmentedControl(params string[] items)
        {
            this.items = items;
        }

        public int Selected
        {
            get { return selected; }
            set
            {
                if (value == selected) return;
                selected = value;
                Invalidate();
                EventHandler handler = SelectedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int index = e.X * items.Length / Math.Max(1, Width);
            Selected = Math.Max(0, Math.Min(items.Length - 1, index));
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Prepare(e.Graphics);
            Theme.FillRound(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 8, Theme.Surface);
            float segment = (Width - 1) / (float)items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle cell = new Rectangle((int)(i * segment), 0, (int)segment, Height);
                if (i == selected)
                {
                    Theme.FillRound(e.Graphics, new Rectangle(cell.X + 3, 3, cell.Width - 6, Height - 7), 6, Theme.Accent);
                }
                DrawCentered(e.Graphics, items[i], cell, i == selected ? Color.White : Theme.Muted);
            }
        }
    }

    internal sealed class Slider : DarkControl
    {
        private const int Pad = 10;
        private const int Thumb = 9;
        private int minimum = 1;
        private int maximum = 100;
        private int value = 1;
        private bool dragging;

        public event EventHandler ValueChanged;

        public Slider()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                int clamped = Math.Max(minimum, Math.Min(maximum, value));
                if (clamped == this.value) return;
                this.value = clamped;
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Value = value - 1;
            else if (e.KeyCode == Keys.Right) Value = value + 1;
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            dragging = true;
            SetFromX(e.X);
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            base.OnMouseUp(e);
        }

        private void SetFromX(int x)
        {
            int span = Math.Max(1, Width - Pad * 2);
            double ratio = Math.Max(0, Math.Min(1, (x - Pad) / (double)span));
            Value = minimum + (int)Math.Round(ratio * (maximum - minimum));
        }

        private int ThumbX()
        {
            int span = Width - Pad * 2;
            return Pad + (int)((long)(value - minimum) * span / Math.Max(1, maximum - minimum));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Prepare(e.Graphics);
            int cy = Height / 2;
            int x = ThumbX();
            Theme.FillRound(e.Graphics, new Rectangle(Pad, cy - 3, Width - Pad * 2, 6), 3, Theme.Surface);
            if (x > Pad + 2)
            {
                Theme.FillRound(e.Graphics, new Rectangle(Pad, cy - 3, x - Pad, 6), 3, Theme.Accent);
            }
            using (SolidBrush brush = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(brush, x - Thumb, cy - Thumb, Thumb * 2, Thumb * 2);
            }
            using (Pen pen = new Pen(Theme.Accent, 2f))
            {
                e.Graphics.DrawEllipse(pen, x - Thumb + 1, cy - Thumb + 1, Thumb * 2 - 2, Thumb * 2 - 2);
            }
        }
    }

    internal sealed class ToggleSwitch : DarkControl
    {
        private bool isChecked;
        private string caption = string.Empty;

        public event EventHandler CheckedChanged;

        public string Caption
        {
            get { return caption; }
            set { caption = value; Invalidate(); }
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (value == isChecked) return;
                isChecked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !isChecked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Prepare(e.Graphics);
            int trackWidth = 40;
            int trackHeight = 22;
            Rectangle track = new Rectangle(Width - trackWidth - 1, (Height - trackHeight) / 2, trackWidth, trackHeight);
            Theme.FillRound(e.Graphics, track, 11, isChecked ? Theme.Accent : Theme.SurfaceHover);
            int knob = trackHeight - 6;
            int knobX = isChecked ? track.Right - knob - 3 : track.X + 3;
            using (SolidBrush brush = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(brush, knobX, track.Y + 3, knob, knob);
            }
            TextRenderer.DrawText(e.Graphics, caption, Font, new Rectangle(0, 0, Width - trackWidth - 10, Height), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}
