using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace QingJi
{
    public class QingAppContext : ApplicationContext
    {
        private const int HOTKEY_ID = 0x514A;
        private readonly DataStore _store;
        private readonly string _baseDir;
        private readonly uint _hashNum;
        private readonly int _msgShowMain;
        private readonly ThumbCache _thumbs;

        private readonly Dictionary<string, NoteForm> _notes = new Dictionary<string, NoteForm>();
        private MainForm _main;
        private QuickCaptureForm _quick;
        private ToastForm _toast;
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;
        private Icon _appIcon;
        private bool _exiting;
        private bool _hotkeyOk;
        private int _cascade;

        public MainForm Main { get { return _main; } }

        public QingAppContext(DataStore store, string baseDir, string folderHash, uint hashNum)
        {
            _store = store;
            _baseDir = baseDir;
            _hashNum = hashNum;
            _msgShowMain = Native.RegisterWindowMessage("QingJiShowMain_" + folderHash);
            _thumbs = new ThumbCache(store);

            _main = new MainForm(this, store, _thumbs);
            _main.NewNoteRequested += delegate { CreateAndOpenNewNote(); };
            _main.QuickCaptureRequested += delegate { ShowQuick(); };
            _main.OpenNoteRequested += delegate(string id) { OpenNote(id, true); };
            _main.TogglePinRequested += delegate(string id) { TogglePinned(id); };
            _main.DeleteNoteRequested += delegate(string id, IWin32Window owner) { DeleteNoteWithConfirm(id, owner); };

            BuildTray();
            RegisterHotkey();
            _main.Show();

            // Restore notes that were open at last exit.
            string saved = "";
            try { saved = store.GetSetting("open_ids", ""); } catch { }
            NoteForm last = null;
            if (!string.IsNullOrEmpty(saved))
            {
                string[] ids = saved.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string raw in ids)
                {
                    string id = raw.Trim();
                    if (id.Length == 0) continue;
                    NoteForm f = OpenNote(id, false);
                    if (f != null) last = f;
                }
            }
            if (last != null && !last.IsDisposed) BringForm(last);
            else _main.Activate();

            if (!_hotkeyOk)
            {
                ShowToast("快捷键 Ctrl+Alt+N 被其他程序占用，可从托盘菜单打开速记", null);
            }
        }

        // ---------------- Tray & hotkey ----------------

        private Icon LoadAppIcon()
        {
            try
            {
                Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ic != null) return ic;
            }
            catch { }
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("QingJi.App.ico"))
                {
                    if (st != null) return new Icon(st);
                }
            }
            catch { }
            return SystemIcons.Application;
        }

        private void BuildTray()
        {
            _appIcon = LoadAppIcon();
            _tray = new NotifyIcon();
            _tray.Icon = _appIcon;
            _tray.Text = "轻记便签 · 轻轻记下，随时翻开";
            _tray.Visible = true;

            _trayMenu = new ContextMenuStrip();
            MenuUtil.Style(_trayMenu);
            _trayMenu.Items.Add(MenuUtil.Item("打开轻记", delegate { ShowMain(); }, true));
            _trayMenu.Items.Add(MenuUtil.Item("快速记一笔   Ctrl+Alt+N", delegate { ShowQuick(); }, false));
            _trayMenu.Items.Add(MenuUtil.Item("新建便签小窗", delegate { CreateAndOpenNewNote(); }, false));
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(MenuUtil.Item("退出轻记", delegate { ExitApp(); }, false));
            _tray.ContextMenuStrip = _trayMenu;
            _tray.DoubleClick += delegate { ShowMain(); };
        }

        private void RegisterHotkey()
        {
            try
            {
                _hotkeyOk = Native.RegisterHotKey(_main.Handle, HOTKEY_ID, 0x0001u | 0x0002u, (uint)Keys.N);
            }
            catch { _hotkeyOk = false; }
        }

        public bool HandleMainMessage(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt64() == HOTKEY_ID)
            {
                ShowQuick();
                m.Result = IntPtr.Zero;
                return true;
            }
            if (_msgShowMain != 0 && m.Msg == _msgShowMain)
            {
                if (m.WParam.ToInt64() == _hashNum) ShowMain();
                m.Result = IntPtr.Zero;
                return true;
            }
            if (m.Msg == Native.WM_QUERYENDSESSION)
            {
                SaveAllOpenNotes();
                m.Result = new IntPtr(1);
                return true;
            }
            return false;
        }

        // ---------------- Main window ----------------

        public void ShowMain()
        {
            if (_exiting || _main == null || _main.IsDisposed) return;
            if (!_main.Visible) _main.Show();
            if (_main.WindowState == FormWindowState.Minimized) _main.WindowState = FormWindowState.Normal;
            _main.Activate();
            Native.SetForegroundWindow(_main.Handle);
            _main.BringToFront();
        }

        public void OnMainHidden()
        {
            if (_exiting) return;
            try
            {
                if (_store.GetSetting("tray_tip_shown", "") != "1")
                {
                    _store.SetSetting("tray_tip_shown", "1");
                    ShowToast("轻记已收进系统托盘 · 按 Ctrl+Alt+N 随时速记", null);
                }
            }
            catch { }
        }

        // ---------------- Toast ----------------

        private void ShowToast(string text, Action onClick)
        {
            if (_exiting) return;
            if (_toast == null || _toast.IsDisposed) _toast = new ToastForm();
            _toast.ShowMessage(text, onClick);
        }

        // ---------------- Notes ----------------

        private Rectangle DefaultNoteBounds()
        {
            Rectangle wa;
            if (_main != null && _main.Visible) wa = Screen.FromControl(_main).WorkingArea;
            else wa = Screen.PrimaryScreen.WorkingArea;
            int nw = Math.Min(Ui.S(440f), wa.Width - Ui.S(20f));
            int nh = Math.Min(Ui.S(540f), wa.Height - Ui.S(20f));
            if (nw < Ui.S(340f)) nw = Math.Min(wa.Width, Ui.S(340f));
            if (nh < Ui.S(360f)) nh = Math.Min(wa.Height, Ui.S(360f));

            int x, y;
            if (_main != null && _main.Visible && wa.Right - _main.Right >= nw + Ui.S(10f))
            {
                int step = _cascade++ % 8;
                x = _main.Right + Ui.S(16f) + step * Ui.S(24f);
                y = _main.Top + Ui.S(14f) + step * Ui.S(24f);
                if (y + nh > wa.Bottom) y = Math.Max(wa.Top, wa.Bottom - nh - Ui.S(12f));
            }
            else
            {
                int off = (_cascade++ % 6) * Ui.S(26f);
                x = wa.Right - nw - Ui.S(18f) - off;
                y = wa.Top + Ui.S(22f) + off;
            }
            return ClampRect(new Rectangle(x, y, nw, nh), wa, nw, nh);
        }

        private static Rectangle ClampRect(Rectangle r, Rectangle wa, int minW, int minH)
        {
            if (r.Width > wa.Width) r.Width = wa.Width;
            if (r.Height > wa.Height) r.Height = wa.Height;
            if (r.Width < Math.Min(minW, wa.Width)) r.Width = Math.Min(minW, wa.Width);
            if (r.Height < Math.Min(minH, wa.Height)) r.Height = Math.Min(minH, wa.Height);
            if (r.X < wa.Left) r.X = wa.Left;
            if (r.Y < wa.Top) r.Y = wa.Top;
            if (r.X + r.Width > wa.Right) r.X = wa.Right - r.Width;
            if (r.Y + r.Height > wa.Bottom) r.Y = wa.Bottom - r.Height;
            return r;
        }

        private Rectangle ComputeNoteBounds(NoteMeta meta)
        {
            int minW = Ui.S(340f), minH = Ui.S(360f);
            if (meta.W >= Ui.S(280f) && meta.H >= Ui.S(280f))
            {
                Rectangle saved = new Rectangle(meta.X, meta.Y, meta.W, meta.H);
                Screen chosen = null;
                int best = 0;
                foreach (Screen sc in Screen.AllScreens)
                {
                    Rectangle inter = Rectangle.Intersect(saved, sc.WorkingArea);
                    int area = inter.Width > 0 && inter.Height > 0 ? inter.Width * inter.Height : 0;
                    if (area > best) { best = area; chosen = sc; }
                }
                if (chosen != null && best >= Ui.S(70f) * Ui.S(40f))
                {
                    return ClampRect(saved, chosen.WorkingArea, minW, minH);
                }
            }
            return DefaultNoteBounds();
        }

        private void BringForm(Form f)
        {
            if (f == null || f.IsDisposed) return;
            if (!f.Visible) f.Show();
            if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
            f.Activate();
            f.BringToFront();
            try { Native.SetForegroundWindow(f.Handle); } catch { }
        }

        public NoteForm OpenNote(string id, bool activate)
        {
            if (_exiting || string.IsNullOrEmpty(id)) return null;
            NoteForm existing;
            if (_notes.TryGetValue(id, out existing) && existing != null && !existing.IsDisposed)
            {
                if (activate) BringForm(existing);
                return existing;
            }
            NoteMeta meta;
            try { meta = _store.GetNote(id); }
            catch { meta = null; }
            if (meta == null) return null;
            Rectangle bounds = ComputeNoteBounds(meta);
            NoteForm form;
            try { form = new NoteForm(this, _store, _thumbs, meta, bounds); }
            catch (Exception ex)
            {
                ConfirmDialog.Alert(_main, "无法打开便签", ex.Message);
                return null;
            }
            _notes[id] = form;
            form.FormClosed += delegate
            {
                OnNoteClosed(form);
            };
            SaveOpenIds();
            form.Show();
            if (activate) BringForm(form);
            UpdateMainOpenIds();
            return form;
        }

        private void OnNoteClosed(NoteForm form)
        {
            string id = form.NoteId;
            NoteForm cur;
            if (_notes.TryGetValue(id, out cur) && cur == form) _notes.Remove(id);
            if (form.DeleteOnClose)
            {
                try { _store.DeleteNote(id); } catch { }
            }
            if (!_exiting) SaveOpenIds();
            UpdateMainOpenIds();
        }

        private void SaveOpenIds()
        {
            try
            {
                List<string> ids = new List<string>();
                foreach (KeyValuePair<string, NoteForm> kv in _notes)
                {
                    if (kv.Value != null && !kv.Value.IsDisposed) ids.Add(kv.Key);
                }
                _store.SetSetting("open_ids", string.Join(",", ids.ToArray()));
            }
            catch { }
        }

        private void UpdateMainOpenIds()
        {
            if (_main != null && !_main.IsDisposed) _main.UpdateOpenIds(new HashSet<string>(_notes.Keys));
        }

        public void CreateAndOpenNewNote()
        {
            if (_exiting) return;
            try
            {
                NoteMeta meta = _store.CreateNote("", "", null, 0);
                OpenNote(meta.Id, true);
            }
            catch (Exception ex)
            {
                ConfirmDialog.Alert(_main, "无法新建便签", "创建便签失败：\n" + ex.Message);
            }
        }

        private void TogglePinned(string id)
        {
            try
            {
                NoteMeta m = _store.GetNote(id);
                if (m == null) return;
                _store.SetPinned(id, !m.Pinned);
            }
            catch (Exception ex)
            {
                ConfirmDialog.Alert(_main, "操作失败", ex.Message);
            }
        }

        public void DeleteNoteWithConfirm(string id, IWin32Window owner)
        {
            NoteMeta m;
            try { m = _store.GetNote(id); } catch { m = null; }
            if (m == null) return;
            bool ok = ConfirmDialog.Confirm(owner, "删除这条便签？", "「" + m.DisplayTitle + "」的文字和图片都会被永久删除，无法恢复。", "删除", true);
            if (!ok) return;
            DeleteNoteNow(id);
            ShowToast("便签已删除", null);
        }

        private void DeleteNoteNow(string id)
        {
            NoteForm f;
            if (_notes.TryGetValue(id, out f) && f != null && !f.IsDisposed)
            {
                f.PrepareDelete();
                try { f.Close(); } catch { }
            }
            try { _store.DeleteNote(id); } catch { }
            UpdateMainOpenIds();
        }

        // ---------------- Quick capture ----------------

        public void ShowQuick()
        {
            if (_exiting) return;
            if (_quick == null || _quick.IsDisposed) _quick = new QuickCaptureForm(this);
            _quick.ShowQuick();
        }

        public void QuickSave(string text)
        {
            NoteMeta meta = _store.CreateNoteFromPlain(text, 0);
            ShowToast("已存入便签 · 点击打开", delegate { OpenNote(meta.Id, true); });
        }

        // ---------------- Exit / shutdown ----------------

        public void SaveAllOpenNotes()
        {
            try
            {
                List<NoteForm> copy = new List<NoteForm>(_notes.Values);
                foreach (NoteForm f in copy)
                {
                    if (f != null && !f.IsDisposed) f.SaveNow();
                }
                SaveOpenIds();
                if (_main != null && !_main.IsDisposed) _main.SaveBoundsToStore();
            }
            catch { }
        }

        public void ExitApp()
        {
            if (_exiting) return;
            SaveAllOpenNotes();
            _exiting = true;

            List<NoteForm> copy = new List<NoteForm>(_notes.Values);
            foreach (NoteForm f in copy)
            {
                if (f != null && !f.IsDisposed) { try { f.Close(); } catch { } }
            }
            _notes.Clear();
            if (_quick != null && !_quick.IsDisposed) { try { _quick.ForceClose(); } catch { } }
            if (_toast != null && !_toast.IsDisposed) { try { _toast.ForceClose(); } catch { } }
            try { if (_hotkeyOk && _main != null && !_main.IsDisposed) Native.UnregisterHotKey(_main.Handle, HOTKEY_ID); } catch { }
            try
            {
                if (_tray != null)
                {
                    _tray.Visible = false;
                    _tray.ContextMenuStrip = null;
                    _tray.Dispose();
                    _tray = null;
                }
                if (_trayMenu != null) { _trayMenu.Dispose(); _trayMenu = null; }
            }
            catch { }
            if (_main != null && !_main.IsDisposed)
            {
                _main.AllowCloseAndSave();
                try { _main.Close(); } catch { }
            }
            if (_appIcon != null) { try { _appIcon.Dispose(); } catch { } _appIcon = null; }
            _thumbs.Dispose();
            ExitThread();
        }
    }
}