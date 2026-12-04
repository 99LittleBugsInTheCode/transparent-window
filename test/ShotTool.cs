using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace TransparentWindow
{
    /// <summary>文档截图工具：截取指定窗口区域，并可自动点开设置窗口。</summary>
    internal static class ShotTool
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr h);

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

        private static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "main";
            if (mode == "mainshot")
            {
                IntPtr gui = FindWindow(null, "窗口透明度");
                if (gui == IntPtr.Zero) { Console.WriteLine("gui not found"); return 2; }
                SetForegroundWindow(gui);
                Thread.Sleep(600);
                Save(gui, args.Length > 1 ? args[1] : "main.png");
                return 0;
            }
            if (mode == "settingsshot")
            {
                IntPtr dlg = FindWindow(null, "快捷键设置");
                if (dlg == IntPtr.Zero) { Console.WriteLine("settings not found"); return 2; }
                SetForegroundWindow(dlg);
                Thread.Sleep(600);
                Save(dlg, args.Length > 1 ? args[1] : "settings.png");
                return 0;
            }
            Console.WriteLine("usage: ShotTool mainshot|settingsshot [outfile]");
            return 1;
        }
    }
}
