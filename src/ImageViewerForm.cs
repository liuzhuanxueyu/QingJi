using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace QingJi
{
    public class ImageViewerForm : SoftForm
    {
        private readonly List<ImageRef> _images;
        private readonly DataStore _store;
        private int _index;
        private Bitmap _img;
        private string _loadError;

        private bool _fitMode = true;
        private float _scale = 1f;
        private float _fitScale = 1f;
        private float _panX, _panY;
        private bool _panning;
        private Point _panStart;
        private float _panStartX, _panStartY;

        private int _hoverBtn = -1;
        private bool _hoverPrev, _hoverNext;
        private RectangleF _btnZoomOut, _btnZoomIn, _btnFit, _btnOne, _btnClose;

        public ImageViewerForm(IWin32Window owner, List<ImageRef> images, int index, DataStore store)
        {
            _store = store;
            _images = images != null ? new List<ImageRef>(images) : new List<ImageRef>();
            _index = Math.Max(0, Math.Min(Math.Max(0, _images.Count - 1), index));

            CornerRadius = 18;
            ResizeBorder = 6;
            BackColor = Palette.ViewerBg;
            BorderColor = Color.FromArgb(0x3B, 0x4C, 0x46);
            ShowInTaskbar = false;
            TopMost = false;
            DoubleBuffered = true;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Form of = owner as Form;
            if (of != null)
            {
                wa = Screen.FromRectangle(of.Bounds).WorkingArea;
                TopMost = of.TopMost;
            }
            int w = Math.Min(Ui.S(920f), wa.Width - Ui.S(40f));
            int h = Math.Min(Ui.S(660f), wa.Height - Ui.S(40f));
            if (w < Ui.S(520f)) w = Math.Min(wa.Width, Ui.S(520f));
            if (h < Ui.S(380f)) h = Math.Min(wa.Height, Ui.S(380f));
            MinimumSize = new Size(Math.Min(w, Ui.S(560f)), Math.Min(h, Ui.S(400f)));
            Size = new Size(w, h);
            if (of != null)
            {
                int x = of.Left + (of.Width - w) / 2;
                int y = of.Top + (of.Height - h) / 2;
                x = Math.Max(wa.Left + 8, Math.Min(wa.Right - w - 8, x));
                y = Math.Max(wa.Top + 8, Math.Min(wa.Bottom - h - 8, y));
                Location = new Point(x, y);
            }
            else
            {
                Location = new Point(wa.Left + (wa.Width - w) / 2, wa.Top + (wa.Height - h) / 2);
            }

            UpdateHeaderRects();
            LoadCurrent();
        }

        private RectangleF ViewRect
        {
            get
            {
                return new RectangleF(Ui.Sf(18f), Ui.Sf(62f), Math.Max(40f, Width - Ui.Sf(36f)), Math.Max(40f, Height - Ui.Sf(62f) - Ui.Sf(32f)));
            }
        }

        private RectangleF PrevRect
        {
            get
            {
                RectangleF v = ViewRect;
                return new RectangleF(v.X + Ui.Sf(12f), v.Y + (v.Height - Ui.Sf(42f)) / 2f, Ui.Sf(42f), Ui.Sf(42f));
            }
        }

        private RectangleF NextRect
        {
            get
            {
                RectangleF v = ViewRect;
                return new RectangleF(v.Right - Ui.Sf(12f) - Ui.Sf(42f), v.Y + (v.Height - Ui.Sf(42f)) / 2f, Ui.Sf(42f), Ui.Sf(42f));
            }
        }

        private void UpdateHeaderRects()
        {
            float y = Ui.Sf(14f);
            float closeX = Width - Ui.Sf(14f) - Ui.Sf(30f);
            _btnClose = new RectangleF(closeX, y, Ui.Sf(30f), Ui.Sf(28f));
            float oneX = closeX - Ui.Sf(8f) - Ui.Sf(48f);
            _btnOne = new RectangleF(oneX, y, Ui.Sf(48f), Ui.Sf(28f));
            float fitX = oneX - Ui.Sf(4f) - Ui.Sf(50f);
            _btnFit = new RectangleF(fitX, y, Ui.Sf(50f), Ui.Sf(28f));
            float zinX = fitX - Ui.Sf(8f) - Ui.Sf(30f);
            _btnZoomIn = new RectangleF(zinX, y, Ui.Sf(30f), Ui.Sf(28f));
            float zoutX = zinX - Ui.Sf(54f) - Ui.Sf(30f);
            _btnZoomOut = new RectangleF(zoutX, y, Ui.Sf(30f), Ui.Sf(28f));
        }

        private void LoadCurrent()
        {
            if (_img != null) { try { _img.Dispose(); } catch { } _img = null; }
            _loadError = null;
            if (_index < 0 || _index >= _images.Count) { _loadError = "没有可查看的图片"; ResetView(); return; }
            try
            {
                string full = _store.ResolveRelPath(_images[_index].RelPath);
                if (!File.Exists(full)) { _loadError = "图片文件不存在"; ResetView(); return; }
                _img = ImageHelper.LoadOrientedBitmap(full);
            }
            catch
            {
                _loadError = "图片文件无法读取";
                _img = null;
            }
            ResetView();
        }

        private void ResetView()
        {
            _fitMode = true;
            _panX = 0; _panY = 0;
            ComputeFit();
            Invalidate();
        }

        private void ComputeFit()
        {
            if (_img == null) { _fitScale = 1f; _scale = 1f; return; }
            RectangleF v = ViewRect;
            float fs = Math.Min(v.Width / _img.Width, v.Height / _img.Height);
            if (fs > 2.0f) fs = 2.0f;
            if (fs <= 0.0001f) fs = 1f;
            _fitScale = fs;
            if (_fitMode) _scale = fs;
        }

        private void ClampPan()
        {
            if (_img == null) { _panX = 0; _panY = 0; return; }
            RectangleF v = ViewRect;
            float dw = _img.Width * _scale;
            float dh = _img.Height * _scale;
            float mx = Math.Max(0f, (dw - v.Width) / 2f);
            float my = Math.Max(0f, (dh - v.Height) / 2f);
            if (_panX < -mx) _panX = -mx;
            if (_panX > mx) _panX = mx;
            if (_panY < -my) _panY = -my;
            if (_panY > my) _panY = my;
        }

        private RectangleF ImageDestRect()
        {
            RectangleF v = ViewRect;
            float dw = _img.Width * _scale;
            float dh = _img.Height * _scale;
            return new RectangleF(v.X + (v.Width - dw) / 2f + _panX, v.Y + (v.Height - dh) / 2f + _panY, dw, dh);
        }

        public void SwitchTo(int index)
        {
            if (_images.Count == 0) return;
            int n = _images.Count;
            int next = ((index % n) + n) % n;
            if (next == _index && _img != null) return;
            _index = next;
            LoadCurrent();
        }

        private void SetFit()
        {
            if (_img == null) return;
            _fitMode = true;
            _panX = 0; _panY = 0;
            ComputeFit();
            Invalidate();
        }

        private void SetActual()
        {
            if (_img == null) return;
            _fitMode = false;
            _scale = 1f;
            _panX = 0; _panY = 0;
            ClampPan();
            Invalidate();
        }

        private void ZoomBy(float factor)
        {
            if (_img == null) return;
            float ns = Math.Max(0.03f, Math.Min(12f, _scale * factor));
            if (Math.Abs(ns - _scale) < 0.0001f) return;
            _scale = ns;
            _fitMode = false;
            ClampPan();
            Invalidate();
        }

        private void ZoomAt(Point pt, float factor)
        {
            if (_img == null) return;
            float old = _scale;
            float ns = Math.Max(0.03f, Math.Min(12f, old * factor));
            if (Math.Abs(ns - old) < 0.0001f) return;
            RectangleF v = ViewRect;
            float oldDw = _img.Width * old, oldDh = _img.Height * old;
            float oldLeft = v.X + (v.Width - oldDw) / 2f + _panX;
            float oldTop = v.Y + (v.Height - oldDh) / 2f + _panY;
            float ix = (pt.X - oldLeft) / old;
            float iy = (pt.Y - oldTop) / old;
            float newDw = _img.Width * ns, newDh = _img.Height * ns;
            float desiredLeft = pt.X - ix * ns;
            float desiredTop = pt.Y - iy * ns;
            _panX = desiredLeft - (v.X + (v.Width - newDw) / 2f);
            _panY = desiredTop - (v.Y + (v.Height - newDh) / 2f);
            _scale = ns;
            _fitMode = false;
            ClampPan();
            Invalidate();
        }

        private int HitHeader(Point p)
        {
            if (_btnZoomOut.Contains(p)) return 0;
            if (_btnZoomIn.Contains(p)) return 1;
            if (_btnFit.Contains(p)) return 2;
            if (_btnOne.Contains(p)) return 3;
            if (_btnClose.Contains(p)) return 4;
            return -1;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateHeaderRects();
            if (_fitMode && _img != null) ComputeFit();
            ClampPan();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            Native.SetForegroundWindow(Handle);
            Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_panning)
            {
                int dx = e.X - _panStart.X;
                int dy = e.Y - _panStart.Y;
                _panX = _panStartX + dx;
                _panY = _panStartY + dy;
                ClampPan();
                Invalidate();
                return;
            }
            int hb = HitHeader(e.Location);
            bool hp = _images.Count > 1 && PrevRect.Contains(e.Location);
            bool hn = _images.Count > 1 && NextRect.Contains(e.Location);
            if (hb != _hoverBtn || hp != _hoverPrev || hn != _hoverNext)
            {
                _hoverBtn = hb; _hoverPrev = hp; _hoverNext = hn;
                Invalidate();
            }
            if (hb >= 0 || hp || hn) Cursor = Cursors.Hand;
            else if (ViewRect.Contains(e.Location) && _img != null) Cursor = Cursors.Hand;
            else Cursor = Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverBtn != -1 || _hoverPrev || _hoverNext)
            {
                _hoverBtn = -1; _hoverPrev = false; _hoverNext = false;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hb = HitHeader(e.Location);
            if (hb == 0) { ZoomBy(1f / 1.18f); return; }
            if (hb == 1) { ZoomBy(1.18f); return; }
            if (hb == 2) { SetFit(); return; }
            if (hb == 3) { SetActual(); return; }
            if (hb == 4) { Close(); return; }
            if (_images.Count > 1 && PrevRect.Contains(e.Location)) { SwitchTo(_index - 1); return; }
            if (_images.Count > 1 && NextRect.Contains(e.Location)) { SwitchTo(_index + 1); return; }
            if (ViewRect.Contains(e.Location))
            {
                if (_img != null)
                {
                    _panning = true;
                    _panStart = e.Location;
                    _panStartX = _panX;
                    _panStartY = _panY;
                    Capture = true;
                    Cursor = Cursors.SizeAll;
                }
                return;
            }
            if (e.Y < Ui.S(56f)) BeginDrag();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_panning)
            {
                _panning = false;
                Capture = false;
                Cursor = Cursors.Hand;
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && ViewRect.Contains(e.Location) && _img != null)
            {
                if (_fitMode) SetActual(); else SetFit();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_img == null) return;
            ZoomAt(e.Location, e.Delta > 0 ? 1.14f : 1f / 1.14f);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
            else if (e.KeyCode == Keys.Left && _images.Count > 1) { SwitchTo(_index - 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Right && _images.Count > 1) { SwitchTo(_index + 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add) { ZoomBy(1.18f); e.Handled = true; }
            else if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract) { ZoomBy(1f / 1.18f); e.Handled = true; }
            else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) { SetFit(); e.Handled = true; }
            else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) { SetActual(); e.Handled = true; }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_img != null) { try { _img.Dispose(); } catch { } _img = null; }
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);

            RectangleF v = ViewRect;

            // viewport backdrop
            Gfx.FillRound(g, v, Ui.Sf(14f), Color.FromArgb(0x1D, 0x28, 0x25));

            // image / empty state
            if (_img != null)
            {
                RectangleF dest = ImageDestRect();
                GraphicsState st = g.Save();
                using (GraphicsPath vp = Gfx.Round(v, Ui.Sf(14f)))
                {
                    g.SetClip(vp, CombineMode.Intersect);
                    if (_scale > 0.99f && _scale < 1.01f) g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    else g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    if (dest.Width <= v.Width + 1f && dest.Height <= v.Height + 1f)
                    {
                        GraphicsState st2 = g.Save();
                        using (GraphicsPath ip = Gfx.Round(dest, Ui.Sf(10f))) g.SetClip(ip, CombineMode.Intersect);
                        g.DrawImage(_img, dest);
                        g.Restore(st2);
                    }
                    else
                    {
                        g.DrawImage(_img, dest);
                    }
                }
                g.Restore(st);

                // small floating zoom badge in viewport bottom-left
                string badge = Math.Round(_scale * 100f) + "%";
                Size bs = TextRenderer.MeasureText(badge, Fonts.Regular(8.6f), new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                RectangleF br = new RectangleF(v.X + Ui.Sf(12f), v.Bottom - Ui.Sf(12f) - Ui.Sf(24f), bs.Width + Ui.Sf(18f), Ui.Sf(24f));
                Gfx.FillRound(g, br, Ui.Sf(12f), Color.FromArgb(190, 0x1B, 0x26, 0x22));
                TextRenderer.DrawText(g, badge, Fonts.Regular(8.6f), Rectangle.Round(br), Color.FromArgb(0xD8, 0xE8, 0xE1),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            else
            {
                float ls = Ui.Sf(40f);
                Icons.Draw(g, IconKind.Image, new RectangleF(v.X + v.Width / 2f - ls / 2f, v.Y + v.Height / 2f - ls - Ui.Sf(4f), ls, ls), Color.FromArgb(0x6F, 0x88, 0x7E), Ui.Sf(1.8f));
                string err = string.IsNullOrEmpty(_loadError) ? "图片无法显示" : _loadError;
                TextRenderer.DrawText(g, err, Fonts.Regular(10.5f), new Rectangle((int)v.X, (int)(v.Y + v.Height / 2f + Ui.Sf(6f)), (int)v.Width, (int)Ui.Sf(26f)), Color.FromArgb(0xB9, 0xCD, 0xC4),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }

            // header text
            string name = "图片";
            string info = "";
            if (_images.Count > 0 && _index >= 0 && _index < _images.Count)
            {
                ImageRef cur = _images[_index];
                name = string.IsNullOrEmpty(cur.OriginalName) ? "图片" : cur.OriginalName;
                int dw = _img != null ? _img.Width : cur.Width;
                int dh = _img != null ? _img.Height : cur.Height;
                info = (_index + 1) + " / " + _images.Count + "  ·  " + dw + " × " + dh;
            }
            float titleX = Ui.Sf(24f);
            float titleW = Math.Max(Ui.Sf(60f), _btnZoomOut.X - titleX - Ui.Sf(10f));
            TextRenderer.DrawText(g, name, Fonts.Bold(10.5f), new Rectangle((int)titleX, (int)Ui.Sf(10f), (int)titleW, (int)Ui.Sf(22f)), Color.FromArgb(0xF2, 0xF7, 0xF5),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, info, Fonts.Regular(8.6f), new Rectangle((int)titleX, (int)Ui.Sf(31f), (int)titleW, (int)Ui.Sf(18f)), Color.FromArgb(0x9C, 0xB8, 0xAD),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // header buttons
            DrawHoverBox(g, _btnZoomOut, _hoverBtn == 0, false);
            Icons.Draw(g, IconKind.Minimize, CenterIn(_btnZoomOut, Ui.Sf(15f)), BtnFg(_hoverBtn == 0), Ui.Sf(1.9f));
            // zoom percent
            string pct = Math.Round(_scale * 100f) + "%";
            TextRenderer.DrawText(g, pct, Fonts.Regular(8.8f), new Rectangle((int)(_btnZoomOut.Right + 1f), (int)_btnZoomOut.Y, (int)(_btnZoomIn.X - _btnZoomOut.Right - 2f), (int)_btnZoomOut.Height), Color.FromArgb(0xB9, 0xCE, 0xC5),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            DrawHoverBox(g, _btnZoomIn, _hoverBtn == 1, false);
            Icons.Draw(g, IconKind.Plus, CenterIn(_btnZoomIn, Ui.Sf(15f)), BtnFg(_hoverBtn == 1), Ui.Sf(1.9f));
            bool fitActive = _fitMode;
            bool oneActive = !_fitMode && Math.Abs(_scale - 1f) < 0.005f;
            DrawTextHeaderBtn(g, _btnFit, "适应", fitActive, _hoverBtn == 2);
            DrawTextHeaderBtn(g, _btnOne, "1:1", oneActive, _hoverBtn == 3);
            DrawHoverBox(g, _btnClose, _hoverBtn == 4, true);
            Icons.Draw(g, IconKind.Close, CenterIn(_btnClose, Ui.Sf(13f)), _hoverBtn == 4 ? Color.White : Color.FromArgb(0xC9, 0xD9, 0xD3), Ui.Sf(1.9f));

            // prev / next arrows
            if (_images.Count > 1)
            {
                DrawNav(g, _hoverPrev, PrevRect, IconKind.ChevronLeft);
                DrawNav(g, _hoverNext, NextRect, IconKind.ChevronRight);
            }

            // footer hint
            TextRenderer.DrawText(g, "滚轮缩放 · 拖动平移 · ← → 切换图片 · Esc 关闭", Fonts.Regular(8.4f),
                new Rectangle(Ui.S(20f), Height - Ui.S(28f), Width - Ui.S(40f), Ui.S(20f)), Color.FromArgb(0x7F, 0x9B, 0x90),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            base.OnPaint(e);
        }

        private Color BtnFg(bool hover) { return hover ? Color.White : Color.FromArgb(0xCB, 0xDB, 0xD4); }

        private static RectangleF CenterIn(RectangleF r, float size)
        {
            return new RectangleF(r.X + (r.Width - size) / 2f, r.Y + (r.Height - size) / 2f, size, size);
        }

        private void DrawHoverBox(Graphics g, RectangleF r, bool hover, bool danger)
        {
            if (hover) Gfx.FillRound(g, r, Ui.Sf(9f), danger ? Color.FromArgb(0x8E, 0x50, 0x4B) : Color.FromArgb(0x36, 0x4A, 0x43));
        }

        private void DrawTextHeaderBtn(Graphics g, RectangleF r, string text, bool active, bool hover)
        {
            Color bg = Color.Transparent;
            Color fg = Color.FromArgb(0xC1, 0xD3, 0xCC);
            if (active) { bg = Color.FromArgb(0x4C, 0x7C, 0x6E); fg = Color.White; }
            else if (hover) { bg = Color.FromArgb(0x36, 0x4A, 0x43); fg = Color.White; }
            if (bg.A > 0) Gfx.FillRound(g, r, Ui.Sf(9f), bg);
            TextRenderer.DrawText(g, text, Fonts.F(8.8f, active ? FontStyle.Bold : FontStyle.Regular), Rectangle.Round(r), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        private void DrawNav(Graphics g, bool hover, RectangleF r, IconKind icon)
        {
            Gfx.FillRound(g, r, r.Width / 2f, hover ? Color.FromArgb(235, 0x4A, 0x66, 0x5C) : Color.FromArgb(205, 0x30, 0x42, 0x3C));
            Gfx.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), r.Width / 2f, Color.FromArgb(80, 255, 255, 255), 1f);
            Icons.Draw(g, icon, CenterIn(r, Ui.Sf(18f)), Color.White, Ui.Sf(2.0f));
        }
    }
}