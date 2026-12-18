using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QingJi
{
    public class MainForm : SoftForm
    {
        private readonly QingAppContext _app;
        private readonly DataStore _store;
        private readonly ThumbCache _thumbs;

        private SearchBox _search;
        private NoteListView _list;
        private SoftButton _btnNew;
        private SoftButton _btnQuick;
        private HeroBanner _hero;
        private RecentBoard _recent;
        private IconButton _btnMin;
        private IconButton _btnClose;
        private ToolTip _tips;
        private ContextMenuStrip _noteMenu;
        private ContextMenuStrip _blankMenu;
        private ToolStripMenuItem _pinItem;
        private string _menuNoteId = "";

        private List<NoteMeta> _allNotes = new List<NoteMeta>();
        private HashSet<string> _openIds = new HashSet<string>();
        private string _query = "";
        private bool _allowClose;
        private WheelRouter _wheelRouter;

        public event Action NewNoteRequested;
        public event Action QuickCaptureRequested;
        public event Action<string> OpenNoteRequested;
        public event Action<string> TogglePinRequested;
        public event Action<string, IWin32Window> DeleteNoteRequested;

        public MainForm(QingAppContext app, DataStore store, ThumbCache thumbs)
        {
            _app = app;
            _store = store;
            _thumbs = thumbs;

            CornerRadius = 18;
            ResizeBorder = 6;
            ShowInTaskbar = true;
            BackColor = Palette.Bg;
            BorderColor = Palette.Line;
            Text = "轻记便签";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int minW = Math.Min(Ui.S(860f), Math.Max(Ui.S(600f), wa.Width));
            int minH = Math.Min(Ui.S(520f), Math.Max(Ui.S(400f), wa.Height));
            MinimumSize = new Size(minW, minH);
            ApplyInitialBounds(minW, minH);

            BuildControls();
            _store.NotesChanged += OnStoreChanged;
            RefreshFromStore();
        }

        private void ApplyInitialBounds(int minW, int minH)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int defW = Math.Min(Ui.S(1020f), wa.Width - Ui.S(28f));
            int defH = Math.Min(Ui.S(690f), wa.Height - Ui.S(28f));
            if (defW < minW) defW = minW;
            if (defH < minH) defH = minH;

            string raw = "";
            try { raw = _store.GetSetting("main_bounds", ""); } catch { }
            int x = int.MinValue, y = int.MinValue, w = 0, h = 0;
            if (!string.IsNullOrEmpty(raw))
            {
                string[] p = raw.Split(',');
                if (p.Length == 4 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) && int.TryParse(p[2], out w) && int.TryParse(p[3], out h))
                {
                    if (w >= Ui.S(700f) && h >= Ui.S(430f))
                    {
                        Rectangle target = new Rectangle(x, y, w, h);
                        Screen sc = Screen.FromRectangle(target);
                        Rectangle area = sc.WorkingArea;
                        if (w > area.Width) w = area.Width;
                        if (h > area.Height) h = area.Height;
                        if (x + w < area.Left + Ui.S(80f) || x > area.Right - Ui.S(80f) || y < area.Top - S(10) || y > area.Bottom - Ui.S(60f))
                        {
                            x = area.Left + (area.Width - w) / 2;
                            y = area.Top + (area.Height - h) / 2;
                        }
                        else
                        {
                            if (x < area.Left) x = area.Left;
                            if (y < area.Top) y = area.Top;
                            if (x + w > area.Right) x = area.Right - w;
                            if (y + h > area.Bottom) y = area.Bottom - h;
                        }
                        Bounds = new Rectangle(x, y, w, h);
                        return;
                    }
                }
            }

            // First run: leave room on the right for the welcome note window when the screen is wide.
            int noteW = Ui.S(440f);
            int extra = (wa.Width >= defW + noteW + Ui.S(72f)) ? noteW + Ui.S(18f) : 0;
            x = wa.Left + (wa.Width - defW - extra) / 2;
            y = wa.Top + (wa.Height - defH) / 2;
            if (y < wa.Top) y = wa.Top;
            Bounds = new Rectangle(x, y, defW, defH);
        }

        private static int S(float v) { return Ui.S(v); }

        private void BuildControls()
        {
            _tips = new ToolTip();
            _tips.AutoPopDelay = 6000;
            _tips.InitialDelay = 350;
            _tips.ReshowDelay = 120;
            _tips.ShowAlways = true;

            _search = new SearchBox();
            _search.Placeholder = "搜索便签…";
            _search.TextChanged += delegate { OnSearchChanged(); };
            Controls.Add(_search);

            _list = new NoteListView(_thumbs);
            _list.NoteActivated += delegate(string id) { Action<string> h = OpenNoteRequested; if (h != null) h(id); };
            _list.NoteContextRequested += ShowNoteMenu;
            _list.BlankContextRequested += delegate(Point p) { _blankMenu.Show(p); };
            Controls.Add(_list);

            _btnNew = new SoftButton();
            _btnNew.Text = "新建小窗";
            _btnNew.Icon = IconKind.Plus;
            _btnNew.Kind = ButtonKind.Primary;
            _btnNew.Radius = 13f;
            _btnNew.IconSize = 14f;
            _btnNew.Click += delegate { Action h = NewNoteRequested; if (h != null) h(); };
            Controls.Add(_btnNew);

            _btnQuick = new SoftButton();
            _btnQuick.Text = "速记";
            _btnQuick.Icon = IconKind.Spark;
            _btnQuick.Kind = ButtonKind.Soft;
            _btnQuick.Radius = 13f;
            _btnQuick.Bold = false;
            _btnQuick.IconSize = 13f;
            _btnQuick.Click += delegate { Action h = QuickCaptureRequested; if (h != null) h(); };
            Controls.Add(_btnQuick);

            _hero = new HeroBanner();
            _hero.NewNoteRequested += delegate { Action h = NewNoteRequested; if (h != null) h(); };
            _hero.QuickCaptureRequested += delegate { Action h = QuickCaptureRequested; if (h != null) h(); };
            Controls.Add(_hero);

            _recent = new RecentBoard(_thumbs);
            _recent.NoteActivated += delegate(string id) { Action<string> h = OpenNoteRequested; if (h != null) h(id); };
            _recent.NoteContextRequested += ShowNoteMenu;
            Controls.Add(_recent);

            _btnMin = new IconButton();
            _btnMin.Icon = IconKind.Minimize;
            _btnMin.IconSize = 16f;
            _btnMin.BackColor = Palette.Bg;
            _btnMin.HoverBack = Palette.MintWash;
            _btnMin.IconColor = Palette.InkSoft;
            _btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(_btnMin);

            _btnClose = new IconButton();
            _btnClose.Icon = IconKind.Close;
            _btnClose.IconSize = 15f;
            _btnClose.BackColor = Palette.Bg;
            _btnClose.HoverBack = Palette.MintWash;
            _btnClose.IconColor = Palette.InkSoft;
            _btnClose.Click += delegate { Close(); };
            Controls.Add(_btnClose);

            _tips.SetToolTip(_btnClose, "收起到托盘，随时可唤出");
            _tips.SetToolTip(_btnMin, "最小化");
            _tips.SetToolTip(_btnQuick, "快速记一笔（Ctrl+Alt+N）");
            _tips.SetToolTip(_btnNew, "新建独立便签小窗（Ctrl+N）");
            _tips.SetToolTip(_search, "搜索便签标题或内容（Ctrl+F）");
            _tips.SetToolTip(_list, "点击便签即可打开独立小窗，可同时打开多个");

            _noteMenu = new ContextMenuStrip();
            MenuUtil.Style(_noteMenu);
            _noteMenu.Items.Add(MenuUtil.Item("打开小窗", delegate { RaiseOpen(_menuNoteId); }, true));
            _pinItem = MenuUtil.Item("置顶到最前", delegate { RaiseTogglePin(_menuNoteId); }, false);
            _noteMenu.Items.Add(_pinItem);
            _noteMenu.Items.Add(new ToolStripSeparator());
            _noteMenu.Items.Add(MenuUtil.Item("删除便签", delegate { RaiseDelete(_menuNoteId); }, false));

            _blankMenu = new ContextMenuStrip();
            MenuUtil.Style(_blankMenu);
            _blankMenu.Items.Add(MenuUtil.Item("新建便签小窗", delegate { Action h = NewNoteRequested; if (h != null) h(); }, true));
            _blankMenu.Items.Add(MenuUtil.Item("快速记一笔  Ctrl+Alt+N", delegate { Action h = QuickCaptureRequested; if (h != null) h(); }, false));
        }

        private void RaiseOpen(string id) { Action<string> h = OpenNoteRequested; if (h != null && !string.IsNullOrEmpty(id)) h(id); }
        private void RaiseTogglePin(string id) { Action<string> h = TogglePinRequested; if (h != null && !string.IsNullOrEmpty(id)) h(id); }
        private void RaiseDelete(string id) { Action<string, IWin32Window> h = DeleteNoteRequested; if (h != null && !string.IsNullOrEmpty(id)) h(id, this); }

        private void ShowNoteMenu(string id, Point screen)
        {
            NoteMeta found = null;
            foreach (NoteMeta m in _allNotes) if (m.Id == id) { found = m; break; }
            if (found == null) return;
            _menuNoteId = id;
            _pinItem.Text = found.Pinned ? "取消置顶" : "置顶到最前";
            _noteMenu.Show(screen);
        }

        public void UpdateOpenIds(HashSet<string> ids)
        {
            _openIds = ids ?? new HashSet<string>();
            _list.SetOpenIds(_openIds);
            _recent.SetOpenIds(_openIds);
        }

        private void OnStoreChanged()
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired) { try { BeginInvoke(new Action(RefreshFromStore)); } catch { } return; }
            RefreshFromStore();
        }

        public void RefreshFromStore()
        {
            if (IsDisposed || Disposing) return;
            _allNotes = _store.GetAllNotes();
            string old = _query ?? "";
            string q = old;
            List<NoteMeta> filtered = new List<NoteMeta>();
            if (q.Length == 0) filtered = _allNotes;
            else
            {
                foreach (NoteMeta m in _allNotes)
                {
                    string title = m.DisplayTitle ?? "";
                    string body = m.PlainText ?? "";
                    if (title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || body.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        filtered.Add(m);
                }
            }
            if (q.Length > 0)
            {
                _list.EmptyTitle = "没有找到相关便签";
                _list.EmptySubtitle = "换个关键词试试，或按 Esc 清空搜索";
            }
            else
            {
                _list.EmptyTitle = "还没有便签";
                _list.EmptySubtitle = "点下方按钮，新建第一张小窗";
            }
            _list.SetNotes(filtered, _openIds);

            List<NoteMeta> recent = new List<NoteMeta>(_allNotes);
            recent.Sort(delegate(NoteMeta a, NoteMeta b) { return b.UpdatedMs.CompareTo(a.UpdatedMs); });
            _recent.SetData(recent, _openIds, _allNotes.Count);
            Invalidate(new Rectangle(0, 0, Width, Ui.S(66f)));
            Invalidate(new Rectangle(0, Ui.S(130f), Ui.S(312f), Ui.S(34f)));
        }

        private void OnSearchChanged()
        {
            _query = (_search.Text ?? "").Trim();
            RefreshFromStore();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_search == null || _list == null || _btnNew == null || _btnQuick == null || _hero == null || _recent == null || _btnMin == null || _btnClose == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            int sw = Ui.S(312f);
            int rx = sw + Ui.S(28f);
            int rw = Math.Max(Ui.S(200f), W - rx - Ui.S(28f));

            _search.SetBounds(Ui.S(14f), Ui.S(82f), sw - Ui.S(28f), Ui.S(40f));
            int btnY = H - Ui.S(56f);
            _list.SetBounds(0, Ui.S(160f), sw, Math.Max(Ui.S(40f), btnY - Ui.S(10f) - Ui.S(160f)));
            int btnH = Ui.S(42f);
            int quickW = Ui.S(84f);
            int newW = sw - Ui.S(28f) - Ui.S(8f) - quickW;
            _btnNew.SetBounds(Ui.S(14f), btnY, newW, btnH);
            _btnQuick.SetBounds(Ui.S(14f) + newW + Ui.S(8f), btnY, quickW, btnH);

            int heroY = Ui.S(66f);
            int heroH = H < Ui.S(620f) ? Ui.S(156f) : Ui.S(176f);
            _hero.SetBounds(rx, heroY, rw, heroH);
            int recentY = heroY + heroH + Ui.S(8f);
            _recent.SetBounds(rx, recentY, rw, Math.Max(Ui.S(80f), H - recentY - Ui.S(6f)));

            _btnClose.SetBounds(W - Ui.S(14f) - Ui.S(32f), Ui.S(14f), Ui.S(32f), Ui.S(32f));
            _btnMin.SetBounds(W - Ui.S(14f) - Ui.S(32f) - Ui.S(30f), Ui.S(14f), Ui.S(32f), Ui.S(32f));
        }

        private static string Greeting()
        {
            int h = DateTime.Now.Hour;
            if (h < 5) return "夜深了";
            if (h < 9) return "早上好";
            if (h < 12) return "上午好";
            if (h < 14) return "中午好";
            if (h < 18) return "下午好";
            return "晚上好";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int W = ClientSize.Width, H = ClientSize.Height;
            int sw = Ui.S(312f);
            int rx = sw + Ui.S(28f);
            int rw = Math.Max(Ui.S(200f), W - rx - Ui.S(28f));

            // sidebar background
            using (SolidBrush sb = new SolidBrush(Palette.SidebarBg)) g.FillRectangle(sb, 0, 0, sw, H);
            using (Pen p = new Pen(Palette.LineSoft, 1f)) g.DrawLine(p, sw, 0, sw, H);

            // brand
            float lx = Ui.Sf(20f), ly = Ui.Sf(18f), ls = Ui.Sf(38f);
            RectangleF lr = new RectangleF(lx, ly, ls, ls);
            Gfx.FillRoundGradient(g, lr, Ui.Sf(12f), Color.FromArgb(0x9A, 0xD4, 0xC1), Color.FromArgb(0x7A, 0xBB, 0xA6), Color.FromArgb(0x5D, 0xA1, 0x8C), 45f);
            Icons.Draw(g, IconKind.Leaf, new RectangleF(lx + ls * 0.22f, ly + ls * 0.22f, ls * 0.56f, ls * 0.56f), Color.White, Ui.Sf(1.9f));
            TextRenderer.DrawText(g, "轻记", Fonts.Bold(16f), new Rectangle((int)Ui.Sf(68f), (int)Ui.Sf(14f), (int)Ui.Sf(160f), (int)Ui.Sf(28f)), Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, "轻轻记下，随时翻开", Fonts.Regular(8.4f), new Rectangle((int)Ui.Sf(69f), (int)Ui.Sf(42f), (int)Ui.Sf(200f), (int)Ui.Sf(18f)), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // list header
            bool searching = _query != null && _query.Length > 0;
            TextRenderer.DrawText(g, searching ? "搜索结果" : "全部便签", Fonts.Bold(9.2f), new Rectangle(Ui.S(22f), Ui.S(134f), Ui.S(130f), Ui.S(22f)), Palette.InkSoft,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            int count = 0;
            foreach (NoteMeta m in _allNotes)
            {
                if (!searching) { count++; continue; }
                string title = m.DisplayTitle ?? "";
                if (title.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0 || (m.PlainText ?? "").IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0) count++;
            }
            string countText = searching ? ("找到 " + count + " 条") : ("共 " + count + " 条");
            TextRenderer.DrawText(g, countText, Fonts.Regular(8.5f), new Rectangle(sw - Ui.S(92f), Ui.S(134f), Ui.S(72f), Ui.S(22f)), Palette.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // header greeting
            string greet = Greeting() + "，今天想记点什么？";
            TextRenderer.DrawText(g, greet, Fonts.Bold(14f), new Rectangle(rx, Ui.S(13f), rw - Ui.S(76f), Ui.S(28f)), Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            string dateText = DateTime.Now.ToString("M月d日 dddd", CultureInfo.GetCultureInfo("zh-CN")) + " · 把灵感轻轻收好";
            TextRenderer.DrawText(g, dateText, Fonts.Regular(8.8f), new Rectangle(rx, Ui.S(39f), rw - Ui.S(76f), Ui.S(18f)), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            base.OnPaint(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < Ui.S(72f)) BeginDrag();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = e.Y < Ui.S(72f) ? Cursors.SizeAll : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.F)
            {
                _search.FocusInput();
                e.SuppressKeyPress = true;
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                Action h = NewNoteRequested;
                if (h != null) h();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (_search.Text.Length > 0)
                {
                    _search.ClearText();
                    e.SuppressKeyPress = true;
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (_app != null && _app.HandleMainMessage(ref m)) return;
            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_wheelRouter == null)
            {
                _wheelRouter = new WheelRouter(this);
                Application.AddMessageFilter(_wheelRouter);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_wheelRouter != null)
            {
                Application.RemoveMessageFilter(_wheelRouter);
                _wheelRouter = null;
            }
            base.OnHandleDestroyed(e);
        }

        public void SaveBoundsToStore()
        {
            try
            {
                if (WindowState == FormWindowState.Normal)
                    _store.SetSetting("main_bounds", Left + "," + Top + "," + Width + "," + Height);
            }
            catch { }
        }

        public void AllowCloseAndSave()
        {
            _allowClose = true;
            SaveBoundsToStore();
        }

        public void HandleHidden()
        {
            SaveBoundsToStore();
            if (_app != null) _app.OnMainHidden();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                SaveBoundsToStore();
                Hide();
                if (_app != null) _app.OnMainHidden();
                return;
            }
            if (e.CloseReason == CloseReason.WindowsShutDown && _app != null)
            {
                _app.SaveAllOpenNotes();
            }
            base.OnFormClosing(e);
        }

        public void FocusSearch()
        {
            _search.FocusInput();
        }

        private class WheelRouter : IMessageFilter
        {
            private readonly MainForm _form;
            public WheelRouter(MainForm form) { _form = form; }

            public bool PreFilterMessage(ref Message m)
            {
                const int WM_MOUSEWHEEL = 0x020A;
                if (m.Msg != WM_MOUSEWHEEL) return false;
                if (_form == null || _form.IsDisposed || !_form.Visible) return false;
                if (Form.ActiveForm != _form) return false;
                long wp = m.WParam.ToInt64();
                int delta = (short)((wp >> 16) & 0xFFFF);
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point client = _form.PointToClient(new Point(sx, sy));
                if (_form._list != null && _form._list.Bounds.Contains(client))
                {
                    _form._list.ScrollBy(-delta * Ui.Sf(74f) / 120f);
                    return true;
                }
                return false;
            }
        }
    }
}