using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ShortcutSetupForm
    {
        private sealed partial class ShortcutKeyboard : Control
        {
            private readonly List<KeyCap> keys = new List<KeyCap>();
            private readonly List<List<KeyCap>> rows = new List<List<KeyCap>>();
            private uint modifiers;
            private uint virtualKey;
            private int focusedIndex;
            private int hoveredIndex = -1;

            public ShortcutKeyboard()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                    | ControlStyles.Selectable, true);
                TabStop = true;
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(234, 239, 247);
                Cursor = Cursors.Hand;
                AddRow(
                    Key("Esc", Keys.Escape), Key("F1", Keys.F1), Key("F2", Keys.F2),
                    Key("F3", Keys.F3), Key("F4", Keys.F4), Key("F5", Keys.F5),
                    Key("F6", Keys.F6), Key("F7", Keys.F7), Key("F8", Keys.F8),
                    Key("F9", Keys.F9), Key("F10", Keys.F10), Key("F11", Keys.F11),
                    Key("F12", Keys.F12), Key("Delete", Keys.Delete, 2));
                AddRow(
                    Key("`", Keys.Oem3), Key("1", Keys.D1), Key("2", Keys.D2),
                    Key("3", Keys.D3), Key("4", Keys.D4), Key("5", Keys.D5),
                    Key("6", Keys.D6), Key("7", Keys.D7), Key("8", Keys.D8),
                    Key("9", Keys.D9), Key("0", Keys.D0), Key("-", Keys.OemMinus),
                    Key("=", Keys.Oemplus), Key("Backspace", Keys.Back, 2));
                AddRow(
                    Key("Tab", Keys.Tab, 1.5F), Key("Q", Keys.Q), Key("W", Keys.W),
                    Key("E", Keys.E), Key("R", Keys.R), Key("T", Keys.T),
                    Key("Y", Keys.Y), Key("U", Keys.U), Key("I", Keys.I),
                    Key("O", Keys.O), Key("P", Keys.P), Key("[", Keys.OemOpenBrackets),
                    Key("]", Keys.OemCloseBrackets), Key("\\", Keys.Oem5, 1.5F));
                AddRow(
                    Key("Caps", Keys.None, 1.75F), Key("A", Keys.A), Key("S", Keys.S),
                    Key("D", Keys.D), Key("F", Keys.F), Key("G", Keys.G),
                    Key("H", Keys.H), Key("J", Keys.J), Key("K", Keys.K),
                    Key("L", Keys.L), Key(";", Keys.Oem1), Key("'", Keys.Oem7),
                    Key("Enter", Keys.Enter, 2.25F));
                AddRow(
                    Modifier("Shift", NativeMethods.ModShift, 2.25F),
                    Key("Z", Keys.Z), Key("X", Keys.X), Key("C", Keys.C),
                    Key("V", Keys.V), Key("B", Keys.B), Key("N", Keys.N),
                    Key("M", Keys.M), Key(",", Keys.Oemcomma), Key(".", Keys.OemPeriod),
                    Key("/", Keys.OemQuestion), Modifier("Shift", NativeMethods.ModShift, 2.75F));
                AddRow(
                    Modifier("Ctrl", NativeMethods.ModControl, 1.25F),
                    Modifier("Win", NativeMethods.ModWin, 1.25F),
                    Modifier("Alt", NativeMethods.ModAlt, 1.25F),
                    Key("Space", Keys.Space, 6),
                    Modifier("Alt", NativeMethods.ModAlt, 1.25F),
                    Key("Left", Keys.Left), Key("Up", Keys.Up),
                    Key("Down", Keys.Down), Key("Right", Keys.Right));
            }

            public event Action<uint, uint> KeyChosen;

            public void SetChord(uint selectedModifiers, uint selectedKey)
            {
                if (modifiers == selectedModifiers && virtualKey == selectedKey)
                {
                    return;
                }

                modifiers = selectedModifiers;
                virtualKey = selectedKey;
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.Selection, -1);
            }

            protected override AccessibleObject CreateAccessibilityInstance()
            {
                return new KeyboardAccessibleObject(this);
            }

            protected override void OnResize(EventArgs eventArgs)
            {
                base.OnResize(eventArgs);
                LayoutKeys();
            }

            protected override void OnPaint(PaintEventArgs eventArgs)
            {
                base.OnPaint(eventArgs);
                Graphics graphics = eventArgs.Graphics;
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool highContrast = SystemInformation.HighContrast;
                using (var normalBrush = new SolidBrush(highContrast ? SystemColors.ButtonFace : Color.White))
                using (var selectedBrush = new SolidBrush(Accent))
                using (var hoverBrush = new SolidBrush(highContrast ? SystemColors.ControlLight : Color.FromArgb(223, 229, 253)))
                using (var disabledBrush = new SolidBrush(highContrast ? SystemColors.Window : Color.FromArgb(224, 231, 241)))
                using (var border = new Pen(highContrast ? SystemColors.WindowText : Color.FromArgb(172, 184, 204)))
                using (var selectedBorder = new Pen(highContrast ? SystemColors.HighlightText : Accent))
                {
                    for (int index = 0; index < keys.Count; index++)
                    {
                        KeyCap key = keys[index];
                        bool selected = IsSelected(key);
                        Brush fill = !key.Enabled ? disabledBrush : selected ? selectedBrush
                            : index == hoveredIndex ? hoverBrush : normalBrush;
                        using (GraphicsPath path = RoundedRectangle(key.Bounds, Math.Max(3, DeviceDpi / 24)))
                        {
                            graphics.FillPath(fill, path);
                            graphics.DrawPath(selected ? selectedBorder : border, path);
                        }

                        TextRenderer.DrawText(graphics, key.Text, Font, key.Bounds,
                            selected ? AccentText : key.Enabled ? Ink : Muted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                        if (Focused && index == focusedIndex)
                        {
                            Rectangle focus = key.Bounds;
                            focus.Inflate(-4, -4);
                            ControlPaint.DrawFocusRectangle(graphics, focus, selected ? AccentText : Accent,
                                selected ? Accent : Surface);
                        }
                    }
                }
            }

            protected override bool IsInputKey(Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                return key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down
                    || key == Keys.Home || key == Keys.End || base.IsInputKey(keyData);
            }

            protected override bool ProcessDialogKey(Keys keyData)
            {
                if (keyData == Keys.Enter)
                {
                    ChooseKey(focusedIndex);
                    return true;
                }

                return base.ProcessDialogKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs eventArgs)
            {
                int next = focusedIndex;
                Keys key = eventArgs.KeyCode;
                if (key == Keys.Space || key == Keys.Enter)
                {
                    ChooseKey(focusedIndex);
                }
                else if (key == Keys.Home)
                {
                    next = 0;
                }
                else if (key == Keys.End)
                {
                    next = keys.Count - 1;
                }
                else if (key == Keys.Left || key == Keys.Right)
                {
                    int step = key == Keys.Left ? -1 : 1;
                    do
                    {
                        next = (next + step + keys.Count) % keys.Count;
                    }
                    while (!keys[next].Enabled);
                }
                else if (key == Keys.Up || key == Keys.Down)
                {
                    KeyCap current = keys[focusedIndex];
                    int row = Math.Max(0, Math.Min(rows.Count - 1, current.Row + (key == Keys.Up ? -1 : 1)));
                    int nearest = int.MaxValue;
                    foreach (KeyCap other in rows[row])
                    {
                        int distance = Math.Abs(other.Bounds.Left + other.Bounds.Width / 2
                            - current.Bounds.Left - current.Bounds.Width / 2);
                        if (other.Enabled && distance < nearest)
                        {
                            nearest = distance;
                            next = keys.IndexOf(other);
                        }
                    }
                }
                else
                {
                    base.OnKeyDown(eventArgs);
                    return;
                }

                focusedIndex = next;
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.Focus, focusedIndex);
            }

            protected override void OnMouseDown(MouseEventArgs eventArgs)
            {
                base.OnMouseDown(eventArgs);
                if (eventArgs.Button != MouseButtons.Left)
                {
                    return;
                }

                int index = HitTestKey(eventArgs.Location);
                if (index >= 0 && keys[index].Enabled)
                {
                    Focus();
                    focusedIndex = index;
                    ChooseKey(index);
                }
            }

            protected override void OnMouseMove(MouseEventArgs eventArgs)
            {
                base.OnMouseMove(eventArgs);
                int index = HitTestKey(eventArgs.Location);
                if (index != hoveredIndex)
                {
                    hoveredIndex = index;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs eventArgs)
            {
                hoveredIndex = -1;
                Invalidate();
                base.OnMouseLeave(eventArgs);
            }

            protected override void OnGotFocus(EventArgs eventArgs)
            {
                base.OnGotFocus(eventArgs);
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.Focus, focusedIndex);
            }

            protected override void OnLostFocus(EventArgs eventArgs)
            {
                base.OnLostFocus(eventArgs);
                Invalidate();
            }

            private void ChooseKey(int index)
            {
                KeyCap key = keys[index];
                if (key.Enabled)
                {
                    focusedIndex = index;
                    KeyChosen?.Invoke(key.VirtualKey, key.Modifier);
                    Invalidate();
                    AccessibilityNotifyClients(AccessibleEvents.StateChange, index);
                }
            }

            private bool IsSelected(KeyCap key)
            {
                return key.Modifier != 0 ? (modifiers & key.Modifier) != 0
                    : key.VirtualKey != 0 && key.VirtualKey == virtualKey;
            }

            private int HitTestKey(Point point)
            {
                for (int index = 0; index < keys.Count; index++)
                {
                    if (keys[index].Bounds.Contains(point))
                    {
                        return index;
                    }
                }

                return -1;
            }

            private void AddRow(params KeyCap[] rowKeys)
            {
                var row = new List<KeyCap>(rowKeys);
                foreach (KeyCap key in row)
                {
                    key.Row = rows.Count;
                    keys.Add(key);
                }

                rows.Add(row);
            }

            private void LayoutKeys()
            {
                if (rows.Count == 0 || Width < 1 || Height < 1)
                {
                    return;
                }

                float inset = 10F * DeviceDpi / 96F;
                float gap = 5F * DeviceDpi / 96F;
                float height = (Height - inset * 2 - gap * (rows.Count - 1)) / rows.Count;
                for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                {
                    List<KeyCap> row = rows[rowIndex];
                    float totalUnits = 0;
                    foreach (KeyCap key in row) totalUnits += key.Units;
                    float unit = (Width - inset * 2 - gap * (row.Count - 1)) / totalUnits;
                    float left = inset;
                    foreach (KeyCap key in row)
                    {
                        float width = unit * key.Units;
                        key.Bounds = new Rectangle((int)left, (int)(inset + rowIndex * (height + gap)),
                            Math.Max(1, (int)width), Math.Max(1, (int)height));
                        left += width + gap;
                    }
                }
            }

            private static KeyCap Key(string text, Keys key, float units = 1F)
            {
                return new KeyCap { Text = text, VirtualKey = (uint)key, Units = units };
            }

            private static KeyCap Modifier(string text, uint modifier, float units)
            {
                return new KeyCap { Text = text, Modifier = modifier, Units = units };
            }

            private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
            {
                int diameter = Math.Min(Math.Min(bounds.Width, bounds.Height), radius * 2);
                var path = new GraphicsPath();
                path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
            }

            private sealed class KeyCap
            {
                public string Text;
                public uint VirtualKey;
                public uint Modifier;
                public float Units;
                public int Row;
                public Rectangle Bounds;
                public bool Enabled { get { return VirtualKey != 0 || Modifier != 0; } }
            }
        }
    }
}
