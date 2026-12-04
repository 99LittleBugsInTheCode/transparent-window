using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>所有可持久化的设置。存放于 %APPDATA%\\TransparentWindow\\settings.ini。</summary>
    internal sealed class AppConfig
    {
        public const int CurrentVersion = 2;

        public List<HotkeyAction> Actions = new List<HotkeyAction>();
        public TargetHotkeys Target = new TargetHotkeys();
        public int Step = 5;

        private static string _resolvedDir;

        /// <summary>优先 %APPDATA%；不可写时回退到程序所在目录，保证绿色版也能存设置。</summary>
        public static string ConfigDirectory
        {
            get
            {
                if (_resolvedDir != null) return _resolvedDir;

                string roaming = string.Empty;
                try
                {
                    roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                }
                catch
                {
                }

                if (roaming.Length > 0)
                {
                    string primary = Path.Combine(roaming, "TransparentWindow");
                    if (EnsureDirectory(primary))
                    {
                        _resolvedDir = primary;
                        return _resolvedDir;
                    }
                }

                string fallback = AppDomain.CurrentDomain.BaseDirectory;
                if (EnsureDirectory(fallback))
                {
                    _resolvedDir = fallback;
                    return _resolvedDir;
                }

                _resolvedDir = Path.GetTempPath();
                return _resolvedDir;
            }
            set
            {
                _resolvedDir = value;
            }
        }

        private static bool EnsureDirectory(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write-probe");
                using (FileStream fs = new FileStream(probe, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(ConfigDirectory, "settings.ini"); }
        }

        public static AppConfig CreateDefault()
        {
            AppConfig cfg = new AppConfig();
            cfg.Step = 5;
            cfg.Target = new TargetHotkeys();
            cfg.Target.PrevModifiers = Native.MOD_CONTROL | Native.MOD_ALT;
            cfg.Target.PrevKey = Native.VK_LEFT;
            cfg.Target.NextModifiers = Native.MOD_CONTROL | Native.MOD_ALT;
            cfg.Target.NextKey = Native.VK_RIGHT;
            cfg.Target.PickModifiers = Native.MOD_CONTROL | Native.MOD_ALT;
            cfg.Target.PickKey = Native.VK_P;

            cfg.Actions.Add(Make(100, Native.MOD_CONTROL | Native.MOD_ALT, Native.VK_0));
            cfg.Actions.Add(Make(75, Native.MOD_CONTROL | Native.MOD_ALT, Native.VK_UP));
            cfg.Actions.Add(Make(50, Native.MOD_CONTROL | Native.MOD_ALT, Native.VK_DOWN));
            return cfg;
        }

        private static HotkeyAction Make(int percent, uint mods, uint key)
        {
            return Make(percent, mods, key, true);
        }

        private static HotkeyAction Make(int percent, uint mods, uint key, bool enabled)
        {
            HotkeyAction a = new HotkeyAction();
            a.Percent = percent;
            a.Enabled = enabled;
            a.Modifiers = mods;
            a.Key = key;
            return a;
        }

        public AppConfig Clone()
        {
            AppConfig copy = new AppConfig();
            copy.Step = Step;
            copy.Target = Target.Clone();
            foreach (HotkeyAction a in Actions)
            {
                copy.Actions.Add(a.Clone());
            }
            return copy;
        }

        public List<HotkeyAction> DefaultActions()
        {
            return CreateDefault().Actions;
        }

        public TargetHotkeys DefaultTarget()
        {
            return CreateDefault().Target;
        }
    }
}
