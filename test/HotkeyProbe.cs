using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>探测某个组合键是否已被系统/其他程序占用。</summary>
    internal static class HotkeyProbe
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private sealed class Sink : Form
        {
        }

        private static bool Try(uint mods, uint vk, out int err)
        {
            using (Sink f = new Sink())
            {
                f.CreateControl();
                IntPtr h = f.Handle;
                bool ok = RegisterHotKey(h, 1, mods | 0x4000, vk);
                err = ok ? 0 : Marshal.GetLastWin32Error();
                if (ok) UnregisterHotKey(h, 1);
                return ok;
            }
        }

        private static int Main(string[] args)
        {
            Console.WriteLine("== 快捷键占用探测 ==");
            uint ctrlAlt = 3;
            uint ctrlShift = 6;
            int[] keys = new int[] { 0x4A, 0x4B, 0x4C, 0x31, 0x32, 0x33, 0x25, 0x27, 0x50, 0x55 };
            foreach (int k in keys)
            {
                foreach (uint mods in new uint[] { ctrlAlt, ctrlShift })
                {
                    int err;
                    bool ok = Try(mods, (uint)k, out err);
                    string combo = (mods == ctrlAlt ? "Ctrl+Alt+" : "Ctrl+Shift+") +
                        (char)(k >= 0x41 && k <= 0x5A ? k : '0' + (k - 0x30));
                    Console.WriteLine((ok ? "FREE  " : "TAKEN ") + combo + "  vk=" + k + (ok ? "" : "  err=" + err));
                }
            }
            return 0;
        }
    }
}
