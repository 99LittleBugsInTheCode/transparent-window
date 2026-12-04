using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace TransparentWindow
{
    /// <summary>
    /// 自定义快捷键 / 目标窗口切换 / 设置界面 的端到端测试。
    /// 自己写入 settings.ini、自己启动主程序，验证“用户自定义”这条完整链路。
    /// </summary>
    internal static class CustomHotkeyE2E
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr h);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr h, out RECT r);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr h, ref POINT p);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int i);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        private static int _checks;
        private static int _fails;

        private static void Check(bool ok, string name, string detail)
        {
            _checks++;
            if (!ok) _fails++;
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  [" + detail + "]" : ""));
        }

        private static bool Layered(IntPtr h)
        {
            return (Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE).ToInt64() & Native.WS_EX_LAYERED) != 0;
        }

        private static int Percent(IntPtr h)
        {
            return OpacityService.GetCurrentPercent(h);
        }

        private static IntPtr WaitWindow(string title, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                IntPtr h = FindWindow(null, title);
                if (h != IntPtr.Zero) return h;
                Thread.Sleep(100);
                waited += 100;
            }
            return IntPtr.Zero;
        }

        private static void ClickAt(int x, int y)
        {
            SetCursorPos(x, y);
            Thread.Sleep(90);
            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            Thread.Sleep(110);
            mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
            Thread.Sleep(220);
        }

        private static void ClickClient(IntPtr h, int baseX, int baseY)
        {
            POINT p = new POINT();
            p.X = baseX;
            p.Y = baseY;
            ClientToScreen(h, ref p);
            ClickAt(p.X, p.Y);
        }

        /// <summary>按下并释放“修饰键组合 + 主键”。</summary>
        private static void ComboN(byte[] modifiers, byte vk)
        {
            for (int i = 0; i < modifiers.Length; i++)
            {
                keybd_event(modifiers[i], 0, 0, IntPtr.Zero);
            }
            Thread.Sleep(60);
            keybd_event(vk, 0, 0, IntPtr.Zero);
            Thread.Sleep(60);
            keybd_event(vk, 0, 2, IntPtr.Zero);
            for (int i = modifiers.Length - 1; i >= 0; i--)
            {
                keybd_event(modifiers[i], 0, 2, IntPtr.Zero);
            }
            Thread.Sleep(340);
        }

        private static void Combo(byte mod1, byte mod2, byte vk)
        {
            ComboN(new byte[] { mod1, mod2 }, vk);
        }

        private static void Combo3(byte mod1, byte mod2, byte mod3, byte vk)
        {
            ComboN(new byte[] { mod1, mod2, mod3 }, vk);
        }

        private const byte VK_CTRL = 0x11;
        private const byte VK_ALT = 0x12;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_LEFT_ARROW = 0x25;
        private const byte VK_RIGHT_ARROW = 0x27;

        private static void Screenshot(string path)
        {
            int w = GetSystemMetrics(0);
            int h = GetSystemMetrics(1);
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(0, 0, 0, 0, new Size(w, h));
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static int Main()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string root = Path.GetFullPath(Path.Combine(dir, "..", ".."));
            string appExe = Path.Combine(root, "dist", "TransparentWindow.exe");
            string testExe = Path.Combine(dir, "TestWindow.exe");
            string cfgDir = Path.Combine(dir, "customcfg");

            Console.WriteLine("== 自定义快捷键 / 目标窗口 / 设置界面 端到端测试 ==");
            if (!File.Exists(appExe)) { Console.WriteLine("FAIL  找不到 " + appExe); return 2; }
            if (!File.Exists(testExe)) { Console.WriteLine("FAIL  找不到 " + testExe); return 2; }

            // 1. 写一份完全自定义的配置：
            //    10% = Ctrl+Shift+1，35% = Ctrl+Shift+2，80% = Ctrl+Shift+3
            //    上一个 = Ctrl+Alt+Shift+←，下一个 = Ctrl+Alt+Shift+→，点选 = Ctrl+Alt+Shift+X
            if (Directory.Exists(cfgDir)) Directory.Delete(cfgDir, true);
            Directory.CreateDirectory(cfgDir);

            // 注意：中文输入法常占用 Ctrl+Shift，这里用 Ctrl+Alt+数字 作为自定义组合
            uint ctrlShift = Native.MOD_CONTROL | Native.MOD_ALT;
            uint ctrlAltShift = Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT;
            StringBuilder ini = new StringBuilder();
            ini.AppendLine("[general]");
            ini.AppendLine("step=10");
            ini.AppendLine("[target]");
            ini.AppendLine("target_prev=" + ctrlAltShift + "," + Native.VK_LEFT);
            ini.AppendLine("target_next=" + ctrlAltShift + "," + Native.VK_RIGHT);
            ini.AppendLine("target_pick=" + ctrlAltShift + ",88");
            ini.AppendLine("[actions]");
            ini.AppendLine("action0=10," + ctrlShift + "," + 0x4A + ",1"); // Ctrl+Alt+J
            ini.AppendLine("action1=35," + ctrlShift + "," + 0x4B + ",1"); // Ctrl+Alt+K
            ini.AppendLine("action2=80," + ctrlShift + "," + 0x4C + ",1"); // Ctrl+Alt+L
            File.WriteAllText(Path.Combine(cfgDir, "settings.ini"), ini.ToString(), new UTF8Encoding(false));
            Console.WriteLine("已写入自定义配置: " + Path.Combine(cfgDir, "settings.ini"));

            // 2. 先清掉可能存在的旧实例（单实例互斥会让新进程直接退出）
            foreach (Process old in Process.GetProcessesByName("TransparentWindow"))
            {
                try { old.Kill(); old.WaitForExit(3000); } catch { }
            }
            Thread.Sleep(600);

            Process app = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(appExe, "--config \"" + cfgDir + "\"");
                psi.UseShellExecute = false;
                app = Process.Start(psi);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL  启动主程序失败: " + ex.Message);
                return 2;
            }

            IntPtr gui = WaitWindow("窗口透明度", 12000);
            Check(gui != IntPtr.Zero, "主程序启动", gui.ToInt64().ToString());
            if (gui == IntPtr.Zero) return 3;
            Thread.Sleep(900);

            app.Refresh();
            Check(!app.HasExited, "新进程实际接管（未被单实例顶掉）",
                app.HasExited ? ("exit=" + app.ExitCode) : ("pid=" + app.Id));

            uint guiPid;
            GetWindowThreadProcessId(gui, out guiPid);
            Check((int)guiPid == app.Id, "窗口属于本次启动的进程",
                "gui pid=" + guiPid + " expected=" + app.Id);

            // 3. 起三个测试窗口（分别放在不同位置，互不遮挡）
            Process w1 = Process.Start(testExe, "--topmost --title TW-Alpha --x 120 --y 560 --width 420 --height 240");
            Process w2 = Process.Start(testExe, "--topmost --title TW-Beta --x 600 --y 560 --width 420 --height 240");
            IntPtr a = WaitWindow("TW-Alpha", 9000);
            IntPtr b = WaitWindow("TW-Beta", 9000);
            Check(a != IntPtr.Zero && b != IntPtr.Zero, "两个测试窗口创建",
                a.ToInt64() + "/" + b.ToInt64());
            if (a == IntPtr.Zero || b == IntPtr.Zero) return 3;
            Thread.Sleep(600);

            RECT cr;
            GetClientRect(gui, out cr);
            double scale = cr.Right / 404.0;
            Console.WriteLine("主窗口宽度 " + cr.Right + "，缩放 " + scale);

            // 4. 用自定义的“点选”快捷键选中 TW-Alpha（验证自定义点选键）
            SetForegroundWindow(gui);
            Thread.Sleep(200);
            Combo3(VK_CTRL, VK_ALT, VK_SHIFT, 0x58); // Ctrl+Alt+Shift+X
            Thread.Sleep(500);

            RECT ar;
            GetWindowRect(a, out ar);
            int ax = (ar.Left + ar.Right) / 2;
            int ay = ar.Top + (ar.Bottom - ar.Top) * 3 / 5;
            TransparentWindow.POINT ap = new TransparentWindow.POINT();
            ap.X = ax;
            ap.Y = ay;
            IntPtr under = Native.WindowFromPoint(ap);
            IntPtr underRoot = under == IntPtr.Zero ? IntPtr.Zero : Native.GetAncestor(under, Native.GA_ROOT);
            Check(underRoot == a, "点选目标可见", "root=" + underRoot.ToInt64());
            ClickAt(ax, ay);
            Thread.Sleep(800);

            // 5. 自定义透明度快捷键
            Combo(0x11, 0x12, 0x4A); // Ctrl+Alt+J
            Check(Percent(a) == 10, "自定义快捷键 Ctrl+Alt+J → 10%", "pct=" + Percent(a));

            Combo(0x11, 0x12, 0x4B); // Ctrl+Alt+K
            Check(Percent(a) == 35, "自定义快捷键 Ctrl+Alt+K → 35%", "pct=" + Percent(a));

            Combo(0x11, 0x12, 0x4C); // Ctrl+Alt+L
            Check(Percent(a) == 80, "自定义快捷键 Ctrl+Alt+L → 80%", "pct=" + Percent(a));

            // 6. 目标窗口循环：B 设为 35%，再用 ← / → 切换后应用 10%，只应影响对应窗口
            Combo3(VK_CTRL, VK_ALT, VK_SHIFT, 0x58); // 点选 B
            Thread.Sleep(500);
            RECT br;
            GetWindowRect(b, out br);
            int bx = (br.Left + br.Right) / 2;
            int by = br.Top + (br.Bottom - br.Top) * 3 / 5;
            TransparentWindow.POINT bp = new TransparentWindow.POINT();
            bp.X = bx;
            bp.Y = by;
            IntPtr under2 = Native.WindowFromPoint(bp);
            IntPtr root2 = under2 == IntPtr.Zero ? IntPtr.Zero : Native.GetAncestor(under2, Native.GA_ROOT);
            if (root2 == b)
            {
                ClickAt(bx, by);
                Thread.Sleep(700);
                Combo(0x11, 0x12, 0x4B); // B → 35%
                Check(Percent(b) == 35, "点选 B 后设为 35%", "pct=" + Percent(b));

                // 当前目标是 B。用“上一个”切走后，10% 快捷键应只影响 A
                Combo3(VK_CTRL, VK_ALT, VK_SHIFT, VK_LEFT_ARROW);
                Thread.Sleep(500);
                Combo(0x11, 0x12, 0x4A); // 10%
                Thread.Sleep(400);

                int pctA = Percent(a);
                int pctB = Percent(b);
                Check(pctA == 10 && pctB == 35,
                    "上一个目标窗口切换到 A 后，10% 只作用于 A",
                    "A=" + pctA + " B=" + pctB);

                // 再切一次“下一个”，应回到 B，80% 只作用于 B
                Combo3(VK_CTRL, VK_ALT, VK_SHIFT, VK_RIGHT_ARROW);
                Thread.Sleep(500);
                Combo(0x11, 0x12, 0x4C); // 80%
                Thread.Sleep(400);
                int pctA2 = Percent(a);
                int pctB2 = Percent(b);
                Check(pctA2 == 10 && pctB2 == 80,
                    "下一个目标窗口回到 B 后，80% 只作用于 B",
                    "A=" + pctA2 + " B=" + pctB2);
            }
            else
            {
                Check(false, "第二个窗口可被点选", "被遮挡");
            }

            // 7. 打开设置界面（点齿轮），确认可打开并可关闭
            ClickClient(gui, 318, 21);
            Thread.Sleep(900);
            IntPtr settings = FindWindow(null, "快捷键设置");
            Check(settings != IntPtr.Zero, "齿轮可打开快捷键设置窗口", settings.ToInt64().ToString());

            if (settings != IntPtr.Zero)
            {
                RECT sr;
                GetWindowRect(settings, out sr);
                Check(sr.Left >= 0 && sr.Top >= 0 && sr.Right <= GetSystemMetrics(0) && sr.Bottom <= GetSystemMetrics(1),
                    "设置窗口完整可见", sr.Left + "," + sr.Top + "," + sr.Right + "," + sr.Bottom);

                string shot = Path.Combine(dir, "settings.png");
                try { Screenshot(shot); Console.WriteLine("设置界面截图: " + shot); } catch { }

                PostMessage(settings, 0x0010, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(700);
                Check(FindWindow(null, "快捷键设置") == IntPtr.Zero, "设置窗口可关闭", "");
            }

            // 8. 收尾：A/B 应可被还原
            PostMessage(gui, 0x0010, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(1800);
            Check(!Layered(a) && !Layered(b), "关闭主程序后窗口恢复原始状态",
                "A layered=" + Layered(a) + " B layered=" + Layered(b));

            try { w1.Kill(); } catch { }
            try { w2.Kill(); } catch { }

            Console.WriteLine();
            Console.WriteLine(_fails == 0
                ? "CUSTOM RESULT: ALL " + _checks + " CHECKS PASSED"
                : "CUSTOM RESULT: " + _fails + " OF " + _checks + " CHECKS FAILED");
            return _fails == 0 ? 0 : 1;
        }


    }
}
