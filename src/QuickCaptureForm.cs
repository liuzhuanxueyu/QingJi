using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingJi
{
    public class QuickCaptureForm : SoftForm
    {
        private readonly QingAppContext _app;
        private readonly TextBox _box;
        private readonly Label _ph;
        private readonly IconButton _closeBtn;
        private readonly SoftButton _saveBtn;
        private bool _allowClose;
        private Rectangle _panelRect;

        public QuickCaptureForm(QingAppContext app)
        {
            _app = app;
            CornerRadius = 18;
            ResizeBorder = 0;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(0xFF, 0xFD, 0xFA);
            BorderColor = Palette.Line;
            Size = new Size(Ui.S(436f), Ui.S(304f));

            _box = new TextBox();
            _box.Multiline = true;
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Color.FromArgb(0xF4, 0xF9, 0xF5);
            _box.ForeColor = Palette.Ink;
            _box.Font = Fonts.Regular(10.5f);
            _box.ScrollBars = ScrollBars.Vertical;
            _box.AcceptsReturn = true;
            _box.AcceptsTab = false;
            _box.TextChanged += delegate { UpdatePlaceholder(); };
            _box.Enter += delegate { UpdatePlaceholder(); };
            _box.Leave += delegate { UpdatePlaceholder(); };
            _box.KeyDown += OnBoxKeyDown;
            Controls.Add(_box);

            _ph = new Label();
            _ph.AutoSize = false;
            _ph.BackColor = Color.FromArgb(0xF4, 0xF9, 0xF5);
            _ph.ForeColor = Palette.Muted;
            _ph.Font = Fonts.Regular(10.5f);
            _ph.Text = "随手写点什么…\r\n记下灵感、待办或一句碎碎念";
            _ph.Cursor = Cursors.IBeam;
            _ph.Click += delegate { _box.Focus(); };
            Controls.Add(_ph);
            _ph.BringToFront();

            _closeBtn = new IconButton();
            _closeBtn.Icon = IconKind.Close;
            _closeBtn.IconSize = 15f;
            _closeBtn.BackColor = BackColor;
            _closeBtn.HoverBack = Palette.MintWash;
            _closeBtn.IconColor = Palette.InkSoft;
            _closeBtn.Click += delegate { HideQuick(); };
            Controls.Add(_closeBtn);

            _saveBtn = new SoftButton();
            _saveBtn.Text = "保存便签";
            _saveBtn.Kind = ButtonKind.Primary;
            _saveBtn.Radius = -1f;
            _saveBtn.Size = new Size(Math.Max(Ui.S(112f), _saveBtn.PreferredWidth() + Ui.S(10f)), Ui.S(38f));
            _saveBtn.Click += delegate { SaveAndClose(); };
            Controls.Add(_saveBtn);
        }

        private void UpdatePlaceholder()
        {
            if (_ph == null || _box == null) return;
            _ph.Visible = _box.TextLength == 0;
        }

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                SaveAndClose();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_box == null || _ph == null || _closeBtn == null || _saveBtn == null) return;
            int sw = Ui.S(20f);
            int top = Ui.S(54f);
            int bottom = Height - Ui.S(58f);
            _panelRect = new Rectangle(sw, top, Width - sw * 2, bottom - top);
            _box.SetBounds(sw + Ui.S(12f), top + Ui.S(11f), Width - sw * 2 - Ui.S(24f), _panelRect.Height - Ui.S(22f));
            _ph.SetBounds(_box.Left + Ui.S(4f), _box.Top + Ui.S(1f), _box.Width - Ui.S(8f), _box.Height - Ui.S(2f));
            _closeBtn.SetBounds(Width - Ui.S(12f) - Ui.S(30f), Ui.S(11f), Ui.S(30f), Ui.S(30f));
            _saveBtn.Location = new Point(Width - Ui.S(20f) - _saveBtn.Width, Height - Ui.S(50f));
            _box.BackColor = Color.FromArgb(0xF4, 0xF9, 0xF5);
            _ph.BackColor = _box.BackColor;
        }

        public void ShowQuick()
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (int)((wa.Height - Height) * 0.30f);
            Location = new Point(x, Math.Max(wa.Top, y));
            if (!Visible) Show();
            UpdatePlaceholder();
            Activate();
            Native.SetForegroundWindow(Handle);
            _box.Focus();
            _box.SelectionStart = _box.TextLength;
            UpdatePlaceholder();
            Invalidate();
        }

        public void HideQuick()
        {
            if (_box.TextLength > 0) _box.Text = "";
            Hide();
        }

        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        private void SaveAndClose()
        {
            string text = (_box.Text ?? "").Trim();
            if (text.Length == 0)
            {
                _box.Focus();
                return;
            }
            try
            {
                _app.QuickSave(text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存失败：" + ex.Message, "轻记便签", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            HideQuick();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                HideQuick();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                HideQuick();
            }
            else if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SaveAndClose();
            }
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
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Icons.Draw(g, IconKind.Spark, new RectangleF(Ui.Sf(22f), Ui.Sf(17f), Ui.Sf(16f), Ui.Sf(16f)), Palette.MintDark, Ui.Sf(1.6f));
            TextRenderer.DrawText(g, "快速记一笔", Fonts.Bold(11f), new Rectangle(Ui.S(46f), Ui.S(12f), Ui.S(200f), Ui.S(28f)), Palette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            Rectangle pr = _panelRect;
            if (pr.Width > 0 && pr.Height > 0)
            {
                bool focused = _box.Focused;
                Gfx.FillRound(g, new RectangleF(pr.X + 0.5f, pr.Y + 0.5f, pr.Width - 1f, pr.Height - 1f), Ui.Sf(14f), _box.BackColor);
                Gfx.DrawRound(g, new RectangleF(pr.X + 0.5f, pr.Y + 0.5f, pr.Width - 1f, pr.Height - 1f), Ui.Sf(14f),
                    focused ? Color.FromArgb(0xA6, 0xD3, 0xC4) : Color.FromArgb(0xE1, 0xEC, 0xE5), focused ? Ui.Sf(1.4f) : 1f);
            }

            TextRenderer.DrawText(g, "Ctrl + Enter 保存   ·   Esc 取消", Fonts.Regular(8.6f), new Rectangle(Ui.S(22f), Height - Ui.S(48f), Ui.S(240f), Ui.S(34f)), Palette.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            base.OnPaint(e);
        }
    }
}