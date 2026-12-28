using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MvC2Setup
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(14, 18, 23);           // #0E1217
        public static readonly Color HeaderBg = Color.FromArgb(18, 24, 32);     // #121820
        public static readonly Color CardBg = Color.FromArgb(36, 43, 52);       // #242B34
        public static readonly Color CardBgAlt = Color.FromArgb(26, 33, 42);    // #1A212A
        public static readonly Color InsetBg = Color.FromArgb(20, 26, 34);      // #141A22
        public static readonly Color TileBg = Color.FromArgb(27, 34, 43);       // #1B222B
        public static readonly Color TileHover = Color.FromArgb(43, 52, 65);    // #2B3441
        public static readonly Color TilePressed = Color.FromArgb(22, 28, 36);  // #161C24
        public static readonly Color InputBg = Color.FromArgb(16, 21, 28);      // #10151C

        public static readonly Color Border = Color.FromArgb(52, 62, 76);       // #343E4C
        public static readonly Color BorderSubtle = Color.FromArgb(37, 45, 56); // #252D38

        public static readonly Color Gold = Color.FromArgb(232, 192, 112);      // #E8C070
        public static readonly Color GoldHover = Color.FromArgb(244, 209, 134); // #F4D186
        public static readonly Color GoldPressed = Color.FromArgb(208, 166, 84);// #D0A654
        public static readonly Color GoldInk = Color.FromArgb(18, 22, 29);      // #12161D

        public static readonly Color SecondaryBtn = Color.FromArgb(40, 48, 59);
        public static readonly Color SecondaryHover = Color.FromArgb(52, 62, 76);
        public static readonly Color SecondaryPressed = Color.FromArgb(30, 37, 46);

        public static readonly Color TextPrimary = Color.FromArgb(243, 246, 250);
        public static readonly Color TextMuted = Color.FromArgb(154, 166, 181);
        public static readonly Color TextDim = Color.FromArgb(112, 124, 140);

        public static readonly Color SuccessBg = Color.FromArgb(20, 45, 35);
        public static readonly Color SuccessBorder = Color.FromArgb(47, 125, 91);
        public static readonly Color SuccessText = Color.FromArgb(110, 231, 183);

        public static readonly Color WarnBg = Color.FromArgb(45, 37, 22);
        public static readonly Color WarnBorder = Color.FromArgb(128, 99, 46);
        public static readonly Color WarnText = Color.FromArgb(240, 204, 128);

        public static readonly Color ErrorBg = Color.FromArgb(58, 24, 31);
        public static readonly Color ErrorBorder = Color.FromArgb(186, 66, 80);
        public static readonly Color ErrorText = Color.FromArgb(255, 214, 220);

        public static readonly Color InfoBg = Color.FromArgb(42, 36, 24);
        public static readonly Color InfoBorder = Color.FromArgb(148, 118, 60);
        public static readonly Color InfoText = Color.FromArgb(246, 224, 174);
    }

    internal static class GfxUtil
    {
        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0f || rect.Height <= 0f)
            {
                return path;
            }

            float maxR = Math.Min(rect.Width, rect.Height) * 0.5f;
            float r = Math.Max(0f, Math.Min(radius, maxR));
            if (r < 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }

    internal class PanelCard : Panel
    {
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public int CornerRadius { get; set; }
        public float BorderWidth { get; set; }

        public PanelCard()
        {
            FillColor = Theme.CardBg;
            BorderColor = Theme.Border;
            CornerRadius = 12;
            BorderWidth = 1f;
            BackColor = Theme.Bg;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.Bg;
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = GfxUtil.CreateRoundedRect(rect, CornerRadius))
            {
                using (var fillBrush = new SolidBrush(FillColor))
                {
                    g.FillPath(fillBrush, path);
                }

                if (BorderWidth > 0f)
                {
                    using (var pen = new Pen(BorderColor, BorderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    internal sealed class RoundButton : Button
    {
        private bool _hovered;
        private bool _pressed;

        public bool IsPrimary { get; set; }
        public int CornerRadius { get; set; }
        public Color CustomFill { get; set; }
        public Color CustomHover { get; set; }
        public Color CustomPressed { get; set; }
        public Color CustomBorder { get; set; }
        public Color CustomForeColor { get; set; }
        public bool UseCustomColors { get; set; }

        public RoundButton()
        {
            IsPrimary = true;
            CornerRadius = 10;
            UseCustomColors = false;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.CardBg;
            PanelCard parentCard = Parent as PanelCard;
            if (parentCard != null)
            {
                parentBg = parentCard.FillColor;
            }
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color fill;
            Color border;
            Color fg;

            if (!Enabled)
            {
                fill = Color.FromArgb(46, 53, 63);
                border = Theme.BorderSubtle;
                fg = Theme.TextDim;
            }
            else if (UseCustomColors)
            {
                fill = _pressed ? CustomPressed : (_hovered ? CustomHover : CustomFill);
                border = (_hovered || Focused) ? Theme.Gold : CustomBorder;
                fg = CustomForeColor;
            }
            else if (IsPrimary)
            {
                fill = _pressed ? Theme.GoldPressed : (_hovered ? Theme.GoldHover : Theme.Gold);
                border = Focused ? Color.White : fill;
                fg = Theme.GoldInk;
            }
            else
            {
                fill = _pressed ? Theme.SecondaryPressed : (_hovered ? Theme.SecondaryHover : Theme.SecondaryBtn);
                border = (_hovered || Focused) ? Theme.Gold : Theme.Border;
                fg = Theme.TextPrimary;
            }

            RectangleF rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath path = GfxUtil.CreateRoundedRect(rect, CornerRadius))
            {
                using (var fillBrush = new SolidBrush(fill))
                {
                    g.FillPath(fillBrush, path);
                }

                float penWidth = Focused && ShowFocusCues ? 1.6f : 1.0f;
                using (var pen = new Pen(border, penWidth))
                {
                    g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class ActionTileButton : Button
    {
        private bool _hovered;
        private bool _pressed;
        private readonly float _scale;

        public string TitleText { get; set; }
        public string SubtitleText { get; set; }
        public Font TitleFont { get; set; }
        public Font SubtitleFont { get; set; }
        public int CornerRadius { get; set; }

        public ActionTileButton(float scale)
        {
            _scale = scale;
            TitleText = string.Empty;
            SubtitleText = string.Empty;
            CornerRadius = (int)Math.Round(10 * scale);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Theme.CardBg;
            PanelCard parentCard = Parent as PanelCard;
            if (parentCard != null)
            {
                parentBg = parentCard.FillColor;
            }
            else if (Parent != null)
            {
                parentBg = Parent.BackColor;
            }

            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            Color bg = _pressed ? Theme.TilePressed : (_hovered ? Theme.TileHover : Theme.TileBg);
            Color border = (_hovered || Focused) ? Theme.Gold : Theme.Border;
            Color accentBar = (_hovered || Focused) ? Theme.Gold : Color.FromArgb(68, 82, 100);

            RectangleF rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath path = GfxUtil.CreateRoundedRect(rect, CornerRadius))
            {
                using (var bgBrush = new SolidBrush(bg))
                {
                    g.FillPath(bgBrush, path);
                }

                // Clip left accent bar inside rounded card
                Region oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                using (var barBrush = new SolidBrush(accentBar))
                {
                    g.FillRectangle(barBrush, 0, 0, S(5), Height);
                }
                g.Clip = oldClip;

                using (var borderPen = new Pen(border, (_hovered || Focused) ? 1.3f : 1f))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            int leftPad = S(18);
            int rightArrowArea = S(34);
            int textW = Math.Max(S(60), Width - leftPad - rightArrowArea);
            int topPad = S(9);
            int titleH = S(22);

            Font tf = TitleFont ?? Font;
            Font sf = SubtitleFont ?? Font;

            Rectangle titleRect = new Rectangle(leftPad, topPad, textW, titleH);
            TextRenderer.DrawText(
                g,
                TitleText,
                tf,
                titleRect,
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Rectangle subRect = new Rectangle(leftPad, topPad + titleH + S(2), textW, Height - (topPad + titleH + S(8)));
            TextRenderer.DrawText(
                g,
                SubtitleText,
                sf,
                subRect,
                Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            // Crisp vector chevron arrow on the right
            int cx = Width - S(18);
            int cy = Height / 2;
            int arm = S(5);
            Color arrowColor = (_hovered || Focused) ? Theme.Gold : Theme.TextDim;
            using (var arrowPen = new Pen(arrowColor, Math.Max(1.8f, 1.8f * _scale)))
            {
                arrowPen.StartCap = LineCap.Round;
                arrowPen.EndCap = LineCap.Round;
                arrowPen.LineJoin = LineJoin.Round;
                g.DrawLines(arrowPen, new Point[]
                {
                    new Point(cx - arm, cy - arm),
                    new Point(cx, cy),
                    new Point(cx - arm, cy + arm)
                });
            }
        }
    }

    internal sealed class StatusBadge : Control
    {
        private readonly float _scale;
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public Color DotColor { get; set; }

        public StatusBadge(float scale)
        {
            _scale = scale;
            FillColor = Theme.SuccessBg;
            BorderColor = Theme.SuccessBorder;
            DotColor = Theme.SuccessText;
            ForeColor = Theme.SuccessText;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        public void SetInstalled(string versionText)
        {
            FillColor = Theme.SuccessBg;
            BorderColor = Theme.SuccessBorder;
            DotColor = Theme.SuccessText;
            ForeColor = Theme.SuccessText;
            Text = "Installed: " + versionText;
            Invalidate();
        }

        public void SetNotInstalled()
        {
            FillColor = Theme.WarnBg;
            BorderColor = Theme.WarnBorder;
            DotColor = Theme.Gold;
            ForeColor = Theme.WarnText;
            Text = "Not installed";
            Invalidate();
        }

        public void SetWorking(string label)
        {
            FillColor = Theme.InfoBg;
            BorderColor = Theme.InfoBorder;
            DotColor = Theme.Gold;
            ForeColor = Theme.InfoText;
            Text = label;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Parent != null ? Parent.BackColor : Theme.HeaderBg;
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            RectangleF rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = rect.Height * 0.5f;
            using (GraphicsPath path = GfxUtil.CreateRoundedRect(rect, radius))
            {
                using (var bgBrush = new SolidBrush(FillColor))
                {
                    g.FillPath(bgBrush, path);
                }
                using (var pen = new Pen(BorderColor, 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            int dotSize = S(7);
            int dotX = S(12);
            int dotY = (Height - dotSize) / 2;
            using (var dotBrush = new SolidBrush(DotColor))
            {
                g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
            }

            Rectangle textRect = new Rectangle(dotX + dotSize + S(8), 0, Width - (dotX + dotSize + S(16)), Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class GoldProgressBar : Control
    {
        private int _value;
        private bool _marquee;
        private float _marqueePhase;
        private readonly System.Windows.Forms.Timer _timer;

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                }
            }
        }

        public bool Marquee
        {
            get { return _marquee; }
            set
            {
                if (_marquee != value)
                {
                    _marquee = value;
                    if (_marquee)
                    {
                        _marqueePhase = 0f;
                        _timer.Start();
                    }
                    else
                    {
                        _timer.Stop();
                    }
                    Invalidate();
                }
            }
        }

        public GoldProgressBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 30;
            _timer.Tick += delegate
            {
                _marqueePhase += 0.025f;
                if (_marqueePhase > 1.35f)
                {
                    _marqueePhase = -0.35f;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Theme.CardBg;
            PanelCard parentCard = Parent as PanelCard;
            if (parentCard != null)
            {
                parentBg = parentCard.FillColor;
            }
            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            RectangleF trackRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float radius = trackRect.Height * 0.5f;

            using (GraphicsPath trackPath = GfxUtil.CreateRoundedRect(trackRect, radius))
            {
                using (var trackBrush = new SolidBrush(Theme.InputBg))
                {
                    g.FillPath(trackBrush, trackPath);
                }

                Region oldClip = g.Clip;
                g.SetClip(trackPath, CombineMode.Intersect);

                if (_marquee)
                {
                    float segW = Math.Max(trackRect.Width * 0.28f, trackRect.Height * 2f);
                    float segX = trackRect.X + _marqueePhase * trackRect.Width;
                    RectangleF segRect = new RectangleF(segX, trackRect.Y, segW, trackRect.Height);
                    using (GraphicsPath fillPath = GfxUtil.CreateRoundedRect(segRect, radius))
                    using (var fillBrush = new LinearGradientBrush(segRect, Theme.GoldPressed, Theme.GoldHover, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }
                else if (_value > 0)
                {
                    float fillW = Math.Max(trackRect.Height, trackRect.Width * (_value / 100f));
                    RectangleF fillRect = new RectangleF(trackRect.X, trackRect.Y, Math.Min(fillW, trackRect.Width), trackRect.Height);
                    using (GraphicsPath fillPath = GfxUtil.CreateRoundedRect(fillRect, radius))
                    using (var fillBrush = new LinearGradientBrush(fillRect, Theme.GoldPressed, Theme.Gold, LinearGradientMode.Horizontal))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }

                g.Clip = oldClip;

                using (var borderPen = new Pen(Theme.Border, 1f))
                {
                    g.DrawPath(borderPen, trackPath);
                }
            }
        }
    }

    internal sealed class RoundedTextInput : PanelCard
    {
        private readonly TextBox _textBox;
        private readonly Label _placeholder;
        private readonly float _scale;

        public TextBox InnerTextBox
        {
            get { return _textBox; }
        }

        public string InputText
        {
            get { return _textBox.Text; }
            set
            {
                _textBox.Text = value ?? string.Empty;
                UpdatePlaceholder();
            }
        }

        public string PlaceholderText
        {
            get { return _placeholder.Text; }
            set { _placeholder.Text = value ?? string.Empty; }
        }

        public event EventHandler EnterPressed;

        public RoundedTextInput(float scale, Font inputFont, Font placeholderFont)
        {
            _scale = scale;
            FillColor = Theme.InputBg;
            BorderColor = Theme.Border;
            CornerRadius = (int)Math.Round(9 * scale);
            BorderWidth = 1.2f;
            Cursor = Cursors.IBeam;

            _textBox = new TextBox();
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.BackColor = Theme.InputBg;
            _textBox.ForeColor = Theme.TextPrimary;
            _textBox.Font = inputFont;
            _textBox.GotFocus += delegate
            {
                BorderColor = Theme.Gold;
                Invalidate();
            };
            _textBox.LostFocus += delegate
            {
                BorderColor = Theme.Border;
                Invalidate();
            };
            _textBox.TextChanged += delegate
            {
                UpdatePlaceholder();
            };
            _textBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    EventHandler handler = EnterPressed;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            };

            _placeholder = new Label();
            _placeholder.BackColor = Theme.InputBg;
            _placeholder.ForeColor = Theme.TextDim;
            _placeholder.Font = placeholderFont;
            _placeholder.AutoEllipsis = true;
            _placeholder.Cursor = Cursors.IBeam;
            _placeholder.Click += delegate
            {
                _textBox.Focus();
            };

            Controls.Add(_textBox);
            Controls.Add(_placeholder);
            _placeholder.BringToFront();

            Click += delegate
            {
                _textBox.Focus();
            };
            Resize += delegate
            {
                LayoutInner();
            };
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        private void LayoutInner()
        {
            int padX = S(12);
            int tbH = _textBox.PreferredHeight;
            int topY = Math.Max(S(4), (Height - tbH) / 2);
            int innerW = Math.Max(S(40), Width - padX * 2);

            _textBox.SetBounds(padX, topY, innerW, tbH);
            _placeholder.SetBounds(padX + S(1), topY + S(1), innerW - S(2), tbH);
        }

        private void UpdatePlaceholder()
        {
            _placeholder.Visible = string.IsNullOrEmpty(_textBox.Text);
        }

        public void FocusInput()
        {
            _textBox.Focus();
            _textBox.SelectionStart = _textBox.Text.Length;
        }
    }

    internal sealed class SegmentedToggle : Control
    {
        private readonly float _scale;
        private int _selectedIndex;
        private int _hoverIndex = -1;
        private string _leftLabel;
        private string _rightLabel;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = value == 1 ? 1 : 0;
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    Invalidate();
                    EventHandler handler = SelectedIndexChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
        }

        public event EventHandler SelectedIndexChanged;

        public SegmentedToggle(float scale, string leftLabel, string rightLabel)
        {
            _scale = scale;
            _leftLabel = leftLabel ?? string.Empty;
            _rightLabel = rightLabel ?? string.Empty;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _scale);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = e.X < Width / 2 ? 0 : 1;
            if (_hoverIndex != idx)
            {
                _hoverIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                SelectedIndex = e.X < Width / 2 ? 0 : 1;
            }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left)
            {
                SelectedIndex = 0;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right)
            {
                SelectedIndex = 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                SelectedIndex = _selectedIndex == 0 ? 1 : 0;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = Theme.CardBg;
            PanelCard parentCard = Parent as PanelCard;
            if (parentCard != null)
            {
                parentBg = parentCard.FillColor;
            }
            else if (Parent != null)
            {
                parentBg = Parent.BackColor;
            }

            using (var clearBrush = new SolidBrush(parentBg))
            {
                g.FillRectangle(clearBrush, ClientRectangle);
            }

            RectangleF track = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float trackRadius = S(9);
            using (GraphicsPath trackPath = GfxUtil.CreateRoundedRect(track, trackRadius))
            {
                using (var bgBrush = new SolidBrush(Theme.InputBg))
                {
                    g.FillPath(bgBrush, trackPath);
                }
                using (var borderPen = new Pen(Focused ? Theme.Gold : Theme.Border, 1.1f))
                {
                    g.DrawPath(borderPen, trackPath);
                }
            }

            int pad = S(3);
            int halfW = (Width - pad * 2) / 2;
            Rectangle leftRect = new Rectangle(pad, pad, halfW, Height - pad * 2);
            Rectangle rightRect = new Rectangle(pad + halfW, pad, Width - pad * 2 - halfW, Height - pad * 2);

            DrawSegment(g, leftRect, _leftLabel, _selectedIndex == 0, _hoverIndex == 0);
            DrawSegment(g, rightRect, _rightLabel, _selectedIndex == 1, _hoverIndex == 1);
        }

        private void DrawSegment(Graphics g, Rectangle rect, string label, bool selected, bool hovered)
        {
            RectangleF rf = new RectangleF(rect.X, rect.Y, rect.Width - 0.5f, rect.Height - 0.5f);
            float r = S(7);

            if (selected)
            {
                using (GraphicsPath segPath = GfxUtil.CreateRoundedRect(rf, r))
                using (var fillBrush = new SolidBrush(hovered ? Theme.GoldHover : Theme.Gold))
                {
                    g.FillPath(fillBrush, segPath);
                }
            }
            else if (hovered)
            {
                using (GraphicsPath segPath = GfxUtil.CreateRoundedRect(rf, r))
                using (var hoverBrush = new SolidBrush(Theme.TileHover))
                {
                    g.FillPath(hoverBrush, segPath);
                }
            }

            Color textColor = selected ? Theme.GoldInk : (hovered ? Theme.TextPrimary : Theme.TextMuted);
            TextRenderer.DrawText(
                g,
                label,
                Font,
                rect,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal static class Program
    {
        internal const string GameVersion = "v1.1.4";
        internal const string SetupDir = @"C:\Games\MvC2";
        internal const string SetupExeName = "MvC2-Setup.exe";
        internal const string InstallDir = @"C:\Games\MvC2\Arcade-Native";
        internal const string ReleaseUrl = "https://github.com/gibletto/mvc2-naomi-dc/releases/download/1.1.4/mvc2-windows-1.1.4.zip";
        internal const string EmbeddedRomResourceName = "mvsc2_rom.zip";
        internal const string ShortcutName = "Marvel vs Capcom 2.lnk";
        internal const string MultiplayerShortcutName = "Marvel vs Capcom 2 - Multiplayer.lnk";
        internal const string LauncherIniName = "launcher.ini";
        internal const string InputModeSdl3 = "sdl3";
        internal const string InputModeXInput = "xinput";

        internal const string HostHintMessage =
            "Your game code appears on screen — press Ctrl+C in game to copy it and send it to your friend.";
        internal const string LobbyHintMessage =
            "In game press F1 then Tab -> NETPLAY -> Play online. First time sign in by QR code or web address.";

        private static readonly Regex HostCodeRegex = new Regex(
            @"^\d{5,8}-[A-Za-z0-9]{5,8}-[A-Za-z0-9]{5,8}$",
            RegexOptions.Compiled);

        private static readonly Regex Ipv4PortRegex = new Regex(
            @"^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3}):(\d{1,5})$",
            RegexOptions.Compiled);

        private static readonly Regex Ipv6PortRegex = new Regex(
            @"^\[[0-9A-Fa-f:]+\]:(\d{1,5})$",
            RegexOptions.Compiled);

        internal static readonly KeyValuePair<string, string>[] ConfigSettings = new KeyValuePair<string, string>[]
        {
            // Display settings (PLAYING.md / mvc2.cfg)
            new KeyValuePair<string, string>("fullscreen", "desktop"),
            new KeyValuePair<string, string>("fullscreen_kind", "desktop"),
            new KeyValuePair<string, string>("scale", "aspect"),
            new KeyValuePair<string, string>("renderer", "gpu"),
            new KeyValuePair<string, string>("sprites", "sharp"),

            // Netplay readiness (PLAYING.md / mvc2.cfg)
            // Built-in "Play online" lobby + relay needs no net_host/net_join/net_relay key.
            // Intentionally leaves 'unlock' commented for the Secret Factor points grind.
            new KeyValuePair<string, string>("net_mode", "rollback"),
            new KeyValuePair<string, string>("net_delay", "auto"),
            new KeyValuePair<string, string>("net_prediction", "8"),
            new KeyValuePair<string, string>("net_stun", "stun.l.google.com:19302"),
            new KeyValuePair<string, string>("net_open", "off"),
            new KeyValuePair<string, string>("net_stats", "all")
        };

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        internal enum PlayMode
        {
            None,
            Single,
            Host,
            JoinCode,
            Lan,
            Lobby
        }

        internal sealed class CliOptions
        {
            public string RomPath;
            public bool NoLaunch;
            public bool Multiplayer;
            public string ModeSpec;
            public string PageOverride;
            public bool PrintEnv;
        }

        internal sealed class LaunchPlan
        {
            public PlayMode Mode;
            public string Arguments;
            public string HintTitle;
            public string HintMessage;
        }

        internal sealed class SetupProgressInfo
        {
            public int StepIndex; // 0..3
            public int Percent;
            public string Title;
            public string Detail;
            public bool Marquee;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            EnableDpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            CliOptions options;
            LaunchPlan cliPlan = null;

            try
            {
                options = ParseArgs(args);
                if (!string.IsNullOrEmpty(options.ModeSpec))
                {
                    cliPlan = BuildLaunchPlanFromSpec(options.ModeSpec);
                }
            }
            catch (Exception ex)
            {
                bool quiet = HasNoLaunchArg(args);
                if (!quiet)
                {
                    ShowError(ex.Message);
                }
                else
                {
                    try { Console.Error.WriteLine(ex.Message); } catch { }
                }
                return 1;
            }

            // Enable TLS 1.2 for GitHub downloads on .NET Framework 4.x
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            }
            catch
            {
            }

            string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");

            // Headless diagnostic: print controller input mode & env overrides
            if (options.PrintEnv)
            {
                PrintControllerEnvironment();
                return 0;
            }

            // Headless / automated path: never block on a GUI window
            if (options.NoLaunch)
            {
                bool runSetup = !options.Multiplayer || !File.Exists(mvc2Exe) || !string.IsNullOrEmpty(options.RomPath);
                if (runSetup)
                {
                    int setupRc = RunSetupCore(options.RomPath, true, CancellationToken.None, null, null);
                    if (setupRc != 0)
                    {
                        return setupRc;
                    }
                }

                if (!File.Exists(mvc2Exe))
                {
                    try { Console.Error.WriteLine("Could not find mvc2.exe in: " + InstallDir); } catch { }
                    return 1;
                }

                return 0;
            }

            // Direct CLI /mode launch when already installed and no /rom or /page override
            if (cliPlan != null && string.IsNullOrEmpty(options.RomPath) && string.IsNullOrEmpty(options.PageOverride) && IsInstalledAndRomReady())
            {
                try
                {
                    LaunchGame(mvc2Exe, InstallDir, cliPlan.Arguments);
                    return 0;
                }
                catch (Exception ex)
                {
                    ShowError("Could not launch Marvel vs. Capcom 2.\n\nDetails: " + ex.Message);
                    return 1;
                }
            }

            using (var form = new MainForm(options, cliPlan))
            {
                Application.Run(form);
                return form.ExitCode;
            }
        }

        private static void EnableDpiAwareness()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    return;
                }
            }
            catch
            {
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        internal static void TryEnableDarkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            int useDark = 1;
            try
            {
                // Windows 10 2004+ / Windows 11
                if (DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int)) != 0)
                {
                    // Older Windows 10 1903/1909 fallback
                    DwmSetWindowAttribute(hwnd, 19, ref useDark, sizeof(int));
                }
            }
            catch
            {
            }
        }

        private static bool HasNoLaunchArg(string[] args)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg)) continue;
                if (arg.Equals("/nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-nolaunch", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static CliOptions ParseArgs(string[] args)
        {
            var opts = new CliOptions();
            if (args == null)
            {
                return opts;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                {
                    continue;
                }

                if (arg.Equals("/nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-nolaunch", StringComparison.OrdinalIgnoreCase))
                {
                    opts.NoLaunch = true;
                }
                else if (arg.Equals("/multiplayer", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--multiplayer", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-multiplayer", StringComparison.OrdinalIgnoreCase))
                {
                    opts.Multiplayer = true;
                }
                else if (arg.Equals("/rom", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--rom", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-rom", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing file path after /rom.");
                    }
                    opts.RomPath = args[++i];
                }
                else if (arg.StartsWith("/rom=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.RomPath = arg.Substring(5);
                }
                else if (arg.StartsWith("--rom=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.RomPath = arg.Substring(6);
                }
                else if (arg.Equals("/mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-mode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("/choicemode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--choicemode", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-choicemode", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing value after " + arg + ".");
                    }
                    opts.ModeSpec = args[++i];
                }
                else if (arg.StartsWith("/mode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(6);
                }
                else if (arg.StartsWith("--mode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(7);
                }
                else if (arg.StartsWith("/choicemode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(12);
                }
                else if (arg.StartsWith("--choicemode=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ModeSpec = arg.Substring(13);
                }
                else if (arg.Equals("/page", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--page", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-page", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing value after " + arg + ".");
                    }
                    opts.PageOverride = args[++i];
                }
                else if (arg.StartsWith("/page=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.PageOverride = arg.Substring(6);
                }
                else if (arg.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.PageOverride = arg.Substring(7);
                }
                else if (arg.Equals("/printenv", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--printenv", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-printenv", StringComparison.OrdinalIgnoreCase))
                {
                    opts.PrintEnv = true;
                }
            }

            return opts;
        }

        internal static LaunchPlan BuildLaunchPlanFromSpec(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec))
            {
                throw new ArgumentException("Empty /mode value. Use: single, host, join:<code>, lan, or lobby.");
            }

            string trimmed = spec.Trim();
            if (trimmed.Equals("single", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Single, null);
            }
            if (trimmed.Equals("host", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Host, null);
            }
            if (trimmed.Equals("lan", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Lan, null);
            }
            if (trimmed.Equals("lobby", StringComparison.OrdinalIgnoreCase))
            {
                return BuildLaunchPlan(PlayMode.Lobby, null);
            }
            if (trimmed.StartsWith("join:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("join=", StringComparison.OrdinalIgnoreCase))
            {
                string target = trimmed.Substring(5);
                return BuildLaunchPlan(PlayMode.JoinCode, target);
            }

            throw new ArgumentException(
                "Unknown /mode value: " + trimmed + "\nExpected: single, host, join:<code>, lan, or lobby.");
        }

        internal static LaunchPlan BuildLaunchPlan(PlayMode mode, string joinTarget)
        {
            switch (mode)
            {
                case PlayMode.Single:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Single,
                        Arguments = null,
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Host:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Host,
                        Arguments = "--host 7000",
                        HintTitle = "Hosting a Game",
                        HintMessage = HostHintMessage
                    };

                case PlayMode.JoinCode:
                    string clean = NormalizeJoinTarget(joinTarget);
                    if (string.IsNullOrEmpty(clean))
                    {
                        throw new ArgumentException("Please enter your friend's game code or IP:PORT first.");
                    }
                    if (ContainsWhitespaceOrQuote(clean))
                    {
                        throw new ArgumentException("Game code cannot contain spaces or quotes.");
                    }
                    return new LaunchPlan
                    {
                        Mode = PlayMode.JoinCode,
                        Arguments = "--join " + clean,
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Lan:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Lan,
                        Arguments = "--join lan",
                        HintTitle = null,
                        HintMessage = null
                    };

                case PlayMode.Lobby:
                    return new LaunchPlan
                    {
                        Mode = PlayMode.Lobby,
                        Arguments = null,
                        HintTitle = "Online Lobby",
                        HintMessage = LobbyHintMessage
                    };

                default:
                    throw new ArgumentException("Unsupported play mode.");
            }
        }

        internal static string NormalizeJoinTarget(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string text = raw.Trim();
            const string uriPrefix = "mvc2://join/";
            if (text.StartsWith(uriPrefix, StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(uriPrefix.Length).Trim();
            }
            return text;
        }

        internal static bool ContainsWhitespaceOrQuote(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c) || c == '"' || c == '\'')
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool LooksLikeJoinTarget(string text)
        {
            string clean = NormalizeJoinTarget(text);
            if (string.IsNullOrEmpty(clean) || clean.Length > 80)
            {
                return false;
            }

            if (HostCodeRegex.IsMatch(clean))
            {
                return true;
            }

            Match ipv4 = Ipv4PortRegex.Match(clean);
            if (ipv4.Success)
            {
                int a, b, c, d, port;
                if (int.TryParse(ipv4.Groups[1].Value, out a) && a <= 255 &&
                    int.TryParse(ipv4.Groups[2].Value, out b) && b <= 255 &&
                    int.TryParse(ipv4.Groups[3].Value, out c) && c <= 255 &&
                    int.TryParse(ipv4.Groups[4].Value, out d) && d <= 255 &&
                    int.TryParse(ipv4.Groups[5].Value, out port) && port >= 1 && port <= 65535)
                {
                    return true;
                }
                return false;
            }

            Match ipv6 = Ipv6PortRegex.Match(clean);
            if (ipv6.Success)
            {
                int port;
                if (int.TryParse(ipv6.Groups[1].Value, out port) && port >= 1 && port <= 65535)
                {
                    return true;
                }
            }

            return false;
        }

        internal static string TryGetJoinTargetFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    return null;
                }
                string text = Clipboard.GetText();
                if (LooksLikeJoinTarget(text))
                {
                    return NormalizeJoinTarget(text);
                }
            }
            catch
            {
            }
            return null;
        }

        internal static void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Marvel vs. Capcom 2 Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        internal static bool IsGameExeInstalled()
        {
            return File.Exists(Path.Combine(InstallDir, "mvc2.exe"));
        }

        internal static bool IsRomPresentQuick()
        {
            string romDir = Path.Combine(InstallDir, @"roms\mvsc2");
            string destZip = Path.Combine(romDir, "mvsc2.zip");
            if (File.Exists(destZip) && new FileInfo(destZip).Length > 0)
            {
                return true;
            }
            string unpackedBin = Path.Combine(romDir, "mvsc2.bin");
            if (!HasEmbeddedRom() && File.Exists(unpackedBin) && new FileInfo(unpackedBin).Length > 0)
            {
                return true;
            }
            return false;
        }

        internal static bool IsInstalledAndRomReady()
        {
            return IsGameExeInstalled() && IsRomPresentQuick();
        }

        internal static int RunSetupCore(
            string cliRomPath,
            bool noLaunch,
            CancellationToken cancelToken,
            Action<SetupProgressInfo> onProgress,
            Func<string> promptRomOnUi)
        {
            try
            {
                Report(onProgress, 0, 8, "Checking game files...", InstallDir, false);
                cancelToken.ThrowIfCancellationRequested();
                EnsureGameBuild(cancelToken, onProgress);

                cancelToken.ThrowIfCancellationRequested();
                Report(
                    onProgress,
                    1,
                    38,
                    HasEmbeddedRom() ? "Unpacking included ROM..." : "Checking for mvsc2.zip arcade ROM...",
                    Path.Combine(InstallDir, @"roms\mvsc2"),
                    false);

                bool romReady = EnsureRomInstalled(cliRomPath, noLaunch, cancelToken, onProgress, promptRomOnUi);
                if (!romReady)
                {
                    return 2;
                }

                cancelToken.ThrowIfCancellationRequested();
                Report(onProgress, 2, 74, "Applying display and rollback netplay settings...", Path.Combine(InstallDir, "mvc2.cfg"), false);
                UpdateConfig(Path.Combine(InstallDir, "mvc2.cfg"), ConfigSettings);

                cancelToken.ThrowIfCancellationRequested();
                Report(onProgress, 3, 90, "Creating Desktop shortcuts...", ShortcutName, false);
                EnsureDesktopShortcuts();

                Report(onProgress, 4, 100, "Setup complete.", "Ready to play.", false);
                return 0;
            }
            catch (OperationCanceledException)
            {
                return 3;
            }
            catch (Exception ex)
            {
                if (noLaunch)
                {
                    try { Console.Error.WriteLine(ex.Message); } catch { }
                    return 1;
                }
                throw;
            }
        }

        internal static void EnsureDesktopShortcuts()
        {
            string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");
            CreateDesktopShortcut(
                mvc2Exe,
                string.Empty,
                InstallDir,
                ShortcutName,
                mvc2Exe + ",0",
                "Marvel vs. Capcom 2 (Arcade Native)");

            string setupExeTarget = EnsureSetupExeTarget();
            CreateDesktopShortcut(
                setupExeTarget,
                "/multiplayer",
                SetupDir,
                MultiplayerShortcutName,
                mvc2Exe + ",0",
                "Marvel vs. Capcom 2 - Multiplayer & Quick Launch");
        }

        private static void Report(
            Action<SetupProgressInfo> onProgress,
            int stepIndex,
            int percent,
            string title,
            string detail,
            bool marquee)
        {
            if (onProgress != null)
            {
                onProgress(new SetupProgressInfo
                {
                    StepIndex = stepIndex,
                    Percent = percent,
                    Title = title,
                    Detail = detail,
                    Marquee = marquee
                });
            }
        }

        private static void EnsureGameBuild(CancellationToken cancelToken, Action<SetupProgressInfo> onProgress)
        {
            string mvc2Exe = Path.Combine(InstallDir, "mvc2.exe");
            if (File.Exists(mvc2Exe))
            {
                Directory.CreateDirectory(Path.Combine(InstallDir, @"roms\mvsc2"));
                return;
            }

            Directory.CreateDirectory(InstallDir);

            string tempRoot = Path.Combine(Path.GetTempPath(), "mvc2-setup-" + Guid.NewGuid().ToString("N"));
            string tempZip = Path.Combine(tempRoot, "mvc2-windows-1.1.4.zip");
            string tempExtract = Path.Combine(tempRoot, "extract");

            try
            {
                Directory.CreateDirectory(tempRoot);
                Report(onProgress, 0, 12, "Downloading Marvel vs. Capcom 2 build (1.1.4)...", "Connecting to GitHub...", false);

                using (var client = new WebClient())
                {
                    client.Headers.Add(HttpRequestHeader.UserAgent, "MvC2-Setup/1.1.4");
                    var done = new ManualResetEventSlim(false);
                    var sw = Stopwatch.StartNew();
                    Exception downloadError = null;
                    bool cancelled = false;

                    using (cancelToken.Register(delegate
                    {
                        try { client.CancelAsync(); } catch { }
                    }))
                    {
                        client.DownloadProgressChanged += delegate(object s, DownloadProgressChangedEventArgs ev)
                        {
                            int pct = 12 + (int)(ev.ProgressPercentage * 0.20);
                            double elapsedSec = Math.Max(0.15, sw.Elapsed.TotalSeconds);
                            double speedMb = (ev.BytesReceived / 1048576.0) / elapsedSec;
                            string detail = ev.TotalBytesToReceive > 0
                                ? string.Format("{0:0.0} MB / {1:0.0} MB  ·  {2:0.1} MB/s",
                                    ev.BytesReceived / 1048576.0,
                                    ev.TotalBytesToReceive / 1048576.0,
                                    speedMb)
                                : string.Format("{0:0.0} MB downloaded  ·  {1:0.1} MB/s",
                                    ev.BytesReceived / 1048576.0,
                                    speedMb);
                            Report(onProgress, 0, pct, "Downloading Marvel vs. Capcom 2 build (1.1.4)...", detail, false);
                        };

                        client.DownloadFileCompleted += delegate(object s, System.ComponentModel.AsyncCompletedEventArgs ev)
                        {
                            if (ev.Cancelled)
                            {
                                cancelled = true;
                            }
                            else if (ev.Error != null)
                            {
                                downloadError = ev.Error;
                            }
                            done.Set();
                        };

                        client.DownloadFileAsync(new Uri(ReleaseUrl), tempZip);
                        done.Wait();
                    }

                    if (cancelled || cancelToken.IsCancellationRequested)
                    {
                        throw new OperationCanceledException("Download was cancelled.");
                    }

                    if (downloadError != null)
                    {
                        throw new IOException(
                            "Could not download the game build from GitHub. Details: " + downloadError.Message,
                            downloadError);
                    }
                }

                cancelToken.ThrowIfCancellationRequested();
                Report(onProgress, 0, 34, "Extracting game files...", InstallDir, true);
                ZipFile.ExtractToDirectory(tempZip, tempExtract);

                string sourceDir = tempExtract;
                string[] topDirs = Directory.GetDirectories(tempExtract);
                string[] topFiles = Directory.GetFiles(tempExtract);
                if (topFiles.Length == 0 && topDirs.Length == 1)
                {
                    sourceDir = topDirs[0];
                }

                CopyDirectoryMerge(sourceDir, InstallDir);
                Directory.CreateDirectory(Path.Combine(InstallDir, @"roms\mvsc2"));

                if (!File.Exists(mvc2Exe))
                {
                    throw new FileNotFoundException(
                        "The downloaded release archive did not contain mvc2.exe.",
                        mvc2Exe);
                }
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempRoot))
                    {
                        Directory.Delete(tempRoot, true);
                    }
                }
                catch
                {
                }
            }
        }

        private static bool EnsureRomInstalled(
            string cliRomPath,
            bool noLaunch,
            CancellationToken cancelToken,
            Action<SetupProgressInfo> onProgress,
            Func<string> promptRomOnUi)
        {
            string romDir = Path.Combine(InstallDir, @"roms\mvsc2");
            string destZip = Path.Combine(romDir, "mvsc2.zip");
            string unpackedBin = Path.Combine(romDir, "mvsc2.bin");
            Directory.CreateDirectory(romDir);

            string sourceZip = null;

            if (!string.IsNullOrWhiteSpace(cliRomPath))
            {
                sourceZip = Path.GetFullPath(cliRomPath);
                if (!File.Exists(sourceZip))
                {
                    throw new FileNotFoundException(
                        "The ROM file specified with /rom was not found: " + sourceZip,
                        sourceZip);
                }
            }
            else
            {
                // Already installed in destination? Keep it without re-extracting.
                if (File.Exists(destZip) && IsValidZipFile(destZip))
                {
                    Report(onProgress, 1, 66, "Arcade ROM verified.", destZip, false);
                    return true;
                }

                // Check usual local places first
                sourceZip = FindRomAutomatically();

                if (sourceZip == null)
                {
                    // Prepacked default: unpack embedded ROM resource with no dialog
                    if (HasEmbeddedRom())
                    {
                        Report(onProgress, 1, 40, "Unpacking included ROM...", destZip, false);
                        long lastReported = -1;
                        var sw = Stopwatch.StartNew();
                        bool extracted = ExtractEmbeddedRom(destZip, cancelToken, delegate(long written, long total)
                        {
                            if (total > 0 && (written == total || written - lastReported >= 4 * 1024 * 1024))
                            {
                                lastReported = written;
                                int pct = 40 + (int)((written * 28L) / total);
                                double sec = Math.Max(0.1, sw.Elapsed.TotalSeconds);
                                double speedMb = (written / 1048576.0) / sec;
                                string detail = string.Format(
                                    "{0:0.0} MB / {1:0.0} MB  ·  {2:0.0} MB/s",
                                    written / 1048576.0,
                                    total / 1048576.0,
                                    speedMb);
                                Report(onProgress, 1, pct, "Unpacking included ROM...", detail, false);
                            }
                        });
                        if (extracted)
                        {
                            return true;
                        }
                    }

                    // Only when no embedded ROM is present, accept an already-unpacked mvsc2.bin
                    if (File.Exists(unpackedBin) && new FileInfo(unpackedBin).Length > 0)
                    {
                        return true;
                    }

                    if (noLaunch || promptRomOnUi == null)
                    {
                        if (noLaunch)
                        {
                            try { Console.Error.WriteLine("No mvsc2.zip ROM found and /nolaunch prevented interactive selection."); } catch { }
                        }
                        return false;
                    }

                    Report(onProgress, 1, 45, "Select your mvsc2.zip ROM file...", "Waiting for file selection", false);
                    sourceZip = promptRomOnUi();
                    if (string.IsNullOrWhiteSpace(sourceZip))
                    {
                        throw new InvalidOperationException(
                            "No ROM file was selected. Place your MAME arcade ROM (mvsc2.zip) in " + romDir + " and try again.");
                    }
                }
            }

            cancelToken.ThrowIfCancellationRequested();
            ValidateRomZip(sourceZip);

            string fullSrc = Path.GetFullPath(sourceZip);
            string fullDst = Path.GetFullPath(destZip);
            if (!fullSrc.Equals(fullDst, StringComparison.OrdinalIgnoreCase))
            {
                Report(onProgress, 1, 56, "Copying arcade ROM (mvsc2.zip)...", fullSrc, false);
                File.Copy(fullSrc, fullDst, true);
            }

            return true;
        }

        internal static string EnsureSetupExeTarget()
        {
            string canonicalExe = Path.Combine(SetupDir, SetupExeName);
            try
            {
                Directory.CreateDirectory(SetupDir);
                string currentExe = Application.ExecutablePath;
                if (!File.Exists(canonicalExe) && !string.IsNullOrEmpty(currentExe) && File.Exists(currentExe))
                {
                    File.Copy(currentExe, canonicalExe, false);
                }
            }
            catch
            {
            }

            if (File.Exists(canonicalExe))
            {
                return canonicalExe;
            }
            return Application.ExecutablePath;
        }

        internal static bool HasEmbeddedRom()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedRomResourceName))
                {
                    return s != null && s.Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static bool ExtractEmbeddedRom(string destPath)
        {
            return ExtractEmbeddedRom(destPath, CancellationToken.None, null);
        }

        internal static bool ExtractEmbeddedRom(string destPath, CancellationToken cancelToken, Action<long, long> onProgress)
        {
            using (Stream resourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedRomResourceName))
            {
                if (resourceStream == null || resourceStream.Length <= 0)
                {
                    return false;
                }

                string dir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = Path.Combine(
                    string.IsNullOrEmpty(dir) ? "." : dir,
                    ".mvsc2.extract.zip");
                long totalBytes = resourceStream.Length;
                long writtenBytes = 0;

                try
                {
                    byte[] buffer = new byte[1024 * 1024];
                    using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, buffer.Length))
                    {
                        int read;
                        while ((read = resourceStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            cancelToken.ThrowIfCancellationRequested();
                            fs.Write(buffer, 0, read);
                            writtenBytes += read;
                            if (onProgress != null)
                            {
                                onProgress(writtenBytes, totalBytes);
                            }
                        }
                    }

                    cancelToken.ThrowIfCancellationRequested();
                    ValidateRomZip(tempPath);

                    if (File.Exists(destPath))
                    {
                        File.Delete(destPath);
                    }
                    File.Move(tempPath, destPath);
                    return true;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static string FindRomAutomatically()
        {
            var candidates = new List<string>();

            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            if (!string.IsNullOrEmpty(exeDir))
            {
                candidates.Add(Path.Combine(exeDir, "mvsc2.zip"));
            }

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(desktop))
            {
                candidates.Add(Path.Combine(desktop, "mvsc2.zip"));
            }

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                candidates.Add(Path.Combine(userProfile, @"Downloads\mvsc2.zip"));
            }

            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(documents))
            {
                candidates.Add(Path.Combine(documents, "mvsc2.zip"));
            }

            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!drive.IsReady) continue;
                        if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) continue;

                        string rootRoms = Path.Combine(drive.RootDirectory.FullName, "roms");
                        candidates.Add(Path.Combine(rootRoms, "mvsc2.zip"));
                        candidates.Add(Path.Combine(rootRoms, @"mvsc2\mvsc2.zip"));
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            foreach (string path in candidates)
            {
                try
                {
                    if (File.Exists(path) && IsValidZipFile(path))
                    {
                        return path;
                    }
                }
                catch
                {
                }
            }

            return null;
        }

        internal static bool IsValidZipFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return false;
            }

            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(path))
                {
                    int count = archive.Entries.Count;
                    return count >= 0;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static void ValidateRomZip(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The selected ROM file does not exist: " + path, path);
            }

            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The selected file must be a .zip archive (mvsc2.zip): " + path);
            }

            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(path))
                {
                    int count = archive.Entries.Count;
                    if (count < 0)
                    {
                        throw new InvalidDataException("Invalid ZIP archive.");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "The selected file is not a valid ZIP archive: " + path + " (" + ex.Message + ")",
                    ex);
            }
        }

        private static void CopyDirectoryMerge(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);

            foreach (string filePath in Directory.GetFiles(sourceDir))
            {
                string fileName = Path.GetFileName(filePath);
                string destPath = Path.Combine(targetDir, fileName);
                // Preserve an existing mvc2.cfg if present; overwrite binaries/docs so the build is complete
                if (fileName.Equals("mvc2.cfg", StringComparison.OrdinalIgnoreCase) && File.Exists(destPath))
                {
                    continue;
                }
                File.Copy(filePath, destPath, true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string dirName = Path.GetFileName(subDir);
                CopyDirectoryMerge(subDir, Path.Combine(targetDir, dirName));
            }
        }

        internal static void UpdateConfig(string cfgPath, KeyValuePair<string, string>[] desiredSettings)
        {
            var desiredMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var desiredOrder = new List<string>();
            foreach (var kv in desiredSettings)
            {
                if (!desiredMap.ContainsKey(kv.Key))
                {
                    desiredOrder.Add(kv.Key);
                }
                desiredMap[kv.Key] = kv.Value;
            }

            List<string> lines = new List<string>();
            string newline = "\r\n";

            if (File.Exists(cfgPath))
            {
                string raw = File.ReadAllText(cfgPath, Encoding.UTF8);
                if (!raw.Contains("\r\n") && raw.Contains("\n"))
                {
                    newline = "\n";
                }

                string normalized = raw.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] split = normalized.Split('\n');
                int count = split.Length;
                if (count > 0 && split[count - 1].Length == 0)
                {
                    count--;
                }
                for (int i = 0; i < count; i++)
                {
                    lines.Add(split[i]);
                }
            }

            var activeKeyRegex = new Regex(@"^\s*([A-Za-z0-9_]+)\s*=", RegexOptions.Compiled);
            var seenDesiredKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var outputLines = new List<string>(lines.Count + desiredOrder.Count);

            foreach (string line in lines)
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("#") || trimmed.Length == 0)
                {
                    outputLines.Add(line);
                    continue;
                }

                Match m = activeKeyRegex.Match(line);
                if (m.Success)
                {
                    string key = m.Groups[1].Value;
                    string targetValue;
                    if (desiredMap.TryGetValue(key, out targetValue))
                    {
                        if (!seenDesiredKeys.Contains(key))
                        {
                            seenDesiredKeys.Add(key);
                            outputLines.Add(key + " = " + targetValue);
                        }
                        continue;
                    }
                }

                outputLines.Add(line);
            }

            foreach (string key in desiredOrder)
            {
                if (!seenDesiredKeys.Contains(key))
                {
                    outputLines.Add(key + " = " + desiredMap[key]);
                }
            }

            string finalContent = string.Join(newline, outputLines.ToArray()) + newline;
            File.WriteAllText(cfgPath, finalContent, new UTF8Encoding(false));
        }

        internal static void CreateDesktopShortcut(
            string targetExe,
            string arguments,
            string workingDir,
            string shortcutFileName,
            string iconLocation,
            string description)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktop, shortcutFileName);

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("Windows Script Host (WScript.Shell) is unavailable to create the Desktop shortcut.");
            }

            object shell = null;
            object shortcut = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments ?? string.Empty });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { string.IsNullOrEmpty(iconLocation) ? (targetExe + ",0") : iconLocation });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description ?? string.Empty });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                {
                    Marshal.ReleaseComObject(shortcut);
                }
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.ReleaseComObject(shell);
                }
            }
        }

        internal static string GetLauncherIniWritePath()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                if (!string.IsNullOrEmpty(exeDir) && Directory.Exists(exeDir))
                {
                    return Path.Combine(exeDir, LauncherIniName);
                }
            }
            catch
            {
            }
            return Path.Combine(SetupDir, LauncherIniName);
        }

        internal static string GetLauncherIniReadPath()
        {
            string besideExe = GetLauncherIniWritePath();
            if (File.Exists(besideExe))
            {
                return besideExe;
            }
            string canonical = Path.Combine(SetupDir, LauncherIniName);
            if (File.Exists(canonical))
            {
                return canonical;
            }
            return besideExe;
        }

        internal static string ReadInputMode()
        {
            try
            {
                string iniPath = GetLauncherIniReadPath();
                if (!File.Exists(iniPath))
                {
                    return InputModeSdl3;
                }

                string[] lines = File.ReadAllLines(iniPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (key.Equals("input_mode", StringComparison.OrdinalIgnoreCase))
                    {
                        if (val.Equals(InputModeXInput, StringComparison.OrdinalIgnoreCase))
                        {
                            return InputModeXInput;
                        }
                        return InputModeSdl3;
                    }
                }
            }
            catch
            {
            }
            return InputModeSdl3;
        }

        internal static void WriteInputMode(string mode)
        {
            string normalized = string.Equals(mode, InputModeXInput, StringComparison.OrdinalIgnoreCase)
                ? InputModeXInput
                : InputModeSdl3;
            string iniPath = GetLauncherIniWritePath();
            string dir = Path.GetDirectoryName(iniPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            List<string> lines = new List<string>();
            bool replaced = false;
            if (File.Exists(iniPath))
            {
                string[] existing = File.ReadAllLines(iniPath, Encoding.UTF8);
                for (int i = 0; i < existing.Length; i++)
                {
                    string raw = existing[i];
                    string trimmed = raw.Trim();
                    int eq = trimmed.IndexOf('=');
                    if (eq > 0 && !trimmed.StartsWith("#") && !trimmed.StartsWith(";"))
                    {
                        string key = trimmed.Substring(0, eq).Trim();
                        if (key.Equals("input_mode", StringComparison.OrdinalIgnoreCase))
                        {
                            if (!replaced)
                            {
                                lines.Add("input_mode = " + normalized);
                                replaced = true;
                            }
                            continue;
                        }
                    }
                    lines.Add(raw);
                }
            }

            if (!replaced)
            {
                lines.Add("input_mode = " + normalized);
            }

            File.WriteAllText(iniPath, string.Join("\r\n", lines.ToArray()) + "\r\n", new UTF8Encoding(false));
        }

        internal static Dictionary<string, string> GetControllerEnvOverrides(string inputMode)
        {
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.Equals(inputMode, InputModeXInput, StringComparison.OrdinalIgnoreCase))
            {
                env["SDL_JOYSTICK_HIDAPI"] = "0";
                env["SDL_JOYSTICK_RAWINPUT"] = "0";
            }
            else
            {
                env["SDL_JOYSTICK_HIDAPI"] = "1";
            }
            return env;
        }

        internal static void PrintControllerEnvironment()
        {
            string iniPath = GetLauncherIniReadPath();
            string mode = ReadInputMode();
            Dictionary<string, string> env = GetControllerEnvOverrides(mode);
            Console.WriteLine("ini_path=" + iniPath);
            Console.WriteLine("ini_exists=" + (File.Exists(iniPath) ? "true" : "false"));
            Console.WriteLine("input_mode=" + mode);
            foreach (KeyValuePair<string, string> kv in env)
            {
                Console.WriteLine(kv.Key + "=" + kv.Value);
            }
        }

        internal static void LaunchGame(string exePath, string workingDir, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = workingDir,
                UseShellExecute = false
            };
            if (!string.IsNullOrEmpty(arguments))
            {
                psi.Arguments = arguments;
            }

            string inputMode = ReadInputMode();
            Dictionary<string, string> overrides = GetControllerEnvOverrides(inputMode);
            foreach (KeyValuePair<string, string> kv in overrides)
            {
                psi.EnvironmentVariables[kv.Key] = kv.Value;
            }

            Process.Start(psi);
        }
    }

    internal sealed class MainForm : Form
    {
        private const int BaseWidth = 1040;
        private const int BaseHeight = 720;

        private enum BannerKind
        {
            None,
            Error,
            Success,
            Info
        }

        private readonly Program.CliOptions _options;
        private readonly Program.LaunchPlan _pendingCliPlan;
        private readonly float _dpiScale;
        private readonly float _fontScale;
        private readonly List<Font> _ownedFonts = new List<Font>();

        // Shared header + inline banner
        private Panel _headerPanel;
        private StatusBadge _statusBadge;
        private RoundButton _repairButton;

        private PanelCard _bannerCard;
        private Label _bannerText;
        private RoundButton _bannerDismissBtn;
        private BannerKind _bannerKind = BannerKind.None;

        // Content container + pages
        private Panel _contentHost;
        private Panel _homePage;
        private Panel _homeInstalledView;
        private Panel _homeNotInstalledView;
        private Panel _installPage;

        // Home (installed) controls
        private RoundedTextInput _joinInput;
        private Label _joinHintLabel;
        private RoundButton _playSingleButton;
        private SegmentedToggle _inputModeToggle;
        private Label _inputModeDescLabel;
        private bool _suppressInputToggleWrite;

        // Install page controls
        private Label _installStepHeading;
        private Label _installDetailLabel;
        private Label _installPercentLabel;
        private GoldProgressBar _installProgressBar;
        private RoundButton _installCancelButton;
        private Label[] _stepIcons;
        private Label[] _stepTexts;

        // Runtime install state
        private CancellationTokenSource _installCts;
        private bool _isInstalling;
        private bool _isPreviewInstall;
        private bool _initialActionStarted;
        private string _lastAutoClipboard;

        public int ExitCode { get; private set; }

        public MainForm(Program.CliOptions options, Program.LaunchPlan pendingCliPlan)
        {
            _options = options ?? new Program.CliOptions();
            _pendingCliPlan = pendingCliPlan;
            ExitCode = 0;

            float rawDpiScale = DetectDpiScale();
            Rectangle workArea = Screen.FromPoint(Cursor.Position).WorkingArea;
            float maxScaleW = (workArea.Width - 40f) / BaseWidth;
            float maxScaleH = (workArea.Height - 70f) / BaseHeight;
            float fittedScale = Math.Min(rawDpiScale, Math.Min(maxScaleW, maxScaleH));
            _dpiScale = Math.Max(0.8f, fittedScale);
            _fontScale = _dpiScale / rawDpiScale;

            Text = "Marvel vs. Capcom 2";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.TextPrimary;
            ClientSize = new Size(S(BaseWidth), S(BaseHeight));
            Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            TryApplyAppIcon();
            BuildHeader();
            BuildBanner();
            BuildContentPages();
            LayoutMainRegions();
            RefreshHomeState();
        }

        private float DetectDpiScale()
        {
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    if (g.DpiX > 0f)
                    {
                        return g.DpiX / 96.0f;
                    }
                }
            }
            catch
            {
            }
            return 1.0f;
        }

        private int S(int logicalPx)
        {
            return (int)Math.Round(logicalPx * _dpiScale);
        }

        private Font MakeFont(string family, float pt, FontStyle style)
        {
            Font f = new Font(family, Math.Max(6.5f, pt * _fontScale), style, GraphicsUnit.Point);
            _ownedFonts.Add(f);
            return f;
        }

        private void TryApplyAppIcon()
        {
            try
            {
                string mvc2Exe = Path.Combine(Program.InstallDir, "mvc2.exe");
                if (File.Exists(mvc2Exe))
                {
                    Icon extracted = Icon.ExtractAssociatedIcon(mvc2Exe);
                    if (extracted != null)
                    {
                        Icon = extracted;
                    }
                }
            }
            catch
            {
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Program.TryEnableDarkTitleBar(Handle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_installCts != null)
                {
                    try { _installCts.Cancel(); } catch { }
                    _installCts.Dispose();
                    _installCts = null;
                }
                for (int i = 0; i < _ownedFonts.Count; i++)
                {
                    try { _ownedFonts[i].Dispose(); } catch { }
                }
                _ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                int x = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
                int y = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
                Location = new Point(x, y);
            }
            catch
            {
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_initialActionStarted)
            {
                return;
            }
            _initialActionStarted = true;

            // Optional /page override for visual preview / screenshots
            if (!string.IsNullOrEmpty(_options.PageOverride))
            {
                if (_options.PageOverride.Equals("install", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInstallPreview();
                    return;
                }
                if (_options.PageOverride.Equals("home", StringComparison.OrdinalIgnoreCase))
                {
                    ShowHomePage();
                    return;
                }
            }

            bool exeExists = Program.IsGameExeInstalled();
            bool romReady = Program.IsRomPresentQuick();

            // /rom passed: run setup immediately to install specified ROM
            if (!string.IsNullOrEmpty(_options.RomPath))
            {
                StartInstallFlow(false);
                return;
            }

            // /multiplayer with missing game -> fall through to Install automatically
            if (_options.Multiplayer && !exeExists)
            {
                StartInstallFlow(false);
                return;
            }

            // Pending CLI /mode with missing game or ROM -> install first, then launch
            if (_pendingCliPlan != null && (!exeExists || !romReady))
            {
                StartInstallFlow(true);
                return;
            }

            // Partial install (exe exists, ROM missing) -> unpack ROM cleanly on Install page
            if (exeExists && !romReady && !_options.Multiplayer)
            {
                StartInstallFlow(false);
                return;
            }

            // Already installed: go straight to Home (and quietly ensure cfg + shortcuts if normal launch)
            if (exeExists && romReady)
            {
                if (!_options.Multiplayer)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            Program.UpdateConfig(Path.Combine(Program.InstallDir, "mvc2.cfg"), Program.ConfigSettings);
                            Program.EnsureDesktopShortcuts();
                        }
                        catch
                        {
                        }
                    });
                }
                ShowHomePage();
                TryAutoFillClipboard(true);
                return;
            }

            // Fresh PC (not installed): show Home in Not Installed state with big gold Install button
            ShowHomePage();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (!_isInstalling && _homePage != null && _homePage.Visible && _homeInstalledView != null && _homeInstalledView.Visible)
            {
                TryAutoFillClipboard(false);
            }
        }

        private void BuildHeader()
        {
            _headerPanel = new Panel();
            _headerPanel.BackColor = Theme.HeaderBg;
            _headerPanel.Bounds = new Rectangle(0, 0, ClientSize.Width, S(90));
            _headerPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Left gold accent bar beside title
                RectangleF bar = new RectangleF(S(32), S(21), S(5), S(48));
                using (GraphicsPath barPath = GfxUtil.CreateRoundedRect(bar, S(3)))
                using (var goldBrush = new SolidBrush(Theme.Gold))
                {
                    g.FillPath(goldBrush, barPath);
                }
                // Subtle bottom divider
                using (var divPen = new Pen(Theme.BorderSubtle, 1f))
                {
                    g.DrawLine(divPen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
                }
            };

            var titleLabel = new Label();
            titleLabel.Text = "MARVEL VS. CAPCOM 2";
            titleLabel.Font = MakeFont("Segoe UI", 20f, FontStyle.Bold);
            titleLabel.ForeColor = Theme.TextPrimary;
            titleLabel.BackColor = Theme.HeaderBg;
            titleLabel.AutoSize = false;
            titleLabel.Bounds = new Rectangle(S(48), S(16), S(560), S(38));

            var subLabel = new Label();
            subLabel.UseMnemonic = false;
            subLabel.Text = "Arcade Native Port  ·  Rollback Netplay & Local Play";
            subLabel.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
            subLabel.ForeColor = Theme.TextMuted;
            subLabel.BackColor = Theme.HeaderBg;
            subLabel.AutoSize = false;
            subLabel.Bounds = new Rectangle(S(50), S(54), S(560), S(22));

            _repairButton = new RoundButton();
            _repairButton.Text = "Install / Repair";
            _repairButton.IsPrimary = false;
            _repairButton.CornerRadius = S(8);
            _repairButton.Font = MakeFont("Segoe UI", 9.0f, FontStyle.Bold);
            _repairButton.Bounds = new Rectangle(ClientSize.Width - S(32) - S(128), S(27), S(128), S(36));
            _repairButton.Click += delegate
            {
                ClearBanner();
                StartInstallFlow(false);
            };

            _statusBadge = new StatusBadge(_dpiScale);
            _statusBadge.Font = MakeFont("Segoe UI", 9.0f, FontStyle.Bold);
            _statusBadge.Bounds = new Rectangle(_repairButton.Left - S(12) - S(156), S(29), S(156), S(32));

            _headerPanel.Controls.Add(titleLabel);
            _headerPanel.Controls.Add(subLabel);
            _headerPanel.Controls.Add(_statusBadge);
            _headerPanel.Controls.Add(_repairButton);
            Controls.Add(_headerPanel);
        }

        private void BuildBanner()
        {
            _bannerCard = new PanelCard();
            _bannerCard.CornerRadius = S(10);
            _bannerCard.BorderWidth = 1.2f;
            _bannerCard.Visible = false;

            _bannerText = new Label();
            _bannerText.UseMnemonic = false;
            _bannerText.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
            _bannerText.AutoSize = false;
            _bannerText.TextAlign = ContentAlignment.MiddleLeft;
            _bannerText.AutoEllipsis = true;

            _bannerDismissBtn = new RoundButton();
            _bannerDismissBtn.Text = "×";
            _bannerDismissBtn.IsPrimary = false;
            _bannerDismissBtn.UseCustomColors = true;
            _bannerDismissBtn.CornerRadius = S(6);
            _bannerDismissBtn.Font = MakeFont("Segoe UI", 11f, FontStyle.Bold);
            _bannerDismissBtn.Click += delegate
            {
                ClearBanner();
            };

            _bannerCard.Controls.Add(_bannerText);
            _bannerCard.Controls.Add(_bannerDismissBtn);
            Controls.Add(_bannerCard);
        }

        private void BuildContentPages()
        {
            _contentHost = new Panel();
            _contentHost.BackColor = Theme.Bg;
            Controls.Add(_contentHost);

            BuildHomePage();
            BuildInstallPage();

            _contentHost.Controls.Add(_homePage);
            _contentHost.Controls.Add(_installPage);
        }

        private void BuildHomePage()
        {
            _homePage = new Panel();
            _homePage.BackColor = Theme.Bg;
            _homePage.Dock = DockStyle.Fill;

            BuildHomeInstalledView();
            BuildHomeNotInstalledView();

            _homePage.Controls.Add(_homeInstalledView);
            _homePage.Controls.Add(_homeNotInstalledView);
        }

        private void BuildHomeInstalledView()
        {
            _homeInstalledView = new Panel();
            _homeInstalledView.BackColor = Theme.Bg;
            _homeInstalledView.Dock = DockStyle.Fill;

            int padX = S(32);
            int padTop = S(18);
            int gap = S(22);
            int cardH = S(472);
            int leftW = S(368);
            int rightW = ClientSize.Width - padX * 2 - gap - leftW;

            // LEFT CARD: Single player / local play
            var singleCard = new PanelCard();
            singleCard.FillColor = Theme.CardBgAlt;
            singleCard.BorderColor = Theme.Border;
            singleCard.CornerRadius = S(14);
            singleCard.Bounds = new Rectangle(padX, padTop, leftW, cardH);

            int inPad = S(26);
            int innerW = leftW - inPad * 2;

            var singleEyebrow = new Label();
            singleEyebrow.UseMnemonic = false;
            singleEyebrow.Text = "SINGLE PLAYER & LOCAL";
            singleEyebrow.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Bold);
            singleEyebrow.ForeColor = Theme.Gold;
            singleEyebrow.BackColor = Theme.CardBgAlt;
            singleEyebrow.Bounds = new Rectangle(inPad, S(26), innerW, S(20));

            var singleTitle = new Label();
            singleTitle.Text = "Play Arcade";
            singleTitle.Font = MakeFont("Segoe UI", 18.5f, FontStyle.Bold);
            singleTitle.ForeColor = Theme.TextPrimary;
            singleTitle.BackColor = Theme.CardBgAlt;
            singleTitle.Bounds = new Rectangle(inPad, S(48), innerW, S(36));

            var singleDesc = new Label();
            singleDesc.Text = "Jump right into Marvel vs. Capcom 2 on this PC — solo or with local controllers.";
            singleDesc.Font = MakeFont("Segoe UI", 9.75f, FontStyle.Regular);
            singleDesc.ForeColor = Theme.TextMuted;
            singleDesc.BackColor = Theme.CardBgAlt;
            singleDesc.Bounds = new Rectangle(inPad, S(88), innerW, S(46));

            // Compact features box
            var specsBox = new PanelCard();
            specsBox.FillColor = Theme.InsetBg;
            specsBox.BorderColor = Theme.BorderSubtle;
            specsBox.CornerRadius = S(10);
            specsBox.Bounds = new Rectangle(inPad, S(142), innerW, S(156));

            string[] bullets = new string[]
            {
                "Native Windows port (" + Program.GameVersion + ")",
                "Sharp fullscreen 4:3 GPU scaling",
                "Arcade ROM prepacked & verified",
                "Secret Factor points progression"
            };
            for (int i = 0; i < bullets.Length; i++)
            {
                int rowY = S(15) + i * S(33);
                var dot = new Label();
                dot.Text = "✓";
                dot.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Bold);
                dot.ForeColor = Theme.Gold;
                dot.BackColor = Theme.InsetBg;
                dot.Bounds = new Rectangle(S(14), rowY, S(20), S(24));

                var txt = new Label();
                txt.UseMnemonic = false;
                txt.Text = bullets[i];
                txt.Font = MakeFont("Segoe UI", 9.25f, FontStyle.Regular);
                txt.ForeColor = Theme.TextPrimary;
                txt.BackColor = Theme.InsetBg;
                txt.AutoEllipsis = true;
                txt.Bounds = new Rectangle(S(38), rowY, innerW - S(52), S(24));

                specsBox.Controls.Add(dot);
                specsBox.Controls.Add(txt);
            }

            _playSingleButton = new RoundButton();
            _playSingleButton.Text = "▶   Play";
            _playSingleButton.IsPrimary = true;
            _playSingleButton.CornerRadius = S(12);
            _playSingleButton.Font = MakeFont("Segoe UI", 13.5f, FontStyle.Bold);
            _playSingleButton.Bounds = new Rectangle(inPad, cardH - S(112), innerW, S(56));
            _playSingleButton.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Single, null));
            };

            var pathNote = new Label();
            pathNote.Text = Program.InstallDir;
            pathNote.Font = MakeFont("Segoe UI", 8.25f, FontStyle.Regular);
            pathNote.ForeColor = Theme.TextDim;
            pathNote.BackColor = Theme.CardBgAlt;
            pathNote.TextAlign = ContentAlignment.MiddleCenter;
            pathNote.AutoEllipsis = true;
            pathNote.Bounds = new Rectangle(inPad, cardH - S(42), innerW, S(22));

            singleCard.Controls.Add(singleEyebrow);
            singleCard.Controls.Add(singleTitle);
            singleCard.Controls.Add(singleDesc);
            singleCard.Controls.Add(specsBox);
            singleCard.Controls.Add(_playSingleButton);
            singleCard.Controls.Add(pathNote);

            // RIGHT CARD: Play with a friend
            var friendCard = new PanelCard();
            friendCard.FillColor = Theme.CardBg;
            friendCard.BorderColor = Theme.Border;
            friendCard.CornerRadius = S(14);
            friendCard.Bounds = new Rectangle(padX + leftW + gap, padTop, rightW, cardH);

            int fPad = S(26);
            int fInnerW = rightW - fPad * 2;

            var friendEyebrow = new Label();
            friendEyebrow.Text = "MULTIPLAYER  ·  ROLLBACK NETPLAY";
            friendEyebrow.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Bold);
            friendEyebrow.ForeColor = Theme.Gold;
            friendEyebrow.BackColor = Theme.CardBg;
            friendEyebrow.Bounds = new Rectangle(fPad, S(24), fInnerW, S(20));

            var friendTitle = new Label();
            friendTitle.Text = "Play with a friend";
            friendTitle.Font = MakeFont("Segoe UI", 16.5f, FontStyle.Bold);
            friendTitle.ForeColor = Theme.TextPrimary;
            friendTitle.BackColor = Theme.CardBg;
            friendTitle.Bounds = new Rectangle(fPad, S(46), fInnerW, S(34));

            // Section 1: Inline Join with a code
            var joinPanel = new PanelCard();
            joinPanel.FillColor = Theme.InsetBg;
            joinPanel.BorderColor = Theme.BorderSubtle;
            joinPanel.CornerRadius = S(10);
            joinPanel.Bounds = new Rectangle(fPad, S(86), fInnerW, S(96));

            int jpPad = S(16);
            int jpW = fInnerW - jpPad * 2;

            var joinLabel = new Label();
            joinLabel.Text = "Join with a code";
            joinLabel.Font = MakeFont("Segoe UI", 10.5f, FontStyle.Bold);
            joinLabel.ForeColor = Theme.TextPrimary;
            joinLabel.BackColor = Theme.InsetBg;
            joinLabel.Bounds = new Rectangle(jpPad, S(12), S(160), S(22));

            _joinHintLabel = new Label();
            _joinHintLabel.Text = "Code, IP:PORT, or mvc2://join/...";
            _joinHintLabel.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            _joinHintLabel.ForeColor = Theme.TextDim;
            _joinHintLabel.BackColor = Theme.InsetBg;
            _joinHintLabel.TextAlign = ContentAlignment.MiddleRight;
            _joinHintLabel.AutoEllipsis = true;
            _joinHintLabel.Bounds = new Rectangle(jpPad + S(164), S(13), jpW - S(164), S(20));

            int btnJoinW = S(86);
            int btnPasteW = S(70);
            int rowGap = S(8);
            int inputW = jpW - btnJoinW - btnPasteW - rowGap * 2;
            int rowYJoin = S(40);
            int rowHJoin = S(40);

            _joinInput = new RoundedTextInput(
                _dpiScale,
                MakeFont("Consolas", 11.0f, FontStyle.Regular),
                MakeFont("Segoe UI", 9.25f, FontStyle.Regular));
            _joinInput.PlaceholderText = "600010-302N4H-MASW94 or 192.168.1.10:7000";
            _joinInput.Bounds = new Rectangle(jpPad, rowYJoin, inputW, rowHJoin);
            _joinInput.EnterPressed += delegate
            {
                OnJoinCodeClicked();
            };

            var pasteBtn = new RoundButton();
            pasteBtn.Text = "Paste";
            pasteBtn.IsPrimary = false;
            pasteBtn.CornerRadius = S(9);
            pasteBtn.Font = MakeFont("Segoe UI", 9.0f, FontStyle.Bold);
            pasteBtn.Bounds = new Rectangle(_joinInput.Right + rowGap, rowYJoin, btnPasteW, rowHJoin);
            pasteBtn.Click += delegate
            {
                OnPasteClicked();
            };

            var joinBtn = new RoundButton();
            joinBtn.Text = "Join";
            joinBtn.IsPrimary = true;
            joinBtn.CornerRadius = S(9);
            joinBtn.Font = MakeFont("Segoe UI", 10.0f, FontStyle.Bold);
            joinBtn.Bounds = new Rectangle(pasteBtn.Right + rowGap, rowYJoin, btnJoinW, rowHJoin);
            joinBtn.Click += delegate
            {
                OnJoinCodeClicked();
            };

            joinPanel.Controls.Add(joinLabel);
            joinPanel.Controls.Add(_joinHintLabel);
            joinPanel.Controls.Add(_joinInput);
            joinPanel.Controls.Add(pasteBtn);
            joinPanel.Controls.Add(joinBtn);

            // Section 2: Action tiles (Host, LAN, Online Lobby)
            int tileY = joinPanel.Bottom + S(12);
            int tileGap = S(10);
            int tileH = S(78);

            Font tileTitleFont = MakeFont("Segoe UI", 10.75f, FontStyle.Bold);
            Font tileSubFont = MakeFont("Segoe UI", 8.75f, FontStyle.Regular);

            var hostTile = new ActionTileButton(_dpiScale);
            hostTile.TitleText = "Host a game (online / LAN)";
            hostTile.SubtitleText = "Starts a session (--host 7000). Your game code appears on screen — Ctrl+C copies it.";
            hostTile.TitleFont = tileTitleFont;
            hostTile.SubtitleFont = tileSubFont;
            hostTile.AccessibleName = hostTile.TitleText;
            hostTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            hostTile.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Host, null));
            };
            tileY += tileH + tileGap;

            var lanTile = new ActionTileButton(_dpiScale);
            lanTile.TitleText = "Join on this network (LAN)";
            lanTile.SubtitleText = "Auto-join a friend hosting on the same Wi-Fi or home network (--join lan).";
            lanTile.TitleFont = tileTitleFont;
            lanTile.SubtitleFont = tileSubFont;
            lanTile.AccessibleName = lanTile.TitleText;
            lanTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            lanTile.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Lan, null));
            };
            tileY += tileH + tileGap;

            var lobbyTile = new ActionTileButton(_dpiScale);
            lobbyTile.TitleText = "Online lobby (everyone)";
            lobbyTile.SubtitleText = "In game press F1 then Tab -> NETPLAY -> Play online (first time: sign in by QR / web address).";
            lobbyTile.TitleFont = tileTitleFont;
            lobbyTile.SubtitleFont = tileSubFont;
            lobbyTile.AccessibleName = lobbyTile.TitleText;
            lobbyTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            lobbyTile.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Lobby, null));
            };

            friendCard.Controls.Add(friendEyebrow);
            friendCard.Controls.Add(friendTitle);
            friendCard.Controls.Add(joinPanel);
            friendCard.Controls.Add(hostTile);
            friendCard.Controls.Add(lanTile);
            friendCard.Controls.Add(lobbyTile);

            // BOTTOM SETTINGS BAR: Controller input backend toggle (SDL3 vs XInput)
            int barTop = padTop + cardH + S(14);
            int barH = S(64);
            int barW = ClientSize.Width - padX * 2;

            var settingsBar = new PanelCard();
            settingsBar.FillColor = Theme.CardBgAlt;
            settingsBar.BorderColor = Theme.Border;
            settingsBar.CornerRadius = S(12);
            settingsBar.Bounds = new Rectangle(padX, barTop, barW, barH);

            int toggleW = S(336);
            int toggleH = S(38);
            int toggleX = barW - S(20) - toggleW;
            int toggleY = (barH - toggleH) / 2;

            var inputTitle = new Label();
            inputTitle.Text = "Controller input";
            inputTitle.Font = MakeFont("Segoe UI", 10.25f, FontStyle.Bold);
            inputTitle.ForeColor = Theme.TextPrimary;
            inputTitle.BackColor = Theme.CardBgAlt;
            inputTitle.Bounds = new Rectangle(S(22), S(11), toggleX - S(36), S(22));

            _inputModeDescLabel = new Label();
            _inputModeDescLabel.UseMnemonic = false;
            _inputModeDescLabel.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Regular);
            _inputModeDescLabel.ForeColor = Theme.TextMuted;
            _inputModeDescLabel.BackColor = Theme.CardBgAlt;
            _inputModeDescLabel.AutoEllipsis = true;
            _inputModeDescLabel.Bounds = new Rectangle(S(22), S(34), toggleX - S(36), S(20));

            _inputModeToggle = new SegmentedToggle(_dpiScale, "SDL3  (All pads)", "XInput  (Xbox)");
            _inputModeToggle.Font = MakeFont("Segoe UI", 9.0f, FontStyle.Bold);
            _inputModeToggle.Bounds = new Rectangle(toggleX, toggleY, toggleW, toggleH);
            _inputModeToggle.SelectedIndexChanged += delegate
            {
                OnInputModeToggleChanged();
            };

            SyncInputModeControlFromDisk();

            settingsBar.Controls.Add(inputTitle);
            settingsBar.Controls.Add(_inputModeDescLabel);
            settingsBar.Controls.Add(_inputModeToggle);

            _homeInstalledView.Controls.Add(singleCard);
            _homeInstalledView.Controls.Add(friendCard);
            _homeInstalledView.Controls.Add(settingsBar);
        }

        private void SyncInputModeControlFromDisk()
        {
            if (_inputModeToggle == null)
            {
                return;
            }
            string mode = Program.ReadInputMode();
            bool isXInput = string.Equals(mode, Program.InputModeXInput, StringComparison.OrdinalIgnoreCase);
            _suppressInputToggleWrite = true;
            try
            {
                _inputModeToggle.SelectedIndex = isXInput ? 1 : 0;
                UpdateInputModeDescription(isXInput);
            }
            finally
            {
                _suppressInputToggleWrite = false;
            }
        }

        private void UpdateInputModeDescription(bool isXInput)
        {
            if (_inputModeDescLabel == null)
            {
                return;
            }
            _inputModeDescLabel.Text = isXInput
                ? "XInput only — Xbox pads & DS4Windows / ViGEm virtual controllers"
                : "SDL3 — all controllers (DualSense, DS4, Switch, Xbox) [default]";
        }

        private void OnInputModeToggleChanged()
        {
            bool isXInput = _inputModeToggle.SelectedIndex == 1;
            UpdateInputModeDescription(isXInput);
            if (_suppressInputToggleWrite)
            {
                return;
            }

            string targetMode = isXInput ? Program.InputModeXInput : Program.InputModeSdl3;
            try
            {
                Program.WriteInputMode(targetMode);
            }
            catch (Exception ex)
            {
                ShowBanner(BannerKind.Error, "Could not save controller input setting: " + ex.Message);
            }
        }

        private void BuildHomeNotInstalledView()
        {
            _homeNotInstalledView = new Panel();
            _homeNotInstalledView.BackColor = Theme.Bg;
            _homeNotInstalledView.Dock = DockStyle.Fill;
            _homeNotInstalledView.Visible = false;

            int cardW = S(680);
            int cardH = S(420);
            int cardX = (ClientSize.Width - cardW) / 2;
            int cardY = S(52);

            var card = new PanelCard();
            card.FillColor = Theme.CardBg;
            card.BorderColor = Theme.Border;
            card.CornerRadius = S(14);
            card.Bounds = new Rectangle(cardX, cardY, cardW, cardH);

            int pad = S(34);
            int innerW = cardW - pad * 2;

            var eyebrow = new Label();
            eyebrow.Text = "ONE-CLICK SETUP";
            eyebrow.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Bold);
            eyebrow.ForeColor = Theme.Gold;
            eyebrow.BackColor = Theme.CardBg;
            eyebrow.Bounds = new Rectangle(pad, S(30), innerW, S(20));

            var title = new Label();
            title.Text = "Install Marvel vs. Capcom 2";
            title.Font = MakeFont("Segoe UI", 20f, FontStyle.Bold);
            title.ForeColor = Theme.TextPrimary;
            title.BackColor = Theme.CardBg;
            title.Bounds = new Rectangle(pad, S(54), innerW, S(40));

            var subtitle = new Label();
            subtitle.Text = "Everything you need is set up automatically — the native Windows build, the included arcade ROM, display settings, and Desktop shortcuts.";
            subtitle.Font = MakeFont("Segoe UI", 9.75f, FontStyle.Regular);
            subtitle.ForeColor = Theme.TextMuted;
            subtitle.BackColor = Theme.CardBg;
            subtitle.Bounds = new Rectangle(pad, S(100), innerW, S(46));

            var infoBox = new PanelCard();
            infoBox.FillColor = Theme.InsetBg;
            infoBox.BorderColor = Theme.BorderSubtle;
            infoBox.CornerRadius = S(10);
            infoBox.Bounds = new Rectangle(pad, S(162), innerW, S(124));

            string[] steps = new string[]
            {
                "1.  Downloads Arcade Native " + Program.GameVersion + " (~9 MB)",
                "2.  Unpacks the included arcade ROM (mvsc2.zip)",
                "3.  Configures fullscreen sharp pixels, rollback netplay & shortcuts"
            };
            for (int i = 0; i < steps.Length; i++)
            {
                var line = new Label();
                line.UseMnemonic = false;
                line.Text = steps[i];
                line.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
                line.ForeColor = Theme.TextPrimary;
                line.BackColor = Theme.InsetBg;
                line.Bounds = new Rectangle(S(18), S(16) + i * S(32), innerW - S(36), S(26));
                infoBox.Controls.Add(line);
            }

            var installBtn = new RoundButton();
            installBtn.Text = "Install Marvel vs. Capcom 2";
            installBtn.IsPrimary = true;
            installBtn.CornerRadius = S(12);
            installBtn.Font = MakeFont("Segoe UI", 13.0f, FontStyle.Bold);
            installBtn.Bounds = new Rectangle(pad, S(308), innerW, S(56));
            installBtn.Click += delegate
            {
                ClearBanner();
                StartInstallFlow(false);
            };

            var destNote = new Label();
            destNote.Text = "Installs to " + Program.InstallDir;
            destNote.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            destNote.ForeColor = Theme.TextDim;
            destNote.BackColor = Theme.CardBg;
            destNote.TextAlign = ContentAlignment.MiddleCenter;
            destNote.Bounds = new Rectangle(pad, S(376), innerW, S(22));

            card.Controls.Add(eyebrow);
            card.Controls.Add(title);
            card.Controls.Add(subtitle);
            card.Controls.Add(infoBox);
            card.Controls.Add(installBtn);
            card.Controls.Add(destNote);

            _homeNotInstalledView.Controls.Add(card);
        }

        private void BuildInstallPage()
        {
            _installPage = new Panel();
            _installPage.BackColor = Theme.Bg;
            _installPage.Dock = DockStyle.Fill;
            _installPage.Visible = false;

            int cardW = S(720);
            int cardH = S(432);
            int cardX = (ClientSize.Width - cardW) / 2;
            int cardY = S(46);

            var card = new PanelCard();
            card.FillColor = Theme.CardBg;
            card.BorderColor = Theme.Border;
            card.CornerRadius = S(14);
            card.Bounds = new Rectangle(cardX, cardY, cardW, cardH);

            int pad = S(34);
            int innerW = cardW - pad * 2;

            var eyebrow = new Label();
            eyebrow.Text = "INSTALLING  ·  ARCADE NATIVE " + Program.GameVersion.ToUpperInvariant();
            eyebrow.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Bold);
            eyebrow.ForeColor = Theme.Gold;
            eyebrow.BackColor = Theme.CardBg;
            eyebrow.Bounds = new Rectangle(pad, S(28), innerW, S(20));

            _installStepHeading = new Label();
            _installStepHeading.UseMnemonic = false;
            _installStepHeading.Text = "Preparing installation...";
            _installStepHeading.Font = MakeFont("Segoe UI", 16.5f, FontStyle.Bold);
            _installStepHeading.ForeColor = Theme.TextPrimary;
            _installStepHeading.BackColor = Theme.CardBg;
            _installStepHeading.AutoEllipsis = true;
            _installStepHeading.Bounds = new Rectangle(pad, S(54), innerW, S(34));

            _installDetailLabel = new Label();
            _installDetailLabel.UseMnemonic = false;
            _installDetailLabel.Text = Program.InstallDir;
            _installDetailLabel.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
            _installDetailLabel.ForeColor = Theme.TextMuted;
            _installDetailLabel.BackColor = Theme.CardBg;
            _installDetailLabel.AutoEllipsis = true;
            _installDetailLabel.Bounds = new Rectangle(pad, S(96), innerW - S(90), S(24));

            _installPercentLabel = new Label();
            _installPercentLabel.Text = "0%";
            _installPercentLabel.Font = MakeFont("Segoe UI", 11.5f, FontStyle.Bold);
            _installPercentLabel.ForeColor = Theme.Gold;
            _installPercentLabel.BackColor = Theme.CardBg;
            _installPercentLabel.TextAlign = ContentAlignment.MiddleRight;
            _installPercentLabel.Bounds = new Rectangle(pad + innerW - S(86), S(92), S(86), S(28));

            _installProgressBar = new GoldProgressBar();
            _installProgressBar.Bounds = new Rectangle(pad, S(128), innerW, S(18));
            _installProgressBar.Value = 0;

            var stepsPanel = new PanelCard();
            stepsPanel.FillColor = Theme.InsetBg;
            stepsPanel.BorderColor = Theme.BorderSubtle;
            stepsPanel.CornerRadius = S(10);
            stepsPanel.Bounds = new Rectangle(pad, S(168), innerW, S(170));

            string[] stepNames = new string[]
            {
                "Game build — Arcade Native " + Program.GameVersion,
                "Included arcade ROM (mvsc2.zip)",
                "Display & rollback netplay settings (mvc2.cfg)",
                "Desktop shortcuts (Play & Multiplayer)"
            };

            _stepIcons = new Label[stepNames.Length];
            _stepTexts = new Label[stepNames.Length];

            for (int i = 0; i < stepNames.Length; i++)
            {
                int rowY = S(18) + i * S(35);

                var iconLbl = new Label();
                iconLbl.Text = "○";
                iconLbl.Font = MakeFont("Segoe UI", 10.5f, FontStyle.Bold);
                iconLbl.ForeColor = Theme.TextDim;
                iconLbl.BackColor = Theme.InsetBg;
                iconLbl.TextAlign = ContentAlignment.MiddleCenter;
                iconLbl.Bounds = new Rectangle(S(14), rowY, S(24), S(26));

                var textLbl = new Label();
                textLbl.UseMnemonic = false;
                textLbl.Text = stepNames[i];
                textLbl.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
                textLbl.ForeColor = Theme.TextDim;
                textLbl.BackColor = Theme.InsetBg;
                textLbl.TextAlign = ContentAlignment.MiddleLeft;
                textLbl.Bounds = new Rectangle(S(46), rowY, innerW - S(64), S(26));

                _stepIcons[i] = iconLbl;
                _stepTexts[i] = textLbl;

                stepsPanel.Controls.Add(iconLbl);
                stepsPanel.Controls.Add(textLbl);
            }

            var footerPath = new Label();
            footerPath.Text = Program.InstallDir;
            footerPath.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            footerPath.ForeColor = Theme.TextDim;
            footerPath.BackColor = Theme.CardBg;
            footerPath.TextAlign = ContentAlignment.MiddleLeft;
            footerPath.AutoEllipsis = true;
            footerPath.Bounds = new Rectangle(pad, S(364), innerW - S(130), S(38));

            _installCancelButton = new RoundButton();
            _installCancelButton.Text = "Cancel";
            _installCancelButton.IsPrimary = false;
            _installCancelButton.CornerRadius = S(9);
            _installCancelButton.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Bold);
            _installCancelButton.Bounds = new Rectangle(pad + innerW - S(116), S(364), S(116), S(38));
            _installCancelButton.Click += delegate
            {
                OnInstallCancelClicked();
            };

            card.Controls.Add(eyebrow);
            card.Controls.Add(_installStepHeading);
            card.Controls.Add(_installDetailLabel);
            card.Controls.Add(_installPercentLabel);
            card.Controls.Add(_installProgressBar);
            card.Controls.Add(stepsPanel);
            card.Controls.Add(footerPath);
            card.Controls.Add(_installCancelButton);

            _installPage.Controls.Add(card);
        }

        private void LayoutMainRegions()
        {
            int topY = _headerPanel.Bottom;
            if (_bannerKind != BannerKind.None)
            {
                int bPadX = S(32);
                int bTop = topY + S(12);
                int bH = S(42);
                _bannerCard.Bounds = new Rectangle(bPadX, bTop, ClientSize.Width - bPadX * 2, bH);
                _bannerDismissBtn.Bounds = new Rectangle(_bannerCard.Width - S(36), S(7), S(28), S(28));
                _bannerText.Bounds = new Rectangle(S(16), 0, _bannerCard.Width - S(62), bH);
                _bannerCard.Visible = true;
                topY = _bannerCard.Bottom;
            }
            else
            {
                _bannerCard.Visible = false;
            }

            _contentHost.Bounds = new Rectangle(0, topY, ClientSize.Width, Math.Max(S(200), ClientSize.Height - topY));
        }

        private void ShowBanner(BannerKind kind, string message)
        {
            _bannerKind = kind;
            if (kind == BannerKind.None || string.IsNullOrEmpty(message))
            {
                _bannerKind = BannerKind.None;
                LayoutMainRegions();
                return;
            }

            if (kind == BannerKind.Error)
            {
                _bannerCard.FillColor = Theme.ErrorBg;
                _bannerCard.BorderColor = Theme.ErrorBorder;
                _bannerText.BackColor = Theme.ErrorBg;
                _bannerText.ForeColor = Theme.ErrorText;
                _bannerDismissBtn.CustomFill = Theme.ErrorBg;
                _bannerDismissBtn.CustomHover = Color.FromArgb(88, 34, 44);
                _bannerDismissBtn.CustomPressed = Theme.ErrorBg;
                _bannerDismissBtn.CustomBorder = Theme.ErrorBorder;
                _bannerDismissBtn.CustomForeColor = Theme.ErrorText;
            }
            else if (kind == BannerKind.Success)
            {
                _bannerCard.FillColor = Theme.SuccessBg;
                _bannerCard.BorderColor = Theme.SuccessBorder;
                _bannerText.BackColor = Theme.SuccessBg;
                _bannerText.ForeColor = Theme.SuccessText;
                _bannerDismissBtn.CustomFill = Theme.SuccessBg;
                _bannerDismissBtn.CustomHover = Color.FromArgb(28, 66, 51);
                _bannerDismissBtn.CustomPressed = Theme.SuccessBg;
                _bannerDismissBtn.CustomBorder = Theme.SuccessBorder;
                _bannerDismissBtn.CustomForeColor = Theme.SuccessText;
            }
            else
            {
                _bannerCard.FillColor = Theme.InfoBg;
                _bannerCard.BorderColor = Theme.InfoBorder;
                _bannerText.BackColor = Theme.InfoBg;
                _bannerText.ForeColor = Theme.InfoText;
                _bannerDismissBtn.CustomFill = Theme.InfoBg;
                _bannerDismissBtn.CustomHover = Color.FromArgb(62, 52, 34);
                _bannerDismissBtn.CustomPressed = Theme.InfoBg;
                _bannerDismissBtn.CustomBorder = Theme.InfoBorder;
                _bannerDismissBtn.CustomForeColor = Theme.InfoText;
            }

            _bannerText.Text = message;
            _bannerCard.Invalidate();
            LayoutMainRegions();
        }

        private void ClearBanner()
        {
            ShowBanner(BannerKind.None, null);
        }

        private void RefreshHomeState()
        {
            bool installed = Program.IsGameExeInstalled();
            if (_isInstalling || _isPreviewInstall)
            {
                _statusBadge.SetWorking("Installing...");
                _repairButton.Visible = false;
            }
            else if (installed)
            {
                _statusBadge.SetInstalled(Program.GameVersion);
                _repairButton.Visible = true;
            }
            else
            {
                _statusBadge.SetNotInstalled();
                _repairButton.Visible = false;
            }

            if (_homeInstalledView != null && _homeNotInstalledView != null)
            {
                _homeInstalledView.Visible = installed;
                _homeNotInstalledView.Visible = !installed;
                if (installed)
                {
                    SyncInputModeControlFromDisk();
                }
            }
        }

        private void ShowHomePage()
        {
            _isPreviewInstall = false;
            _installPage.Visible = false;
            _homePage.Visible = true;
            RefreshHomeState();
        }

        private void ShowInstallPage()
        {
            _homePage.Visible = false;
            _installPage.Visible = true;
            RefreshHomeState();
        }

        private void ShowInstallPreview()
        {
            _isPreviewInstall = true;
            ShowInstallPage();
            ApplyInstallProgress(new Program.SetupProgressInfo
            {
                StepIndex = 1,
                Percent = 64,
                Title = "Unpacking included ROM...",
                Detail = "56.2 MB / 87.5 MB  ·  48.0 MB/s",
                Marquee = false
            });
        }

        private void UpdateStepChecklist(int activeStep)
        {
            for (int i = 0; i < _stepIcons.Length; i++)
            {
                if (i < activeStep)
                {
                    _stepIcons[i].Text = "✓";
                    _stepIcons[i].ForeColor = Theme.SuccessText;
                    _stepTexts[i].ForeColor = Theme.TextMuted;
                }
                else if (i == activeStep)
                {
                    _stepIcons[i].Text = "●";
                    _stepIcons[i].ForeColor = Theme.Gold;
                    _stepTexts[i].ForeColor = Theme.TextPrimary;
                }
                else
                {
                    _stepIcons[i].Text = "○";
                    _stepIcons[i].ForeColor = Theme.TextDim;
                    _stepTexts[i].ForeColor = Theme.TextDim;
                }
            }
        }

        private void ApplyInstallProgress(Program.SetupProgressInfo info)
        {
            if (IsDisposed || info == null)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke((Action)delegate { ApplyInstallProgress(info); });
                }
                catch
                {
                }
                return;
            }

            if (IsDisposed)
            {
                return;
            }

            if (!string.IsNullOrEmpty(info.Title))
            {
                _installStepHeading.Text = info.Title;
            }
            if (info.Detail != null)
            {
                _installDetailLabel.Text = info.Detail;
            }

            _installProgressBar.Marquee = info.Marquee;
            _installProgressBar.Value = info.Percent;
            _installPercentLabel.Text = info.Marquee ? "..." : (info.Percent.ToString() + "%");
            UpdateStepChecklist(info.StepIndex);
        }

        private void StartInstallFlow(bool launchPendingCliOnComplete)
        {
            if (_isInstalling)
            {
                return;
            }

            _isInstalling = true;
            _isPreviewInstall = false;
            ClearBanner();
            _installCancelButton.Enabled = true;
            _installCancelButton.Text = "Cancel";
            ApplyInstallProgress(new Program.SetupProgressInfo
            {
                StepIndex = 0,
                Percent = 5,
                Title = "Starting setup...",
                Detail = Program.InstallDir,
                Marquee = false
            });
            ShowInstallPage();

            if (_installCts != null)
            {
                try { _installCts.Dispose(); } catch { }
            }
            _installCts = new CancellationTokenSource();
            CancellationToken token = _installCts.Token;

            Thread worker = new Thread((ThreadStart)delegate
            {
                string errorMessage = null;
                int rc = 0;

                try
                {
                    rc = Program.RunSetupCore(
                        _options.RomPath,
                        false,
                        token,
                        delegate(Program.SetupProgressInfo p)
                        {
                            ApplyInstallProgress(p);
                        },
                        PromptForRomOnUiThread);
                }
                catch (Exception ex)
                {
                    rc = 1;
                    errorMessage = ex.Message;
                }

                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;

                        _isInstalling = false;
                        if (rc == 0)
                        {
                            TryApplyAppIcon();
                            if (launchPendingCliOnComplete && _pendingCliPlan != null)
                            {
                                string exe = Path.Combine(Program.InstallDir, "mvc2.exe");
                                try
                                {
                                    Program.LaunchGame(exe, Program.InstallDir, _pendingCliPlan.Arguments);
                                    ExitCode = 0;
                                    Close();
                                    return;
                                }
                                catch (Exception launchEx)
                                {
                                    ShowHomePage();
                                    ShowBanner(BannerKind.Error, "Installed, but could not launch game: " + launchEx.Message);
                                    return;
                                }
                            }

                            ShowHomePage();
                            ShowBanner(BannerKind.Success, "Ready to play — Marvel vs. Capcom 2 " + Program.GameVersion + " is installed.");
                            TryAutoFillClipboard(true);
                        }
                        else if (rc == 3)
                        {
                            ShowHomePage();
                            ShowBanner(BannerKind.Info, "Installation cancelled.");
                        }
                        else
                        {
                            ShowHomePage();
                            ShowBanner(BannerKind.Error, string.IsNullOrEmpty(errorMessage)
                                ? "Setup could not finish. Check your connection or ROM file and try again."
                                : errorMessage);
                        }
                    });
                }
                catch
                {
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void OnInstallCancelClicked()
        {
            if (_isPreviewInstall)
            {
                ShowHomePage();
                return;
            }

            if (_isInstalling && _installCts != null && !_installCts.IsCancellationRequested)
            {
                _installCancelButton.Enabled = false;
                _installCancelButton.Text = "Cancelling...";
                _installDetailLabel.Text = "Stopping current step and cleaning up...";
                try { _installCts.Cancel(); } catch { }
            }
            else
            {
                ShowHomePage();
            }
        }

        private string PromptForRomOnUiThread()
        {
            string selected = null;
            if (IsDisposed || !IsHandleCreated)
            {
                return null;
            }

            Invoke((Action)delegate
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Title = "Select your Marvel vs Capcom 2 arcade ROM (mvsc2.zip)";
                    dlg.Filter = "ZIP Archive (*.zip)|*.zip|All Files (*.*)|*.*";
                    dlg.FileName = "mvsc2.zip";
                    dlg.CheckFileExists = true;
                    dlg.Multiselect = false;
                    dlg.RestoreDirectory = true;

                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        selected = dlg.FileName;
                    }
                }
            });
            return selected;
        }

        private void TryAutoFillClipboard(bool forceCheck)
        {
            if (_joinInput == null)
            {
                return;
            }

            string detected = Program.TryGetJoinTargetFromClipboard();
            if (string.IsNullOrEmpty(detected))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_joinInput.InputText) &&
                (forceCheck || !string.Equals(detected, _lastAutoClipboard, StringComparison.Ordinal)))
            {
                _lastAutoClipboard = detected;
                _joinInput.InputText = detected;
                _joinHintLabel.Text = "Filled from clipboard — ready to join";
                _joinHintLabel.ForeColor = Theme.Gold;
            }
        }

        private void OnPasteClicked()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    ShowBanner(BannerKind.Info, "Nothing found on your clipboard to paste.");
                    return;
                }

                string pasted = Program.NormalizeJoinTarget(Clipboard.GetText());
                if (string.IsNullOrEmpty(pasted))
                {
                    ShowBanner(BannerKind.Info, "Clipboard text was empty.");
                    return;
                }

                ClearBanner();
                _joinInput.InputText = pasted;
                _joinInput.FocusInput();
                _joinHintLabel.Text = "Pasted from clipboard";
                _joinHintLabel.ForeColor = Theme.Gold;
            }
            catch (Exception ex)
            {
                ShowBanner(BannerKind.Error, "Could not read clipboard: " + ex.Message);
            }
        }

        private void OnJoinCodeClicked()
        {
            try
            {
                Program.LaunchPlan plan = Program.BuildLaunchPlan(Program.PlayMode.JoinCode, _joinInput.InputText);
                TryLaunchFromUi(plan);
            }
            catch (ArgumentException ex)
            {
                ShowBanner(BannerKind.Error, ex.Message);
                _joinInput.FocusInput();
            }
        }

        private void TryLaunchFromUi(Program.LaunchPlan plan)
        {
            if (plan == null)
            {
                return;
            }

            string mvc2Exe = Path.Combine(Program.InstallDir, "mvc2.exe");
            if (!File.Exists(mvc2Exe))
            {
                RefreshHomeState();
                ShowBanner(BannerKind.Error, "mvc2.exe was not found in " + Program.InstallDir + ". Click Install to set it up.");
                return;
            }

            try
            {
                Program.LaunchGame(mvc2Exe, Program.InstallDir, plan.Arguments);
                if (!string.IsNullOrEmpty(plan.HintMessage))
                {
                    ShowBanner(BannerKind.Info, plan.HintMessage);
                }
                else
                {
                    ClearBanner();
                    ShowBanner(BannerKind.Success, "Launching Marvel vs. Capcom 2...");
                }
            }
            catch (Exception ex)
            {
                ShowBanner(BannerKind.Error, "Could not launch Marvel vs. Capcom 2: " + ex.Message);
            }
        }
    }
}
