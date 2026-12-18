using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace QingJi
{
    internal static class Program
    {
        private static uint FolderHash(string dir)
        {
            string s = (dir ?? "").TrimEnd('\\', '/').ToLowerInvariant();
            uint h = 2166136261u;
            foreach (char c in s)
            {
                h ^= c;
                h *= 16777619u;
            }
            return h & 0x7FFFFFFFu;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            bool seedOnly = false;
            if (args != null)
            {
                foreach (string a in args)
                    if (string.Equals(a, "--seed-only", StringComparison.OrdinalIgnoreCase)) seedOnly = true;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                try
                {
                    MessageBox.Show("轻记便签遇到了一点问题：\n\n" + e.Exception.Message, "轻记便签", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch { }
                try
                {
                    File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + e.Exception.ToString() + "\r\n\r\n", Encoding.UTF8);
                }
                catch { }
            };
            Ui.Init();

            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (seedOnly)
            {
                try
                {
                    using (DataStore seedStore = new DataStore(baseDir))
                    {
                        seedStore.Initialize();
                        seedStore.SeedWelcomeIfEmpty();
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("初始化 data.db 失败：\n" + ex.Message, "轻记便签", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return 1;
                }
            }

            uint hashNum = FolderHash(baseDir);
            string hashHex = hashNum.ToString("x8");
            bool createdNew;
            Mutex mutex = new Mutex(true, "Local\\QingJi_" + hashHex, out createdNew);
            if (!createdNew)
            {
                try
                {
                    int msg = Native.RegisterWindowMessage("QingJiShowMain_" + hashHex);
                    Native.PostMessage(new IntPtr(Native.HWND_BROADCAST), msg, new IntPtr((int)hashNum), IntPtr.Zero);
                }
                catch { }
                return 0;
            }

            DataStore store = null;
            try
            {
                try
                {
                    store = new DataStore(baseDir);
                    store.Initialize();
                    if (store.CountNotes() == 0 && store.GetSetting("initialized", "") != "1")
                    {
                        store.SeedWelcomeIfEmpty();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "轻记便签无法读取或写入程序所在文件夹。\n\n" + ex.Message +
                        "\n\n请确认：\n1. 压缩包已完整解压到可写的位置（如桌面或 D 盘），不要直接在压缩包里双击运行；\n2. data.db 没有被其他程序占用或损坏；\n3. 系统为 Windows 10 或 Windows 11。",
                        "轻记便签", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return 1;
                }

                using (store)
                {
                    QingAppContext ctx = new QingAppContext(store, baseDir, hashHex, hashNum);
                    Application.Run(ctx);
                }
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
                try { mutex.Dispose(); } catch { }
            }
            return 0;
        }
    }
}