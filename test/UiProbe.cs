using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>向主窗口直接投递鼠标消息，隔离“注入失败”与“应用处理失败”。</summary>
    internal static class UiProbe
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(POINT p);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr h, ref POINT p);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int i);

        private static IntPtr MakeLParam(int x, int y)
        {
            return (IntPtr)((y << 16) | (x & 0xFFFF));
        }

        private static int Main()
        {
            Console.WriteLine("== UI probe ==");
            IntPtr gui = FindWindow(null, "窗口透明度");
            if (gui == IntPtr.Zero)
            {
                Console.WriteLine("GUI not found");
                return 2;
            }

            RECT cr, wr;
            GetClientRect(gui, out cr);
            GetWindowRect(gui, out wr);
            Console.WriteLine("client " + cr.Right + "x" + cr.Bottom +
                "  window " + wr.Left + "," + wr.Top + "," + wr.Right + "," + wr.Bottom);

            POINT pt = new POINT();
            pt.X = 200;
            pt.Y = 78;
            ClientToScreen(gui, ref pt);
            IntPtr under = WindowFromPoint(pt);
            StringBuilder sb = new StringBuilder(256);
            GetWindowText(under, sb, 256);
            Console.WriteLine("window at (200,78) -> " + under.ToInt64() + " '" + sb + "'  gui=" + gui.ToInt64());
            Console.WriteLine("topmost/covered: " + (under == gui ? "GUI is on top" : "another window covers the card"));

            SetForegroundWindow(gui);
            Thread.Sleep(200);

            Console.WriteLine("posting WM_LBUTTONDOWN/UP directly...");
            PostMessage(gui, 0x0201, new IntPtr(1), MakeLParam(200, 78));
            Thread.Sleep(80);
            PostMessage(gui, 0x0202, IntPtr.Zero, MakeLParam(200, 78));
            Thread.Sleep(900);

            IntPtr dlg = FindWindow(null, "选择窗口");
            Console.WriteLine("dialog after post = " + dlg.ToInt64());

            if (dlg != IntPtr.Zero)
            {
                PostMessage(dlg, 0x0010, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(400);
            }

            Console.WriteLine("now trying physical click...");
            SetCursorPos(pt.X, pt.Y);
            Thread.Sleep(200);
            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            Thread.Sleep(120);
            mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
            Thread.Sleep(900);
            dlg = FindWindow(null, "选择窗口");
            Console.WriteLine("dialog after physical click = " + dlg.ToInt64());

            string shot = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uiprobe.png");
            int w = GetSystemMetrics(0);
            int h = GetSystemMetrics(1);
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(0, 0, 0, 0, new Size(w, h));
                bmp.Save(shot, ImageFormat.Png);
            }
            Console.WriteLine("screenshot: " + shot);
            return 0;
        }
    }
}
