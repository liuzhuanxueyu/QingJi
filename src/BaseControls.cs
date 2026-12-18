using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingJi
{
    public class SoftForm : Form
    {
        public int CornerRadius = 18;
        public Color BorderColor = Palette.Line;
        public bool DrawBorder = true;
        public int ResizeBorder = 6;
        private bool _settingRegion;

        public SoftForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            ForeColor = Palette.Ink;
            Font = Fonts.Regular(9.5f);
            KeyPreview = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Native.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRoundedRegion();
            Invalidate();
        }

        protected void UpdateRoundedRegion()
        {
            if (_settingRegion || IsDisposed) return;
            if (Width <= 0 || Height <= 0) return;
            _settingRegion = true;
            try
            {
                Region old = Region;
                using (GraphicsPath p = Gfx.Round(new RectangleF(0, 0, Width, Height), Ui.S(CornerRadius)))
                    Region = new Region(p);
                if (old != null) old.Dispose();
            }
            finally { _settingRegion = false; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (DrawBorder)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Gfx.DrawRound(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Ui.S(CornerRadius), BorderColor, 1f);
            }
        }

        protected void BeginDrag()
        {
            Native.ReleaseCapture();
            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, new IntPtr(Native.HTCAPTION), IntPtr.Zero);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == Native.WM_NCHITTEST && ResizeBorder > 0 && WindowState == FormWindowState.Normal && (int)m.Result == 1)
            {
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point p = PointToClient(new Point(sx, sy));
                int b = Ui.S(ResizeBorder);
                bool left = p.X >= 0 && p.X <= b;
                bool right = p.X < Width && p.X >= Width - b;
                bool top = p.Y >= 0 && p.Y <= b;
                bool bottom = p.Y < Height && p.Y >= Height - b;
                if (top && left) m.Result = (IntPtr)13;
                else if (top && right) m.Result = (IntPtr)14;
                else if (bottom && left) m.Result = (IntPtr)16;
                else if (bottom && right) m.Result = (IntPtr)17;
                else if (left) m.Result = (IntPtr)10;
                else if (right) m.Result = (IntPtr)11;
                else if (top) m.Result = (IntPtr)12;
                else if (bottom) m.Result = (IntPtr)15;
            }
        }
    }

    public enum ButtonKind { Primary, Soft, White, Ghost, Danger, GhostDanger, AccentSoft }

    public class SoftButton : Control
    {
        private ButtonKind _kind = ButtonKind.Primary;
        private IconKind? _icon;
        private float _radius = 12f;
        private bool _bold = true;
        private float _padX = 16f;
        private bool _hover, _down;
        private float _iconSize = 15f;

        public ButtonKind Kind { get { return _kind; } set { _kind = value; Invalidate(); } }
        public IconKind? Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public float Radius { get { return _radius; } set { _radius = value; Invalidate(); } }
        public bool Bold { get { return _bold; } set { _bold = value; Invalidate(); } }
        public float PadX { get { return _padX; } set { _padX = value; } }
        public float IconSize { get { return _iconSize; } set { _iconSize = value; Invalidate(); } }

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        private Font BtnFont { get { return Fonts.F(9.5f, _bold ? FontStyle.Bold : FontStyle.Regular); } }

        public int PreferredWidth()
        {
            Size ts = TextRenderer.MeasureText(Text ?? "", BtnFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconW = _icon.HasValue ? Ui.S(_iconSize) + Ui.S(6) : 0;
            return ts.Width + iconW + Ui.S(_padX * 2f) + 2;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        private Color BgColor()
        {
            switch (_kind)
            {
                case ButtonKind.Primary:
                    return _down ? Color.FromArgb(0x3F, 0x77, 0x67) : (_hover ? Palette.MintDeep : Palette.MintDark);
                case ButtonKind.Soft:
                    return _down ? Color.FromArgb(0xEA, 0xF4, 0xEF) : (_hover ? Color.FromArgb(0xF5, 0xFA, 0xF7) : Color.White);
                case ButtonKind.White:
                    return _down ? Color.FromArgb(0xEA, 0xF5, 0xF0) : (_hover ? Color.FromArgb(0xF7, 0xFB, 0xF9) : Color.White);
                case ButtonKind.Ghost:
                    return _down ? Color.FromArgb(0xE3, 0xEF, 0xE9) : (_hover ? Color.FromArgb(0xEC, 0xF5, 0xF1) : Color.Transparent);
                case ButtonKind.Danger:
                    return _down ? Color.FromArgb(0xB3, 0x57, 0x50) : (_hover ? Palette.DangerDark : Palette.Danger);
                case ButtonKind.GhostDanger:
                    return _down ? Color.FromArgb(0xF6, 0xDA, 0xD7) : (_hover ? Palette.DangerWash : Color.Transparent);
                case ButtonKind.AccentSoft:
                    return _down ? Color.FromArgb(0xD2, 0xE9, 0xDF) : (_hover ? Color.FromArgb(0xDF, 0xF0, 0xE9) : Palette.MintWash);
            }
            return Palette.MintDark;
        }

        private Color FgColor()
        {
            switch (_kind)
            {
                case ButtonKind.Primary: return Color.White;
                case ButtonKind.Danger: return Color.White;
                case ButtonKind.Ghost: return Palette.InkSoft;
                case ButtonKind.GhostDanger: return Palette.DangerDark;
                case ButtonKind.White: return Palette.Ink;
                case ButtonKind.AccentSoft: return Palette.MintDeep;
                default: return Palette.Ink;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float rad = _radius < 0 ? r.Height / 2f : Ui.S(_radius);
            if (rad > r.Height / 2f) rad = r.Height / 2f;
            Color bg = BgColor();
            if (bg.A > 0) Gfx.FillRound(g, r, rad, bg);
            switch (_kind)
            {
                case ButtonKind.Soft:
                    Gfx.DrawRound(g, r, rad, _hover ? Color.FromArgb(0xD2, 0xE4, 0xDB) : Palette.Line, 1f);
                    break;
                case ButtonKind.White:
                    Gfx.DrawRound(g, r, rad, _hover ? Color.FromArgb(0xE3, 0xEF, 0xE9) : Color.FromArgb(0xEC, 0xF3, 0xEF), 1f);
                    break;
            }
            Color fg = FgColor();
            if (!Enabled) fg = Gfx.Alpha(fg, 110);
            Font font = BtnFont;
            string txt = Text ?? "";
            Size ts = TextRenderer.MeasureText(txt, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconW = _icon.HasValue ? Ui.S(_iconSize) + (txt.Length > 0 ? Ui.S(6) : 0) : 0;
            int totalW = iconW + ts.Width;
            float startX = (Width - totalW) / 2f;
            if (_icon.HasValue)
            {
                float isz = Ui.S(_iconSize);
                RectangleF ir = new RectangleF(startX, (Height - isz) / 2f, isz, isz);
                Icons.Draw(g, _icon.Value, ir, fg, Ui.Sf(1.8f));
            }
            if (txt.Length > 0)
            {
                Rectangle textRect = new Rectangle((int)Math.Round(startX + iconW), 0, ts.Width + 2, Height);
                TextRenderer.DrawText(g, txt, font, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }

    public class IconButton : Control
    {
        private IconKind _icon = IconKind.Close;
        private float _iconSize = 18f;
        private bool _selected;
        private bool _hover, _down;
        private bool _showTintDot;
        private Color _tintColor = Palette.Mint;

        public IconKind Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public float IconSize { get { return _iconSize; } set { _iconSize = value; Invalidate(); } }
        public bool Selected { get { return _selected; } set { _selected = value; Invalidate(); } }
        public bool DangerHover = false;
        public bool ShowTintDot { get { return _showTintDot; } set { _showTintDot = value; Invalidate(); } }
        public Color TintColor { get { return _tintColor; } set { _tintColor = value; Invalidate(); } }
        public Color IconColor = Palette.InkSoft;
        public Color SelectedIconColor = Palette.MintDark;
        public Color HoverBack = Palette.MintWash;
        public Color SelectedBack = Color.Transparent;
        public Color DangerHoverBack = Palette.DangerWash;
        public float Stroke = 1.7f;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);
            RectangleF bg = new RectangleF(Ui.S(1f), Ui.S(1f), Width - Ui.S(2f), Height - Ui.S(2f));
            Color back = Color.Transparent;
            if (_selected && SelectedBack.A > 0) back = SelectedBack;
            if (_hover || _down)
            {
                if (DangerHover) back = DangerHoverBack;
                else back = HoverBack;
            }
            if (back.A > 0)
            {
                using (SolidBrush sb = new SolidBrush(back))
                    g.FillEllipse(sb, bg);
            }
            if (_showTintDot)
            {
                float sz = Ui.Sf(13f);
                RectangleF dr = new RectangleF((Width - sz) / 2f, (Height - sz) / 2f, sz, sz);
                using (SolidBrush sb = new SolidBrush(_tintColor)) g.FillEllipse(sb, dr);
                using (Pen p = new Pen(Color.FromArgb(255, 255, 255), Ui.Sf(1.8f))) g.DrawEllipse(p, dr.X + 1, dr.Y + 1, dr.Width - 2, dr.Height - 2);
                using (Pen p = new Pen(Gfx.Alpha(Palette.Ink, 55), 1f)) g.DrawEllipse(p, dr);
            }
            else
            {
                Color ic = _selected ? SelectedIconColor : IconColor;
                if (DangerHover && _hover) ic = Palette.DangerDark;
                float isz = Ui.Sf(_iconSize);
                RectangleF ir = new RectangleF((Width - isz) / 2f, (Height - isz) / 2f, isz, isz);
                Icons.Draw(g, _icon, ir, ic, Ui.Sf(Stroke));
            }
        }
    }

    public enum FormatKind { Bold, Italic, Underline, Bullet }

    public class FormatButton : Control
    {
        private FormatKind _kind;
        private bool _selected;
        private bool _hover, _down;

        public FormatKind Kind { get { return _kind; } set { _kind = value; Invalidate(); } }
        public bool Selected { get { return _selected; } set { if (_selected != value) { _selected = value; Invalidate(); } } }
        public Color HoverBack = Palette.MintWash;
        public Color SelectedBack = Palette.MintSoft;
        public Color SelectedColor = Palette.MintDeep;
        public Color NormalColor = Palette.InkSoft;

        public FormatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            TabStop = false;
            Cursor = Cursors.Hand;
        }

        public void ApplyBack(Color back, Color hover, Color selected)
        {
            BackColor = back; HoverBack = hover; SelectedBack = selected; Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            if (_selected) Gfx.FillRound(g, r, Ui.S(8f), SelectedBack);
            else if (_hover) Gfx.FillRound(g, r, Ui.S(8f), HoverBack);
            Color c = _selected ? SelectedColor : NormalColor;
            RectangleF glyph = new RectangleF(0, 0, Width, Height);
            if (_kind == FormatKind.Bold)
            {
                TextRenderer.DrawText(g, "B", Fonts.Bold(10.5f), Rectangle.Round(glyph), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else if (_kind == FormatKind.Italic)
            {
                TextRenderer.DrawText(g, "I", Fonts.F(10.5f, FontStyle.Italic | FontStyle.Bold), Rectangle.Round(glyph), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else if (_kind == FormatKind.Underline)
            {
                Rectangle tr = new Rectangle(0, -Ui.S(1f), Width, Height);
                TextRenderer.DrawText(g, "U", Fonts.Regular(10f), tr, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                float lw = Ui.Sf(10f);
                using (Pen p = new Pen(c, Ui.Sf(1.6f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, (Width - lw) / 2f, Height / 2f + Ui.Sf(6.5f), (Width + lw) / 2f, Height / 2f + Ui.Sf(6.5f));
                }
            }
            else
            {
                using (Pen p = new Pen(c, Ui.Sf(1.6f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    float cx = Width / 2f;
                    float[] ys = new float[] { -Ui.Sf(5.5f), 0f, Ui.Sf(5.5f) };
                    foreach (float dy in ys)
                    {
                        g.DrawLine(p, cx - Ui.Sf(7f), cx + dy, cx + Ui.Sf(7.5f), cx + dy);
                    }
                    using (SolidBrush sb = new SolidBrush(c))
                    {
                        foreach (float dy in ys)
                            g.FillEllipse(sb, cx - Ui.Sf(10.5f), cx + dy - Ui.Sf(1.4f), Ui.Sf(2.8f), Ui.Sf(2.8f));
                    }
                }
            }
        }
    }

    public class SearchBox : Control
    {
        private readonly TextBox _box;
        private string _placeholder = "搜索便签…";
        private bool _clearHover;

        public SearchBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.SidebarBg;
            TabStop = false;
            Cursor = Cursors.IBeam;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Color.FromArgb(0xF1, 0xF7, 0xF3);
            _box.ForeColor = Palette.Ink;
            _box.Font = Fonts.Regular(9.5f);
            _box.TextChanged += delegate { PositionBox(); OnTextChanged(EventArgs.Empty); Invalidate(); };
            _box.GotFocus += delegate { Invalidate(); };
            _box.LostFocus += delegate { Invalidate(); };
            Controls.Add(_box);
        }

        public string Placeholder
        {
            get { return _placeholder; }
            set { _placeholder = value ?? ""; Native.SetCueBanner(_box.Handle, _placeholder); }
        }

        public override string Text
        {
            get { return _box.Text; }
            set { _box.Text = value ?? ""; }
        }

        public void FocusInput()
        {
            _box.Focus();
            _box.SelectAll();
        }

        public void ClearText()
        {
            _box.Text = "";
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetCueBanner(_box.Handle, _placeholder);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionBox();
        }

        private void PositionBox()
        {
            if (_box == null) return;
            int x = Ui.S(35f);
            int right = Ui.S(_box.TextLength > 0 ? 31f : 12f);
            int w = Math.Max(Ui.S(40f), Width - x - right);
            _box.SetBounds(x, Math.Max(0, (Height - _box.Height) / 2), w, _box.Height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool ch = _box.TextLength > 0 && e.X >= Width - Ui.S(31f);
            if (ch != _clearHover) { _clearHover = ch; Invalidate(); }
            Cursor = ch ? Cursors.Hand : Cursors.IBeam;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _clearHover = false; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_box.TextLength > 0 && e.X >= Width - Ui.S(31f))
                {
                    _box.Text = "";
                    _box.Focus();
                    return;
                }
                _box.Focus();
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Gfx.FillRound(g, r, Ui.S(13f), Color.FromArgb(0xF1, 0xF7, 0xF3));
            bool focused = _box.Focused;
            Gfx.DrawRound(g, r, Ui.S(13f), focused ? Color.FromArgb(0x9A, 0xCB, 0xBB) : Palette.Line, focused ? Ui.Sf(1.5f) : 1f);
            float isz = Ui.Sf(16f);
            RectangleF ir = new RectangleF(Ui.Sf(12f), (Height - isz) / 2f, isz, isz);
            Icons.Draw(g, IconKind.Search, ir, focused ? Palette.MintDark : Palette.Muted, Ui.Sf(1.8f));
            if (_box.TextLength > 0)
            {
                float cx = Width - Ui.Sf(17f);
                float cy = Height / 2f;
                if (_clearHover)
                {
                    using (SolidBrush sb = new SolidBrush(Palette.MintSoft)) g.FillEllipse(sb, cx - Ui.Sf(9f), cy - Ui.Sf(9f), Ui.Sf(18f), Ui.Sf(18f));
                }
                Icons.Draw(g, IconKind.Close, new RectangleF(cx - Ui.Sf(5f), cy - Ui.Sf(5f), Ui.Sf(10f), Ui.Sf(10f)), Palette.InkSoft, Ui.Sf(1.7f));
            }
        }
    }

    public class ToastForm : SoftForm
    {
        private string _text = "";
        private Action _onClick;
        private readonly Timer _life = new Timer();
        private readonly Timer _fade = new Timer();
        private bool _reallyClose;

        public ToastForm()
        {
            CornerRadius = 14;
            ResizeBorder = 0;
            DrawBorder = false;
            TopMost = true;
            BackColor = Color.FromArgb(0x2F, 0x45, 0x3E);
            ShowInTaskbar = false;
            _life.Interval = 2300;
            _life.Tick += delegate { _life.Stop(); _fade.Start(); };
            _fade.Interval = 24;
            _fade.Tick += delegate
            {
                Opacity -= 0.09;
                if (Opacity <= 0.03) { _fade.Stop(); Hide(); }
            };
            Cursor = Cursors.Hand;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void ShowMessage(string text, Action onClick)
        {
            _text = text ?? "";
            _onClick = onClick;
            _life.Stop(); _fade.Stop();
            Size ts = TextRenderer.MeasureText(_text, Fonts.Regular(9.2f), new Size(Ui.S(400f), Ui.S(100f)), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int w = Math.Max(Ui.S(232f), Math.Min(Ui.S(480f), ts.Width + Ui.S(68f)));
            int h = Ui.S(46f);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(w, h);
            Location = new Point(wa.Right - w - Ui.S(20f), wa.Bottom - h - Ui.S(20f));
            Opacity = 1.0;
            UpdateRoundedRegion();
            if (!Visible) Show();
            else { BringToFront(); Invalidate(); }
            _life.Start();
        }

        public void HideNow()
        {
            _life.Stop(); _fade.Stop(); Hide();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            Action a = _onClick;
            HideNow();
            if (a != null) { try { a(); } catch { } }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_reallyClose) { e.Cancel = true; HideNow(); return; }
            base.OnFormClosing(e);
        }

        public void ForceClose()
        {
            _reallyClose = true;
            _life.Stop(); _fade.Stop();
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float isz = Ui.Sf(19f);
            RectangleF cr = new RectangleF(Ui.Sf(15f), (Height - isz) / 2f, isz, isz);
            using (SolidBrush sb = new SolidBrush(Palette.Mint)) g.FillEllipse(sb, cr);
            Icons.Draw(g, IconKind.Check, new RectangleF(cr.X + Ui.Sf(4f), cr.Y + Ui.Sf(4f), cr.Width - Ui.Sf(8f), cr.Height - Ui.Sf(8f)), Color.White, Ui.Sf(2.0f));
            Rectangle tr = new Rectangle(Ui.S(43f), 0, Width - Ui.S(58f), Height);
            TextRenderer.DrawText(g, _text, Fonts.Regular(9.2f), tr, Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    public class ConfirmDialog : SoftForm
    {
        private string _titleText;
        private string _messageText;
        private SoftButton _cancel;
        private SoftButton _ok;
        private int _messageH;
        public bool Confirmed;

        private ConfirmDialog(string title, string message, string okText, bool danger, bool showCancel)
        {
            CornerRadius = 18;
            ResizeBorder = 0;
            BackColor = Color.FromArgb(0xFF, 0xFD, 0xFA);
            BorderColor = Palette.Line;
            _titleText = title ?? "";
            _messageText = message ?? "";
            int w = Ui.S(386f);
            Font mf = Fonts.Regular(9.5f);
            _messageH = TextRenderer.MeasureText(_messageText, mf, new Size(w - Ui.S(50f), Ui.S(400f)), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            int h = Ui.S(24f + 30f + 8f) + _messageH + Ui.S(22f + 38f + 20f);
            if (h < Ui.S(190f)) h = Ui.S(190f);
            Size = new Size(w, h);
            int btnY = h - Ui.S(20f) - Ui.S(38f);
            _ok = new SoftButton();
            _ok.Kind = danger ? ButtonKind.Danger : ButtonKind.Primary;
            _ok.Text = okText ?? "确定";
            _ok.Radius = 12f;
            _ok.Font = Fonts.Regular(9.5f);
            _ok.Size = new Size(Math.Max(Ui.S(92f), _ok.PreferredWidth() + Ui.S(6f)), Ui.S(38f));
            _ok.Location = new Point(w - Ui.S(24f) - _ok.Width, btnY);
            _ok.Click += delegate { Confirmed = true; Close(); };
            Controls.Add(_ok);
            if (showCancel)
            {
                _cancel = new SoftButton();
                _cancel.Kind = ButtonKind.Soft;
                _cancel.Text = "取消";
                _cancel.Radius = 12f;
                _cancel.Bold = false;
                _cancel.Size = new Size(Ui.S(84f), Ui.S(38f));
                _cancel.Location = new Point(_ok.Left - Ui.S(10f) - _cancel.Width, btnY);
                _cancel.Click += delegate { Confirmed = false; Close(); };
                Controls.Add(_cancel);
            }
        }

        private static Point CenterOnOwner(IWin32Window owner, Size size)
        {
            Rectangle wa;
            Rectangle ob;
            if (owner is Form)
            {
                Form f = (Form)owner;
                ob = f.Bounds;
                wa = Screen.FromRectangle(ob).WorkingArea;
            }
            else if (owner is Control)
            {
                Control c = (Control)owner;
                ob = c.RectangleToScreen(c.ClientRectangle);
                wa = Screen.FromRectangle(ob).WorkingArea;
            }
            else
            {
                wa = Screen.PrimaryScreen.WorkingArea;
                ob = wa;
            }
            int x = ob.X + (ob.Width - size.Width) / 2;
            int y = ob.Y + (ob.Height - size.Height) / 2;
            if (x < wa.Left + 8) x = wa.Left + 8;
            if (x + size.Width > wa.Right - 8) x = wa.Right - 8 - size.Width;
            if (y < wa.Top + 8) y = wa.Top + 8;
            if (y + size.Height > wa.Bottom - 8) y = wa.Bottom - 8 - size.Height;
            return new Point(x, y);
        }

        public static bool Confirm(IWin32Window owner, string title, string message, string okText, bool danger)
        {
            using (ConfirmDialog d = new ConfirmDialog(title, message, okText, danger, true))
            {
                Form of = owner as Form;
                if (of != null) d.TopMost = of.TopMost;
                d.Location = CenterOnOwner(owner, d.Size);
                d.ShowDialog(owner);
                return d.Confirmed;
            }
        }

        public static void Alert(IWin32Window owner, string title, string message)
        {
            using (ConfirmDialog d = new ConfirmDialog(title, message, "知道了", false, false))
            {
                Form of = owner as Form;
                if (of != null) d.TopMost = of.TopMost;
                d.Location = CenterOnOwner(owner, d.Size);
                d.ShowDialog(owner);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { Confirmed = false; Close(); }
            else if (e.KeyCode == Keys.Enter) { Confirmed = true; Close(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < Ui.S(52f)) BeginDrag();
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TextRenderer.DrawText(g, _titleText, Fonts.Bold(12.5f), new Rectangle(Ui.S(24f), Ui.S(22f), Width - Ui.S(48f), Ui.S(30f)), Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, _messageText, Fonts.Regular(9.5f), new Rectangle(Ui.S(24f), Ui.S(62f), Width - Ui.S(50f), _messageH + Ui.S(4f)), Palette.InkSoft,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            base.OnPaint(e);
        }
    }

    public class PastelMenuRenderer : ToolStripProfessionalRenderer
    {
        public PastelMenuRenderer() : base(new PastelColorTable()) { RoundedEdges = true; }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Rectangle r = new Rectangle(Ui.S(4f), 1, e.Item.Width - Ui.S(8f), e.Item.Height - 2);
            if (e.Item.Selected && e.Item.Enabled)
            {
                using (GraphicsPath p = Gfx.Round(r, Ui.S(8f)))
                using (SolidBrush b = new SolidBrush(Palette.MintWash))
                    e.Graphics.FillPath(b, p);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? (e.Item.Selected ? Palette.MintDeep : Palette.Ink) : Palette.Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen p = new Pen(Palette.Line, 1f))
            {
                int y = e.Item.Height / 2;
                e.Graphics.DrawLine(p, Ui.S(12f), y, e.Item.Width - Ui.S(12f), y);
            }
        }
    }

    public class PastelColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.White; } }
        public override Color MenuBorder { get { return Palette.Line; } }
        public override Color MenuItemBorder { get { return Palette.MintWash; } }
        public override Color MenuItemSelected { get { return Palette.MintWash; } }
        public override Color ImageMarginGradientBegin { get { return Color.White; } }
        public override Color ImageMarginGradientMiddle { get { return Color.White; } }
        public override Color ImageMarginGradientEnd { get { return Color.White; } }
        public override Color SeparatorDark { get { return Palette.Line; } }
        public override Color SeparatorLight { get { return Palette.Line; } }
    }

    public static class MenuUtil
    {
        public static void Style(ContextMenuStrip menu)
        {
            menu.Renderer = new PastelMenuRenderer();
            menu.BackColor = Color.White;
            menu.ForeColor = Palette.Ink;
            menu.Font = Fonts.Regular(9.3f);
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Padding = new Padding(Ui.S(4f), Ui.S(5f), Ui.S(4f), Ui.S(5f));
            menu.DropShadowEnabled = true;
        }

        public static ToolStripMenuItem Item(string text, EventHandler onClick, bool bold)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.Padding = new Padding(Ui.S(8f), Ui.S(5f), Ui.S(14f), Ui.S(5f));
            it.Font = Fonts.F(9.3f, bold ? FontStyle.Bold : FontStyle.Regular);
            it.ForeColor = Palette.Ink;
            if (onClick != null) it.Click += onClick;
            return it;
        }
    }
}