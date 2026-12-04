using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace TransparentWindow
{
    /// <summary>生成文档用的界面截图（选中真实窗口 + 打开设置窗口）。</summary>
    internal static class DocShot
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr h, ref POINT p);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr h);

        private static IntPtr Wait(string title, int ms)
        {
            for (int i = 0; i < ms / 100; i++)
            {
                IntPtr h = FindWindow(null, title);
                if (h != IntPtr.Zero) return h;
                Thread.Sleep(100);
            }
            return IntPtr.Zero;
        }

        private static void Save(IntPtr hwnd, string path)
        {
            RECT r;
            GetWindowRect(hwnd, out r);
            int w = r.Right - r.Left;
            int h = r.Bottom - r.Top;
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(r.Left, r.Top, 0, 0, new Size(w, h));
                bmp.Save(path, ImageFormat.Png);
            }
            Console.WriteLine("saved " + path + " (" + w + "x" + h + ")");
        }

        private static void ClickClient(IntPtr h, int x, int y)
        {
            POINT p = new POINT();
            p.X = x;
            p.Y = y;
            ClientToScreen(h, ref p);
            Native.SetCursorPos(p.X, p.Y);
            Thread.Sleep(120);
            Native.MouseEvent(0x0002);
            Thread.Sleep(120);
            Native.MouseEvent(0x0004);
            Thread.Sleep(300);
        }

        private static int Main(string[] args)
        {
            try
            {
                return Run(args);
            }
            catch (Exception ex)
            {
                Console.WriteLine("EXCEPTION: " + ex.GetType().Name + ": " + ex.Message);
                Console.WriteLine(ex.StackTrace);
                return 9;
            }
        }

        private static int Run(string[] args)
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            IntPtr gui = FindWindow(null, "窗口透明度");
            if (gui == IntPtr.Zero) { Console.WriteLine("主程序未运行"); return 2; }

            // 起一个演示窗口，点选它，让界面显示真实目标
            foreach (Process p in Process.GetProcessesByName("TestWindow"))
            {
                try { p.Kill(); } catch { }
            }
            Thread.Sleep(400);
            Process demo = Process.Start(System.IO.Path.Combine(root, "TestWindow.exe"),
                "--topmost --title 演示窗口 --x 380 --y 460 --width 420 --height 240");
            IntPtr tw = Wait("演示窗口", 9000);
            if (tw == IntPtr.Zero) { Console.WriteLine("演示窗口未创建"); return 2; }
            Thread.Sleep(600);

            SetForegroundWindow(gui);
            Thread.Sleep(300);

            // 点准星 → 点演示窗口
            ClickClient(gui, 360, 78);
            Thread.Sleep(400);
            RECT tr;
            GetWindowRect(tw, out tr);
            Native.SetCursorPos((tr.Left + tr.Right) / 2, tr.Top + (tr.Bottom - tr.Top) / 2);
            Thread.Sleep(200);
            Native.MouseEvent(0x0002);
            Thread.Sleep(150);
            Native.MouseEvent(0x0004);
            Thread.Sleep(900);

            // 设成 50%
            ClickClient(gui, 171, 212);
            Thread.Sleep(700);

            Save(gui, "docs/ui.png");

            // 打开设置窗口
            ClickClient(gui, 318, 21);
            Thread.Sleep(1200);
            IntPtr dlg = FindWindow(null, "快捷键设置");
            if (dlg != IntPtr.Zero)
            {
                SetForegroundWindow(dlg);
                Thread.Sleep(600);
                Save(dlg, "docs/settings.png");
                Native.PostMessage(dlg, 0x0010, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(700);
            }
            else
            {
                Console.WriteLine("设置窗口未打开");
            }

            try { demo.Kill(); } catch { }
            return 0;
        }
    }
}
