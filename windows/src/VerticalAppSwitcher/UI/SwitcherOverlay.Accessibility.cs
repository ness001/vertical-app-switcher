using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        internal const int ObjIdClient = -4;

        internal int GetRowAccessibleChildIndex(int rowIndex)
        {
            return 1 + tabs.Length + rowIndex;
        }

        internal int GetRowAccessibleChildId(int rowIndex)
        {
            // MSAA child IDs are 1-based (0 = CHILDID_SELF), whereas GetChild(index) is 0-based.
            return GetRowAccessibleChildIndex(rowIndex) + 1;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new OverlayAccessibleObject(this);
        }

        private Rectangle ToScreenBounds(RectangleF logicalBounds)
        {
            var clientBounds = new Rectangle(
                (int)(logicalBounds.X * uiScale),
                (int)(logicalBounds.Y * uiScale),
                (int)(logicalBounds.Width * uiScale),
                (int)(logicalBounds.Height * uiScale));
            return RectangleToScreen(clientBounds);
        }

        private sealed class OverlayAccessibleObject : ControlAccessibleObject
        {
            private readonly SwitcherOverlay overlay;

            public OverlayAccessibleObject(SwitcherOverlay overlay)
                : base(overlay)
            {
                this.overlay = overlay;
            }

            public override AccessibleRole Role
            {
                get { return AccessibleRole.Dialog; }
            }

            public override int GetChildCount()
            {
                return 1 + overlay.tabs.Length + overlay.VisibleWindows.Count;
            }

            public override AccessibleObject GetChild(int index)
            {
                if (index < 0)
                {
                    return null;
                }

                if (index == 0)
                {
                    return new ShortcutChipAccessibleObject(overlay);
                }

                int tabIndex = index - 1;
                if (tabIndex < overlay.tabs.Length)
                {
                    return new TabAccessibleObject(overlay, tabIndex);
                }

                int rowIndex = tabIndex - overlay.tabs.Length;
                if (rowIndex < overlay.VisibleWindows.Count)
                {
                    return new RowAccessibleObject(overlay, rowIndex);
                }

                return null;
            }

            public override AccessibleObject GetFocused()
            {
                if (!overlay.Visible || overlay.searchFocused)
                {
                    return null;
                }

                if (overlay.selectedIndex >= 0 && overlay.selectedIndex < overlay.VisibleWindows.Count)
                {
                    return new RowAccessibleObject(overlay, overlay.selectedIndex);
                }

                return new TabAccessibleObject(overlay, overlay.activeTab);
            }

            public override AccessibleObject HitTest(int x, int y)
            {
                Point client = overlay.PointToClient(new Point(x, y));
                if (overlay.HitTestShortcutChip(client))
                {
                    return new ShortcutChipAccessibleObject(overlay);
                }

                int tabIndex = overlay.HitTestTab(client);
                if (tabIndex >= 0)
                {
                    return new TabAccessibleObject(overlay, tabIndex);
                }

                int rowIndex = overlay.HitTestWindow(client);
                if (rowIndex >= 0)
                {
                    return new RowAccessibleObject(overlay, rowIndex);
                }

                return base.HitTest(x, y);
            }
        }

        private sealed class ShortcutChipAccessibleObject : AccessibleObject
        {
            private readonly SwitcherOverlay overlay;

            public ShortcutChipAccessibleObject(SwitcherOverlay overlay)
            {
                this.overlay = overlay;
            }

            public override string Name
            {
                get { return L10n.Text("ShortcutDescription", overlay.invocationShortcut); }
            }

            public override string Description
            {
                get { return L10n.Text("OpenShortcutSettings"); }
            }

            public override string DefaultAction
            {
                get { return L10n.Text("Press"); }
            }

            public override AccessibleObject Parent
            {
                get { return overlay.AccessibilityObject; }
            }

            public override AccessibleRole Role
            {
                get { return AccessibleRole.PushButton; }
            }

            public override Rectangle Bounds
            {
                get { return overlay.ToScreenBounds(overlay.shortcutChipBounds); }
            }

            public override AccessibleStates State
            {
                get { return AccessibleStates.Focusable; }
            }

            public override void DoDefaultAction()
            {
                overlay.ShortcutSetupRequested?.Invoke();
            }
        }

        private sealed class TabAccessibleObject : AccessibleObject
        {
            private readonly SwitcherOverlay overlay;
            private readonly int index;

            public TabAccessibleObject(SwitcherOverlay overlay, int index)
            {
                this.overlay = overlay;
                this.index = index;
            }

            public override string Name
            {
                get
                {
                    TabView tab = overlay.tabs[index];
                    return tab.Title + " (" + tab.FilteredWindows.Count + ")";
                }
            }

            public override string Description
            {
                get { return overlay.tabs[index].Description; }
            }

            public override string DefaultAction
            {
                get { return L10n.Text("SelectTab"); }
            }

            public override AccessibleObject Parent
            {
                get { return overlay.AccessibilityObject; }
            }

            public override AccessibleRole Role
            {
                get { return AccessibleRole.PageTab; }
            }

            public override Rectangle Bounds
            {
                get { return overlay.ToScreenBounds(overlay.GetTabBounds(index, PanelWidth)); }
            }

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                    if (overlay.activeTab == index)
                    {
                        state |= AccessibleStates.Selected;
                    }

                    return state;
                }
            }

            public override void DoDefaultAction()
            {
                overlay.SelectTab(index);
            }

            public override void Select(AccessibleSelection flags)
            {
                if ((flags & (AccessibleSelection.TakeSelection | AccessibleSelection.TakeFocus)) != 0)
                {
                    overlay.SelectTab(index);
                }
            }
        }

        private sealed class RowAccessibleObject : AccessibleObject
        {
            private readonly SwitcherOverlay overlay;
            private readonly int index;

            public RowAccessibleObject(SwitcherOverlay overlay, int index)
            {
                this.overlay = overlay;
                this.index = index;
            }

            public override string Name
            {
                get
                {
                    if (index < 0 || index >= overlay.VisibleWindows.Count)
                    {
                        return string.Empty;
                    }

                    return overlay.VisibleWindows[index].Title;
                }
            }

            public override string Description
            {
                get
                {
                    if (index < 0 || index >= overlay.VisibleWindows.Count)
                    {
                        return string.Empty;
                    }

                    return overlay.GetDetailText(overlay.VisibleWindows[index]);
                }
            }

            public override string KeyboardShortcut
            {
                get
                {
                    return index >= 0 && index < 9 && index < overlay.VisibleWindows.Count
                        ? overlay.GetNumberShortcutLabel(index) : string.Empty;
                }
            }

            public override string DefaultAction
            {
                get { return L10n.Text("Activate"); }
            }

            public override AccessibleObject Parent
            {
                get { return overlay.AccessibilityObject; }
            }

            public override AccessibleRole Role
            {
                get { return AccessibleRole.ListItem; }
            }

            public override Rectangle Bounds
            {
                get
                {
                    int visibleOffset = index - overlay.firstVisibleIndex;
                    if (visibleOffset < 0 || visibleOffset >= overlay.visibleCapacity)
                    {
                        return Rectangle.Empty;
                    }

                    float top = overlay.HeaderHeight + visibleOffset * ItemHeight;
                    return overlay.ToScreenBounds(new RectangleF(12f, top + 3f, PanelWidth - 24f, ItemHeight - 6f));
                }
            }

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                    int visibleOffset = index - overlay.firstVisibleIndex;
                    if (visibleOffset < 0 || visibleOffset >= overlay.visibleCapacity)
                    {
                        state |= AccessibleStates.Offscreen;
                    }

                    if (overlay.selectedIndex == index)
                    {
                        state |= AccessibleStates.Selected;
                        if (!overlay.searchFocused && overlay.Visible)
                        {
                            state |= AccessibleStates.Focused;
                        }
                    }

                    return state;
                }
            }

            public override void DoDefaultAction()
            {
                if (index >= 0 && index < overlay.VisibleWindows.Count)
                {
                    overlay.SelectIndex(index);
                    overlay.ActivateSelection();
                }
            }

            public override void Select(AccessibleSelection flags)
            {
                if (index >= 0 && index < overlay.VisibleWindows.Count
                    && (flags & (AccessibleSelection.TakeSelection | AccessibleSelection.TakeFocus)) != 0)
                {
                    overlay.SelectIndex(index);
                }
            }
        }
    }
}
