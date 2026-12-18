using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace LiteFinder
{
    // Optional diagnostic log. Set LITEFINDER_TRACE to a file path to record
    // window, focus and file-system probe events while reproducing a problem.
    internal static class Trace
    {
        private static readonly object Gate = new object();
        private static readonly string LogPath = Environment.GetEnvironmentVariable("LITEFINDER_TRACE");

        public static void Write(string message)
        {
            if (string.IsNullOrEmpty(LogPath)) return;
            try
            {
                lock (Gate)
                {
                    File.AppendAllText(LogPath,
                        DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine);
                }
            }
            catch
            {
            }
        }
    }

    internal static class Program
    {
        private const string MutexName = "Local\\LiteFinder.SingleInstance";

        [STAThread]
        private static void Main(string[] args)
        {
            Native.EnableDpiAwareness();

            bool startHidden = false;
            foreach (string argument in args)
            {
                if (string.Equals(argument, "--tray", StringComparison.OrdinalIgnoreCase))
                {
                    startHidden = true;
                }
            }

            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    Native.ShowExistingWindow();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    LogError(e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    LogError(e.ExceptionObject as Exception);
                };

                try
                {
                    Application.Run(new FinderForm(startHidden));
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show(L.T("LiteFinder encountered a problem. Details were written to the log.\n", "轻寻遇到了一个问题，详细信息已写入日志。\n") + ex.Message,
                        L.T("LiteFinder", "轻寻"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    GC.KeepAlive(mutex);
                }
            }
        }

        private static void LogError(Exception ex)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "litefinder-error.log");
                File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine +
                    (ex == null ? "Unknown error" : ex.ToString()) + Environment.NewLine + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}