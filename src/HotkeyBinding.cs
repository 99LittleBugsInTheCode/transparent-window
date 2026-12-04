using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>一条“全局快捷键 → 透明度”绑定。</summary>
    internal sealed class HotkeyAction
    {
        public int Percent = 50;
        public bool Enabled = true;
        public uint Modifiers;
        public uint Key;

        public HotkeyAction Clone()
        {
            HotkeyAction copy = new HotkeyAction();
            copy.Percent = Percent;
            copy.Enabled = Enabled;
            copy.Modifiers = Modifiers;
            copy.Key = Key;
            return copy;
        }

        public bool HasHotkey
        {
            get { return Key != 0 && Modifiers != 0; }
        }

        public string Describe()
        {
            if (!HasHotkey) return "未设置快捷键";
            return HotkeyText.Format(Modifiers, Key);
        }
    }

    /// <summary>目标窗口相关的全局快捷键。</summary>
    internal sealed class TargetHotkeys
    {
        public uint PrevModifiers;
        public uint PrevKey;
        public uint NextModifiers;
        public uint NextKey;
        public uint PickModifiers;
        public uint PickKey;

        public TargetHotkeys Clone()
        {
            TargetHotkeys c = new TargetHotkeys();
            c.PrevModifiers = PrevModifiers;
            c.PrevKey = PrevKey;
            c.NextModifiers = NextModifiers;
            c.NextKey = NextKey;
            c.PickModifiers = PickModifiers;
            c.PickKey = PickKey;
            return c;
        }
    }

    internal static class HotkeyText
    {
        public static string ModifierText(uint mods)
        {
            if (mods == 0) return string.Empty;
            StringBuilder sb = new StringBuilder();
            if ((mods & Native.MOD_CONTROL) != 0) sb.Append("Ctrl+");
            if ((mods & Native.MOD_ALT) != 0) sb.Append("Alt+");
            if ((mods & Native.MOD_SHIFT) != 0) sb.Append("Shift+");
            if ((mods & Native.MOD_WIN) != 0) sb.Append("Win+");
            return sb.ToString();
        }

        public static uint NormalizeModifiers(uint mods)
        {
            return mods & (Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_SHIFT | Native.MOD_WIN);
        }

        public static string Format(uint mods, uint key)
        {
            if (key == 0) return "未设置";
            string k = KeyName((int)key);
            string prefix = ModifierText(mods);
            if (prefix.Length == 0) return k;
            return prefix + k;
        }

        public static string KeyName(int vk)
        {
            try
            {
                Keys key = (Keys)vk;
                if (key >= Keys.A && key <= Keys.Z)
                {
                    return ((char)('A' + (vk - (int)Keys.A))).ToString();
                }
                if (key >= Keys.D0 && key <= Keys.D9)
                {
                    return ((char)('0' + (vk - (int)Keys.D0))).ToString();
                }
                if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                {
                    return "小键盘" + (vk - (int)Keys.NumPad0);
                }
                if (vk >= 0x70 && vk <= 0x87)
                {
                    return "F" + (vk - 0x6F);
                }
                switch (key)
                {
                    case Keys.Oemtilde: return "`";
                    case Keys.OemMinus: return "-";
                    case Keys.Oemplus: return "=";
                    case Keys.OemOpenBrackets: return "[";
                    case Keys.Oem6: return "]";
                    case Keys.Oem5: return "\\";
                    case Keys.Oem1: return ";";
                    case Keys.Oem7: return "'";
                    case Keys.Oemcomma: return ",";
                    case Keys.OemPeriod: return ".";
                    case Keys.OemQuestion: return "/";
                    case Keys.Space: return "Space";
                    case Keys.Left: return "←";
                    case Keys.Right: return "→";
                    case Keys.Up: return "↑";
                    case Keys.Down: return "↓";
                    case Keys.Home: return "Home";
                    case Keys.End: return "End";
                    case Keys.PageUp: return "PageUp";
                    case Keys.PageDown: return "PageDown";
                    case Keys.Insert: return "Insert";
                    case Keys.Delete: return "Delete";
                    case Keys.Tab: return "Tab";
                    case Keys.Enter: return "Enter";
                    case Keys.Back: return "Backspace";
                    case Keys.Escape: return "Esc";
                }
                string s = key.ToString();
                return s.Length > 0 ? s : ("VK" + vk);
            }
            catch
            {
                return "VK" + vk;
            }
        }
    }
}
