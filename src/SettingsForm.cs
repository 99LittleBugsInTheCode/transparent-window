using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TransparentWindow
{
    internal sealed class SettingsForm : Form
    {
        private const int BaseW = 520;
        private const int BaseH = 700;

        // 布局常量（基准像素，会按 DPI 缩放）
        private const int ActionTop = 96;
        private const int ActionHeight = 232;
        private const int AddButtonY = 336;
        private const int DividerY = 380;
        private const int TargetY = 392;

        private readonly AppConfig _working;

        private Panel _actionPanel;
        private TextBox _stepBox;
        private ShortcutBox _prevBox;
        private ShortcutBox _nextBox;
        private ShortcutBox _pickBox;

        private Rectangle _closeR;
        private bool _closeHot;
        private bool _closePressed;

        private Button _addButton;
        private Button _saveButton;
        private Button _cancelButton;
        private Button _defaultsButton;

        public SettingsForm(AppConfig current)
        {
            _working = current.Clone();

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);

            Text = "快捷键设置";
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            KeyPreview = true;
            TopMost = true;

            ClientSize = new Size(Ui.S(BaseW), Ui.S(BaseH));
            MinimumSize = Size;
            MaximumSize = Size;

            _closeR = new Rectangle(ClientSize.Width - Ui.S(38), Ui.S(8), Ui.S(28), Ui.S(26));

            BuildControls();
            RebuildActionRows();

            Load += OnLoadPosition;
        }

        public AppConfig Result
        {
            get { return _working; }
        }

        private void OnLoadPosition(object sender, EventArgs e)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x;
            int y;

            if (Owner != null && Owner.Visible)
            {
                wa = Screen.FromControl(Owner).WorkingArea;
                x = Owner.Left + (Owner.Width - Width) / 2;
                y = Owner.Top + (Owner.Height - Height) / 2;
            }
            else
            {
                x = wa.Left + (wa.Width - Width) / 2;
                y = wa.Top + (wa.Height - Height) / 2;
            }

            if (x + Width > wa.Right) x = wa.Right - Width - Ui.S(12);
            if (y + Height > wa.Bottom) y = wa.Bottom - Height - Ui.S(12);
            if (x < wa.Left) x = wa.Left + Ui.S(12);
            if (y < wa.Top) y = wa.Top + Ui.S(12);
            Location = new Point(x, y);
        }

        private void BuildControls()
        {
            int w = ClientSize.Width;

            // 目标窗口快捷键区
            int ty = TargetY;
            _prevBox = MakeShortcutBox(Ui.S(170), ty + Ui.S(40));
            _prevBox.SetValue(_working.Target.PrevModifiers, _working.Target.PrevKey);
            _nextBox = MakeShortcutBox(Ui.S(170), ty + Ui.S(78));
            _nextBox.SetValue(_working.Target.NextModifiers, _working.Target.NextKey);
            _pickBox = MakeShortcutBox(Ui.S(170), ty + Ui.S(116));
            _pickBox.SetValue(_working.Target.PickModifiers, _working.Target.PickKey);

            _stepBox = new TextBox();
            _stepBox.Text = _working.Step.ToString();
            _stepBox.Font = Ui.Body;
            _stepBox.BackColor = Theme.Card;
            _stepBox.ForeColor = Theme.Text;
            _stepBox.BorderStyle = BorderStyle.FixedSingle;
            _stepBox.Bounds = new Rectangle(Ui.S(170), ty + Ui.S(158), Ui.S(58), Ui.S(26));
            _stepBox.TextAlign = HorizontalAlignment.Center;
            Controls.Add(_stepBox);

            // 动作列表
            _actionPanel = new Panel();
            _actionPanel.BackColor = Theme.Bg;
            _actionPanel.Bounds = new Rectangle(Ui.S(16), ActionTop, ClientSize.Width - Ui.S(32), ActionHeight);
            _actionPanel.AutoScroll = true;
            _actionPanel.HorizontalScroll.Enabled = false;
            _actionPanel.HorizontalScroll.Visible = false;
            Controls.Add(_actionPanel);

            _addButton = MakeButton("＋ 添加快捷键", Theme.Card, Theme.Text);
            _addButton.Bounds = new Rectangle(Ui.S(16), AddButtonY, Ui.S(132), Ui.S(32));
            _addButton.Click += delegate { AddAction(); };
            Controls.Add(_addButton);

            _defaultsButton = MakeButton("恢复默认", Theme.Card, Theme.Muted);
            _defaultsButton.Bounds = new Rectangle(Ui.S(156), AddButtonY, Ui.S(88), Ui.S(32));
            _defaultsButton.Click += delegate { RestoreDefaults(); };
            Controls.Add(_defaultsButton);

            _cancelButton = MakeButton("取消", Theme.Card, Theme.Text);
            _cancelButton.Bounds = new Rectangle(ClientSize.Width - Ui.S(16) - Ui.S(88), ClientSize.Height - Ui.S(16) - Ui.S(34), Ui.S(88), Ui.S(34));
            _cancelButton.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_cancelButton);

            _saveButton = MakeButton("保存", Theme.Accent, Theme.White);
            _saveButton.Bounds = new Rectangle(_cancelButton.Left - Ui.S(8) - Ui.S(96), _cancelButton.Top, Ui.S(96), Ui.S(34));
            _saveButton.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
            _saveButton.Click += delegate { Save(); };
            Controls.Add(_saveButton);
        }

        private ShortcutBox MakeShortcutBox(int x, int y)
        {
            ShortcutBox box = new ShortcutBox();
            box.Bounds = new Rectangle(x, y, ClientSize.Width - x - Ui.S(16), Ui.S(30));
            box.TabStop = false;
            Controls.Add(box);
            return box;
        }

        private Button MakeButton(string text, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = Ui.Body;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseDownBackColor = back;
            b.FlatAppearance.MouseOverBackColor = Theme.CardHover;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            return b;
        }

        private void RebuildActionRows()
        {
            _actionPanel.SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in _actionPanel.Controls) old.Add(c);
            _actionPanel.Controls.Clear();
            foreach (Control c in old) c.Dispose();

            int rowH = Ui.S(52);
            int y = 0;
            for (int i = 0; i < _working.Actions.Count; i++)
            {
                HotkeyAction action = _working.Actions[i];
                ActionRow row = new ActionRow(action, i);
                row.Bounds = new Rectangle(0, y, _actionPanel.ClientSize.Width - Ui.S(20), rowH);
                row.RemoveClicked += delegate { RemoveAction(row); };
                _actionPanel.Controls.Add(row);
                y += rowH + Ui.S(6);
            }
            if (_working.Actions.Count == 0)
            {
                Label empty = new Label();
                empty.Text = "还没有自定义快捷键，点下方“添加快捷键”";
                empty.ForeColor = Theme.Muted;
                empty.Font = Ui.Body;
                empty.Bounds = new Rectangle(0, 0, _actionPanel.ClientSize.Width, rowH);
                empty.TextAlign = ContentAlignment.MiddleLeft;
                _actionPanel.Controls.Add(empty);
            }
            _actionPanel.ResumeLayout();
        }

        private void AddAction()
        {
            HotkeyAction a = new HotkeyAction();
            a.Percent = 50;
            a.Enabled = false;
            a.Modifiers = 0;
            a.Key = 0;
            _working.Actions.Add(a);
            RebuildActionRows();
            _actionPanel.ScrollControlIntoView(_actionPanel.Controls[_working.Actions.Count - 1]);
        }

        private void RemoveAction(ActionRow row)
        {
            int index = _working.Actions.IndexOf(row.Action);
            if (index >= 0)
            {
                _working.Actions.RemoveAt(index);
                RebuildActionRows();
            }
        }

        private void RestoreDefaults()
        {
            List<HotkeyAction> defs = _working.DefaultActions();
            _working.Actions.Clear();
            foreach (HotkeyAction a in defs) _working.Actions.Add(a);

            TargetHotkeys t = _working.DefaultTarget();
            _working.Target = t;
            _prevBox.SetValue(t.PrevModifiers, t.PrevKey);
            _nextBox.SetValue(t.NextModifiers, t.NextKey);
            _pickBox.SetValue(t.PickModifiers, t.PickKey);
            _working.Step = 5;
            _stepBox.Text = "5";

            RebuildActionRows();
        }

        private void Save()
        {
            int step;
            if (!int.TryParse(_stepBox.Text.Trim(), out step) || step < 1 || step > 50)
            {
                MessageBox.Show(this, "微调步进需要是 1–50 之间的整数。", "快捷键设置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _stepBox.Focus();
                return;
            }
            _working.Step = step;

            _working.Target.PrevModifiers = _prevBox.Modifiers;
            _working.Target.PrevKey = _prevBox.Key;
            _working.Target.NextModifiers = _nextBox.Modifiers;
            _working.Target.NextKey = _nextBox.Key;
            _working.Target.PickModifiers = _pickBox.Modifiers;
            _working.Target.PickKey = _pickBox.Key;

            for (int i = _working.Actions.Count - 1; i >= 0; i--)
            {
                HotkeyAction a = _working.Actions[i];
                if (!a.HasHotkey)
                {
                    _working.Actions.RemoveAt(i);
                }
            }

            try
            {
                FindDuplicate();
            }
            catch (HotkeyConflictException ex)
            {
                MessageBox.Show(this, ex.Message, "快捷键冲突",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void FindDuplicate()
        {
            Dictionary<string, string> seen = new Dictionary<string, string>();
            foreach (HotkeyAction a in _working.Actions)
            {
                if (!a.HasHotkey) continue;
                string k = a.Modifiers + ":" + a.Key;
                string label = "透明度 " + a.Percent + "%";
                if (seen.ContainsKey(k))
                {
                    throw new HotkeyConflictException("“" + label + "” 和 “" + seen[k] +
                        "” 使用了相同的快捷键 " + a.Describe() + "，请修改其中一个。");
                }
                seen[k] = label;
            }

            AddCheck(seen, _working.Target.PrevModifiers, _working.Target.PrevKey, "上一个目标窗口");
            AddCheck(seen, _working.Target.NextModifiers, _working.Target.NextKey, "下一个目标窗口");
            AddCheck(seen, _working.Target.PickModifiers, _working.Target.PickKey, "点选目标窗口");
        }

        private static void AddCheck(Dictionary<string, string> seen, uint mods, uint key, string label)
        {
            if (key == 0 || mods == 0) return;
            string k = mods + ":" + key;
            if (seen.ContainsKey(k))
            {
                throw new HotkeyConflictException("“" + label + "” 和 “" + seen[k] + "” 使用了相同的快捷键，请修改其中一个。");
            }
            seen[k] = label;
        }

        private sealed class HotkeyConflictException : Exception
        {
            public HotkeyConflictException(string message) : base(message) { }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);

            int w = ClientSize.Width;
            int h = ClientSize.Height;

            Ui.FillRound(g, new Rectangle(Ui.S(18), Ui.S(13), Ui.S(4), Ui.S(16)), Ui.S(2), Theme.Accent);
            Ui.DrawText(g, "快捷键设置", Ui.DialogTitle, Theme.Text,
                new Rectangle(Ui.S(30), Ui.S(9), w - Ui.S(120), Ui.S(24)), Ui.LeftMid);

            if (_closeHot)
            {
                Ui.FillRound(g, _closeR, Ui.S(7), Theme.CloseHover);
            }
            Color closeColor = _closeHot ? Theme.White : Theme.Muted;
            using (Pen pen = new Pen(closeColor, Math.Max(1f, Ui.S(1))))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int pad = Ui.S(9);
                g.DrawLine(pen, _closeR.X + pad, _closeR.Y + pad, _closeR.Right - pad, _closeR.Bottom - pad);
                g.DrawLine(pen, _closeR.Right - pad, _closeR.Y + pad, _closeR.X + pad, _closeR.Bottom - pad);
            }

            Ui.DrawText(g, "透明度快捷键", Ui.BodyBold, Theme.Text,
                new Rectangle(Ui.S(16), Ui.S(44), w - Ui.S(32), Ui.S(20)), Ui.LeftMid);
            Ui.DrawText(g, "每条快捷键把当前目标窗口调到指定透明度", Ui.Tiny, Theme.Muted,
                new Rectangle(Ui.S(16), Ui.S(64), w - Ui.S(32), Ui.S(16)), Ui.LeftMid);

            int ty = Ui.S(TargetY);
            using (Pen line = new Pen(Theme.Line))
            {
                int dy = Ui.S(DividerY);
                g.DrawLine(line, Ui.S(16), dy, w - Ui.S(16), dy);
            }

            Ui.DrawText(g, "目标窗口快捷键", Ui.BodyBold, Theme.Text,
                new Rectangle(Ui.S(16), ty - Ui.S(4), w - Ui.S(32), Ui.S(20)), Ui.LeftMid);
            Ui.DrawText(g, "全局生效，主界面隐藏时也可以使用", Ui.Tiny, Theme.Muted,
                new Rectangle(Ui.S(16), ty + Ui.S(14), w - Ui.S(32), Ui.S(16)), Ui.LeftMid);

            Ui.DrawText(g, "上一个目标窗口", Ui.Body, Theme.Text,
                new Rectangle(Ui.S(16), ty + Ui.S(40), Ui.S(150), Ui.S(30)), Ui.LeftMid);
            Ui.DrawText(g, "下一个目标窗口", Ui.Body, Theme.Text,
                new Rectangle(Ui.S(16), ty + Ui.S(78), Ui.S(150), Ui.S(30)), Ui.LeftMid);
            Ui.DrawText(g, "点选目标窗口", Ui.Body, Theme.Text,
                new Rectangle(Ui.S(16), ty + Ui.S(116), Ui.S(150), Ui.S(30)), Ui.LeftMid);
            Ui.DrawText(g, "微调步进", Ui.Body, Theme.Text,
                new Rectangle(Ui.S(16), ty + Ui.S(158), Ui.S(150), Ui.S(26)), Ui.LeftMid);
            Ui.DrawText(g, "%", Ui.Body, Theme.Muted,
                new Rectangle(Ui.S(234), ty + Ui.S(158), Ui.S(28), Ui.S(26)), Ui.LeftMid);

            Ui.DrawText(g, "提示：点击输入框后按下组合键即可录制，Backspace 清除，Esc 取消录制。", Ui.Tiny, Theme.Muted,
                new Rectangle(Ui.S(16), h - Ui.S(58), w - Ui.S(32) - Ui.S(200), Ui.S(40)),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            Ui.StrokeRound(g, new Rectangle(Ui.S(1), Ui.S(1), w - Ui.S(2), h - Ui.S(2)), Ui.S(12), Theme.Line, 1f);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int pref = Native.DWMWCP_ROUND;
                Native.DwmSetWindowAttribute(Handle, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, 4);
            }
            catch
            {
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hot = _closeR.Contains(e.Location);
            if (hot != _closeHot)
            {
                _closeHot = hot;
                Invalidate();
            }
            Cursor = hot ? Cursors.Hand : (e.Y < Ui.S(44) ? Cursors.SizeAll : Cursors.Default);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_closeR.Contains(e.Location))
            {
                _closePressed = true;
                return;
            }
            if (e.Button == MouseButtons.Left && e.Y < Ui.S(44))
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, new IntPtr(Native.HTCAPTION), IntPtr.Zero);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_closePressed)
            {
                _closePressed = false;
                if (_closeR.Contains(e.Location))
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            }
        }

        /// <summary>一行：透明度输入 + 快捷键 + 删除。</summary>
        private sealed class ActionRow : Control
        {
            private readonly TextBox _percent;
            private readonly ShortcutBox _box;
            private readonly Button _remove;
            private bool _hover;

            public readonly HotkeyAction Action;

            public ActionRow(HotkeyAction action, int index)
            {
                Action = action;
                SetStyle(ControlStyles.UserPaint |
                         ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw, true);
                BackColor = Theme.Bg;

                _percent = new TextBox();
                _percent.Text = action.Percent.ToString();
                _percent.Font = Ui.Body;
                _percent.BackColor = Theme.Card;
                _percent.ForeColor = Theme.Text;
                _percent.BorderStyle = BorderStyle.FixedSingle;
                _percent.Bounds = new Rectangle(Ui.S(12), Ui.S(12), Ui.S(48), Ui.S(24));
                _percent.TextAlign = HorizontalAlignment.Center;
                _percent.TextChanged += delegate
                {
                    int v;
                    if (int.TryParse(_percent.Text.Trim(), out v))
                    {
                        if (v < 1) v = 1;
                        if (v > 100) v = 100;
                        Action.Percent = v;
                    }
                };
                Controls.Add(_percent);

                _box = new ShortcutBox();
                _box.Bounds = new Rectangle(Ui.S(92), Ui.S(9), Width - Ui.S(92) - Ui.S(46), Ui.S(30));
                _box.SetValue(action.Modifiers, action.Key);
                _box.Changed += delegate
                {
                    Action.Modifiers = _box.Modifiers;
                    Action.Key = _box.Key;
                    Action.Enabled = _box.HasValue;
                };
                Controls.Add(_box);

                _remove = new Button();
                _remove.Text = "✕";
                _remove.FlatStyle = FlatStyle.Flat;
                _remove.FlatAppearance.BorderSize = 0;
                _remove.BackColor = Theme.Bg;
                _remove.ForeColor = Theme.Muted;
                _remove.Font = Ui.Body;
                _remove.Cursor = Cursors.Hand;
                _remove.TabStop = false;
                _remove.UseVisualStyleBackColor = false;
                _remove.Click += delegate { RemoveRequested(this); };
                Controls.Add(_remove);
            }

            public event EventHandler RemoveClicked;

            private void RemoveRequested(ActionRow row)
            {
                EventHandler h = RemoveClicked;
                if (h != null) h(row, EventArgs.Empty);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                if (_box != null)
                {
                    _box.Bounds = new Rectangle(Ui.S(92), Ui.S(9), Width - Ui.S(92) - Ui.S(46), Ui.S(30));
                }
                if (_remove != null)
                {
                    _remove.Bounds = new Rectangle(Width - Ui.S(38), Ui.S(9), Ui.S(30), Ui.S(30));
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width, Height);
                Ui.FillRound(g, r, Ui.S(10), _hover ? Theme.CardHover : Theme.Card);
                Ui.DrawText(g, "%", Ui.Small, Theme.Muted,
                    new Rectangle(Ui.S(66), Ui.S(12), Ui.S(24), Ui.S(24)), Ui.LeftMid);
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
        }
    }
}
