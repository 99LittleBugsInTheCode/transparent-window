using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TransparentWindow
{
    internal enum HotkeyKind
    {
        Action = 0,
        TargetPrev = 1,
        TargetNext = 2,
        TargetPick = 3
    }

    internal sealed class HotkeySlot
    {
        public HotkeyKind Kind;
        public int ActionIndex = -1;
        public uint Modifiers;
        public uint Key;
        public int Percent;
    }

    /// <summary>集中注册全部全局快捷键，并负责冲突检测与失败回滚。</summary>
    internal sealed class HotkeyManager : IDisposable
    {
        private readonly IntPtr _hwnd;
        private readonly List<HotkeySlot> _slots = new List<HotkeySlot>();
        private readonly HashSet<int> _registeredIds = new HashSet<int>();

        private int _nextId = 100;

        public HotkeyManager(IntPtr hwnd)
        {
            _hwnd = hwnd;
        }

        public IList<HotkeySlot> Slots
        {
            get { return _slots; }
        }

        /// <summary>重新注册全部快捷键。返回每条失败信息。</summary>
        public List<string> Apply(AppConfig cfg)
        {
            UnregisterAll();
            _slots.Clear();
            List<string> errors = new List<string>();

            uint repeat = Native.MOD_NOREPEAT;

            for (int i = 0; i < cfg.Actions.Count; i++)
            {
                HotkeyAction a = cfg.Actions[i];
                if (!a.Enabled || !a.HasHotkey) continue;
                HotkeySlot slot = new HotkeySlot();
                slot.Kind = HotkeyKind.Action;
                slot.ActionIndex = i;
                slot.Modifiers = a.Modifiers;
                slot.Key = a.Key;
                slot.Percent = a.Percent;
                Register(slot, repeat, errors,
                    "透明度 " + a.Percent + "%（" + a.Describe() + "）");
            }

            if (cfg.Target.PrevKey != 0 && cfg.Target.PrevModifiers != 0)
            {
                HotkeySlot slot = new HotkeySlot();
                slot.Kind = HotkeyKind.TargetPrev;
                slot.Modifiers = cfg.Target.PrevModifiers;
                slot.Key = cfg.Target.PrevKey;
                Register(slot, repeat, errors, "上一个目标窗口（" + HotkeyText.Format(slot.Modifiers, slot.Key) + "）");
            }
            if (cfg.Target.NextKey != 0 && cfg.Target.NextModifiers != 0)
            {
                HotkeySlot slot = new HotkeySlot();
                slot.Kind = HotkeyKind.TargetNext;
                slot.Modifiers = cfg.Target.NextModifiers;
                slot.Key = cfg.Target.NextKey;
                Register(slot, repeat, errors, "下一个目标窗口（" + HotkeyText.Format(slot.Modifiers, slot.Key) + "）");
            }
            if (cfg.Target.PickKey != 0 && cfg.Target.PickModifiers != 0)
            {
                HotkeySlot slot = new HotkeySlot();
                slot.Kind = HotkeyKind.TargetPick;
                slot.Modifiers = cfg.Target.PickModifiers;
                slot.Key = cfg.Target.PickKey;
                Register(slot, repeat, errors, "点选目标窗口（" + HotkeyText.Format(slot.Modifiers, slot.Key) + "）");
            }

            return errors;
        }

        private void Register(HotkeySlot slot, uint repeat, List<string> errors, string label)
        {
            foreach (HotkeySlot existing in _slots)
            {
                if (existing.Modifiers == slot.Modifiers && existing.Key == slot.Key)
                {
                    errors.Add(label + " 与其他快捷键重复，未注册");
                    return;
                }
            }

            int id = ++_nextId;
            if (Native.RegisterHotKey(_hwnd, id, slot.Modifiers | repeat, slot.Key))
            {
                _registeredIds.Add(id);
                _slots.Add(slot);
                _slotIds[slot] = id;
            }
            else
            {
                int code = Marshal.GetLastWin32Error();
                errors.Add(label + " 注册失败（" + DescribeCode(code) + "）");
            }
        }

        private readonly Dictionary<HotkeySlot, int> _slotIds = new Dictionary<HotkeySlot, int>();

        private static string DescribeCode(int code)
        {
            if (code == 1409) return "已被其他程序占用";
            if (code == 5) return "权限不足";
            if (code == 1400) return "无效的按键";
            return "Win32 错误 " + code;
        }

        public HotkeySlot Find(int id)
        {
            foreach (KeyValuePair<HotkeySlot, int> pair in _slotIds)
            {
                if (pair.Value == id) return pair.Key;
            }
            return null;
        }

        public void UnregisterAll()
        {
            List<int> ids = new List<int>();
            foreach (int id in _registeredIds) ids.Add(id);
            foreach (int id in ids)
            {
                Native.UnregisterHotKey(_hwnd, id);
            }
            _registeredIds.Clear();
            _slotIds.Clear();
        }

        public void Dispose()
        {
            UnregisterAll();
        }
    }
}
