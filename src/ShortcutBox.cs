using System;
using System.Drawing;
using System.Windows.Forms;

namespace TransparentWindow
{
    /// <summary>可点击录制的快捷键输入框。点击后进入录制态，按下组合键即写入。</summary>
    internal sealed class ShortcutBox : Control
    {
        private uint _modifiers;
        private uint _key;
        private bool _hover;
        private bool _recording;

        public event EventHandler Changed;

        public ShortcutBox()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Theme.Bg;
            TabStop = true;
            Height = Ui.S(30);
            Cursor = Cursors.Hand;
        }

        public uint Modifiers
        {
            get { return _modifiers; }
        }

        public uint Key
        {
            get { return _key; }
        }

        public bool Recording
        {
            get { return _recording; }
        }

        public bool HasValue
        {
            get { return _key != 0 && _modifiers != 0; }
        }

        public void SetValue(uint modifiers, uint key)
        {
            _modifiers = modifiers;
            _key = key;
            _recording = false;
            Invalidate();
        }

        public void BeginRecord()
        {
            _recording = true;
            Focus();
            Invalidate();
        }

        public void CancelRecord()
        {
            _recording = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(BackColor))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            Rectangle r = new Rectangle(0, 0, Width, Height);
            Color bg = _recording ? Theme.AccentSoft : (_hover ? Theme.CardHover : Theme.Card);
            Ui.FillRound(g, r, Ui.S(8), bg);
            if (_recording || Focused)
            {
                Ui.StrokeRound(g, r, Ui.S(8), Theme.Accent, Math.Max(1f, Ui.S(1)));
            }

            string text;
            Color color;
            if (_recording)
            {
                text = "请按下快捷键…";
                color = Theme.Accent;
            }
            else if (HasValue)
            {
                text = HotkeyText.Format(_modifiers, _key);
                color = Theme.Text;
            }
            else
            {
                text = "点击设置";
                color = Theme.Muted;
            }

            Ui.DrawText(g, text, Ui.Body, color,
                new Rectangle(Ui.S(12), 0, Width - Ui.S(24), Height), Ui.LeftMid);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            BeginRecord();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return true;
        }

        protected override void OnPreviewKeyDown(PreviewKeyDownEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            e.IsInputKey = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!_recording) return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys code = e.KeyCode;

            if (code == Keys.Escape)
            {
                CancelRecord();
                return;
            }

            if (IsModifierKey(code))
            {
                return;
            }

            if (code == Keys.Back || code == Keys.Delete)
            {
                _modifiers = 0;
                _key = 0;
                _recording = false;
                Invalidate();
                RaiseChanged();
                return;
            }

            uint mods = 0;
            if ((e.Modifiers & Keys.Control) != 0) mods |= Native.MOD_CONTROL;
            if ((e.Modifiers & Keys.Alt) != 0) mods |= Native.MOD_ALT;
            if ((e.Modifiers & Keys.Shift) != 0) mods |= Native.MOD_SHIFT;

            if (mods == 0)
            {
                // 强制至少一个修饰键，避免抢占普通输入
                return;
            }

            _modifiers = mods;
            _key = (uint)code;
            _recording = false;
            Invalidate();
            RaiseChanged();
        }

        private static bool IsModifierKey(Keys code)
        {
            return code == Keys.ControlKey || code == Keys.LControlKey || code == Keys.RControlKey ||
                   code == Keys.Menu || code == Keys.LMenu || code == Keys.RMenu ||
                   code == Keys.ShiftKey || code == Keys.LShiftKey || code == Keys.RShiftKey ||
                   code == Keys.LWin || code == Keys.RWin ||
                   code == Keys.None;
        }

        private void RaiseChanged()
        {
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (_recording)
            {
                _recording = false;
            }
            Invalidate();
        }
    }
}
