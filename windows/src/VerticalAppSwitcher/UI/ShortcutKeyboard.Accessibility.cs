using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class ShortcutSetupForm
    {
        private sealed partial class ShortcutKeyboard
        {
            private sealed class KeyboardAccessibleObject : ControlAccessibleObject
            {
                private readonly ShortcutKeyboard keyboard;

                public KeyboardAccessibleObject(ShortcutKeyboard keyboard) : base(keyboard)
                {
                    this.keyboard = keyboard;
                }

                public override AccessibleRole Role { get { return AccessibleRole.Grouping; } }
                public override int GetChildCount() { return keyboard.keys.Count; }
                public override AccessibleObject GetChild(int index)
                {
                    return index < 0 || index >= keyboard.keys.Count ? null : new KeyAccessibleObject(keyboard, index);
                }

                public override AccessibleObject GetFocused()
                {
                    return keyboard.Focused ? GetChild(keyboard.focusedIndex) : null;
                }

                public override AccessibleObject HitTest(int x, int y)
                {
                    int index = keyboard.HitTestKey(keyboard.PointToClient(new Point(x, y)));
                    return index >= 0 ? GetChild(index) : base.HitTest(x, y);
                }
            }

            private sealed class KeyAccessibleObject : AccessibleObject
            {
                private readonly ShortcutKeyboard keyboard;
                private readonly int index;
                private KeyCap Key { get { return keyboard.keys[index]; } }

                public KeyAccessibleObject(ShortcutKeyboard keyboard, int index)
                {
                    this.keyboard = keyboard;
                    this.index = index;
                }

                public override string Name { get { return Key.Text; } }
                public override string Description
                {
                    get { return Key.Modifier != 0 ? L10n.Text("ToggleModifier") : L10n.Text("ToggleShortcutKey"); }
                }
                public override string DefaultAction { get { return L10n.Text("Toggle"); } }
                public override AccessibleObject Parent { get { return keyboard.AccessibilityObject; } }
                public override Rectangle Bounds { get { return keyboard.RectangleToScreen(Key.Bounds); } }
                public override AccessibleRole Role
                {
                    get { return Key.Modifier != 0 ? AccessibleRole.CheckButton : AccessibleRole.PushButton; }
                }
                public override AccessibleStates State
                {
                    get
                    {
                        if (!Key.Enabled) return AccessibleStates.Unavailable;
                        AccessibleStates state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                        if (keyboard.Focused && keyboard.focusedIndex == index) state |= AccessibleStates.Focused;
                        if (keyboard.IsSelected(Key)) state |= Key.Modifier != 0 ? AccessibleStates.Checked : AccessibleStates.Selected;
                        return state;
                    }
                }

                public override void DoDefaultAction() { keyboard.ChooseKey(index); }
                public override void Select(AccessibleSelection flags)
                {
                    if (Key.Enabled && (flags & AccessibleSelection.TakeFocus) != 0)
                    {
                        keyboard.Focus();
                        keyboard.focusedIndex = index;
                        keyboard.Invalidate();
                    }
                }
            }
        }
    }
}
