using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingJi
{
    // ============================================================
    //  Sidebar notes list (custom drawn + slim scrollbar)
    // ============================================================
    public class NoteListView : Control
    {
        private List<NoteMeta> _notes = new List<NoteMeta>();
        private HashSet<string> _openIds = new HashSet<string>();
        private readonly ThumbCache _thumbs;
        private float _scroll;
        private int _hover = -1;
        private bool _scrollbarHover;
        private bool _dragging;
        private float _dragStartY;
        private float _dragStartScroll;

        public string EmptyTitle = "还没有便签";
        public string EmptySubtitle = "点下方按钮，新建第一张小窗";
        public event Action<string> NoteActivated;
        public event Action<string, Point> NoteContextRequested;
        public event Action<Point> BlankContextRequested;

        public NoteListView(ThumbCache thumbs)
        {
            _thumbs = thumbs;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.SidebarBg;
            TabStop = false;
        }

        private int PadX { get { return Ui.S(12f); } }
        private int PadTop { get { return Ui.S(2f); } }
        private int CardH { get { return Ui.S(90f); } }
        private int Gap { get { return Ui.S(10f); } }
        private int BottomPad { get { return Ui.S(10f); } }

        private float ContentHeight
        {
            get
            {
                if (_notes.Count == 0) return 0;
                return PadTop + _notes.Count * CardH + (_notes.Count - 1) * Gap + BottomPad;
            }
        }

        private float MaxScroll { get { return Math.Max(0f, ContentHeight - Height); } }

        public void SetNotes(List<NoteMeta> notes, HashSet<string> openIds)
        {
            _notes = notes ?? new List<NoteMeta>();
            _openIds = openIds ?? new HashSet<string>();
            _hover = -1;
            if (_scroll > MaxScroll) _scroll = MaxScroll;
            if (_scroll < 0) _scroll = 0;
            Invalidate();
        }

        public void SetOpenIds(HashSet<string> openIds)
        {
            _openIds = openIds ?? new HashSet<string>();
            Invalidate();
        }

        public void ScrollBy(float delta)
        {
            if (MaxScroll <= 0) return;
            _scroll = Math.Max(0f, Math.Min(MaxScroll, _scroll + delta));
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_scroll > MaxScroll) _scroll = MaxScroll;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollBy(-e.Delta * Ui.Sf(74f) / 120f);
            base.OnMouseWheel(e);
        }

        private RectangleF CardRect(int i)
        {
            return new RectangleF(PadX, PadTop + i * (CardH + Gap) - _scroll, Width - PadX * 2, CardH);
        }

        private int HitIndex(Point p)
        {
            if (p.X < PadX || p.X > Width - PadX) return -1;
            float y = p.Y + _scroll - PadTop;
            if (y < 0) return -1;
            float cell = CardH + Gap;
            int i = (int)(y / cell);
            if (i < 0 || i >= _notes.Count) return -1;
            float within = y - i * cell;
            if (within > CardH) return -1;
            return i;
        }

        private void GetScrollMetrics(out float trackX, out float trackY, out float trackW, out float thumbH, out float thumbY)
        {
            trackX = Width - Ui.Sf(8f);
            trackY = Ui.Sf(3f);
            float trackH = Height - Ui.Sf(6f);
            trackW = Ui.Sf(4f);
            float ch = ContentHeight;
            thumbH = ch > 0 ? Math.Max(Ui.Sf(34f), trackH * Height / ch) : trackH;
            if (thumbH > trackH) thumbH = trackH;
            float ms = MaxScroll;
            thumbY = trackY + (trackH - thumbH) * (ms > 0 ? (_scroll / ms) : 0f);
        }

        private bool IsOnThumb(Point p)
        {
            if (MaxScroll <= 0) return false;
            if (p.X < Width - Ui.Sf(16f)) return false;
            float tx, ty, tw, th, thy;
            GetScrollMetrics(out tx, out ty, out tw, out th, out thy);
            return p.Y >= ty && p.Y <= ty + th;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                float tx, ty, tw, th, thy;
                GetScrollMetrics(out tx, out ty, out tw, out th, out thy);
                float trackH = Height - Ui.Sf(6f);
                float range = Math.Max(1f, trackH - th);
                float dy = e.Y - _dragStartY;
                _scroll = Math.Max(0f, Math.Min(MaxScroll, _dragStartScroll + dy * MaxScroll / range));
                Invalidate();
                return;
            }
            int idx = HitIndex(e.Location);
            bool sbHover = MaxScroll > 0 && e.X >= Width - Ui.Sf(16f);
            if (idx != _hover || sbHover != _scrollbarHover)
            {
                _hover = idx;
                _scrollbarHover = sbHover;
                Invalidate();
            }
            Cursor = (idx >= 0 || IsOnThumb(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_dragging && (_hover != -1 || _scrollbarHover))
            {
                _hover = -1;
                _scrollbarHover = false;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                if (IsOnThumb(e.Location))
                {
                    _dragging = true;
                    _dragStartY = e.Y;
                    _dragStartScroll = _scroll;
                    Capture = true;
                    return;
                }
                if (MaxScroll > 0 && e.X >= Width - Ui.Sf(16f))
                {
                    float tx, ty, tw, th, thy;
                    GetScrollMetrics(out tx, out ty, out tw, out th, out thy);
                    if (e.Y > thy + th) ScrollBy(Height * 0.82f);
                    else if (e.Y < thy) ScrollBy(-Height * 0.82f);
                    return;
                }
                int idx = HitIndex(e.Location);
                if (idx >= 0)
                {
                    Action<string> h = NoteActivated;
                    if (h != null) h(_notes[idx].Id);
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                int idx = HitIndex(e.Location);
                if (idx >= 0)
                {
                    Action<string, Point> h = NoteContextRequested;
                    if (h != null) h(_notes[idx].Id, Cursor.Position);
                }
                else
                {
                    Action<Point> h = BlankContextRequested;
                    if (h != null) h(Cursor.Position);
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            if (_notes.Count == 0)
            {
                DrawEmpty(g);
                return;
            }

            for (int i = 0; i < _notes.Count; i++)
            {
                RectangleF r = CardRect(i);
                if (r.Bottom < -Ui.Sf(12f)) continue;
                if (r.Top > Height + Ui.Sf(12f)) break;
                DrawCard(g, i, r);
            }

            if (MaxScroll > 0)
            {
                float tx, ty, tw, th, thy;
                GetScrollMetrics(out tx, out ty, out tw, out th, out thy);
                bool active = _scrollbarHover || _dragging;
                Gfx.FillRound(g, new RectangleF(tx, ty, tw, Height - Ui.Sf(6f)), tw / 2f, Color.FromArgb(active ? 18 : 8, Palette.MintDeep));
                Gfx.FillRound(g, new RectangleF(tx, thy, tw, th), tw / 2f, active ? Color.FromArgb(0xAF, 0xC8, 0xBD) : Color.FromArgb(0xCF, 0xDD, 0xD6));
            }
        }

        private void DrawEmpty(Graphics g)
        {
            float cx = Width / 2f;
            float cy = Math.Min(Height * 0.30f, Ui.Sf(128f));
            float d = Ui.Sf(66f);
            using (SolidBrush b = new SolidBrush(Palette.MintWash)) g.FillEllipse(b, cx - d / 2f, cy - d / 2f, d, d);
            float ls = Ui.Sf(28f);
            Icons.Draw(g, IconKind.Leaf, new RectangleF(cx - ls / 2f, cy - ls / 2f, ls, ls), Palette.Mint, Ui.Sf(1.7f));
            Rectangle tr = new Rectangle(0, (int)(cy + d / 2f + Ui.Sf(12f)), Width, (int)Ui.Sf(24f));
            TextRenderer.DrawText(g, EmptyTitle, Fonts.Bold(10.2f), tr, Palette.InkSoft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            Rectangle sr = new Rectangle(Ui.S(24f), (int)(cy + d / 2f + Ui.Sf(38f)), Width - Ui.S(48f), (int)Ui.Sf(40f));
            TextRenderer.DrawText(g, EmptySubtitle, Fonts.Regular(8.8f), sr, Palette.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        private void DrawCard(Graphics g, int i, RectangleF r)
        {
            NoteMeta m = _notes[i];
            bool open = _openIds.Contains(m.Id);
            bool hover = i == _hover;
            Color back = open ? Color.FromArgb(0xEE, 0xF7, 0xF2) : (hover ? Color.FromArgb(0xF5, 0xFA, 0xF7) : Color.White);
            Color border = open ? Color.FromArgb(0xC3, 0xE0, 0xD4) : (hover ? Color.FromArgb(0xD7, 0xE7, 0xDF) : Color.FromArgb(0xEA, 0xF0, 0xEC));
            float rad = Ui.Sf(14f);
            if (hover) Gfx.Shadow(g, r, rad, Ui.Sf(1.5f), 2, 16, Color.FromArgb(0x3E, 0x67, 0x59));
            Gfx.FillRound(g, r, rad, back);
            Gfx.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), rad, border, 1f);

            float padL = Ui.Sf(14f), padR = Ui.Sf(14f);
            float thumbSz = Ui.Sf(46f);
            float thumbX = r.Right - padR - thumbSz;
            float thumbY = r.Y + Ui.Sf(11f);
            Image thumb = null;
            if (m.Images != null && m.Images.Count > 0 && _thumbs != null) thumb = _thumbs.Get(m.Images[0].RelPath);
            bool hasThumb = thumb != null;
            float textRight = r.Right - padR - (hasThumb ? (thumbSz + Ui.Sf(10f)) : 0f);
            if (hasThumb)
            {
                Gfx.DrawImageCover(g, thumb, new RectangleF(thumbX, thumbY, thumbSz, thumbSz), Ui.Sf(10f));
                Gfx.DrawRound(g, new RectangleF(thumbX + 0.5f, thumbY + 0.5f, thumbSz - 1f, thumbSz - 1f), Ui.Sf(10f), Color.FromArgb(26, Palette.Ink), 1f);
            }

            float textW = Math.Max(Ui.Sf(40f), textRight - (r.X + padL));
            Rectangle titleR = new Rectangle((int)(r.X + padL), (int)(r.Y + Ui.Sf(9f)), (int)textW, (int)Ui.Sf(22f));
            TextRenderer.DrawText(g, m.DisplayTitle, Fonts.Bold(10.2f), titleR, Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string preview = m.Preview;
            bool blank = string.IsNullOrEmpty(preview);
            if (blank) preview = "空白便签";
            string wrapped = TextUtil.WrapLines(preview, Fonts.Regular(8.7f), (int)textW, 2);
            Rectangle prevR = new Rectangle((int)(r.X + padL), (int)(r.Y + Ui.Sf(32f)), (int)textW, (int)Ui.Sf(32f));
            TextRenderer.DrawText(g, wrapped, Fonts.Regular(8.7f), prevR, blank ? Palette.Muted : Palette.InkSoft,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);

            // Footer
            float footY = r.Y + Ui.Sf(65f);
            float footH = Ui.Sf(18f);
            float fx = r.X + padL;
            if (m.Pinned)
            {
                Icons.Draw(g, IconKind.PinFilled, new RectangleF(fx, footY + (footH - Ui.Sf(12f)) / 2f, Ui.Sf(12f), Ui.Sf(12f)), Color.FromArgb(0xBF, 0x99, 0x50), Ui.Sf(1.2f));
                fx += Ui.Sf(17f);
            }
            Rectangle footLeft = new Rectangle((int)fx, (int)footY, (int)(textRight - fx), (int)footH);
            TextRenderer.DrawText(g, TextUtil.FriendlyTime(m.UpdatedMs), Fonts.Regular(8.3f), footLeft, Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (m.Images != null && m.Images.Count > 0)
            {
                string cnt = m.Images.Count.ToString();
                int cw = TextRenderer.MeasureText(cnt, Fonts.Regular(8.3f), new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                float total = Ui.Sf(12f) + Ui.Sf(4f) + cw;
                float bx = r.Right - padR - total;
                Icons.Draw(g, IconKind.Image, new RectangleF(bx, footY + (footH - Ui.Sf(12f)) / 2f, Ui.Sf(12f), Ui.Sf(12f)), Palette.Muted, Ui.Sf(1.5f));
                TextRenderer.DrawText(g, cnt, Fonts.Regular(8.3f), new Rectangle((int)(bx + Ui.Sf(16f)), (int)footY, cw + 4, (int)footH), Palette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }

    // ============================================================
    //  Hero banner on the dashboard
    // ============================================================
    public class HeroBanner : Control
    {
        private readonly SoftButton _btnNew;
        private readonly SoftButton _btnQuick;
        public event Action NewNoteRequested;
        public event Action QuickCaptureRequested;

        public HeroBanner()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            TabStop = false;

            _btnNew = new SoftButton();
            _btnNew.Text = "新建便签小窗";
            _btnNew.Icon = IconKind.Plus;
            _btnNew.Kind = ButtonKind.Primary;
            _btnNew.Radius = -1f;
            _btnNew.IconSize = 14f;
            _btnNew.Click += delegate { Action h = NewNoteRequested; if (h != null) h(); };
            Controls.Add(_btnNew);

            _btnQuick = new SoftButton();
            _btnQuick.Text = "快速记一笔";
            _btnQuick.Icon = IconKind.Spark;
            _btnQuick.Kind = ButtonKind.White;
            _btnQuick.Radius = -1f;
            _btnQuick.Bold = false;
            _btnQuick.IconSize = 14f;
            _btnQuick.Click += delegate { Action h = QuickCaptureRequested; if (h != null) h(); };
            Controls.Add(_btnQuick);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
        }

        private void LayoutButtons()
        {
            if (_btnNew == null || _btnQuick == null) return;
            int bh = Ui.S(38f);
            int y = Height - Ui.S(50f);
            _btnQuick.Text = Width < Ui.S(575f) ? "快速记一笔" : "快速记一笔  Ctrl+Alt+N";
            int wNew = _btnNew.PreferredWidth();
            int wQuick = _btnQuick.PreferredWidth();
            int x = Ui.S(26f);
            _btnNew.SetBounds(x, y, wNew, bh);
            _btnQuick.SetBounds(x + wNew + Ui.S(10f), y, wQuick, bh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);
            if (Width < Ui.S(80f) || Height < Ui.S(80f)) return;

            RectangleF hr = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float rad = Ui.Sf(24f);
            using (GraphicsPath clip = Gfx.Round(hr, rad))
            {
                GraphicsState st = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                Gfx.FillRoundGradient(g, hr, rad,
                    Color.FromArgb(0xE6, 0xF5, 0xEF),
                    Color.FromArgb(0xFB, 0xF2, 0xE8),
                    Color.FromArgb(0xF2, 0xEE, 0xFA),
                    12f);

                // soft decorative translucent circles
                using (SolidBrush w1 = new SolidBrush(Color.FromArgb(96, 255, 255, 255)))
                {
                    g.FillEllipse(w1, Width - Ui.Sf(245f), -Ui.Sf(80f), Ui.Sf(250f), Ui.Sf(250f));
                    g.FillEllipse(w1, Width - Ui.Sf(108f), Height - Ui.Sf(88f), Ui.Sf(130f), Ui.Sf(130f));
                }
                using (SolidBrush m1 = new SolidBrush(Color.FromArgb(26, Palette.MintDark)))
                    g.FillEllipse(m1, -Ui.Sf(34f), Height - Ui.Sf(80f), Ui.Sf(128f), Ui.Sf(128f));

                // illustration area
                int btnTotal = _btnNew.PreferredWidth() + Ui.S(10f) + _btnQuick.PreferredWidth();
                float illoW = Math.Max(Ui.Sf(132f), Math.Min(Ui.Sf(188f), Width - btnTotal - Ui.Sf(48f)));
                float textX = Ui.Sf(26f);
                float textW = Width - illoW - textX - Ui.Sf(10f);
                RectangleF illo = new RectangleF(Width - illoW - Ui.Sf(8f), Ui.Sf(6f), illoW, Height - Ui.Sf(8f));
                DrawIllustration(g, illo);

                // texts
                float tagY = Height < Ui.S(168f) ? Ui.Sf(18f) : Ui.Sf(24f);
                TextRenderer.DrawText(g, "轻轻记下 · 随时翻开", Fonts.Bold(8.6f),
                    new Rectangle((int)textX, (int)tagY, (int)textW, (int)Ui.Sf(18f)), Palette.MintDeep,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                float headY = tagY + Ui.Sf(17f);
                TextRenderer.DrawText(g, "把此刻，轻轻记下来。", Fonts.Bold(18.5f),
                    new Rectangle((int)textX, (int)headY, (int)textW + 2, (int)Ui.Sf(36f)), Palette.Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                float subY = headY + Ui.Sf(36f);
                string sub = textW < Ui.Sf(320f) ? "独立小窗，随手记下文字与图片。" : "每张便签都是一个独立小窗，文字与图片都能安放。";
                TextRenderer.DrawText(g, sub, Fonts.Regular(9.5f),
                    new Rectangle((int)textX, (int)subY, (int)textW + 2, (int)Ui.Sf(22f)), Palette.InkSoft,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                g.Restore(st);
            }
            using (Pen p = new Pen(Color.FromArgb(140, 255, 255, 255), 1f))
            {
                using (GraphicsPath bp = Gfx.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), rad)) g.DrawPath(p, bp);
            }
        }

        private static void Leaf(Graphics g, float cx, float cy, float w, float h, float angle, Color color)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(angle);
            using (SolidBrush b = new SolidBrush(color))
                g.FillEllipse(b, -w / 2f, -h / 2f, w, h);
            g.Restore(st);
        }

        private static void DrawIllustration(Graphics g, RectangleF area)
        {
            float u = Math.Min(area.Width / 165f, area.Height / 148f);
            if (u <= 0.1f) return;
            float cx = area.X + area.Width / 2f + u * 2f;
            float cy = area.Y + area.Height / 2f + u * 2f;

            // ----- potted plant (back right) -----
            float px = cx + u * 47f;
            float py = cy + u * 22f;
            using (Pen stem = new Pen(Color.FromArgb(0x7D, 0xAF, 0x9B), Math.Max(1f, u * 2.2f)))
            {
                stem.StartCap = LineCap.Round; stem.EndCap = LineCap.Round;
                g.DrawLine(stem, px, py - u * 4f, px - u * 4f, py - u * 42f);
                g.DrawLine(stem, px, py - u * 16f, px + u * 15f, py - u * 34f);
                g.DrawLine(stem, px, py - u * 24f, px - u * 14f, py - u * 44f);
            }
            Leaf(g, px - u * 16f, py - u * 42f, u * 31f, u * 15f, -38f, Color.FromArgb(0x98, 0xCF, 0xBB));
            Leaf(g, px + u * 20f, py - u * 37f, u * 34f, u * 16f, 32f, Color.FromArgb(0x82, 0xBE, 0xA8));
            Leaf(g, px - u * 4f, py - u * 58f, u * 36f, u * 17f, -8f, Color.FromArgb(0xA8, 0xD8, 0xC6));
            Leaf(g, px + u * 17f, py - u * 56f, u * 24f, u * 12f, 46f, Color.FromArgb(0x74, 0xB2, 0x9E));
            using (GraphicsPath pot = new GraphicsPath())
            {
                pot.AddLine(px - u * 20f, py - u * 2f, px - u * 15f, py + u * 25f);
                pot.AddArc(px - u * 18f, py + u * 20f, u * 36f, u * 14f, 0, 180);
                pot.AddLine(px + u * 18f, py + u * 27f, px + u * 20f, py - u * 2f);
                pot.CloseFigure();
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(0xF3, 0xBA, 0xA3))) g.FillPath(sb, pot);
            }
            Gfx.FillRound(g, new RectangleF(px - u * 23f, py - u * 8f, u * 46f, u * 12f), u * 5f, Color.FromArgb(0xF7, 0xC8, 0xB4));
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(0xC0, 0xFF, 0xFF, 0xFF))) g.FillEllipse(hb, px - u * 11f, py + u * 1f, u * 7f, u * 3.2f);

            // ----- back lavender card -----
            GraphicsState s1 = g.Save();
            g.TranslateTransform(cx + u * 27f, cy - u * 8f);
            g.RotateTransform(-11f);
            Gfx.FillRound(g, new RectangleF(-u * 46f, -u * 52f, u * 88f, u * 104f), u * 13f, Color.FromArgb(0xEE, 0xE7, 0xFA));
            Gfx.DrawRound(g, new RectangleF(-u * 46f, -u * 52f, u * 88f, u * 104f), u * 13f, Color.FromArgb(0xDE, 0xD4, 0xF1), 1f);
            Gfx.FillRound(g, new RectangleF(-u * 28f, -u * 26f, u * 38f, u * 6f), u * 3f, Color.FromArgb(0xC9, 0xB9, 0xE7));
            Gfx.FillRound(g, new RectangleF(-u * 28f, -u * 10f, u * 54f, u * 5f), u * 2.5f, Color.FromArgb(0xDB, 0xD0, 0xEF));
            Gfx.FillRound(g, new RectangleF(-u * 28f, u * 4f, u * 42f, u * 5f), u * 2.5f, Color.FromArgb(0xDB, 0xD0, 0xEF));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(0xF2, 0xB4, 0x9D))) g.FillEllipse(b, u * 12f, u * 18f, u * 11f, u * 11f);
            g.Restore(s1);

            // ----- middle peach card -----
            GraphicsState s2 = g.Save();
            g.TranslateTransform(cx - u * 26f, cy + u * 3f);
            g.RotateTransform(7f);
            Gfx.FillRound(g, new RectangleF(-u * 45f, -u * 52f, u * 86f, u * 104f), u * 13f, Color.FromArgb(0xFF, 0xF1, 0xE7));
            Gfx.DrawRound(g, new RectangleF(-u * 45f, -u * 52f, u * 86f, u * 104f), u * 13f, Color.FromArgb(0xF5, 0xD8, 0xC9), 1f);
            RectangleF photo = new RectangleF(-u * 32f, -u * 39f, u * 64f, u * 42f);
            GraphicsState ps = g.Save();
            using (GraphicsPath pp = Gfx.Round(photo, u * 7f))
            {
                g.SetClip(pp, CombineMode.Intersect);
                using (LinearGradientBrush sky = new LinearGradientBrush(photo, Color.FromArgb(0xCA, 0xE6, 0xF5), Color.FromArgb(0xEE, 0xF6, 0xE7), 90f))
                    g.FillRectangle(sky, photo);
                using (SolidBrush sun = new SolidBrush(Color.FromArgb(0xF4, 0xD6, 0x92))) g.FillEllipse(sun, -u * 2f, -u * 32f, u * 12f, u * 12f);
                using (SolidBrush hill = new SolidBrush(Color.FromArgb(0xA9, 0xD4, 0xC1)))
                    g.FillEllipse(hill, -u * 36f, -u * 16f, u * 52f, u * 36f);
                using (SolidBrush hill2 = new SolidBrush(Color.FromArgb(0x8C, 0xC0, 0xAC)))
                    g.FillEllipse(hill2, -u * 2f, -u * 10f, u * 48f, u * 28f);
            }
            g.Restore(ps);
            Gfx.FillRound(g, new RectangleF(-u * 32f, u * 10f, u * 40f, u * 6f), u * 3f, Color.FromArgb(0xEE, 0xBD, 0xA9));
            Gfx.FillRound(g, new RectangleF(-u * 32f, u * 24f, u * 28f, u * 6f), u * 3f, Color.FromArgb(0xF5, 0xD9, 0xCD));
            g.Restore(s2);

            // ----- front white card -----
            GraphicsState s3 = g.Save();
            g.TranslateTransform(cx + u * 3f, cy + u * 10f);
            g.RotateTransform(-3f);
            Gfx.FillRound(g, new RectangleF(-u * 42f, -u * 47f, u * 84f, u * 100f), u * 13f, Color.FromArgb(38, 0x2C, 0x56, 0x49));
            Gfx.FillRound(g, new RectangleF(-u * 43f, -u * 52f, u * 84f, u * 100f), u * 13f, Color.White);
            Gfx.DrawRound(g, new RectangleF(-u * 43f, -u * 52f, u * 84f, u * 100f), u * 13f, Color.FromArgb(0xE7, 0xEF, 0xEA), 1f);
            // washi tape
            GraphicsState ts = g.Save();
            g.RotateTransform(-3f);
            Gfx.FillRound(g, new RectangleF(-u * 13f, -u * 60f, u * 30f, u * 13f), u * 3f, Color.FromArgb(205, 0x8C, 0xC6, 0xB3));
            g.Restore(ts);
            Gfx.FillRound(g, new RectangleF(-u * 27f, -u * 29f, u * 39f, u * 8f), u * 4f, Color.FromArgb(0x79, 0xB8, 0xA4));
            Gfx.FillRound(g, new RectangleF(-u * 27f, -u * 11f, u * 53f, u * 5f), u * 2.5f, Color.FromArgb(0xDC, 0xE7, 0xE1));
            Gfx.FillRound(g, new RectangleF(-u * 27f, u * 3f, u * 46f, u * 5f), u * 2.5f, Color.FromArgb(0xDC, 0xE7, 0xE1));
            Gfx.FillRound(g, new RectangleF(-u * 27f, u * 17f, u * 28f, u * 5f), u * 2.5f, Color.FromArgb(0xDC, 0xE7, 0xE1));
            using (SolidBrush db = new SolidBrush(Color.FromArgb(0xF2, 0xB4, 0x9D))) g.FillEllipse(db, -u * 27f, u * 29f, u * 8f, u * 8f);
            Gfx.FillRound(g, new RectangleF(-u * 14f, u * 31f, u * 22f, u * 4.5f), u * 2.2f, Color.FromArgb(0xDC, 0xE7, 0xE1));
            g.Restore(s3);
        }
    }

    // ============================================================
    //  Dashboard recent notes board
    // ============================================================
    public class RecentBoard : Control
    {
        private List<NoteMeta> _notes = new List<NoteMeta>();
        private HashSet<string> _openIds = new HashSet<string>();
        private readonly ThumbCache _thumbs;
        private int _hover = -1;
        public int TotalCount;
        public event Action<string> NoteActivated;
        public event Action<string, Point> NoteContextRequested;

        public RecentBoard(ThumbCache thumbs)
        {
            _thumbs = thumbs;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            TabStop = false;
        }

        public void SetData(List<NoteMeta> recent, HashSet<string> openIds, int totalCount)
        {
            _notes = recent ?? new List<NoteMeta>();
            if (_notes.Count > 4)
            {
                _notes = _notes.GetRange(0, 4);
            }
            _openIds = openIds ?? new HashSet<string>();
            TotalCount = totalCount;
            _hover = -1;
            Invalidate();
        }

        public void SetOpenIds(HashSet<string> openIds)
        {
            _openIds = openIds ?? new HashSet<string>();
            Invalidate();
        }

        private float Gap { get { return Ui.Sf(14f); } }
        private float HeaderH { get { return Ui.Sf(38f); } }
        private float BottomPad { get { return Ui.Sf(26f); } }

        private float CardRowHeight
        {
            get
            {
                float avail = Height - HeaderH - BottomPad;
                float h = (avail - Gap) / 2f;
                if (h < Ui.Sf(90f)) h = Ui.Sf(90f);
                if (h > Ui.Sf(160f)) h = Ui.Sf(160f);
                return h;
            }
        }

        private RectangleF CardRect(int i)
        {
            float cw = (Width - Gap) / 2f;
            float ch = CardRowHeight;
            int row = i / 2;
            int col = i % 2;
            return new RectangleF(col * (cw + Gap), HeaderH + row * (ch + Gap), cw, ch);
        }

        private int HitCard(Point p)
        {
            for (int i = 0; i < _notes.Count; i++)
                if (CardRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitCard(e.Location);
            if (idx != _hover)
            {
                _hover = idx;
                Invalidate();
            }
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = HitCard(e.Location);
            if (e.Button == MouseButtons.Left && idx >= 0)
            {
                Action<string> h = NoteActivated;
                if (h != null) h(_notes[idx].Id);
            }
            else if (e.Button == MouseButtons.Right && idx >= 0)
            {
                Action<string, Point> h = NoteContextRequested;
                if (h != null) h(_notes[idx].Id, Cursor.Position);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);

            // footer hint
            string hint = "关闭主窗口会收进系统托盘 · 按 Ctrl+Alt+N 随时速记";
            TextRenderer.DrawText(g, hint, Fonts.Regular(8.5f), new Rectangle(0, Height - Ui.S(22f), Width, Ui.S(20f)), Palette.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (_notes.Count == 0)
            {
                DrawEmpty(g);
                return;
            }

            TextRenderer.DrawText(g, "最近便签", Fonts.Bold(11.5f), new Rectangle(0, (int)Ui.Sf(2f), (int)(Width * 0.5f), (int)Ui.Sf(26f)), Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            string sub = "共 " + TotalCount + " 条便签 · 最近更新在前";
            TextRenderer.DrawText(g, sub, Fonts.Regular(8.8f), new Rectangle((int)(Width * 0.45f), (int)Ui.Sf(2f), (int)(Width * 0.55f), (int)Ui.Sf(26f)), Palette.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            for (int i = 0; i < _notes.Count; i++) DrawCard(g, i, CardRect(i));
        }

        private void DrawEmpty(Graphics g)
        {
            float cx = Width / 2f;
            float cy = Math.Max(Ui.Sf(60f), Math.Min(Height * 0.27f, Ui.Sf(132f)));
            float d = Ui.Sf(84f);
            using (SolidBrush b = new SolidBrush(Palette.MintWash)) g.FillEllipse(b, cx - d / 2f, cy - d / 2f, d, d);
            using (SolidBrush b2 = new SolidBrush(Palette.PeachWash)) g.FillEllipse(b2, cx + d * 0.14f, cy - d * 0.54f, d * 0.46f, d * 0.46f);
            using (SolidBrush b3 = new SolidBrush(Palette.LavenderWash)) g.FillEllipse(b3, cx - d * 0.54f, cy + d * 0.06f, d * 0.38f, d * 0.38f);
            float ls = Ui.Sf(34f);
            Icons.Draw(g, IconKind.Leaf, new RectangleF(cx - ls / 2f, cy - ls / 2f, ls, ls), Palette.MintDark, Ui.Sf(1.8f));

            float ty = cy + d / 2f + Ui.Sf(16f);
            TextRenderer.DrawText(g, "从一张小便签开始吧", Fonts.Bold(13f), new Rectangle(0, (int)ty, Width, (int)Ui.Sf(28f)), Palette.Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            string sub = "点上方「新建便签小窗」，写下此刻的想法；\n图片也可以一起收进来。";
            TextRenderer.DrawText(g, sub, Fonts.Regular(9.2f), new Rectangle(Ui.S(20f), (int)(ty + Ui.Sf(34f)), Width - Ui.S(40f), (int)Ui.Sf(48f)), Palette.InkSoft,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        private void DrawCard(Graphics g, int i, RectangleF r)
        {
            NoteMeta m = _notes[i];
            PaperStyle paper = Palette.Paper(m.Tint);
            bool hover = i == _hover;
            bool open = _openIds.Contains(m.Id);
            float rad = Ui.Sf(18f);
            if (hover)
            {
                Gfx.Shadow(g, r, rad, Ui.Sf(3f), 4, 20, Color.FromArgb(0x3E, 0x67, 0x59));
            }
            Gfx.FillRound(g, r, rad, paper.Bg);

            // subtle decorative tint circle + inner clip
            using (GraphicsPath clip = Gfx.Round(r, rad))
            {
                GraphicsState st = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                using (SolidBrush dc = new SolidBrush(Color.FromArgb(34, paper.Swatch)))
                    g.FillEllipse(dc, r.Right - Ui.Sf(76f), r.Y - Ui.Sf(56f), Ui.Sf(130f), Ui.Sf(130f));
                g.Restore(st);
            }

            Gfx.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), rad,
                hover || open ? Gfx.Blend(paper.Line, paper.Accent, 0.62f) : paper.Line, hover || open ? Ui.Sf(1.4f) : 1f);

            float padL = Ui.Sf(16f), padR = Ui.Sf(14f);
            float footerY = r.Bottom - Ui.Sf(28f);
            float footerH = Ui.Sf(18f);

            // thumbnail (optional)
            float textRight = r.Right - padR;
            Image thumb = null;
            if (m.Images != null && m.Images.Count > 0 && _thumbs != null) thumb = _thumbs.Get(m.Images[0].RelPath);
            if (thumb != null)
            {
                float ts = Math.Min(Ui.Sf(92f), Math.Max(Ui.Sf(48f), r.Height - Ui.Sf(46f)));
                float tx = r.Right - padR - ts;
                float ty = r.Y + Ui.Sf(14f);
                float candidateTextW = tx - Ui.Sf(11f) - (r.X + padL);
                if (candidateTextW >= Ui.Sf(128f))
                {
                    Gfx.DrawImageCover(g, thumb, new RectangleF(tx, ty, ts, ts), Ui.Sf(14f));
                    Gfx.DrawRound(g, new RectangleF(tx + 0.5f, ty + 0.5f, ts - 1f, ts - 1f), Ui.Sf(14f), Color.FromArgb(26, Palette.Ink), 1f);
                    textRight = tx - Ui.Sf(11f);
                }
            }

            float textW = Math.Max(Ui.Sf(50f), textRight - (r.X + padL));
            Rectangle titleR = new Rectangle((int)(r.X + padL), (int)(r.Y + Ui.Sf(11f)), (int)textW, (int)Ui.Sf(24f));
            TextRenderer.DrawText(g, m.DisplayTitle, Fonts.Bold(11.2f), titleR, Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string preview = m.Preview;
            bool blank = string.IsNullOrEmpty(preview);
            if (blank) preview = "空白便签";
            int maxLines = r.Height >= Ui.Sf(138f) ? 3 : 2;
            int prevTop = (int)(r.Y + Ui.Sf(38f));
            int prevH = Math.Max((int)Ui.Sf(20f), (int)footerY - prevTop - (int)Ui.Sf(2f));
            int fitLines = Math.Max(1, Math.Min(maxLines, prevH / (int)Ui.Sf(17.5f)));
            string wrapped = TextUtil.WrapLines(preview, Fonts.Regular(9f), (int)textW, fitLines);
            TextRenderer.DrawText(g, wrapped, Fonts.Regular(9f), new Rectangle((int)(r.X + padL), prevTop, (int)textW, prevH), blank ? Palette.Muted : Palette.InkSoft,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);

            // footer
            float fx = r.X + padL;
            if (m.Pinned)
            {
                Icons.Draw(g, IconKind.PinFilled, new RectangleF(fx, footerY + (footerH - Ui.Sf(13f)) / 2f, Ui.Sf(13f), Ui.Sf(13f)), Color.FromArgb(0xBF, 0x99, 0x50), Ui.Sf(1.2f));
                fx += Ui.Sf(18f);
            }
            TextRenderer.DrawText(g, TextUtil.FriendlyTime(m.UpdatedMs), Fonts.Regular(8.5f), new Rectangle((int)fx, (int)footerY, (int)Math.Max(20f, textRight - fx), (int)footerH), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (m.Images != null && m.Images.Count > 0)
            {
                string cnt = m.Images.Count.ToString();
                int cw = TextRenderer.MeasureText(cnt, Fonts.Regular(8.5f), new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                float total = Ui.Sf(13f) + Ui.Sf(4f) + cw;
                float bx = r.Right - padR - total;
                Icons.Draw(g, IconKind.Image, new RectangleF(bx, footerY + (footerH - Ui.Sf(13f)) / 2f, Ui.Sf(13f), Ui.Sf(13f)), Palette.Muted, Ui.Sf(1.5f));
                TextRenderer.DrawText(g, cnt, Fonts.Regular(8.5f), new Rectangle((int)(bx + Ui.Sf(17f)), (int)footerY, cw + 4, (int)footerH), Palette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }

    // ============================================================
    //  Images attached to a note (thumbnails strip)
    // ============================================================
    public class ImageStrip : Control
    {
        private List<ImageRef> _images = new List<ImageRef>();
        private ThumbCache _thumbs;
        private PaperStyle _paper = Palette.Paper(0);
        private int _hover = -1;
        private bool _hoverClose;
        private bool _hoverOverflow;
        private int _shown;
        private int _overflow;

        public event Action<int> ViewRequested;
        public event Action<ImageRef> RemoveRequested;
        public event Action<int, Point> ContextRequested;

        public ImageStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
            TabStop = false;
        }

        public void SetContent(List<ImageRef> images, ThumbCache thumbs, PaperStyle paper)
        {
            _images = images ?? new List<ImageRef>();
            _thumbs = thumbs;
            _paper = paper;
            _hover = -1; _hoverClose = false; _hoverOverflow = false;
            Invalidate();
        }

        private float ThumbSize { get { return Ui.Sf(54f); } }
        private float ThumbGap { get { return Ui.Sf(8f); } }
        private float PadX { get { return Ui.Sf(12f); } }
        private float ThumbTop { get { return Ui.Sf(27f); } }

        private void ComputeLayout()
        {
            float avail = Width - PadX * 2f;
            float ts = ThumbSize, gap = ThumbGap;
            int fit = (int)Math.Floor((avail + gap) / (ts + gap));
            if (fit < 1) fit = 1;
            int n = _images.Count;
            if (n <= fit) { _shown = n; _overflow = 0; }
            else { _shown = Math.Max(0, fit - 1); _overflow = n - _shown; }
        }

        private RectangleF ThumbRect(int i)
        {
            return new RectangleF(PadX + i * (ThumbSize + ThumbGap), ThumbTop, ThumbSize, ThumbSize);
        }

        private RectangleF OverflowRect()
        {
            return new RectangleF(PadX + _shown * (ThumbSize + ThumbGap), ThumbTop, ThumbSize, ThumbSize);
        }

        private bool IsOverClose(Point p, int index)
        {
            if (index < 0 || index >= _shown) return false;
            RectangleF r = ThumbRect(index);
            float cx = r.Right - Ui.Sf(2f);
            float cy = r.Y + Ui.Sf(2f);
            float dx = p.X - cx, dy = p.Y - cy;
            float rr = Ui.Sf(10f);
            return dx * dx + dy * dy <= rr * rr;
        }

        private int HitThumb(Point p)
        {
            for (int i = 0; i < _shown; i++)
                if (ThumbRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ComputeLayout();
            int idx = HitThumb(e.Location);
            bool ov = idx < 0 && _overflow > 0 && OverflowRect().Contains(e.Location);
            bool cl = idx >= 0 && IsOverClose(e.Location, idx);
            if (idx != _hover || ov != _hoverOverflow || cl != _hoverClose)
            {
                _hover = idx; _hoverOverflow = ov; _hoverClose = cl;
                Invalidate();
            }
            Cursor = (idx >= 0 || ov) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1 || _hoverOverflow || _hoverClose)
            {
                _hover = -1; _hoverOverflow = false; _hoverClose = false;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            ComputeLayout();
            int idx = HitThumb(e.Location);
            bool ov = idx < 0 && _overflow > 0 && OverflowRect().Contains(e.Location);
            if (e.Button == MouseButtons.Left)
            {
                if (idx >= 0 && IsOverClose(e.Location, idx))
                {
                    Action<ImageRef> h = RemoveRequested;
                    if (h != null) h(_images[idx]);
                    return;
                }
                if (idx >= 0)
                {
                    Action<int> h = ViewRequested;
                    if (h != null) h(idx);
                    return;
                }
                if (ov)
                {
                    Action<int> h = ViewRequested;
                    if (h != null) h(_shown);
                }
            }
            else if (e.Button == MouseButtons.Right && idx >= 0)
            {
                Action<int, Point> h = ContextRequested;
                if (h != null) h(idx, Cursor.Position);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bb = new SolidBrush(BackColor)) g.FillRectangle(bb, ClientRectangle);
            ComputeLayout();
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float rad = Ui.Sf(14f);
            Gfx.FillRound(g, r, rad, _paper.Card);
            Gfx.DrawRound(g, r, rad, _paper.Line, 1f);

            TextRenderer.DrawText(g, "图片 · " + _images.Count, Fonts.Bold(8.6f), new Rectangle((int)PadX + Ui.S(2f), (int)Ui.Sf(7f), (int)(Width * 0.45f), (int)Ui.Sf(16f)), _paper.AccentDark,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, "点击查看大图 · 右键管理", Fonts.Regular(8.2f), new Rectangle((int)(Width * 0.42f), (int)Ui.Sf(7f), (int)(Width * 0.58f - PadX - Ui.S(2f)), (int)Ui.Sf(16f)), Palette.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            for (int i = 0; i < _shown && i < _images.Count; i++)
            {
                RectangleF tr = ThumbRect(i);
                Image img = _thumbs != null ? _thumbs.Get(_images[i].RelPath) : null;
                if (img != null) Gfx.DrawImageCover(g, img, tr, Ui.Sf(10f));
                else
                {
                    Gfx.FillRound(g, tr, Ui.Sf(10f), _paper.Bg);
                    Icons.Draw(g, IconKind.Image, new RectangleF(tr.X + tr.Width * 0.3f, tr.Y + tr.Height * 0.3f, tr.Width * 0.4f, tr.Height * 0.4f), Palette.Muted, Ui.Sf(1.5f));
                }
                bool hov = i == _hover;
                Gfx.DrawRound(g, new RectangleF(tr.X + 0.5f, tr.Y + 0.5f, tr.Width - 1f, tr.Height - 1f), Ui.Sf(10f),
                    hov ? _paper.Accent : Color.FromArgb(40, Palette.Ink), hov ? Ui.Sf(2f) : 1f);
                if (hov && _hoverClose)
                {
                    // draw close badge with danger tint
                    float cr = Ui.Sf(9f);
                    float cx = tr.Right - Ui.Sf(2f), cy = tr.Y + Ui.Sf(2f);
                    using (SolidBrush wb = new SolidBrush(Palette.Danger)) g.FillEllipse(wb, cx - cr, cy - cr, cr * 2f, cr * 2f);
                    Icons.Draw(g, IconKind.Close, new RectangleF(cx - Ui.Sf(4.5f), cy - Ui.Sf(4.5f), Ui.Sf(9f), Ui.Sf(9f)), Color.White, Ui.Sf(2f));
                }
                else if (hov)
                {
                    float cr = Ui.Sf(9f);
                    float cx = tr.Right - Ui.Sf(2f), cy = tr.Y + Ui.Sf(2f);
                    using (SolidBrush wb = new SolidBrush(Color.White)) g.FillEllipse(wb, cx - cr, cy - cr, cr * 2f, cr * 2f);
                    using (Pen bp = new Pen(_paper.Line, 1f)) g.DrawEllipse(bp, cx - cr, cy - cr, cr * 2f, cr * 2f);
                    Icons.Draw(g, IconKind.Close, new RectangleF(cx - Ui.Sf(4f), cy - Ui.Sf(4f), Ui.Sf(8f), Ui.Sf(8f)), Palette.InkSoft, Ui.Sf(1.8f));
                }
            }

            if (_overflow > 0)
            {
                RectangleF or = OverflowRect();
                Gfx.FillRound(g, or, Ui.Sf(10f), _hoverOverflow ? Gfx.Blend(_paper.Bg, _paper.Accent, 0.16f) : _paper.Bg);
                Gfx.DrawRound(g, new RectangleF(or.X + 0.5f, or.Y + 0.5f, or.Width - 1f, or.Height - 1f), Ui.Sf(10f), _paper.Line, 1f);
                TextRenderer.DrawText(g, "+" + _overflow, Fonts.Bold(10f), new Rectangle((int)or.X, (int)or.Y + (int)Ui.Sf(9f), (int)or.Width, (int)Ui.Sf(22f)), _paper.AccentDark,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, "更多", Fonts.Regular(7.3f), new Rectangle((int)or.X, (int)or.Y + (int)Ui.Sf(29f), (int)or.Width, (int)Ui.Sf(16f)), Palette.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }
}