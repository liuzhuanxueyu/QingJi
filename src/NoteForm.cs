using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace QingJi
{
    public class NoteForm : SoftForm
    {
        private readonly QingAppContext _app;
        private readonly DataStore _store;
        private readonly ThumbCache _thumbs;
        private readonly NoteMeta _meta;
        private PaperStyle _paper;

        private TextBox _titleBox;
        private Label _titlePlaceholder;
        private RichTextBox _rtb;
        private Label _placeholder;
        private FormatButton _fmtB, _fmtI, _fmtU, _fmtBullet;
        private SoftButton _insertBtn;
        private IconButton _tintBtn, _pinBtn, _delBtn, _closeBtn;
        private ImageStrip _strip;
        private ContextMenuStrip _imgMenu;
        private ToolStripMenuItem _imgViewItem, _imgRemoveItem;
        private ToolTip _tips;
        private Timer _saveTimer;
        private ImageViewerForm _viewer;
        private int _menuImgIndex = -1;

        private bool _loading;
        private bool _dirty;
        private bool _savedState = true;
        private string _saveError;
        private bool _saveErrorShown;
        private bool _deleted;
        private bool _everHadContent;
        private Rectangle _stripRect;

        public bool DeleteOnClose;

        public string NoteId { get { return _meta.Id; } }

        public NoteForm(QingAppContext app, DataStore store, ThumbCache thumbs, NoteMeta meta, Rectangle bounds)
        {
            _app = app;
            _store = store;
            _thumbs = thumbs;
            _meta = meta;
            if (_meta.Images == null) _meta.Images = new List<ImageRef>();
            _paper = Palette.Paper(_meta.Tint);
            _loading = true;

            CornerRadius = 16;
            ResizeBorder = 6;
            ShowInTaskbar = false;
            BackColor = _paper.Bg;
            BorderColor = _paper.Line;
            TopMost = _meta.AlwaysOnTop;
            Text = "轻记便签";
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            MinimumSize = new Size(Ui.S(340f), Ui.S(360f));
            Size = new Size(Math.Max(Ui.S(340f), bounds.Width), Math.Max(Ui.S(360f), bounds.Height));
            Location = new Point(bounds.X, bounds.Y);

            BuildControls();
            LoadContent();
            _loading = false;
            _everHadContent = HasMeaningfulContent();
        }

        private int S(float v) { return Ui.S(v); }

        private void BuildControls()
        {
            _tips = new ToolTip();
            _tips.AutoPopDelay = 5000;
            _tips.InitialDelay = 320;
            _tips.ShowAlways = true;

            _rtb = new RichTextBox();
            _rtb.BorderStyle = BorderStyle.None;
            _rtb.BackColor = _paper.Bg;
            _rtb.ForeColor = Palette.Ink;
            _rtb.Font = Fonts.Regular(10.5f);
            _rtb.DetectUrls = true;
            _rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
            _rtb.AcceptsTab = false;
            _rtb.HideSelection = false;
            _rtb.ShortcutsEnabled = true;
            _rtb.AllowDrop = true;
            _rtb.TextChanged += OnRtbChanged;
            _rtb.SelectionChanged += delegate { UpdateFormatStates(); };
            _rtb.LinkClicked += OnLinkClicked;
            _rtb.KeyDown += OnRtbKeyDown;
            _rtb.Enter += delegate { UpdatePlaceholder(); };
            _rtb.Leave += delegate { UpdatePlaceholder(); };
            _rtb.DragEnter += OnDragEnter;
            _rtb.DragDrop += OnDragDrop;
            Controls.Add(_rtb);

            _placeholder = new Label();
            _placeholder.AutoSize = false;
            _placeholder.BackColor = _paper.Bg;
            _placeholder.ForeColor = Palette.Muted;
            _placeholder.Font = Fonts.Regular(10.5f);
            _placeholder.Text = "在这里写下你的想法…\r\n也可以按 Ctrl+V 粘贴图片，或把图片拖进来";
            _placeholder.Cursor = Cursors.IBeam;
            _placeholder.Visible = false;
            _placeholder.AllowDrop = true;
            _placeholder.Click += delegate { _rtb.Focus(); };
            _placeholder.DragEnter += OnDragEnter;
            _placeholder.DragDrop += OnDragDrop;
            Controls.Add(_placeholder);
            _placeholder.BringToFront();

            _strip = new ImageStrip();
            _strip.Visible = false;
            _strip.ViewRequested += OpenViewer;
            _strip.RemoveRequested += ConfirmRemoveImage;
            _strip.ContextRequested += ShowImageMenu;
            Controls.Add(_strip);
            _strip.SendToBack();

            _titleBox = new TextBox();
            _titleBox.Multiline = true;
            _titleBox.BorderStyle = BorderStyle.None;
            _titleBox.BackColor = _paper.Bg;
            _titleBox.ForeColor = Palette.Ink;
            _titleBox.Font = Fonts.Bold(13.5f);
            _titleBox.AcceptsReturn = false;
            _titleBox.WordWrap = false;
            _titleBox.ScrollBars = ScrollBars.None;
            _titleBox.TextChanged += OnTitleChanged;
            _titleBox.KeyDown += OnTitleKeyDown;
            _titleBox.Enter += delegate { UpdateTitlePlaceholder(); };
            _titleBox.Leave += delegate { UpdateTitlePlaceholder(); };
            Controls.Add(_titleBox);

            _titlePlaceholder = new Label();
            _titlePlaceholder.AutoSize = false;
            _titlePlaceholder.BackColor = _paper.Bg;
            _titlePlaceholder.ForeColor = Palette.Muted;
            _titlePlaceholder.Font = Fonts.Bold(13.5f);
            _titlePlaceholder.Text = "便签标题（可留空）";
            _titlePlaceholder.TextAlign = ContentAlignment.TopLeft;
            _titlePlaceholder.Cursor = Cursors.IBeam;
            _titlePlaceholder.Click += delegate { _titleBox.Focus(); };
            Controls.Add(_titlePlaceholder);
            _titlePlaceholder.BringToFront();

            _fmtB = MakeFormatButton(FormatKind.Bold, delegate { ToggleStyle(FontStyle.Bold); });
            _fmtI = MakeFormatButton(FormatKind.Italic, delegate { ToggleStyle(FontStyle.Italic); });
            _fmtU = MakeFormatButton(FormatKind.Underline, delegate { ToggleStyle(FontStyle.Underline); });
            _fmtBullet = MakeFormatButton(FormatKind.Bullet, delegate { ToggleBullet(); });
            Controls.Add(_fmtB); Controls.Add(_fmtI); Controls.Add(_fmtU); Controls.Add(_fmtBullet);
            _tips.SetToolTip(_fmtB, "加粗（Ctrl+B）");
            _tips.SetToolTip(_fmtI, "斜体（Ctrl+I）");
            _tips.SetToolTip(_fmtU, "下划线（Ctrl+U）");
            _tips.SetToolTip(_fmtBullet, "项目符号列表");

            _insertBtn = new SoftButton();
            _insertBtn.Text = "插入图片";
            _insertBtn.Icon = IconKind.Image;
            _insertBtn.Kind = ButtonKind.Soft;
            _insertBtn.Bold = false;
            _insertBtn.Radius = -1f;
            _insertBtn.IconSize = 14f;
            _insertBtn.PadX = 11f;
            _insertBtn.Click += delegate { PickImages(); };
            Controls.Add(_insertBtn);
            _tips.SetToolTip(_insertBtn, "插入图片（也可以直接粘贴或拖入图片）");

            Color btnBack = _paper.Bg;
            Color hover = Gfx.Blend(_paper.Bg, _paper.Accent, 0.14f);

            _tintBtn = new IconButton();
            _tintBtn.ShowTintDot = true;
            _tintBtn.TintColor = _paper.Swatch;
            _tintBtn.BackColor = btnBack;
            _tintBtn.HoverBack = hover;
            _tintBtn.Click += delegate { CycleTint(); };
            Controls.Add(_tintBtn);
            _tips.SetToolTip(_tintBtn, "换一种纸色");

            _pinBtn = new IconButton();
            _pinBtn.Icon = _meta.AlwaysOnTop ? IconKind.PinFilled : IconKind.Pin;
            _pinBtn.Selected = _meta.AlwaysOnTop;
            _pinBtn.IconSize = 16f;
            _pinBtn.IconColor = Palette.InkSoft;
            _pinBtn.SelectedIconColor = _paper.AccentDark;
            _pinBtn.BackColor = btnBack;
            _pinBtn.HoverBack = hover;
            _pinBtn.SelectedBack = Gfx.Blend(_paper.Bg, _paper.Accent, 0.2f);
            _pinBtn.Click += delegate { TogglePin(); };
            Controls.Add(_pinBtn);
            _tips.SetToolTip(_pinBtn, _meta.AlwaysOnTop ? "取消窗口置顶" : "窗口置顶");

            _delBtn = new IconButton();
            _delBtn.Icon = IconKind.Trash;
            _delBtn.IconSize = 16f;
            _delBtn.DangerHover = true;
            _delBtn.DangerHoverBack = Palette.DangerWash;
            _delBtn.IconColor = Palette.InkSoft;
            _delBtn.BackColor = btnBack;
            _delBtn.HoverBack = hover;
            _delBtn.Click += delegate { _app.DeleteNoteWithConfirm(_meta.Id, this); };
            Controls.Add(_delBtn);
            _tips.SetToolTip(_delBtn, "删除这条便签");

            _closeBtn = new IconButton();
            _closeBtn.Icon = IconKind.Close;
            _closeBtn.IconSize = 15f;
            _closeBtn.IconColor = Palette.InkSoft;
            _closeBtn.BackColor = btnBack;
            _closeBtn.HoverBack = hover;
            _closeBtn.Click += delegate { Close(); };
            Controls.Add(_closeBtn);
            _tips.SetToolTip(_closeBtn, "关闭小窗（内容已自动保存）");

            _imgMenu = new ContextMenuStrip();
            MenuUtil.Style(_imgMenu);
            _imgViewItem = MenuUtil.Item("查看大图", delegate { OpenViewer(_menuImgIndex); }, true);
            _imgRemoveItem = MenuUtil.Item("移除这张图片", delegate
            {
                if (_menuImgIndex >= 0 && _menuImgIndex < _meta.Images.Count)
                {
                    ImageRef target = _meta.Images[_menuImgIndex];
                    ConfirmRemoveImage(target);
                }
            }, false);
            _imgMenu.Items.Add(_imgViewItem);
            _imgMenu.Items.Add(_imgRemoveItem);

            _saveTimer = new Timer();
            _saveTimer.Interval = 550;
            _saveTimer.Tick += delegate { _saveTimer.Stop(); SaveNow(); };

            ApplyPaperColors(false);
        }

        private FormatButton MakeFormatButton(FormatKind kind, EventHandler onClick)
        {
            FormatButton b = new FormatButton();
            b.Kind = kind;
            b.Size = new Size(S(28f), S(28f));
            b.Click += onClick;
            return b;
        }

        private void LoadContent()
        {
            string plain = _meta.PlainText ?? "";
            string derived = TextUtil.MakeTitle("", plain, _meta.Images.Count);
            string explicitTitle = (_meta.Title == derived) ? "" : (_meta.Title ?? "");
            _titleBox.Text = explicitTitle;

            if (!string.IsNullOrEmpty(_meta.Rtf))
            {
                try { _rtb.Rtf = _meta.Rtf; }
                catch { _rtb.Text = plain; }
            }
            else _rtb.Text = plain;

            _rtb.Select(_rtb.TextLength, 0);
            RefreshImages(false);
            UpdatePlaceholder();
            UpdateTitlePlaceholder();
            UpdateFormatStates();
        }

        private bool HasMeaningfulContent()
        {
            if (_meta.Images != null && _meta.Images.Count > 0) return true;
            if (!string.IsNullOrWhiteSpace(_titleBox.Text)) return true;
            if (!string.IsNullOrWhiteSpace(_rtb.Text)) return true;
            return false;
        }

        private bool IsEmptyNow()
        {
            return (_meta.Images == null || _meta.Images.Count == 0)
                && string.IsNullOrWhiteSpace(_titleBox.Text)
                && string.IsNullOrWhiteSpace(_rtb.Text);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                Native.SetCueBanner(_titleBox.Handle, "便签标题（可留空）");
            }
            catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try { Native.SetCueBanner(_titleBox.Handle, "便签标题（可留空）"); } catch { }
            _rtb.Focus();
            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.SelectionLength = 0;
            UpdatePlaceholder();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_rtb == null || _placeholder == null || _titlePlaceholder == null || _strip == null || _titleBox == null || _fmtB == null || _fmtI == null || _fmtU == null || _fmtBullet == null || _insertBtn == null || _tintBtn == null || _pinBtn == null || _delBtn == null || _closeBtn == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;

            // title bar icon buttons
            int tb = S(30f), ty = S(7f), right = S(12f);
            _closeBtn.SetBounds(W - right - tb, ty, tb, tb);
            _delBtn.SetBounds(W - right - tb * 2, ty, tb, tb);
            _pinBtn.SetBounds(W - right - tb * 3, ty, tb, tb);
            _tintBtn.SetBounds(W - right - tb * 4, ty, tb, tb);

            _titleBox.SetBounds(S(18f), S(41f), Math.Max(S(60f), W - S(36f)), S(34f));
            _titlePlaceholder.SetBounds(_titleBox.Left + S(4f), _titleBox.Top + S(1f), Math.Max(S(40f), _titleBox.Width - S(8f)), _titleBox.Height - S(2f));
            if (_titlePlaceholder.Visible) _titlePlaceholder.BringToFront();

            int fy = S(88f), fh = S(28f);
            _fmtB.SetBounds(S(15f), fy, S(28f), fh);
            _fmtI.SetBounds(S(45f), fy, S(28f), fh);
            _fmtU.SetBounds(S(75f), fy, S(28f), fh);
            _fmtBullet.SetBounds(S(105f), fy, S(28f), fh);
            _insertBtn.Size = new Size(_insertBtn.PreferredWidth(), fh);
            _insertBtn.Location = new Point(S(146f), fy);

            int footerTop = H - S(32f);
            bool hasImages = _meta.Images != null && _meta.Images.Count > 0;
            int rtbBottom = footerTop - S(2f);
            if (hasImages)
            {
                int stripH = S(94f);
                _stripRect = new Rectangle(S(16f), footerTop - S(4f) - stripH, Math.Max(S(80f), W - S(32f)), stripH);
                _strip.Bounds = _stripRect;
                _strip.Visible = true;
                rtbBottom = _stripRect.Y - S(8f);
            }
            else
            {
                _strip.Visible = false;
                _stripRect = Rectangle.Empty;
            }
            int rtbTop = S(124f);
            int rtbH = Math.Max(S(28f), rtbBottom - rtbTop);
            _rtb.SetBounds(S(18f), rtbTop, Math.Max(S(60f), W - S(36f)), rtbH);
            _placeholder.SetBounds(S(22f), rtbTop + S(4f), Math.Max(S(60f), W - S(48f)), S(56f));
            if (_placeholder.Visible) _placeholder.BringToFront();
        }

        // ---------------- Content & save ----------------

        private void OnTitleKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                _rtb.Focus();
                _rtb.SelectionStart = _rtb.TextLength;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                _rtb.Focus();
            }
        }

        private void OnTitleChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            string t = _titleBox.Text ?? "";
            if (t.IndexOf('\n') >= 0 || t.IndexOf('\r') >= 0)
            {
                int pos = _titleBox.SelectionStart;
                string clean = t.Replace("\r", "").Replace("\n", " ");
                _titleBox.Text = clean;
                _titleBox.SelectionStart = Math.Min(pos, clean.Length);
                return;
            }
            if (!string.IsNullOrWhiteSpace(t)) _everHadContent = true;
            UpdateTitlePlaceholder();
            MarkDirty();
        }

        private void UpdateTitlePlaceholder()
        {
            if (_titlePlaceholder == null || _titleBox == null) return;
            bool show = _titleBox.TextLength == 0;
            if (_titlePlaceholder.Visible != show) _titlePlaceholder.Visible = show;
            if (show) _titlePlaceholder.BringToFront();
        }

        private void OnRtbChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            if (_rtb.TextLength > 0 && !string.IsNullOrWhiteSpace(_rtb.Text)) _everHadContent = true;
            UpdatePlaceholder();
            MarkDirty();
        }

        private void UpdatePlaceholder()
        {
            if (_placeholder == null || _rtb == null) return;
            bool show = _rtb.TextLength == 0;
            if (_placeholder.Visible != show) _placeholder.Visible = show;
            if (show) _placeholder.BringToFront();
        }

        private void MarkDirty()
        {
            _dirty = true;
            _savedState = false;
            _saveError = null;
            if (_saveTimer != null)
            {
                _saveTimer.Stop();
                _saveTimer.Start();
            }
            InvalidateChrome();
        }

        private void UpdateMetaBounds()
        {
            if (WindowState == FormWindowState.Normal)
            {
                _meta.X = Left; _meta.Y = Top; _meta.W = Width; _meta.H = Height;
            }
        }

        public void SaveNow()
        {
            if (_loading || _deleted) return;
            if (_saveTimer != null) _saveTimer.Stop();
            try
            {
                UpdateMetaBounds();
                string plain = _rtb.Text ?? "";
                string rtf = _rtb.Rtf ?? "";
                string titleInput = (_titleBox.Text ?? "").Trim();
                _store.SaveNote(_meta, rtf, plain, titleInput, _dirty);
                _dirty = false;
                _savedState = true;
                _saveError = null;
                InvalidateChrome();
            }
            catch (Exception ex)
            {
                _savedState = false;
                _saveError = ex.Message;
                InvalidateChrome();
                if (!_saveErrorShown)
                {
                    _saveErrorShown = true;
                    ConfirmDialog.Alert(this, "自动保存失败", "便签内容未能写入 data.db。\n请确认程序所在文件夹可写、磁盘空间充足。\n\n" + ex.Message);
                }
            }
        }

        public void PrepareDelete()
        {
            _deleted = true;
            _dirty = false;
            if (_saveTimer != null) _saveTimer.Stop();
            if (_viewer != null && !_viewer.IsDisposed) { try { _viewer.Close(); } catch { } }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_saveTimer != null) _saveTimer.Stop();
            if (_deleted)
            {
                base.OnFormClosing(e);
                return;
            }
            if (!_everHadContent && IsEmptyNow())
            {
                DeleteOnClose = true;
                _dirty = false;
                base.OnFormClosing(e);
                return;
            }
            SaveNow();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_saveTimer != null) { _saveTimer.Dispose(); _saveTimer = null; }
            if (_viewer != null && !_viewer.IsDisposed) { try { _viewer.Close(); } catch { } }
            base.OnFormClosed(e);
        }

        private void OpenLink(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            string u = url.Trim();
            if (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                try { Process.Start(u); } catch { }
            }
        }

        private void OnLinkClicked(object sender, LinkClickedEventArgs e)
        {
            OpenLink(e.LinkText);
        }

        // ---------------- Formatting ----------------

        private void OnRtbKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.V)
            {
                if (TryPasteImage())
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                }
                return;
            }
            if (e.Control && e.KeyCode == Keys.B) { e.SuppressKeyPress = true; e.Handled = true; ToggleStyle(FontStyle.Bold); return; }
            if (e.Control && e.KeyCode == Keys.I) { e.SuppressKeyPress = true; e.Handled = true; ToggleStyle(FontStyle.Italic); return; }
            if (e.Control && e.KeyCode == Keys.U) { e.SuppressKeyPress = true; e.Handled = true; ToggleStyle(FontStyle.Underline); return; }
            if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; e.Handled = true; SaveNow(); return; }
        }

        private void ToggleStyle(FontStyle style)
        {
            Font cur = _rtb.SelectionFont;
            float size = 10.5f;
            FontStyle ns = FontStyle.Regular;
            if (cur != null)
            {
                size = cur.Size;
                ns = cur.Style;
            }
            if ((ns & style) == style) ns &= ~style; else ns |= style;
            Font nf = Fonts.F(size, ns);
            _rtb.SelectionFont = nf;
            UpdateFormatStates();
            _rtb.Focus();
        }

        private void ToggleBullet()
        {
            _rtb.SelectionBullet = !_rtb.SelectionBullet;
            UpdateFormatStates();
            _rtb.Focus();
        }

        private void UpdateFormatStates()
        {
            if (_fmtB == null || _rtb == null) return;
            Font f = _rtb.SelectionFont;
            _fmtB.Selected = f != null && f.Bold;
            _fmtI.Selected = f != null && f.Italic;
            _fmtU.Selected = f != null && f.Underline;
            _fmtBullet.Selected = _rtb.SelectionBullet;
        }

        // ---------------- Theme / pin ----------------

        private void ApplyPaperColors(bool invalidateAll)
        {
            Color bg = _paper.Bg;
            Color hover = Gfx.Blend(_paper.Bg, _paper.Accent, 0.14f);
            Color selBack = Gfx.Blend(_paper.Bg, _paper.Accent, 0.22f);
            BorderColor = _paper.Line;

            _rtb.BackColor = bg;
            _placeholder.BackColor = bg;
            _titleBox.BackColor = bg;
            if (_titlePlaceholder != null) _titlePlaceholder.BackColor = bg;

            IconButton[] ibs = new IconButton[] { _tintBtn, _pinBtn, _delBtn, _closeBtn };
            foreach (IconButton ib in ibs)
            {
                if (ib == null) continue;
                ib.BackColor = bg;
                ib.HoverBack = ib.DangerHover ? Palette.DangerWash : hover;
            }
            if (_pinBtn != null)
            {
                _pinBtn.SelectedBack = selBack;
                _pinBtn.SelectedIconColor = _paper.AccentDark;
                _pinBtn.IconColor = Palette.InkSoft;
            }
            if (_tintBtn != null) _tintBtn.TintColor = _paper.Swatch;

            FormatButton[] fbs = new FormatButton[] { _fmtB, _fmtI, _fmtU, _fmtBullet };
            foreach (FormatButton fb in fbs)
            {
                if (fb == null) continue;
                fb.ApplyBack(bg, hover, selBack);
                fb.SelectedColor = _paper.AccentDark;
                fb.NormalColor = Palette.InkSoft;
                fb.Invalidate();
            }
            if (_strip != null) _strip.SetContent(_meta.Images, _thumbs, _paper);

            if (invalidateAll)
            {
                BackColor = bg;
                try { UpdateRoundedRegion(); } catch { }
                Invalidate(true);
            }
        }

        private void CycleTint()
        {
            _meta.Tint = (_meta.Tint + 1) % Palette.Papers.Length;
            _paper = Palette.Paper(_meta.Tint);
            ApplyPaperColors(true);
            _everHadContent = true;
            _dirty = true;
            SaveNow();
            _rtb.Focus();
        }

        private void TogglePin()
        {
            _meta.AlwaysOnTop = !_meta.AlwaysOnTop;
            TopMost = _meta.AlwaysOnTop;
            _pinBtn.Selected = _meta.AlwaysOnTop;
            _pinBtn.Icon = _meta.AlwaysOnTop ? IconKind.PinFilled : IconKind.Pin;
            _pinBtn.Invalidate();
            _tips.SetToolTip(_pinBtn, _meta.AlwaysOnTop ? "取消窗口置顶" : "窗口置顶");
            _everHadContent = true;
            _dirty = true;
            SaveNow();
            _rtb.Focus();
        }

        // ---------------- Images ----------------

        private void RefreshImages(bool relayout)
        {
            _strip.SetContent(_meta.Images, _thumbs, _paper);
            if (relayout) PerformLayout();
            InvalidateChrome();
        }

        private void PickImages()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "插入图片";
                d.Multiselect = true;
                d.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|所有文件|*.*";
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    InsertImageFiles(d.FileNames);
                }
            }
            if (!_deleted && Visible) _rtb.Focus();
        }

        private void InsertImageFiles(IEnumerable<string> files)
        {
            int added = 0;
            string firstError = null;
            foreach (string path in files)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                try
                {
                    ImageRef r = _store.AddImageFromFile(_meta.Id, path);
                    _meta.Images.Add(r);
                    added++;
                }
                catch (Exception ex)
                {
                    if (firstError == null) firstError = ex.Message;
                }
            }
            if (added > 0)
            {
                _everHadContent = true;
                RefreshImages(true);
                _dirty = true;
                SaveNow();
                _rtb.SelectionStart = _rtb.TextLength;
                _rtb.Focus();
            }
            if (firstError != null)
            {
                ConfirmDialog.Alert(this, "有图片未能添加", "部分文件无法读取为图片，已跳过。\n支持 PNG、JPG、BMP、GIF、TIFF。\n\n" + firstError);
            }
        }

        private bool TryPasteImage()
        {
            try
            {
                if (Clipboard.ContainsFileDropList())
                {
                    List<string> imgs = new List<string>();
                    foreach (string f in Clipboard.GetFileDropList())
                        if (!string.IsNullOrEmpty(f) && ImageHelper.IsImageExt(Path.GetExtension(f))) imgs.Add(f);
                    if (imgs.Count > 0)
                    {
                        InsertImageFiles(imgs);
                        return true;
                    }
                }
                if (Clipboard.ContainsImage())
                {
                    Image img = Clipboard.GetImage();
                    if (img != null)
                    {
                        using (img)
                        {
                            ImageRef r = _store.AddImageFromBitmap(_meta.Id, img, "粘贴的图片.png");
                            _meta.Images.Add(r);
                        }
                        _everHadContent = true;
                        RefreshImages(true);
                        _dirty = true;
                        SaveNow();
                        _rtb.SelectionStart = _rtb.TextLength;
                        _rtb.Focus();
                        return true;
                    }
                }
            }
            catch (ExternalException)
            {
                try
                {
                    Thread.Sleep(60);
                    if (Clipboard.ContainsImage())
                    {
                        Image img = Clipboard.GetImage();
                        if (img != null)
                        {
                            using (img)
                            {
                                ImageRef r = _store.AddImageFromBitmap(_meta.Id, img, "粘贴的图片.png");
                                _meta.Images.Add(r);
                            }
                            _everHadContent = true;
                            RefreshImages(true);
                            _dirty = true;
                            SaveNow();
                            _rtb.SelectionStart = _rtb.TextLength;
                            _rtb.Focus();
                            return true;
                        }
                    }
                }
                catch { }
            }
            catch (Exception ex)
            {
                ConfirmDialog.Alert(this, "图片粘贴失败", ex.Message);
                return true;
            }
            return false;
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null)
                {
                    foreach (string f in files)
                    {
                        if (ImageHelper.IsImageExt(Path.GetExtension(f))) { e.Effect = DragDropEffects.Copy; return; }
                    }
                }
            }
            e.Effect = DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return;
            List<string> imgs = new List<string>();
            foreach (string f in files)
                if (ImageHelper.IsImageExt(Path.GetExtension(f))) imgs.Add(f);
            if (imgs.Count > 0) InsertImageFiles(imgs);
        }

        private void OpenViewer(int index)
        {
            if (_meta.Images == null || _meta.Images.Count == 0) return;
            if (index < 0) index = 0;
            if (index >= _meta.Images.Count) index = _meta.Images.Count - 1;
            if (_viewer == null || _viewer.IsDisposed)
            {
                _viewer = new ImageViewerForm(this, _meta.Images, index, _store);
                _viewer.FormClosed += delegate { _viewer = null; _rtb.Focus(); };
                _viewer.Show(this);
                _viewer.Activate();
            }
            else
            {
                _viewer.SwitchTo(index);
                _viewer.Activate();
                Native.SetForegroundWindow(_viewer.Handle);
            }
        }

        private void ShowImageMenu(int index, Point screen)
        {
            if (index < 0 || index >= _meta.Images.Count) return;
            _menuImgIndex = index;
            _imgViewItem.Text = "查看大图";
            _imgMenu.Show(screen);
        }

        private void ConfirmRemoveImage(ImageRef img)
        {
            if (img == null) return;
            string name = string.IsNullOrEmpty(img.OriginalName) ? "这张图片" : "「" + img.OriginalName + "」";
            bool ok = ConfirmDialog.Confirm(this, "移除这张图片？", name + " 会从这条便签和 images 文件夹中移除，此操作无法撤销。", "移除", true);
            if (!ok) return;
            if (_viewer != null && !_viewer.IsDisposed) { try { _viewer.Close(); } catch { } _viewer = null; }
            try
            {
                _store.RemoveImage(img);
            }
            catch (Exception ex)
            {
                ConfirmDialog.Alert(this, "移除失败", ex.Message);
                return;
            }
            _meta.Images.RemoveAll(delegate(ImageRef x) { return x.Id == img.Id; });
            _everHadContent = true;
            RefreshImages(true);
            _dirty = true;
            SaveNow();
            _rtb.Focus();
        }

        // ---------------- Header dragging / painting ----------------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < S(42f)) BeginDrag();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = e.Y < S(40f) ? Cursors.SizeAll : Cursors.Default;
            base.OnMouseMove(e);
        }

        private void InvalidateChrome()
        {
            if (IsDisposed || Disposing) return;
            Invalidate(new Rectangle(Math.Max(0, Width - S(110f)), S(86f), S(100f), S(34f)));
            Invalidate(new Rectangle(0, Height - S(34f), Width, S(34f)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int W = ClientSize.Width, H = ClientSize.Height;

            // header mark
            Icons.Draw(g, IconKind.Leaf, new RectangleF(S(20f), S(14f), Sf(15f), Sf(15f)), _paper.Accent, Sf(1.7f));
            TextRenderer.DrawText(g, "轻记 · " + _paper.Name + "纸", Fonts.Bold(8.6f), new Rectangle(S(40f), S(7f), S(200f), S(28f)), _paper.AccentDark,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // divider
            using (Pen p = new Pen(_paper.Line, 1f)) g.DrawLine(p, S(18f), S(83f), W - S(18f), S(83f));

            // save status
            string statusText = _savedState ? "已保存" : (_saveError != null ? "保存失败" : "保存中…");
            Color statusColor = _saveError != null ? Palette.DangerDark : Palette.Muted;
            Font sf = Fonts.Regular(8.5f);
            Size stSize = TextRenderer.MeasureText(statusText, sf, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            bool showCheck = _savedState;
            int iconW = showCheck ? S(11f) + S(4f) : 0;
            float startX = W - S(18f) - stSize.Width - iconW;
            float sy = S(88f), sh = S(28f);
            if (showCheck)
            {
                Icons.Draw(g, IconKind.Check, new RectangleF(startX, sy + (sh - Sf(11f)) / 2f, Sf(11f), Sf(11f)), Palette.MintDark, Sf(1.7f));
            }
            TextRenderer.DrawText(g, statusText, sf, new Rectangle((int)(startX + iconW), (int)sy, stSize.Width + S(2f), (int)sh), statusColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            // footer
            string plain = _rtb.Text ?? "";
            int chars = 0;
            foreach (char c in plain) if (!char.IsWhiteSpace(c)) chars++;
            string left = "自动保存到本机 data.db";
            TextRenderer.DrawText(g, left, Fonts.Regular(8.4f), new Rectangle(S(18f), H - S(29f), W - S(120f), S(20f)), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (chars > 0)
            {
                TextRenderer.DrawText(g, chars + " 字", Fonts.Regular(8.4f), new Rectangle(W - S(110f), H - S(29f), S(92f), S(20f)), Palette.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            base.OnPaint(e);
        }

        private static float Sf(float v) { return Ui.Sf(v); }
    }
}