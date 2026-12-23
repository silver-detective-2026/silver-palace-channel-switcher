using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SilverSwitch.UI
{
    internal static class UiColors
    {
        public static readonly Color Bg = Color.FromArgb(11, 15, 24);
        public static readonly Color Surface = Color.FromArgb(21, 28, 42);
        public static readonly Color Surface2 = Color.FromArgb(28, 38, 56);
        public static readonly Color Surface3 = Color.FromArgb(36, 49, 72);
        public static readonly Color Border = Color.FromArgb(43, 56, 79);
        public static readonly Color Text = Color.FromArgb(241, 245, 249);
        public static readonly Color Muted = Color.FromArgb(148, 163, 184);
        public static readonly Color Dim = Color.FromArgb(108, 127, 151);
        public static readonly Color Gold = Color.FromArgb(216, 172, 91);
        public static readonly Color GoldHover = Color.FromArgb(235, 193, 113);
        public static readonly Color GoldPressed = Color.FromArgb(190, 146, 65);
        public static readonly Color Pink = Color.FromArgb(251, 114, 153);
        public static readonly Color PinkHover = Color.FromArgb(255, 137, 174);
        public static readonly Color PinkPressed = Color.FromArgb(224, 89, 130);
        public static readonly Color DisabledBack = Color.FromArgb(34, 45, 64);
        public static readonly Color DisabledText = Color.FromArgb(108, 124, 148);
        public static readonly Color Success = Color.FromArgb(84, 214, 160);
        public static readonly Color LogBg = Color.FromArgb(8, 12, 19);
    }

    internal static class UiDraw
    {
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = radius * 2f;
            if (diameter > rect.Width) diameter = rect.Width;
            if (diameter > rect.Height) diameter = rect.Height;
            if (diameter <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class AccentButton : Button
    {
        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public Color DisabledBackColor { get; set; }
        public Color DisabledTextColor { get; set; }
        public Color EnabledTextColor { get; set; }

        public AccentButton()
        {
            NormalColor = UiColors.Surface3;
            HoverColor = Color.FromArgb(47, 63, 91);
            PressedColor = UiColors.Surface2;
            DisabledBackColor = UiColors.DisabledBack;
            DisabledTextColor = UiColors.DisabledText;
            EnabledTextColor = Color.FromArgb(255, 255, 255);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            TabStop = true;
            TextAlign = ContentAlignment.MiddleCenter;
            ApplyStateColors();
        }

        private void ApplyStateColors()
        {
            if (!Enabled)
            {
                BackColor = DisabledBackColor;
                ForeColor = DisabledTextColor;
                Cursor = Cursors.Default;
            }
            else
            {
                BackColor = NormalColor;
                ForeColor = EnabledTextColor;
                Cursor = Cursors.Hand;
            }
            FlatAppearance.MouseOverBackColor = Enabled ? HoverColor : DisabledBackColor;
            FlatAppearance.MouseDownBackColor = Enabled ? PressedColor : DisabledBackColor;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyStateColors();
        }
    }

    internal class CardPanel : Panel
    {
        private Color _accentColor;
        private bool _isCurrent;
        private bool _hover;

        public Color AccentColor
        {
            get { return _accentColor; }
            set { _accentColor = value; Invalidate(); }
        }

        public bool IsCurrent
        {
            get { return _isCurrent; }
            set { _isCurrent = value; Invalidate(); }
        }

        public CardPanel()
        {
            BackColor = UiColors.Surface;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            using (GraphicsPath path = UiDraw.RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), 16))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (!string.IsNullOrEmpty(_accentColor.Name) && _accentColor != Color.Empty)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(_isCurrent ? 255 : 185, _accentColor)))
                using (GraphicsPath p = UiDraw.RoundedRect(new RectangleF(0, 28, 4, 46), 2))
                {
                    e.Graphics.FillPath(b, p);
                }
            }
            Color border = _isCurrent ? _accentColor : (_hover ? Color.FromArgb(77, 96, 126) : UiColors.Border);
            using (Pen pen = new Pen(border, _isCurrent ? 1.5f : 1f))
            using (GraphicsPath p = UiDraw.RoundedRect(new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f), 16))
            {
                e.Graphics.DrawPath(pen, p);
            }
        }
    }

    internal class PillLabel : Control
    {
        private Color _fillColor;
        private Color _textColor;

        public Color FillColor
        {
            get { return _fillColor; }
            set { _fillColor = value; Invalidate(); }
        }

        public Color PillTextColor
        {
            get { return _textColor; }
            set { _textColor = value; Invalidate(); }
        }

        public PillLabel()
        {
            _fillColor = UiColors.Surface3;
            _textColor = UiColors.Muted;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush fill = new SolidBrush(_fillColor))
            using (GraphicsPath path = UiDraw.RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
            {
                e.Graphics.FillPath(fill, path);
            }
            Rectangle textRect = new Rectangle(0, 0, Width, Height + 1);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, _textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal class SlimProgressBar : Control
    {
        private int _value;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (v != _value)
                {
                    _value = v;
                    Invalidate();
                }
            }
        }

        public SlimProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0, 0, Width, Height);
            using (SolidBrush track = new SolidBrush(Color.FromArgb(36, 48, 70)))
            using (GraphicsPath trackPath = UiDraw.RoundedRect(rect, Height / 2f))
            {
                e.Graphics.FillPath(track, trackPath);
            }
            if (_value <= 0)
                return;
            float fillWidth = Math.Max(Height, Width * _value / 100f);
            RectangleF fillRect = new RectangleF(0, 0, fillWidth, Height);
            using (LinearGradientBrush gradient = new LinearGradientBrush(rect, UiColors.Gold, UiColors.Pink, 0f))
            using (GraphicsPath fillPath = UiDraw.RoundedRect(fillRect, Height / 2f))
            {
                e.Graphics.FillPath(gradient, fillPath);
            }
        }
    }
}
