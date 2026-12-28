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
using System.Security.Cryptography;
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
        internal const string LauncherVersion = "1.2.0";
        internal const string GameVersion = "v1.1.4";
        internal const string UpdateManifestUrl = "https://github.com/cputroll/mvc2-store/releases/latest/download/manifest.json";
        internal const int UpdateCheckTimeoutMs = 8000;
        internal const int UpdateDownloadTimeoutMs = 30000;
        internal const int ApplyUpdateTimeoutMs = 30000;
        internal const int ApplyUpdateRetryMs = 250;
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

        internal const string DefaultRoomServerUrl = "http://161.153.32.156:8090";
        internal const string DefaultNetRelay = "161.153.32.156:7100";
        internal const int RoomPollIntervalMs = 350;
        internal const int RoomPollTimeoutMs = 20000;
        internal const int RoomRefreshIntervalMs = 5 * 60 * 1000;
        internal const int RoomHttpTimeoutMs = 8000;

        internal const string HostHintMessage =
            "Hosting through the community relay — share your 3-digit room code with your friend.";
        internal const string LobbyHintMessage =
            "In game press F1 then Tab -> NETPLAY -> Play online. First time sign in by QR code or web address.";
        internal const string RoomServerUnreachableMessage =
            "Room server unreachable — try LAN or the Online lobby";
        internal const string RoomNotFoundMessage =
            "No room with that code — check the 3 digits";
        internal const string RoomShareInstruction =
            "Share this code with your friend — they join with it on their launcher's Join with a code";

        private static readonly Regex ThreeDigitPinRegex = new Regex(
            @"^\d{3}$",
            RegexOptions.Compiled);

        private static readonly Regex LogRelayCodeRegex = new Regex(
            @"this side's code\s+([0-9A-Z]{6}-[0-9A-Z]{6}-[0-9A-Z]{6})",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex JsonPinRegex = new Regex(
            @"""pin""\s*:\s*""?(\d{3})""?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex JsonCodeRegex = new Regex(
            @"""code""\s*:\s*""([^""]+)""",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
            public string ApplyUpdateTarget;
            public bool NoRestart;
            public bool CheckUpdate;
            public string OutPath;
            public string FakeVersion;
        }

        internal sealed class UpdateManifest
        {
            public string Version;
            public string ExeName;
            public string Sha256;
            public string Url;
            public string Notes;
        }

        internal sealed class UpdateCheckResult
        {
            public bool Success;
            public string CurrentVersion;
            public string LatestVersion;
            public bool UpdateAvailable;
            public UpdateManifest Manifest;
            public string ErrorMessage;
        }

        internal sealed class LaunchPlan
        {
            public PlayMode Mode;
            public string Arguments;
            public string RoomPin;
            public bool UseRelay;
            public string HintTitle;
            public string HintMessage;
        }

        internal enum RoomLookupStatus
        {
            Ok,
            NotFound,
            Unreachable
        }

        internal sealed class RoomRegisterResult
        {
            public bool Success;
            public string Pin;
            public string ErrorDetail;
        }

        internal sealed class RoomLookupResult
        {
            public RoomLookupStatus Status;
            public string Code;
            public string ErrorDetail;
        }

        internal sealed class LogSnapshot
        {
            public string LogPath;
            public bool Existed;
            public long Length;
            public DateTime LastWriteUtc;
            public string FirstLine;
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

            // Headless self-update apply path (invoked by updater after download + SHA-256 verify)
            if (!string.IsNullOrEmpty(options.ApplyUpdateTarget))
            {
                return RunApplyUpdate(options.ApplyUpdateTarget, options.NoRestart);
            }

            // Headless update manifest check (for CLI / automated tests)
            if (options.CheckUpdate)
            {
                return RunHeadlessCheckUpdate(options);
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

                if (cliPlan != null)
                {
                    if (cliPlan.Mode == PlayMode.Host)
                    {
                        Console.WriteLine("mode=host");
                        Console.WriteLine("launch_args=" + cliPlan.Arguments);
                        Console.WriteLine("MVC2_NET_RELAY=" + GetNetRelayAddress());
                        Console.WriteLine("MVC2_LOG=on");
                        Console.WriteLine("room_server=" + GetRoomServerUrl());
                        return 0;
                    }

                    if (cliPlan.Mode == PlayMode.JoinCode && !string.IsNullOrEmpty(cliPlan.RoomPin))
                    {
                        Console.WriteLine("mode=join_pin");
                        Console.WriteLine("room_server=" + GetRoomServerUrl());
                        Console.WriteLine("room_pin=" + cliPlan.RoomPin);
                        RoomLookupResult lookup = ResolveRoomPin(cliPlan.RoomPin);
                        if (lookup.Status == RoomLookupStatus.Ok)
                        {
                            Console.WriteLine("room_lookup_status=ok");
                            Console.WriteLine("room_resolved_code=" + lookup.Code);
                            Console.WriteLine("launch_args=--join " + lookup.Code);
                            return 0;
                        }
                        if (lookup.Status == RoomLookupStatus.NotFound)
                        {
                            Console.WriteLine("room_lookup_status=not_found");
                            Console.WriteLine("room_error=" + RoomNotFoundMessage);
                            return 2;
                        }
                        Console.WriteLine("room_lookup_status=unreachable");
                        Console.WriteLine("room_error=" + RoomServerUnreachableMessage);
                        if (!string.IsNullOrEmpty(lookup.ErrorDetail))
                        {
                            Console.WriteLine("room_detail=" + lookup.ErrorDetail);
                        }
                        return 3;
                    }

                    Console.WriteLine("mode=" + cliPlan.Mode.ToString().ToLowerInvariant());
                    Console.WriteLine("launch_args=" + (cliPlan.Arguments ?? string.Empty));
                }

                return 0;
            }

            // Direct CLI /mode launch when already installed and no /rom or /page override
            if (cliPlan != null && string.IsNullOrEmpty(options.RomPath) && string.IsNullOrEmpty(options.PageOverride) && IsInstalledAndRomReady())
            {
                if (cliPlan.Mode == PlayMode.Host)
                {
                    using (var hostForm = new MainForm(options, cliPlan))
                    {
                        Application.Run(hostForm);
                        return hostForm.ExitCode;
                    }
                }

                try
                {
                    string launchArgs = cliPlan.Arguments;
                    if (cliPlan.Mode == PlayMode.JoinCode && !string.IsNullOrEmpty(cliPlan.RoomPin))
                    {
                        RoomLookupResult lookup = ResolveRoomPin(cliPlan.RoomPin);
                        if (lookup.Status == RoomLookupStatus.Ok)
                        {
                            launchArgs = "--join " + lookup.Code;
                        }
                        else if (lookup.Status == RoomLookupStatus.NotFound)
                        {
                            ShowError(RoomNotFoundMessage);
                            return 2;
                        }
                        else
                        {
                            ShowError(RoomServerUnreachableMessage);
                            return 3;
                        }
                    }

                    LaunchGame(mvc2Exe, InstallDir, launchArgs);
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
                    arg.Equals("-nolaunch", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("/checkupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--checkupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-checkupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("/applyupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--applyupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-applyupdate", StringComparison.OrdinalIgnoreCase) ||
                    arg.StartsWith("/applyupdate=", StringComparison.OrdinalIgnoreCase) ||
                    arg.StartsWith("--applyupdate=", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("/printenv", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("--printenv", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-printenv", StringComparison.OrdinalIgnoreCase))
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
                else if (arg.Equals("/applyupdate", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--applyupdate", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-applyupdate", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing target path after /applyupdate.");
                    }
                    opts.ApplyUpdateTarget = args[++i];
                }
                else if (arg.StartsWith("/applyupdate=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ApplyUpdateTarget = arg.Substring(13);
                }
                else if (arg.StartsWith("--applyupdate=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ApplyUpdateTarget = arg.Substring(14);
                }
                else if (arg.Equals("/norestart", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--norestart", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-norestart", StringComparison.OrdinalIgnoreCase))
                {
                    opts.NoRestart = true;
                }
                else if (arg.Equals("/checkupdate", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--checkupdate", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-checkupdate", StringComparison.OrdinalIgnoreCase))
                {
                    opts.CheckUpdate = true;
                }
                else if (arg.Equals("/out", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--out", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-out", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing file path after /out.");
                    }
                    opts.OutPath = args[++i];
                }
                else if (arg.StartsWith("/out=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.OutPath = arg.Substring(5);
                }
                else if (arg.StartsWith("--out=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.OutPath = arg.Substring(6);
                }
                else if (arg.Equals("/fakeversion", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("--fakeversion", StringComparison.OrdinalIgnoreCase) ||
                         arg.Equals("-fakeversion", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException("Missing version after /fakeversion.");
                    }
                    opts.FakeVersion = args[++i];
                }
                else if (arg.StartsWith("/fakeversion=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.FakeVersion = arg.Substring(13);
                }
                else if (arg.StartsWith("--fakeversion=", StringComparison.OrdinalIgnoreCase))
                {
                    opts.FakeVersion = arg.Substring(14);
                }
            }

            return opts;
        }

        private static readonly Regex Sha256HexRegex = new Regex(
            @"^[0-9a-fA-F]{64}$",
            RegexOptions.Compiled);

        internal static string GetEffectiveLauncherVersion(CliOptions options)
        {
            if (options != null && !string.IsNullOrWhiteSpace(options.FakeVersion))
            {
                return options.FakeVersion.Trim().TrimStart('v', 'V');
            }
            return LauncherVersion;
        }

        internal static string GetUpdateManifestUrl()
        {
            string env = Environment.GetEnvironmentVariable("MVC2_UPDATE_MANIFEST_URL");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.Trim();
            }
            return UpdateManifestUrl;
        }

        internal static bool TryParseVersionParts(string version, out int[] parts)
        {
            parts = null;
            if (string.IsNullOrWhiteSpace(version))
            {
                return false;
            }

            string clean = version.Trim().TrimStart('v', 'V');
            if (clean.Length == 0)
            {
                return false;
            }

            string[] tokens = clean.Split('.');
            int[] parsed = new int[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                int val;
                if (!int.TryParse(tokens[i], out val) || val < 0)
                {
                    return false;
                }
                parsed[i] = val;
            }

            parts = parsed;
            return true;
        }

        internal static int CompareVersions(string left, string right)
        {
            int[] a;
            int[] b;
            if (!TryParseVersionParts(left, out a) || !TryParseVersionParts(right, out b))
            {
                return string.Compare(left ?? string.Empty, right ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }

            int maxLen = Math.Max(a.Length, b.Length);
            for (int i = 0; i < maxLen; i++)
            {
                int av = i < a.Length ? a[i] : 0;
                int bv = i < b.Length ? b[i] : 0;
                if (av != bv)
                {
                    return av < bv ? -1 : 1;
                }
            }
            return 0;
        }

        internal static string ExtractJsonStringField(string json, string fieldName)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(fieldName))
            {
                return null;
            }

            string pattern = "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\"";
            Match m = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return null;
            }

            int idx = m.Index + m.Length;
            var sb = new StringBuilder();
            while (idx < json.Length)
            {
                char c = json[idx++];
                if (c == '"')
                {
                    return sb.ToString();
                }
                if (c == '\\')
                {
                    if (idx >= json.Length)
                    {
                        return null;
                    }
                    char esc = json[idx++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (idx + 4 <= json.Length)
                            {
                                string hex = json.Substring(idx, 4);
                                int code;
                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code))
                                {
                                    sb.Append((char)code);
                                    idx += 4;
                                }
                            }
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            return null;
        }

        internal static UpdateCheckResult CheckForUpdate(string currentVersion)
        {
            string cur = string.IsNullOrWhiteSpace(currentVersion)
                ? LauncherVersion
                : currentVersion.Trim().TrimStart('v', 'V');

            try
            {
                string manifestUrl = GetUpdateManifestUrl();
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(manifestUrl);
                req.Method = "GET";
                req.Accept = "application/json";
                req.UserAgent = "MvC2-Launcher/" + LauncherVersion;
                req.Timeout = UpdateCheckTimeoutMs;
                req.ReadWriteTimeout = UpdateCheckTimeoutMs;
                req.Proxy = null;
                req.AllowAutoRedirect = true;
                req.MaximumAutomaticRedirections = 10;
                req.KeepAlive = false;
                req.Headers[HttpRequestHeader.CacheControl] = "no-cache";

                string body;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    body = reader.ReadToEnd();
                }

                string version = ExtractJsonStringField(body, "version");
                string exe = ExtractJsonStringField(body, "exe");
                string sha256 = ExtractJsonStringField(body, "sha256");
                string url = ExtractJsonStringField(body, "url");
                string notes = ExtractJsonStringField(body, "notes");

                int[] parsedVer;
                if (!TryParseVersionParts(version, out parsedVer))
                {
                    return new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = cur,
                        ErrorMessage = "Manifest has invalid version."
                    };
                }

                if (string.IsNullOrWhiteSpace(sha256) || !Sha256HexRegex.IsMatch(sha256.Trim()))
                {
                    return new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = cur,
                        ErrorMessage = "Manifest has invalid SHA-256."
                    };
                }

                if (string.IsNullOrWhiteSpace(url) || !url.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    return new UpdateCheckResult
                    {
                        Success = false,
                        CurrentVersion = cur,
                        ErrorMessage = "Manifest has invalid download URL."
                    };
                }

                string cleanLatest = version.Trim().TrimStart('v', 'V');
                var manifest = new UpdateManifest
                {
                    Version = cleanLatest,
                    ExeName = string.IsNullOrWhiteSpace(exe) ? "mvc2-installer.exe" : exe.Trim(),
                    Sha256 = sha256.Trim().ToLowerInvariant(),
                    Url = url.Trim(),
                    Notes = notes != null ? notes.Trim() : string.Empty
                };

                bool newer = CompareVersions(manifest.Version, cur) > 0;
                return new UpdateCheckResult
                {
                    Success = true,
                    CurrentVersion = cur,
                    LatestVersion = manifest.Version,
                    UpdateAvailable = newer,
                    Manifest = manifest
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = cur,
                    ErrorMessage = ex.Message
                };
            }
        }

        internal static string ComputeFileSha256Hex(string filePath)
        {
            using (SHA256 sha = SHA256.Create())
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 262144))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        internal static string DownloadAndVerifyUpdate(
            UpdateManifest manifest,
            CancellationToken cancelToken,
            Action<long, long> onProgress)
        {
            if (manifest == null || string.IsNullOrWhiteSpace(manifest.Url))
            {
                throw new ArgumentException("Missing update manifest.");
            }

            string updateDir = Path.Combine(Path.GetTempPath(), "mvc2-update");
            Directory.CreateDirectory(updateDir);
            string destPath = Path.Combine(updateDir, "mvc2-installer.exe");

            try
            {
                if (File.Exists(destPath))
                {
                    File.Delete(destPath);
                }
            }
            catch
            {
            }

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(manifest.Url);
                req.Method = "GET";
                req.UserAgent = "MvC2-Launcher/" + LauncherVersion;
                req.Timeout = UpdateDownloadTimeoutMs;
                req.ReadWriteTimeout = UpdateDownloadTimeoutMs;
                req.Proxy = null;
                req.AllowAutoRedirect = true;
                req.MaximumAutomaticRedirections = 10;
                req.KeepAlive = false;

                using (cancelToken.Register(delegate
                {
                    try { req.Abort(); } catch { }
                }))
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream respStream = resp.GetResponseStream())
                {
                    long totalBytes = resp.ContentLength;
                    long totalRead = 0;
                    long lastReported = -1;
                    byte[] buffer = new byte[131072];

                    using (var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, buffer.Length))
                    {
                        int read;
                        while ((read = respStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            cancelToken.ThrowIfCancellationRequested();
                            fs.Write(buffer, 0, read);
                            totalRead += read;

                            if (onProgress != null && (totalRead == totalBytes || totalRead - lastReported >= 524288))
                            {
                                lastReported = totalRead;
                                onProgress(totalRead, totalBytes);
                            }
                        }
                    }

                    if (onProgress != null)
                    {
                        onProgress(totalRead, totalBytes > 0 ? totalBytes : totalRead);
                    }
                }

                cancelToken.ThrowIfCancellationRequested();

                string actualHash = ComputeFileSha256Hex(destPath);
                if (!string.Equals(actualHash, manifest.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("SHA-256 verification failed.");
                }

                return destPath;
            }
            catch
            {
                try
                {
                    if (File.Exists(destPath))
                    {
                        File.Delete(destPath);
                    }
                }
                catch
                {
                }
                throw;
            }
        }

        private static bool TryAtomicCopyOver(string sourcePath, string targetPath)
        {
            string targetDir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            string stagePath = targetPath + ".updating." + Process.GetCurrentProcess().Id.ToString();
            try
            {
                File.Copy(sourcePath, stagePath, true);
                if (File.Exists(targetPath))
                {
                    File.Replace(stagePath, targetPath, null, true);
                }
                else
                {
                    File.Move(stagePath, targetPath);
                }
                return true;
            }
            catch
            {
                try
                {
                    if (File.Exists(stagePath))
                    {
                        File.Delete(stagePath);
                    }
                }
                catch
                {
                }

                try
                {
                    File.Copy(sourcePath, targetPath, true);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        internal static int RunApplyUpdate(string targetPathArg, bool noRestart)
        {
            try
            {
                string selfPath = Path.GetFullPath(Application.ExecutablePath);
                string targetPath = Path.GetFullPath(targetPathArg.Trim().Trim('"'));
                string targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                bool sameAsSelf = string.Equals(selfPath, targetPath, StringComparison.OrdinalIgnoreCase);
                if (!sameAsSelf)
                {
                    string stagePath = targetPath + ".updating." + Process.GetCurrentProcess().Id.ToString();
                    bool stageReady = false;
                    bool replaced = false;
                    var sw = Stopwatch.StartNew();

                    try
                    {
                        try
                        {
                            File.Copy(selfPath, stagePath, true);
                            stageReady = true;
                        }
                        catch
                        {
                            stageReady = false;
                        }

                        while (true)
                        {
                            try
                            {
                                if (stageReady && File.Exists(stagePath))
                                {
                                    if (File.Exists(targetPath))
                                    {
                                        File.Replace(stagePath, targetPath, null, true);
                                    }
                                    else
                                    {
                                        File.Move(stagePath, targetPath);
                                    }
                                    replaced = true;
                                    break;
                                }
                                else
                                {
                                    File.Copy(selfPath, targetPath, true);
                                    replaced = true;
                                    break;
                                }
                            }
                            catch (IOException)
                            {
                            }
                            catch (UnauthorizedAccessException)
                            {
                            }

                            if (sw.ElapsedMilliseconds >= ApplyUpdateTimeoutMs)
                            {
                                break;
                            }
                            Thread.Sleep(ApplyUpdateRetryMs);
                        }
                    }
                    finally
                    {
                        try
                        {
                            if (File.Exists(stagePath))
                            {
                                File.Delete(stagePath);
                            }
                        }
                        catch
                        {
                        }
                    }

                    if (!replaced)
                    {
                        try { Console.Error.WriteLine("Timed out waiting to replace: " + targetPath); } catch { }
                        return 1;
                    }
                }

                // Best-effort update of known sibling copies if present and distinct from target/self
                var siblings = new List<string>();
                siblings.Add(Path.Combine(SetupDir, SetupExeName));
                try
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (!string.IsNullOrEmpty(desktop))
                    {
                        siblings.Add(Path.Combine(desktop, SetupExeName));
                    }
                }
                catch
                {
                }

                for (int i = 0; i < siblings.Count; i++)
                {
                    try
                    {
                        string sibFull = Path.GetFullPath(siblings[i]);
                        if (!File.Exists(sibFull))
                        {
                            continue;
                        }
                        if (string.Equals(sibFull, targetPath, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(sibFull, selfPath, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        TryAtomicCopyOver(selfPath, sibFull);
                    }
                    catch
                    {
                    }
                }

                if (!noRestart)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = targetPath,
                        WorkingDirectory = string.IsNullOrEmpty(targetDir) ? Environment.CurrentDirectory : targetDir,
                        UseShellExecute = false
                    };
                    Process.Start(psi);
                }

                return 0;
            }
            catch (Exception ex)
            {
                try { Console.Error.WriteLine("ApplyUpdate failed: " + ex.Message); } catch { }
                return 1;
            }
        }

        internal static int RunHeadlessCheckUpdate(CliOptions options)
        {
            string current = GetEffectiveLauncherVersion(options);
            UpdateCheckResult res = CheckForUpdate(current);

            var lines = new List<string>();
            lines.Add("current=" + res.CurrentVersion);
            lines.Add("latest=" + (res.LatestVersion ?? string.Empty));
            lines.Add("update=" + (res.UpdateAvailable ? "yes" : "no"));
            if (!res.Success && !string.IsNullOrEmpty(res.ErrorMessage))
            {
                lines.Add("error=" + res.ErrorMessage);
            }

            string output = string.Join("\r\n", lines.ToArray()) + "\r\n";
            try
            {
                Console.Write(output);
            }
            catch
            {
            }

            if (options != null && !string.IsNullOrWhiteSpace(options.OutPath))
            {
                try
                {
                    string outFull = Path.GetFullPath(options.OutPath);
                    string outDir = Path.GetDirectoryName(outFull);
                    if (!string.IsNullOrEmpty(outDir))
                    {
                        Directory.CreateDirectory(outDir);
                    }
                    File.WriteAllText(outFull, output, new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    try { Console.Error.WriteLine("Failed to write /out file: " + ex.Message); } catch { }
                    return 2;
                }
            }

            return res.Success ? 0 : 1;
        }

        internal static void TryCleanupTempUpdateDirAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string updateDir = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "mvc2-update"));
                    if (!Directory.Exists(updateDir))
                    {
                        return;
                    }
                    string selfPath = Path.GetFullPath(Application.ExecutablePath);
                    string updateDirPrefix = updateDir.TrimEnd('\\') + "\\";
                    if (selfPath.StartsWith(updateDirPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                    Directory.Delete(updateDir, true);
                }
                catch
                {
                }
            });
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
                        UseRelay = true,
                        HintTitle = "Hosting a Game",
                        HintMessage = HostHintMessage
                    };

                case PlayMode.JoinCode:
                    if (string.IsNullOrWhiteSpace(joinTarget))
                    {
                        throw new ArgumentException("Type the 3-digit room code your friend shared.");
                    }

                    string pin;
                    if (TryExtractThreeDigitPin(joinTarget, out pin))
                    {
                        return new LaunchPlan
                        {
                            Mode = PlayMode.JoinCode,
                            RoomPin = pin,
                            Arguments = null,
                            HintTitle = null,
                            HintMessage = null
                        };
                    }

                    string rawTrim = joinTarget.Trim();
                    bool isUri = rawTrim.StartsWith("mvc2://join/", StringComparison.OrdinalIgnoreCase);
                    string clean = NormalizeJoinTarget(rawTrim);
                    if (string.IsNullOrEmpty(clean))
                    {
                        throw new ArgumentException("Type the 3-digit room code your friend shared.");
                    }
                    if (ContainsWhitespaceOrQuote(clean))
                    {
                        throw new ArgumentException("Game code cannot contain spaces or quotes.");
                    }
                    if (isUri || clean.IndexOf('-') >= 0 || IsIpPortTarget(clean))
                    {
                        return new LaunchPlan
                        {
                            Mode = PlayMode.JoinCode,
                            RoomPin = null,
                            Arguments = "--join " + clean,
                            HintTitle = null,
                            HintMessage = null
                        };
                    }
                    throw new ArgumentException("Enter a 3-digit room code (e.g. 482) — or a full game code / IP:PORT.");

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

        internal static bool TryExtractThreeDigitPin(string raw, out string pin)
        {
            pin = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string trimmed = raw.Trim();
            if (trimmed.StartsWith("mvc2://join/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var sb = new StringBuilder(trimmed.Length);
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c == ' ' || c == '\t' || c == '-' || c == '\u2013' || c == '\u2014')
                {
                    continue;
                }
                sb.Append(c);
            }

            string stripped = sb.ToString();
            if (ThreeDigitPinRegex.IsMatch(stripped))
            {
                pin = stripped;
                return true;
            }

            return false;
        }

        internal static bool IsIpPortTarget(string clean)
        {
            if (string.IsNullOrEmpty(clean))
            {
                return false;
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

        internal static bool LooksLikeJoinTarget(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string trimmed = text.Trim();
            if (trimmed.Length > 80)
            {
                return false;
            }

            string pin;
            if (trimmed.Length <= 7 && TryExtractThreeDigitPin(trimmed, out pin))
            {
                return true;
            }

            string clean = NormalizeJoinTarget(trimmed);
            if (string.IsNullOrEmpty(clean) || clean.Length > 80)
            {
                return false;
            }

            if (HostCodeRegex.IsMatch(clean))
            {
                return true;
            }

            return IsIpPortTarget(clean);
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
                if (!LooksLikeJoinTarget(text))
                {
                    return null;
                }
                string pin;
                if (TryExtractThreeDigitPin(text, out pin))
                {
                    return pin;
                }
                return NormalizeJoinTarget(text);
            }
            catch
            {
            }
            return null;
        }

        internal static string GetRoomServerUrl()
        {
            string env = Environment.GetEnvironmentVariable("MVC2_ROOM_SERVER");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.Trim().TrimEnd('/');
            }
            return DefaultRoomServerUrl;
        }

        internal static string GetNetRelayAddress()
        {
            string env = Environment.GetEnvironmentVariable("MVC2_NET_RELAY");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.Trim();
            }
            return DefaultNetRelay;
        }

        internal static Dictionary<string, string> GetHostRelayEnvOverrides()
        {
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            env["MVC2_NET_RELAY"] = GetNetRelayAddress();
            env["MVC2_LOG"] = "on";
            return env;
        }

        private static string JsonEscape(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        internal static RoomRegisterResult RegisterRoomCode(string relayCode)
        {
            if (string.IsNullOrWhiteSpace(relayCode))
            {
                return new RoomRegisterResult { Success = false, ErrorDetail = "Empty relay code." };
            }

            string url = GetRoomServerUrl() + "/api/room";
            string body = "{\"code\":\"" + JsonEscape(relayCode.Trim()) + "\"}";
            byte[] payload = Encoding.UTF8.GetBytes(body);

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Accept = "application/json";
                req.UserAgent = "MvC2-Launcher/" + LauncherVersion;
                req.Timeout = RoomHttpTimeoutMs;
                req.ReadWriteTimeout = RoomHttpTimeoutMs;
                req.Proxy = null;
                req.KeepAlive = false;
                req.ContentLength = payload.Length;

                using (Stream reqStream = req.GetRequestStream())
                {
                    reqStream.Write(payload, 0, payload.Length);
                }

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream respStream = resp.GetResponseStream())
                using (var reader = new StreamReader(respStream, Encoding.UTF8))
                {
                    string respText = reader.ReadToEnd();
                    Match m = JsonPinRegex.Match(respText ?? string.Empty);
                    if (m.Success)
                    {
                        return new RoomRegisterResult
                        {
                            Success = true,
                            Pin = m.Groups[1].Value
                        };
                    }
                    return new RoomRegisterResult
                    {
                        Success = false,
                        ErrorDetail = "Invalid response from room server."
                    };
                }
            }
            catch (Exception ex)
            {
                return new RoomRegisterResult
                {
                    Success = false,
                    ErrorDetail = ex.Message
                };
            }
        }

        internal static RoomLookupResult ResolveRoomPin(string pin)
        {
            string normalized;
            if (!TryExtractThreeDigitPin(pin, out normalized))
            {
                return new RoomLookupResult
                {
                    Status = RoomLookupStatus.NotFound,
                    ErrorDetail = "Invalid 3-digit PIN."
                };
            }

            string url = GetRoomServerUrl() + "/api/room/" + normalized;
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Accept = "application/json";
                req.UserAgent = "MvC2-Launcher/" + LauncherVersion;
                req.Timeout = RoomHttpTimeoutMs;
                req.ReadWriteTimeout = RoomHttpTimeoutMs;
                req.Proxy = null;
                req.KeepAlive = false;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream respStream = resp.GetResponseStream())
                using (var reader = new StreamReader(respStream, Encoding.UTF8))
                {
                    string respText = reader.ReadToEnd();
                    Match m = JsonCodeRegex.Match(respText ?? string.Empty);
                    if (m.Success)
                    {
                        string code = m.Groups[1].Value.Trim();
                        if (!string.IsNullOrEmpty(code) && !ContainsWhitespaceOrQuote(code))
                        {
                            return new RoomLookupResult
                            {
                                Status = RoomLookupStatus.Ok,
                                Code = code
                            };
                        }
                    }
                    return new RoomLookupResult
                    {
                        Status = RoomLookupStatus.Unreachable,
                        ErrorDetail = "Unexpected response from room server."
                    };
                }
            }
            catch (WebException wex)
            {
                HttpWebResponse httpResp = wex.Response as HttpWebResponse;
                if (httpResp != null)
                {
                    try
                    {
                        if (httpResp.StatusCode == HttpStatusCode.NotFound)
                        {
                            return new RoomLookupResult
                            {
                                Status = RoomLookupStatus.NotFound,
                                ErrorDetail = "404 Not Found"
                            };
                        }
                        return new RoomLookupResult
                        {
                            Status = RoomLookupStatus.Unreachable,
                            ErrorDetail = "HTTP " + ((int)httpResp.StatusCode).ToString()
                        };
                    }
                    finally
                    {
                        httpResp.Close();
                    }
                }
                return new RoomLookupResult
                {
                    Status = RoomLookupStatus.Unreachable,
                    ErrorDetail = wex.Message
                };
            }
            catch (Exception ex)
            {
                return new RoomLookupResult
                {
                    Status = RoomLookupStatus.Unreachable,
                    ErrorDetail = ex.Message
                };
            }
        }

        private static string ReadFirstLineShared(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs, Encoding.UTF8))
                {
                    return sr.ReadLine() ?? string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        internal static LogSnapshot CaptureLogSnapshot(string installDir)
        {
            string logPath = Path.Combine(installDir, "mvc2.log");
            var snap = new LogSnapshot
            {
                LogPath = logPath,
                Existed = false,
                Length = 0,
                LastWriteUtc = DateTime.MinValue,
                FirstLine = string.Empty
            };

            try
            {
                if (File.Exists(logPath))
                {
                    var fi = new FileInfo(logPath);
                    snap.Existed = true;
                    snap.Length = fi.Length;
                    snap.LastWriteUtc = fi.LastWriteTimeUtc;
                    snap.FirstLine = ReadFirstLineShared(logPath);
                }
            }
            catch
            {
            }

            return snap;
        }

        internal static string TryReadRelayCodeFromLog(LogSnapshot pre)
        {
            if (pre == null || string.IsNullOrEmpty(pre.LogPath) || !File.Exists(pre.LogPath))
            {
                return null;
            }

            try
            {
                using (var fs = new FileStream(pre.LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long curLen = fs.Length;
                    if (curLen <= 0)
                    {
                        return null;
                    }

                    long startOffset = 0;
                    if (pre.Existed)
                    {
                        if (curLen < pre.Length)
                        {
                            // Log was rotated/truncated for the new run
                            startOffset = 0;
                        }
                        else
                        {
                            string curFirst = ReadFirstLineShared(pre.LogPath);
                            if (!string.Equals(curFirst, pre.FirstLine, StringComparison.Ordinal))
                            {
                                // New log file created by mvc2.exe
                                startOffset = 0;
                            }
                            else if (curLen > pre.Length)
                            {
                                // Appended to existing log
                                startOffset = pre.Length;
                            }
                            else
                            {
                                // Same file, no new content yet
                                return null;
                            }
                        }
                    }

                    if (startOffset > 0 && startOffset < curLen)
                    {
                        fs.Seek(startOffset, SeekOrigin.Begin);
                    }

                    using (var sr = new StreamReader(fs, Encoding.UTF8))
                    {
                        string text = sr.ReadToEnd();
                        MatchCollection matches = LogRelayCodeRegex.Matches(text);
                        if (matches.Count > 0)
                        {
                            return matches[matches.Count - 1].Groups[1].Value.ToUpperInvariant();
                        }
                    }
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

        internal static Process LaunchGame(string exePath, string workingDir, string arguments)
        {
            return LaunchGame(exePath, workingDir, arguments, null);
        }

        internal static Process LaunchGame(
            string exePath,
            string workingDir,
            string arguments,
            Dictionary<string, string> extraEnv)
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

            if (extraEnv != null)
            {
                foreach (KeyValuePair<string, string> kv in extraEnv)
                {
                    psi.EnvironmentVariables[kv.Key] = kv.Value;
                }
            }

            return Process.Start(psi);
        }
    }

    internal sealed class MainForm : Form
    {
        private const int BaseWidth = 1040;
        private const int BaseHeight = 752;

        private enum BannerKind
        {
            None,
            Error,
            Warn,
            Success,
            Info
        }

        private const string DefaultHostTileSubtitle =
            "Creates a 3-digit room code via the community relay — no port forwarding needed.";
        private const string DefaultJoinHintText =
            "Type the 3-digit room code your friend shared";

        private readonly Program.CliOptions _options;
        private readonly Program.LaunchPlan _pendingCliPlan;
        private readonly float _dpiScale;
        private readonly float _fontScale;
        private readonly List<Font> _ownedFonts = new List<Font>();

        // Shared header + inline banner + update banner + footer
        private Panel _headerPanel;
        private StatusBadge _statusBadge;
        private RoundButton _repairButton;

        private PanelCard _updateBannerCard;
        private Label _updateBannerText;
        private RoundButton _updateNowBtn;
        private RoundButton _updateLaterBtn;
        private bool _updateBannerVisible;
        private bool _updateBannerErrorMode;
        private bool _updateDismissedThisSession;
        private bool _isUpdateChecking;
        private bool _isUpdateDownloading;
        private Program.UpdateManifest _availableUpdate;
        private CancellationTokenSource _updateCts;
        private System.Windows.Forms.Timer _startupUpdateTimer;
        private System.Windows.Forms.Timer _footerStatusTimer;

        private Panel _footerPanel;
        private Label _versionLabel;
        private Label _checkUpdateLink;
        private Label _updateFooterStatus;
        private ToolTip _toolTip;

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
        private RoundButton _joinButton;
        private RoundButton _playSingleButton;
        private SegmentedToggle _inputModeToggle;
        private Label _inputModeDescLabel;
        private bool _suppressInputToggleWrite;
        private bool _isJoinLookupInProgress;

        // Home multiplayer tiles + Host Room panel
        private ActionTileButton _hostTile;
        private ActionTileButton _lanTile;
        private ActionTileButton _lobbyTile;
        private PanelCard _roomPanel;
        private Label _roomEyebrowLabel;
        private RoundButton _roomCloseBtn;
        private Panel _roomLoadingBox;
        private Label _roomLoadingTitle;
        private Label _roomLoadingDetail;
        private GoldProgressBar _roomLoadingBar;
        private Panel _roomActiveBox;
        private Label _roomPinLabel;
        private RoundButton _roomCopyBtn;
        private Label _roomShareLabel;
        private Label _roomStatusNote;

        // Runtime host room state
        private CancellationTokenSource _hostFlowCts;
        private Process _activeHostProcess;
        private string _activeRoomPin;
        private string _activeRelayCode;
        private DateTime _lastRoomRefreshUtc;
        private bool _roomRefreshInFlight;
        private System.Windows.Forms.Timer _roomWatchTimer;
        private System.Windows.Forms.Timer _copyResetTimer;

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
            BuildUpdateBanner();
            BuildBanner();
            BuildContentPages();
            BuildFooter();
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
                if (_hostFlowCts != null)
                {
                    try { _hostFlowCts.Cancel(); } catch { }
                    _hostFlowCts.Dispose();
                    _hostFlowCts = null;
                }
                if (_roomWatchTimer != null)
                {
                    try { _roomWatchTimer.Stop(); } catch { }
                    _roomWatchTimer.Dispose();
                    _roomWatchTimer = null;
                }
                if (_copyResetTimer != null)
                {
                    try { _copyResetTimer.Stop(); } catch { }
                    _copyResetTimer.Dispose();
                    _copyResetTimer = null;
                }
                if (_startupUpdateTimer != null)
                {
                    try { _startupUpdateTimer.Stop(); } catch { }
                    _startupUpdateTimer.Dispose();
                    _startupUpdateTimer = null;
                }
                if (_footerStatusTimer != null)
                {
                    try { _footerStatusTimer.Stop(); } catch { }
                    _footerStatusTimer.Dispose();
                    _footerStatusTimer = null;
                }
                if (_updateCts != null)
                {
                    try { _updateCts.Cancel(); } catch { }
                    _updateCts.Dispose();
                    _updateCts = null;
                }
                if (_toolTip != null)
                {
                    try { _toolTip.Dispose(); } catch { }
                    _toolTip = null;
                }
                if (_activeHostProcess != null)
                {
                    try { _activeHostProcess.Dispose(); } catch { }
                    _activeHostProcess = null;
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

            Program.TryCleanupTempUpdateDirAsync();
            ScheduleStartupUpdateCheck();

            // Optional /page override for visual preview / screenshots
            if (!string.IsNullOrEmpty(_options.PageOverride))
            {
                if (_options.PageOverride.Equals("install", StringComparison.OrdinalIgnoreCase))
                {
                    ShowInstallPreview();
                    return;
                }
                if (_options.PageOverride.Equals("room", StringComparison.OrdinalIgnoreCase))
                {
                    ShowHomePage();
                    ShowRoomPreview("482");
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
                if (_pendingCliPlan != null && _pendingCliPlan.Mode == Program.PlayMode.Host)
                {
                    StartHostRoomFlow();
                    return;
                }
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

            _toolTip = new ToolTip();
            _toolTip.SetToolTip(titleLabel, "Launcher v" + Program.LauncherVersion);
        }

        private void BuildUpdateBanner()
        {
            _updateBannerCard = new PanelCard();
            _updateBannerCard.CornerRadius = S(10);
            _updateBannerCard.BorderWidth = 1.2f;
            _updateBannerCard.FillColor = Theme.InfoBg;
            _updateBannerCard.BorderColor = Theme.Gold;
            _updateBannerCard.Visible = false;

            _updateBannerText = new Label();
            _updateBannerText.UseMnemonic = false;
            _updateBannerText.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Bold);
            _updateBannerText.BackColor = Theme.InfoBg;
            _updateBannerText.ForeColor = Theme.InfoText;
            _updateBannerText.AutoSize = false;
            _updateBannerText.TextAlign = ContentAlignment.MiddleLeft;
            _updateBannerText.AutoEllipsis = true;

            _updateNowBtn = new RoundButton();
            _updateNowBtn.Text = "Update now";
            _updateNowBtn.IsPrimary = true;
            _updateNowBtn.CornerRadius = S(7);
            _updateNowBtn.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Bold);
            _updateNowBtn.Click += delegate
            {
                OnUpdateNowClicked();
            };

            _updateLaterBtn = new RoundButton();
            _updateLaterBtn.Text = "Later";
            _updateLaterBtn.IsPrimary = false;
            _updateLaterBtn.CornerRadius = S(7);
            _updateLaterBtn.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Bold);
            _updateLaterBtn.Click += delegate
            {
                OnUpdateLaterClicked();
            };

            _updateBannerCard.Controls.Add(_updateBannerText);
            _updateBannerCard.Controls.Add(_updateNowBtn);
            _updateBannerCard.Controls.Add(_updateLaterBtn);
            Controls.Add(_updateBannerCard);
        }

        private void BuildFooter()
        {
            _footerPanel = new Panel();
            _footerPanel.BackColor = Theme.HeaderBg;
            _footerPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(Theme.BorderSubtle, 1f))
                {
                    e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
                }
            };

            int padX = S(32);
            int rowH = S(32);

            _versionLabel = new Label();
            _versionLabel.UseMnemonic = false;
            _versionLabel.Text = "Launcher v" + Program.LauncherVersion;
            _versionLabel.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            _versionLabel.ForeColor = Theme.TextDim;
            _versionLabel.BackColor = Theme.HeaderBg;
            _versionLabel.AutoSize = true;
            _versionLabel.Location = new Point(padX, S(8));
            if (_toolTip != null)
            {
                _toolTip.SetToolTip(_versionLabel, "Launcher v" + Program.LauncherVersion);
            }

            var sepLabel = new Label();
            sepLabel.UseMnemonic = false;
            sepLabel.Text = "·";
            sepLabel.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Bold);
            sepLabel.ForeColor = Theme.TextDim;
            sepLabel.BackColor = Theme.HeaderBg;
            sepLabel.AutoSize = true;

            _checkUpdateLink = new Label();
            _checkUpdateLink.UseMnemonic = false;
            _checkUpdateLink.Text = "Check for updates";
            _checkUpdateLink.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Underline);
            _checkUpdateLink.ForeColor = Theme.TextMuted;
            _checkUpdateLink.BackColor = Theme.HeaderBg;
            _checkUpdateLink.Cursor = Cursors.Hand;
            _checkUpdateLink.AutoSize = true;
            _checkUpdateLink.MouseEnter += delegate
            {
                if (!_isUpdateChecking && !_isUpdateDownloading)
                {
                    _checkUpdateLink.ForeColor = Theme.Gold;
                }
            };
            _checkUpdateLink.MouseLeave += delegate
            {
                _checkUpdateLink.ForeColor = Theme.TextMuted;
            };
            _checkUpdateLink.Click += delegate
            {
                if (!_isUpdateChecking && !_isUpdateDownloading)
                {
                    StartUpdateCheck(true);
                }
            };

            _updateFooterStatus = new Label();
            _updateFooterStatus.UseMnemonic = false;
            _updateFooterStatus.Text = string.Empty;
            _updateFooterStatus.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            _updateFooterStatus.ForeColor = Theme.TextDim;
            _updateFooterStatus.BackColor = Theme.HeaderBg;
            _updateFooterStatus.AutoSize = false;
            _updateFooterStatus.AutoEllipsis = true;
            _updateFooterStatus.TextAlign = ContentAlignment.MiddleLeft;

            _footerPanel.Controls.Add(_versionLabel);
            _footerPanel.Controls.Add(sepLabel);
            _footerPanel.Controls.Add(_checkUpdateLink);
            _footerPanel.Controls.Add(_updateFooterStatus);

            int verW = TextRenderer.MeasureText(_versionLabel.Text, _versionLabel.Font).Width;
            int sepX = padX + verW + S(6);
            sepLabel.Location = new Point(sepX, S(8));
            int linkX = sepX + S(14);
            _checkUpdateLink.Location = new Point(linkX, S(8));
            int linkW = TextRenderer.MeasureText(_checkUpdateLink.Text, _checkUpdateLink.Font).Width;
            int statusX = linkX + linkW + S(14);
            _updateFooterStatus.Bounds = new Rectangle(statusX, S(1), Math.Max(S(120), ClientSize.Width - statusX - padX), rowH - S(2));

            Controls.Add(_footerPanel);
        }

        private void ScheduleStartupUpdateCheck()
        {
            if (!string.IsNullOrEmpty(_options.PageOverride) &&
                !_options.PageOverride.Equals("home", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (_startupUpdateTimer != null)
            {
                try { _startupUpdateTimer.Stop(); _startupUpdateTimer.Dispose(); } catch { }
            }
            _startupUpdateTimer = new System.Windows.Forms.Timer();
            _startupUpdateTimer.Interval = 1500;
            _startupUpdateTimer.Tick += delegate
            {
                if (_startupUpdateTimer != null)
                {
                    _startupUpdateTimer.Stop();
                }
                if (!IsDisposed)
                {
                    StartUpdateCheck(false);
                }
            };
            _startupUpdateTimer.Start();
        }

        private void SetFooterUpdateStatus(string text, Color color, int autoClearMs)
        {
            if (IsDisposed || _updateFooterStatus == null)
            {
                return;
            }
            _updateFooterStatus.Text = text ?? string.Empty;
            _updateFooterStatus.ForeColor = color;

            if (_footerStatusTimer != null)
            {
                _footerStatusTimer.Stop();
            }
            if (autoClearMs > 0 && !string.IsNullOrEmpty(text))
            {
                if (_footerStatusTimer == null)
                {
                    _footerStatusTimer = new System.Windows.Forms.Timer();
                    _footerStatusTimer.Tick += delegate
                    {
                        _footerStatusTimer.Stop();
                        if (!IsDisposed && _updateFooterStatus != null && !_isUpdateChecking)
                        {
                            _updateFooterStatus.Text = string.Empty;
                        }
                    };
                }
                _footerStatusTimer.Interval = autoClearMs;
                _footerStatusTimer.Start();
            }
        }

        private void StartUpdateCheck(bool manual)
        {
            if (_isUpdateChecking || _isUpdateDownloading)
            {
                return;
            }

            _isUpdateChecking = true;
            if (manual)
            {
                SetFooterUpdateStatus("Checking for updates...", Theme.TextMuted, 0);
            }

            string currentVer = Program.GetEffectiveLauncherVersion(_options);
            ThreadPool.QueueUserWorkItem(delegate
            {
                Program.UpdateCheckResult res = Program.CheckForUpdate(currentVer);
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        _isUpdateChecking = false;

                        if (!res.Success)
                        {
                            if (manual)
                            {
                                SetFooterUpdateStatus("Could not check for updates", Theme.TextDim, 6000);
                            }
                            return;
                        }

                        if (res.UpdateAvailable && res.Manifest != null)
                        {
                            _availableUpdate = res.Manifest;
                            if (manual)
                            {
                                _updateDismissedThisSession = false;
                                SetFooterUpdateStatus(string.Empty, Theme.TextDim, 0);
                            }
                            if (!_updateDismissedThisSession)
                            {
                                ShowUpdateAvailableBanner(res.Manifest);
                            }
                        }
                        else
                        {
                            if (manual)
                            {
                                SetFooterUpdateStatus("You're up to date", Theme.SuccessText, 6000);
                            }
                        }
                    });
                }
                catch
                {
                }
            });
        }

        private void StyleUpdateBannerNormal()
        {
            _updateBannerErrorMode = false;
            _updateBannerCard.FillColor = Theme.InfoBg;
            _updateBannerCard.BorderColor = Theme.Gold;
            _updateBannerText.BackColor = Theme.InfoBg;
            _updateBannerText.ForeColor = Theme.InfoText;
            _updateBannerCard.Invalidate();
        }

        private void StyleUpdateBannerError()
        {
            _updateBannerErrorMode = true;
            _updateBannerCard.FillColor = Theme.ErrorBg;
            _updateBannerCard.BorderColor = Theme.ErrorBorder;
            _updateBannerText.BackColor = Theme.ErrorBg;
            _updateBannerText.ForeColor = Theme.ErrorText;
            _updateBannerCard.Invalidate();
        }

        private void ShowUpdateAvailableBanner(Program.UpdateManifest manifest)
        {
            StyleUpdateBannerNormal();
            _updateBannerText.Text = "Update available: v" + manifest.Version;
            _updateNowBtn.Text = "Update now";
            _updateNowBtn.Enabled = true;
            _updateNowBtn.Visible = true;
            _updateLaterBtn.Text = "Later";
            _updateLaterBtn.Enabled = true;
            _updateBannerVisible = true;
            LayoutMainRegions();
        }

        private void OnUpdateLaterClicked()
        {
            if (_isUpdateDownloading)
            {
                if (_updateCts != null && !_updateCts.IsCancellationRequested)
                {
                    _updateLaterBtn.Enabled = false;
                    _updateBannerText.Text = "Cancelling update...";
                    try { _updateCts.Cancel(); } catch { }
                }
                return;
            }

            if (!_updateBannerErrorMode)
            {
                _updateDismissedThisSession = true;
            }
            _updateBannerVisible = false;
            LayoutMainRegions();
        }

        private void OnUpdateNowClicked()
        {
            if (_isUpdateDownloading || _availableUpdate == null)
            {
                return;
            }

            Program.UpdateManifest manifest = _availableUpdate;
            _isUpdateDownloading = true;
            StyleUpdateBannerNormal();
            _updateNowBtn.Enabled = false;
            _updateNowBtn.Text = "Updating...";
            _updateLaterBtn.Text = "Cancel";
            _updateLaterBtn.Enabled = true;
            _updateBannerText.Text = "Downloading v" + manifest.Version + "... 0%";

            if (_updateCts != null)
            {
                try { _updateCts.Dispose(); } catch { }
            }
            _updateCts = new CancellationTokenSource();
            CancellationToken token = _updateCts.Token;

            Thread worker = new Thread((ThreadStart)delegate
            {
                string downloadedPath = null;
                string errorMsg = null;
                bool cancelled = false;

                try
                {
                    downloadedPath = Program.DownloadAndVerifyUpdate(manifest, token, delegate(long done, long total)
                    {
                        try
                        {
                            BeginInvoke((Action)delegate
                            {
                                if (IsDisposed || !_isUpdateDownloading) return;
                                if (total > 0)
                                {
                                    int pct = (int)Math.Min(100L, (done * 100L) / total);
                                    if (pct >= 100)
                                    {
                                        _updateBannerText.Text = string.Format(
                                            "Verifying v{0} (SHA-256)... ({1:0.1} MB)",
                                            manifest.Version,
                                            done / 1048576.0);
                                    }
                                    else
                                    {
                                        _updateBannerText.Text = string.Format(
                                            "Downloading v{0}... {1}% ({2:0.1} / {3:0.1} MB)",
                                            manifest.Version,
                                            pct,
                                            done / 1048576.0,
                                            total / 1048576.0);
                                    }
                                }
                                else
                                {
                                    _updateBannerText.Text = string.Format(
                                        "Downloading v{0}... {1:0.1} MB",
                                        manifest.Version,
                                        done / 1048576.0);
                                }
                            });
                        }
                        catch
                        {
                        }
                    });
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested)
                    {
                        cancelled = true;
                    }
                    else
                    {
                        errorMsg = ex.Message;
                    }
                }

                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        _isUpdateDownloading = false;

                        if (cancelled)
                        {
                            ShowUpdateAvailableBanner(manifest);
                            return;
                        }

                        if (!string.IsNullOrEmpty(errorMsg) || string.IsNullOrEmpty(downloadedPath))
                        {
                            StyleUpdateBannerError();
                            _updateBannerText.Text = "Update failed: " + (string.IsNullOrEmpty(errorMsg) ? "Download error." : errorMsg);
                            _updateNowBtn.Text = "Retry";
                            _updateNowBtn.Enabled = true;
                            _updateLaterBtn.Text = "Dismiss";
                            _updateLaterBtn.Enabled = true;
                            _updateBannerVisible = true;
                            LayoutMainRegions();
                            return;
                        }

                        try
                        {
                            string currentExe = Path.GetFullPath(Application.ExecutablePath);
                            string currentDir = Path.GetDirectoryName(currentExe);
                            var psi = new ProcessStartInfo
                            {
                                FileName = downloadedPath,
                                Arguments = "/applyupdate \"" + currentExe + "\"",
                                WorkingDirectory = string.IsNullOrEmpty(currentDir) ? Environment.CurrentDirectory : currentDir,
                                UseShellExecute = false
                            };
                            Process.Start(psi);
                            ExitCode = 0;
                            Application.Exit();
                        }
                        catch (Exception launchEx)
                        {
                            StyleUpdateBannerError();
                            _updateBannerText.Text = "Update failed: " + launchEx.Message;
                            _updateNowBtn.Text = "Retry";
                            _updateNowBtn.Enabled = true;
                            _updateLaterBtn.Text = "Dismiss";
                            _updateLaterBtn.Enabled = true;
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
            int padTop = S(14);
            int gap = S(22);
            int cardH = S(468);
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
            joinLabel.Bounds = new Rectangle(jpPad, S(12), S(136), S(22));

            _joinHintLabel = new Label();
            _joinHintLabel.UseMnemonic = false;
            _joinHintLabel.Text = DefaultJoinHintText;
            _joinHintLabel.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            _joinHintLabel.ForeColor = Theme.TextDim;
            _joinHintLabel.BackColor = Theme.InsetBg;
            _joinHintLabel.TextAlign = ContentAlignment.MiddleRight;
            _joinHintLabel.AutoEllipsis = true;
            _joinHintLabel.Bounds = new Rectangle(jpPad + S(140), S(13), jpW - S(140), S(20));

            int btnJoinW = S(86);
            int btnPasteW = S(70);
            int rowGap = S(8);
            int inputW = jpW - btnJoinW - btnPasteW - rowGap * 2;
            int rowYJoin = S(40);
            int rowHJoin = S(40);

            _joinInput = new RoundedTextInput(
                _dpiScale,
                MakeFont("Consolas", 12.0f, FontStyle.Bold),
                MakeFont("Segoe UI", 9.5f, FontStyle.Regular));
            _joinInput.PlaceholderText = "482";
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

            _joinButton = new RoundButton();
            _joinButton.Text = "Join";
            _joinButton.IsPrimary = true;
            _joinButton.CornerRadius = S(9);
            _joinButton.Font = MakeFont("Segoe UI", 10.0f, FontStyle.Bold);
            _joinButton.Bounds = new Rectangle(pasteBtn.Right + rowGap, rowYJoin, btnJoinW, rowHJoin);
            _joinButton.Click += delegate
            {
                OnJoinCodeClicked();
            };

            joinPanel.Controls.Add(joinLabel);
            joinPanel.Controls.Add(_joinHintLabel);
            joinPanel.Controls.Add(_joinInput);
            joinPanel.Controls.Add(pasteBtn);
            joinPanel.Controls.Add(_joinButton);

            // Section 2: Action tiles (Host, LAN, Online Lobby)
            int tilesStartY = joinPanel.Bottom + S(12);
            int tileY = tilesStartY;
            int tileGap = S(10);
            int tileH = S(78);

            Font tileTitleFont = MakeFont("Segoe UI", 10.75f, FontStyle.Bold);
            Font tileSubFont = MakeFont("Segoe UI", 8.75f, FontStyle.Regular);

            _hostTile = new ActionTileButton(_dpiScale);
            _hostTile.TitleText = "Host a game (online / LAN)";
            _hostTile.SubtitleText = DefaultHostTileSubtitle;
            _hostTile.TitleFont = tileTitleFont;
            _hostTile.SubtitleFont = tileSubFont;
            _hostTile.AccessibleName = _hostTile.TitleText;
            _hostTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            _hostTile.Click += delegate
            {
                OnHostTileClicked();
            };
            tileY += tileH + tileGap;

            _lanTile = new ActionTileButton(_dpiScale);
            _lanTile.TitleText = "Join on this network (LAN)";
            _lanTile.SubtitleText = "Auto-join a friend hosting on the same Wi-Fi or home network (--join lan).";
            _lanTile.TitleFont = tileTitleFont;
            _lanTile.SubtitleFont = tileSubFont;
            _lanTile.AccessibleName = _lanTile.TitleText;
            _lanTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            _lanTile.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Lan, null));
            };
            tileY += tileH + tileGap;

            _lobbyTile = new ActionTileButton(_dpiScale);
            _lobbyTile.TitleText = "Online lobby (everyone)";
            _lobbyTile.SubtitleText = "In game press F1 then Tab -> NETPLAY -> Play online (first time: sign in by QR / web address).";
            _lobbyTile.TitleFont = tileTitleFont;
            _lobbyTile.SubtitleFont = tileSubFont;
            _lobbyTile.AccessibleName = _lobbyTile.TitleText;
            _lobbyTile.Bounds = new Rectangle(fPad, tileY, fInnerW, tileH);
            _lobbyTile.Click += delegate
            {
                TryLaunchFromUi(Program.BuildLaunchPlan(Program.PlayMode.Lobby, null));
            };

            // Section 2b: Dedicated Host Room panel (shown over tiles area while setting up / hosting)
            int roomPanelH = tileH * 3 + tileGap * 2;
            _roomPanel = new PanelCard();
            _roomPanel.FillColor = Theme.InsetBg;
            _roomPanel.BorderColor = Theme.Gold;
            _roomPanel.CornerRadius = S(12);
            _roomPanel.BorderWidth = 1.4f;
            _roomPanel.Bounds = new Rectangle(fPad, tilesStartY, fInnerW, roomPanelH);
            _roomPanel.Visible = false;

            int rpPad = S(20);
            int rpInnerW = fInnerW - rpPad * 2;

            _roomEyebrowLabel = new Label();
            _roomEyebrowLabel.UseMnemonic = false;
            _roomEyebrowLabel.Text = "YOUR ROOM CODE";
            _roomEyebrowLabel.Font = MakeFont("Segoe UI", 8.75f, FontStyle.Bold);
            _roomEyebrowLabel.ForeColor = Theme.Gold;
            _roomEyebrowLabel.BackColor = Theme.InsetBg;
            _roomEyebrowLabel.Bounds = new Rectangle(rpPad, S(18), rpInnerW - S(86), S(20));

            _roomCloseBtn = new RoundButton();
            _roomCloseBtn.Text = "Hide";
            _roomCloseBtn.IsPrimary = false;
            _roomCloseBtn.CornerRadius = S(7);
            _roomCloseBtn.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Bold);
            _roomCloseBtn.Bounds = new Rectangle(fInnerW - rpPad - S(72), S(14), S(72), S(28));
            _roomCloseBtn.Click += delegate
            {
                HideRoomPanel();
            };

            // Loading sub-panel ("Setting up room...")
            _roomLoadingBox = new Panel();
            _roomLoadingBox.BackColor = Theme.InsetBg;
            _roomLoadingBox.Bounds = new Rectangle(rpPad, S(48), rpInnerW, roomPanelH - S(60));
            _roomLoadingBox.Visible = false;

            _roomLoadingTitle = new Label();
            _roomLoadingTitle.UseMnemonic = false;
            _roomLoadingTitle.Text = "Setting up room...";
            _roomLoadingTitle.Font = MakeFont("Segoe UI", 15.0f, FontStyle.Bold);
            _roomLoadingTitle.ForeColor = Theme.TextPrimary;
            _roomLoadingTitle.BackColor = Theme.InsetBg;
            _roomLoadingTitle.Bounds = new Rectangle(0, S(14), rpInnerW, S(32));

            _roomLoadingDetail = new Label();
            _roomLoadingDetail.UseMnemonic = false;
            _roomLoadingDetail.Text = "Starting game and registering your 3-digit room code...";
            _roomLoadingDetail.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
            _roomLoadingDetail.ForeColor = Theme.TextMuted;
            _roomLoadingDetail.BackColor = Theme.InsetBg;
            _roomLoadingDetail.Bounds = new Rectangle(0, S(50), rpInnerW, S(24));

            _roomLoadingBar = new GoldProgressBar();
            _roomLoadingBar.Bounds = new Rectangle(0, S(86), rpInnerW, S(14));
            _roomLoadingBar.Marquee = false;

            var loadingHint = new Label();
            loadingHint.UseMnemonic = false;
            loadingHint.Text = "Connecting through the community relay — no port forwarding needed.";
            loadingHint.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            loadingHint.ForeColor = Theme.TextDim;
            loadingHint.BackColor = Theme.InsetBg;
            loadingHint.Bounds = new Rectangle(0, S(114), rpInnerW, S(22));

            _roomLoadingBox.Controls.Add(_roomLoadingTitle);
            _roomLoadingBox.Controls.Add(_roomLoadingDetail);
            _roomLoadingBox.Controls.Add(_roomLoadingBar);
            _roomLoadingBox.Controls.Add(loadingHint);

            // Active room sub-panel (big gold 3-digit PIN + Copy button + share instructions)
            _roomActiveBox = new Panel();
            _roomActiveBox.BackColor = Theme.InsetBg;
            _roomActiveBox.Bounds = new Rectangle(rpPad, S(48), rpInnerW, roomPanelH - S(58));
            _roomActiveBox.Visible = false;

            var pinPill = new PanelCard();
            pinPill.FillColor = Theme.InputBg;
            pinPill.BorderColor = Theme.Gold;
            pinPill.CornerRadius = S(10);
            pinPill.BorderWidth = 1.2f;
            pinPill.Bounds = new Rectangle(0, S(4), S(236), S(84));

            _roomPinLabel = new Label();
            _roomPinLabel.UseMnemonic = false;
            _roomPinLabel.Text = "---";
            _roomPinLabel.Font = MakeFont("Consolas", 38.0f, FontStyle.Bold);
            _roomPinLabel.ForeColor = Theme.Gold;
            _roomPinLabel.BackColor = Theme.InputBg;
            _roomPinLabel.TextAlign = ContentAlignment.MiddleCenter;
            _roomPinLabel.Bounds = new Rectangle(S(6), S(4), S(224), S(76));
            pinPill.Controls.Add(_roomPinLabel);

            _roomCopyBtn = new RoundButton();
            _roomCopyBtn.Text = "Copy code";
            _roomCopyBtn.IsPrimary = true;
            _roomCopyBtn.CornerRadius = S(10);
            _roomCopyBtn.Font = MakeFont("Segoe UI", 11.5f, FontStyle.Bold);
            _roomCopyBtn.Bounds = new Rectangle(pinPill.Right + S(16), S(20), S(156), S(52));
            _roomCopyBtn.Click += delegate
            {
                OnCopyRoomPinClicked();
            };

            _roomShareLabel = new Label();
            _roomShareLabel.UseMnemonic = false;
            _roomShareLabel.Text = Program.RoomShareInstruction;
            _roomShareLabel.Font = MakeFont("Segoe UI", 9.5f, FontStyle.Regular);
            _roomShareLabel.ForeColor = Theme.TextPrimary;
            _roomShareLabel.BackColor = Theme.InsetBg;
            _roomShareLabel.Bounds = new Rectangle(0, S(100), rpInnerW, S(44));

            _roomStatusNote = new Label();
            _roomStatusNote.UseMnemonic = false;
            _roomStatusNote.Text = "Room stays up while the game is open (refreshes automatically).";
            _roomStatusNote.Font = MakeFont("Segoe UI", 8.5f, FontStyle.Regular);
            _roomStatusNote.ForeColor = Theme.TextMuted;
            _roomStatusNote.BackColor = Theme.InsetBg;
            _roomStatusNote.Bounds = new Rectangle(0, S(150), rpInnerW, S(34));

            _roomActiveBox.Controls.Add(pinPill);
            _roomActiveBox.Controls.Add(_roomCopyBtn);
            _roomActiveBox.Controls.Add(_roomShareLabel);
            _roomActiveBox.Controls.Add(_roomStatusNote);

            _roomPanel.Controls.Add(_roomEyebrowLabel);
            _roomPanel.Controls.Add(_roomCloseBtn);
            _roomPanel.Controls.Add(_roomLoadingBox);
            _roomPanel.Controls.Add(_roomActiveBox);

            friendCard.Controls.Add(friendEyebrow);
            friendCard.Controls.Add(friendTitle);
            friendCard.Controls.Add(joinPanel);
            friendCard.Controls.Add(_hostTile);
            friendCard.Controls.Add(_lanTile);
            friendCard.Controls.Add(_lobbyTile);
            friendCard.Controls.Add(_roomPanel);

            // BOTTOM SETTINGS BAR: Controller input backend toggle (SDL3 vs XInput)
            int barTop = padTop + cardH + S(12);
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
            int bPadX = S(32);

            if (_updateBannerVisible && _updateBannerCard != null)
            {
                int uTop = topY + S(10);
                int uH = S(44);
                _updateBannerCard.Bounds = new Rectangle(bPadX, uTop, ClientSize.Width - bPadX * 2, uH);
                int laterW = S(76);
                int nowW = S(112);
                int btnH = S(30);
                int btnY = (uH - btnH) / 2;
                int rightPad = S(10);
                int btnGap = S(8);
                _updateLaterBtn.Bounds = new Rectangle(_updateBannerCard.Width - rightPad - laterW, btnY, laterW, btnH);
                _updateNowBtn.Bounds = new Rectangle(_updateLaterBtn.Left - btnGap - nowW, btnY, nowW, btnH);
                _updateBannerText.Bounds = new Rectangle(S(16), 0, Math.Max(S(100), _updateNowBtn.Left - S(26)), uH);
                _updateBannerCard.Visible = true;
                topY = _updateBannerCard.Bottom;
            }
            else if (_updateBannerCard != null)
            {
                _updateBannerCard.Visible = false;
            }

            if (_bannerKind != BannerKind.None)
            {
                int bTop = topY + S(10);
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

            int footerH = S(32);
            if (_footerPanel != null)
            {
                _footerPanel.Bounds = new Rectangle(0, ClientSize.Height - footerH, ClientSize.Width, footerH);
            }

            int contentH = Math.Max(S(200), ClientSize.Height - footerH - topY);
            _contentHost.Bounds = new Rectangle(0, topY, ClientSize.Width, contentH);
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
            else if (kind == BannerKind.Warn)
            {
                _bannerCard.FillColor = Theme.WarnBg;
                _bannerCard.BorderColor = Theme.WarnBorder;
                _bannerText.BackColor = Theme.WarnBg;
                _bannerText.ForeColor = Theme.WarnText;
                _bannerDismissBtn.CustomFill = Theme.WarnBg;
                _bannerDismissBtn.CustomHover = Color.FromArgb(68, 55, 32);
                _bannerDismissBtn.CustomPressed = Theme.WarnBg;
                _bannerDismissBtn.CustomBorder = Theme.WarnBorder;
                _bannerDismissBtn.CustomForeColor = Theme.WarnText;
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
                                if (_pendingCliPlan.Mode == Program.PlayMode.Host)
                                {
                                    ShowHomePage();
                                    StartHostRoomFlow();
                                    return;
                                }

                                if (_pendingCliPlan.Mode == Program.PlayMode.JoinCode && !string.IsNullOrEmpty(_pendingCliPlan.RoomPin))
                                {
                                    ShowHomePage();
                                    _joinInput.InputText = _pendingCliPlan.RoomPin;
                                    StartJoinPinFlow(_pendingCliPlan.RoomPin);
                                    return;
                                }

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

            if (!string.IsNullOrEmpty(_activeRoomPin) &&
                string.Equals(detected, _activeRoomPin, StringComparison.Ordinal))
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

                string raw = Clipboard.GetText();
                string pin;
                string pasted = Program.TryExtractThreeDigitPin(raw, out pin)
                    ? pin
                    : Program.NormalizeJoinTarget(raw);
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
            if (_isJoinLookupInProgress)
            {
                return;
            }

            try
            {
                Program.LaunchPlan plan = Program.BuildLaunchPlan(Program.PlayMode.JoinCode, _joinInput.InputText);
                if (!string.IsNullOrEmpty(plan.RoomPin))
                {
                    StartJoinPinFlow(plan.RoomPin);
                }
                else
                {
                    TryLaunchFromUi(plan);
                }
            }
            catch (ArgumentException ex)
            {
                ShowBanner(BannerKind.Error, ex.Message);
                _joinInput.FocusInput();
            }
        }

        private void StartJoinPinFlow(string pin)
        {
            string mvc2Exe = Path.Combine(Program.InstallDir, "mvc2.exe");
            if (!File.Exists(mvc2Exe))
            {
                RefreshHomeState();
                ShowBanner(BannerKind.Error, "mvc2.exe was not found in " + Program.InstallDir + ". Click Install to set it up.");
                return;
            }

            _isJoinLookupInProgress = true;
            _joinButton.Enabled = false;
            _joinButton.Text = "...";
            _joinHintLabel.Text = "Looking up room " + pin + "...";
            _joinHintLabel.ForeColor = Theme.Gold;
            ClearBanner();

            ThreadPool.QueueUserWorkItem(delegate
            {
                Program.RoomLookupResult lookup = Program.ResolveRoomPin(pin);

                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;

                        _isJoinLookupInProgress = false;
                        _joinButton.Enabled = true;
                        _joinButton.Text = "Join";
                        _joinHintLabel.Text = DefaultJoinHintText;
                        _joinHintLabel.ForeColor = Theme.TextDim;

                        if (lookup.Status == Program.RoomLookupStatus.Ok)
                        {
                            try
                            {
                                Program.LaunchGame(mvc2Exe, Program.InstallDir, "--join " + lookup.Code);
                                ShowBanner(BannerKind.Success, "Joining room " + pin + " — launching Marvel vs. Capcom 2...");
                            }
                            catch (Exception launchEx)
                            {
                                ShowBanner(BannerKind.Error, "Could not launch Marvel vs. Capcom 2: " + launchEx.Message);
                            }
                        }
                        else if (lookup.Status == Program.RoomLookupStatus.NotFound)
                        {
                            ShowBanner(BannerKind.Error, Program.RoomNotFoundMessage);
                            _joinInput.FocusInput();
                        }
                        else
                        {
                            ShowBanner(BannerKind.Warn, Program.RoomServerUnreachableMessage);
                        }
                    });
                }
                catch
                {
                }
            });
        }

        private bool IsActiveHostRunning()
        {
            try
            {
                return _activeHostProcess != null && !_activeHostProcess.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private void OnHostTileClicked()
        {
            if (!string.IsNullOrEmpty(_activeRoomPin) && IsActiveHostRunning())
            {
                ShowRoomActivePanel(_activeRoomPin);
                return;
            }

            StartHostRoomFlow();
        }

        private void ShowRoomLoadingPanel()
        {
            _hostTile.Visible = false;
            _lanTile.Visible = false;
            _lobbyTile.Visible = false;

            _roomPanel.BorderColor = Theme.Gold;
            _roomEyebrowLabel.Text = "HOSTING A ROOM";
            _roomEyebrowLabel.ForeColor = Theme.Gold;
            _roomCloseBtn.Text = "Hide";
            _roomActiveBox.Visible = false;
            _roomLoadingBox.Visible = true;
            _roomLoadingTitle.Text = "Setting up room...";
            _roomLoadingDetail.Text = "Starting game and registering your 3-digit room code...";
            _roomLoadingBar.Marquee = true;
            _roomPanel.Visible = true;
            _roomPanel.Invalidate();
        }

        private void ShowRoomActivePanel(string pin)
        {
            _hostTile.Visible = false;
            _lanTile.Visible = false;
            _lobbyTile.Visible = false;

            _roomPanel.BorderColor = Theme.Gold;
            _roomEyebrowLabel.Text = "YOUR ROOM CODE";
            _roomEyebrowLabel.ForeColor = Theme.Gold;
            _roomCloseBtn.Text = "Hide";
            _roomLoadingBar.Marquee = false;
            _roomLoadingBox.Visible = false;
            _roomPinLabel.Text = pin;
            _roomCopyBtn.Text = "Copy code";
            _roomShareLabel.Text = Program.RoomShareInstruction;
            _roomStatusNote.Text = "Room stays up while the game is open (auto-refreshes every 5 min).";
            _roomActiveBox.Visible = true;
            _roomPanel.Visible = true;
            _roomPanel.Invalidate();
        }

        private void ShowRoomPreview(string samplePin)
        {
            _activeRoomPin = samplePin;
            ShowRoomActivePanel(samplePin);
        }

        private void HideRoomPanel()
        {
            if (_hostFlowCts != null)
            {
                try { _hostFlowCts.Cancel(); } catch { }
            }

            _roomLoadingBar.Marquee = false;
            _roomPanel.Visible = false;
            _hostTile.Visible = true;
            _lanTile.Visible = true;
            _lobbyTile.Visible = true;

            if (!string.IsNullOrEmpty(_activeRoomPin) && IsActiveHostRunning())
            {
                _hostTile.SubtitleText = "Room " + _activeRoomPin + " is live — click to view your 3-digit code.";
            }
            else
            {
                _hostTile.SubtitleText = DefaultHostTileSubtitle;
            }
            _hostTile.Invalidate();
        }

        private void OnCopyRoomPinClicked()
        {
            if (string.IsNullOrEmpty(_activeRoomPin))
            {
                return;
            }

            try
            {
                Clipboard.SetText(_activeRoomPin);
                _lastAutoClipboard = _activeRoomPin;
                _roomCopyBtn.Text = "✓ Copied!";

                if (_copyResetTimer == null)
                {
                    _copyResetTimer = new System.Windows.Forms.Timer();
                    _copyResetTimer.Interval = 2000;
                    _copyResetTimer.Tick += delegate
                    {
                        _copyResetTimer.Stop();
                        if (!IsDisposed && _roomCopyBtn != null)
                        {
                            _roomCopyBtn.Text = "Copy code";
                        }
                    };
                }
                _copyResetTimer.Stop();
                _copyResetTimer.Start();
            }
            catch (Exception ex)
            {
                ShowBanner(BannerKind.Error, "Could not copy room code: " + ex.Message);
            }
        }

        private void EnsureRoomWatchTimerRunning()
        {
            if (_roomWatchTimer == null)
            {
                _roomWatchTimer = new System.Windows.Forms.Timer();
                _roomWatchTimer.Interval = 2000;
                _roomWatchTimer.Tick += delegate
                {
                    OnRoomWatchTick();
                };
            }
            _roomWatchTimer.Start();
        }

        private void OnRoomWatchTick()
        {
            if (string.IsNullOrEmpty(_activeRoomPin) || string.IsNullOrEmpty(_activeRelayCode))
            {
                if (_roomWatchTimer != null)
                {
                    _roomWatchTimer.Stop();
                }
                return;
            }

            if (!IsActiveHostRunning())
            {
                if (_roomWatchTimer != null)
                {
                    _roomWatchTimer.Stop();
                }
                _activeRoomPin = null;
                _activeRelayCode = null;
                _hostTile.SubtitleText = DefaultHostTileSubtitle;
                _hostTile.Invalidate();

                if (_roomPanel.Visible && _roomActiveBox.Visible)
                {
                    _roomEyebrowLabel.Text = "ROOM ENDED";
                    _roomEyebrowLabel.ForeColor = Theme.TextMuted;
                    _roomPanel.BorderColor = Theme.Border;
                    _roomStatusNote.Text = "Game closed — click Hide and Host again to open a new room.";
                    _roomPanel.Invalidate();
                }
                return;
            }

            if (!_roomRefreshInFlight &&
                (DateTime.UtcNow - _lastRoomRefreshUtc).TotalMilliseconds >= Program.RoomRefreshIntervalMs)
            {
                _roomRefreshInFlight = true;
                string codeToRefresh = _activeRelayCode;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    Program.RoomRegisterResult refreshed = Program.RegisterRoomCode(codeToRefresh);
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed) return;
                            _roomRefreshInFlight = false;
                            _lastRoomRefreshUtc = DateTime.UtcNow;
                            if (refreshed.Success && !string.IsNullOrEmpty(refreshed.Pin))
                            {
                                _activeRoomPin = refreshed.Pin;
                                if (_roomPanel.Visible && _roomActiveBox.Visible)
                                {
                                    _roomPinLabel.Text = refreshed.Pin;
                                }
                            }
                        });
                    }
                    catch
                    {
                        _roomRefreshInFlight = false;
                    }
                });
            }
        }

        private void StartHostRoomFlow()
        {
            string mvc2Exe = Path.Combine(Program.InstallDir, "mvc2.exe");
            if (!File.Exists(mvc2Exe))
            {
                RefreshHomeState();
                ShowBanner(BannerKind.Error, "mvc2.exe was not found in " + Program.InstallDir + ". Click Install to set it up.");
                return;
            }

            ClearBanner();

            if (_hostFlowCts != null)
            {
                try { _hostFlowCts.Cancel(); } catch { }
                try { _hostFlowCts.Dispose(); } catch { }
                _hostFlowCts = null;
            }

            if (_activeHostProcess != null)
            {
                try { _activeHostProcess.Dispose(); } catch { }
                _activeHostProcess = null;
            }
            _activeRoomPin = null;
            _activeRelayCode = null;
            _hostTile.SubtitleText = DefaultHostTileSubtitle;

            Program.LogSnapshot preLog = Program.CaptureLogSnapshot(Program.InstallDir);
            Process hostProc;
            try
            {
                hostProc = Program.LaunchGame(
                    mvc2Exe,
                    Program.InstallDir,
                    "--host 7000",
                    Program.GetHostRelayEnvOverrides());
            }
            catch (Exception ex)
            {
                ShowBanner(BannerKind.Error, "Could not launch Marvel vs. Capcom 2: " + ex.Message);
                return;
            }

            _activeHostProcess = hostProc;
            ShowRoomLoadingPanel();

            _hostFlowCts = new CancellationTokenSource();
            CancellationToken token = _hostFlowCts.Token;

            Thread worker = new Thread((ThreadStart)delegate
            {
                string relayCode = null;
                bool processExitedEarly = false;
                var sw = Stopwatch.StartNew();

                while (!token.IsCancellationRequested && sw.ElapsedMilliseconds < Program.RoomPollTimeoutMs)
                {
                    relayCode = Program.TryReadRelayCodeFromLog(preLog);
                    if (!string.IsNullOrEmpty(relayCode))
                    {
                        break;
                    }

                    try
                    {
                        if (hostProc != null && hostProc.HasExited)
                        {
                            // One final log read in case it wrote right before exiting
                            relayCode = Program.TryReadRelayCodeFromLog(preLog);
                            processExitedEarly = string.IsNullOrEmpty(relayCode);
                            break;
                        }
                    }
                    catch
                    {
                    }

                    try
                    {
                        if (token.WaitHandle.WaitOne(Program.RoomPollIntervalMs))
                        {
                            break;
                        }
                    }
                    catch
                    {
                        break;
                    }
                }

                if (token.IsCancellationRequested)
                {
                    return;
                }

                if (processExitedEarly)
                {
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed) return;
                            HideRoomPanel();
                            ShowBanner(BannerKind.Info, "Game closed before a room code was ready.");
                        });
                    }
                    catch
                    {
                    }
                    return;
                }

                if (string.IsNullOrEmpty(relayCode))
                {
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (IsDisposed) return;
                            HideRoomPanel();
                            ShowBanner(BannerKind.Warn, Program.RoomServerUnreachableMessage);
                        });
                    }
                    catch
                    {
                    }
                    return;
                }

                Program.RoomRegisterResult reg = Program.RegisterRoomCode(relayCode);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;

                        if (reg.Success && !string.IsNullOrEmpty(reg.Pin))
                        {
                            _activeRelayCode = relayCode;
                            _activeRoomPin = reg.Pin;
                            _lastRoomRefreshUtc = DateTime.UtcNow;
                            _roomRefreshInFlight = false;
                            _hostTile.SubtitleText = "Room " + reg.Pin + " is live — click to view your 3-digit code.";
                            ShowRoomActivePanel(reg.Pin);
                            EnsureRoomWatchTimerRunning();
                        }
                        else
                        {
                            HideRoomPanel();
                            ShowBanner(BannerKind.Warn, Program.RoomServerUnreachableMessage);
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

        private void TryLaunchFromUi(Program.LaunchPlan plan)
        {
            if (plan == null)
            {
                return;
            }

            if (plan.Mode == Program.PlayMode.Host)
            {
                StartHostRoomFlow();
                return;
            }

            if (plan.Mode == Program.PlayMode.JoinCode && !string.IsNullOrEmpty(plan.RoomPin))
            {
                StartJoinPinFlow(plan.RoomPin);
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
