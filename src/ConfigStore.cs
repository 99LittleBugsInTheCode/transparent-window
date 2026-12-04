using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TransparentWindow
{
    /// <summary>settings.ini 的读写（INIH 风格，纯文本，便于用户手改）。</summary>
    internal static class ConfigStore
    {
        public static AppConfig Load()
        {
            AppConfig cfg = AppConfig.CreateDefault();
            string path = AppConfig.ConfigPath;
            try
            {
                if (!File.Exists(path)) return cfg;

                List<HotkeyAction> actions = new List<HotkeyAction>();
                TargetHotkeys target = new TargetHotkeys();
                int step = cfg.Step;
                bool hadTarget = false;

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                    if (line.StartsWith("[")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();

                    if (key == "step")
                    {
                        int parsed;
                        if (int.TryParse(value, out parsed) && parsed >= 1 && parsed <= 50) step = parsed;
                    }
                    else if (key.StartsWith("action"))
                    {
                        HotkeyAction a = ParseAction(value);
                        if (a != null) actions.Add(a);
                    }
                    else if (key == "target_prev")
                    {
                        hadTarget = true;
                        ParseKey(value, out target.PrevModifiers, out target.PrevKey);
                    }
                    else if (key == "target_next")
                    {
                        hadTarget = true;
                        ParseKey(value, out target.NextModifiers, out target.NextKey);
                    }
                    else if (key == "target_pick")
                    {
                        hadTarget = true;
                        ParseKey(value, out target.PickModifiers, out target.PickKey);
                    }
                }

                cfg.Step = step;
                if (hadTarget) cfg.Target = target;
                if (actions.Count > 0) cfg.Actions = actions;
                return cfg;
            }
            catch
            {
                return AppConfig.CreateDefault();
            }
        }

        public static bool Save(AppConfig cfg)
        {
            try
            {
                string dir = AppConfig.ConfigDirectory;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; 窗口透明度 设置文件");
                sb.AppendLine("; percent=目标透明度(1-100)  mods=修饰键(1=Alt 2=Ctrl 4=Shift 8=Win)  vk=虚拟键码  enabled=1/0");
                sb.AppendLine("[general]");
                sb.AppendLine("step=" + cfg.Step.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine();
                sb.AppendLine("[target]");
                sb.AppendLine("target_prev=" + FormatKey(cfg.Target.PrevModifiers, cfg.Target.PrevKey));
                sb.AppendLine("target_next=" + FormatKey(cfg.Target.NextModifiers, cfg.Target.NextKey));
                sb.AppendLine("target_pick=" + FormatKey(cfg.Target.PickModifiers, cfg.Target.PickKey));
                sb.AppendLine();
                sb.AppendLine("[actions]");
                for (int i = 0; i < cfg.Actions.Count; i++)
                {
                    HotkeyAction a = cfg.Actions[i];
                    sb.AppendLine("action" + i.ToString(CultureInfo.InvariantCulture) + "=" +
                        a.Percent.ToString(CultureInfo.InvariantCulture) + "," +
                        a.Modifiers.ToString(CultureInfo.InvariantCulture) + "," +
                        a.Key.ToString(CultureInfo.InvariantCulture) + "," +
                        (a.Enabled && a.HasHotkey ? "1" : "0"));
                }

                string path = AppConfig.ConfigPath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string FormatKey(uint mods, uint key)
        {
            return mods.ToString(CultureInfo.InvariantCulture) + "," + key.ToString(CultureInfo.InvariantCulture);
        }

        private static void ParseKey(string value, out uint mods, out uint key)
        {
            mods = 0;
            key = 0;
            string[] parts = value.Split(',');
            if (parts.Length >= 1) mods = ParseNumber(parts[0].Trim(), 0);
            if (parts.Length >= 2) key = ParseNumber(parts[1].Trim(), 0);
        }

        /// <summary>同时接受十进制和 0x 前缀的十六进制，方便手工编辑。</summary>
        private static uint ParseNumber(string text, uint fallback)
        {
            if (text.Length == 0) return fallback;
            uint v;
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (uint.TryParse(text.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return v;
                return fallback;
            }
            if (uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        private static HotkeyAction ParseAction(string value)
        {
            string[] parts = value.Split(',');
            if (parts.Length < 3) return null;
            HotkeyAction a = new HotkeyAction();
            int percent;
            uint mods;
            uint key;
            if (!int.TryParse(parts[0].Trim(), out percent)) return null;
            if (percent < 1) percent = 1;
            if (percent > 100) percent = 100;
            mods = ParseNumber(parts[1].Trim(), 0);
            key = ParseNumber(parts[2].Trim(), 0);
            a.Percent = percent;
            a.Modifiers = mods;
            a.Key = key;
            a.Enabled = true;
            if (parts.Length >= 4)
            {
                a.Enabled = parts[3].Trim() != "0";
            }
            return a;
        }
    }
}
