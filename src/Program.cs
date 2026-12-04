using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TransparentWindow
{
    internal static class Program
    {
        private static Mutex _instanceMutex;

        [STAThread]
        private static void Main(string[] args)
        {
            // 允许通过 --config <目录> 指定设置文件位置（便于测试与便携使用）
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--config" && i + 1 < args.Length)
                {
                    AppConfig.ConfigDirectory = args[i + 1];
                }
            }

            // 诊断：--dump-config 打印最终生效的配置（便于排错与自动化测试）
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--dump-config")
                {
                    AppConfig dump = ConfigStore.Load();
                    Console.WriteLine("CONFIG_DIR=" + AppConfig.ConfigDirectory);
                    Console.WriteLine("CONFIG_PATH=" + AppConfig.ConfigPath);
                    Console.WriteLine("STEP=" + dump.Step);
                    Console.WriteLine("TARGET_PREV=" + HotkeyText.Format(dump.Target.PrevModifiers, dump.Target.PrevKey));
                    Console.WriteLine("TARGET_NEXT=" + HotkeyText.Format(dump.Target.NextModifiers, dump.Target.NextKey));
                    Console.WriteLine("TARGET_PICK=" + HotkeyText.Format(dump.Target.PickModifiers, dump.Target.PickKey));
                    for (int k = 0; k < dump.Actions.Count; k++)
                    {
                        HotkeyAction a = dump.Actions[k];
                        Console.WriteLine("ACTION" + k + "=" + a.Percent + "% " + a.Describe() + " enabled=" + a.Enabled);
                    }
                    return;
                }
            }

            bool created = true;
            try
            {
                _instanceMutex = new Mutex(true, "Local\\TransparentWindow.SingleInstance", out created);
            }
            catch
            {
                created = false;
            }
            if (!created)
            {
                IntPtr existing = Native.FindWindow(null, "窗口透明度");
                if (existing != IntPtr.Zero)
                {
                    Native.ShowWindow(existing, 9);
                    Native.SetForegroundWindow(existing);
                }
                return;
            }

            Native.SetProcessDPIAware();

            float scale = 1f;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    scale = g.DpiX / 96f;
                }
            }
            catch
            {
                scale = 1f;
            }

            Ui.Init(scale);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs ev)
            {
                LogCrash(ev.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs ev)
            {
                LogCrash(ev.ExceptionObject as Exception);
            };

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                LogCrash(ex);
                throw;
            }
            GC.KeepAlive(_instanceMutex);
        }

        private static void LogCrash(Exception ex)
        {
            try
            {
                string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                System.IO.File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                    (ex == null ? "(null)" : ex.ToString()) + "\r\n\r\n");
            }
            catch
            {
            }
        }
    }
}
