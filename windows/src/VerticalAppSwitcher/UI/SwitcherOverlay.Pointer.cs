using System;
using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        protected override void OnMouseMove(MouseEventArgs eventArgs)
        {
            base.OnMouseMove(eventArgs);
            if (gamepadInputMode)
            {
                Point location = PointToScreen(eventArgs.Location);
                int threshold = Math.Max(1, (int)Math.Ceiling(4f * uiScale));
                if (Math.Abs(location.X - gamepadMouseOrigin.X) < threshold
                    && Math.Abs(location.Y - gamepadMouseOrigin.Y) < threshold)
                {
                    return;
                }

                SetInputMode(false);
            }

            if (hoverSuppressed)
            {
                Point screenLocation = PointToScreen(eventArgs.Location);
                int hoverThreshold = Math.Max(1, (int)Math.Ceiling(4f * uiScale));
                if (Math.Abs(screenLocation.X - hoverOrigin.X) < hoverThreshold
                    && Math.Abs(screenLocation.Y - hoverOrigin.Y) < hoverThreshold)
                {
                    return;
                }

                hoverSuppressed = false;
            }

            int index = HitTestWindow(eventArgs.Location);
            bool overShortcut = HitTestShortcutChip(eventArgs.Location);
            if (shortcutChipHovered != overShortcut)
            {
                shortcutChipHovered = overShortcut;
                Invalidate();
            }

            Cursor = index >= 0 || HitTestTab(eventArgs.Location) >= 0
                || overShortcut
                ? Cursors.Hand
                : Cursors.Default;
            if (index >= 0 && index != selectedIndex)
            {
                SelectIndex(index);
            }
        }

        protected override void OnMouseLeave(EventArgs eventArgs)
        {
            base.OnMouseLeave(eventArgs);
            shortcutChipHovered = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs eventArgs)
        {
            base.OnMouseDown(eventArgs);
            pressedIndex = -1;
            SetInputMode(false);
            if (confirmationVisible)
            {
                return;
            }

            if (eventArgs.Button == MouseButtons.Left
                && HitTestShortcutChip(eventArgs.Location))
            {
                return;
            }

            var logicalPoint = new PointF(
                eventArgs.X / uiScale,
                eventArgs.Y / uiScale);
            if (eventArgs.Button == MouseButtons.Left
                && searchExpanded
                && GetSearchBounds(ClientSize.Width / uiScale).Contains(logicalPoint))
            {
                searchBox.Focus();
                return;
            }

            FocusBrowsingList();
            int tabIndex = HitTestTab(eventArgs.Location);
            if (tabIndex >= 0)
            {
                if (eventArgs.Button == MouseButtons.Left)
                {
                    SelectTab(tabIndex);
                }

                return;
            }

            int index = HitTestWindow(eventArgs.Location);
            if (index < 0)
            {
                return;
            }

            SelectIndex(index);
            if (eventArgs.Button == MouseButtons.Left)
            {
                pressedIndex = index;
            }
            else if (eventArgs.Button == MouseButtons.Right)
            {
                ShowItemMenu(eventArgs.Location);
            }
        }

        protected override void OnMouseClick(MouseEventArgs eventArgs)
        {
            base.OnMouseClick(eventArgs);
            if (eventArgs.Button == MouseButtons.Left
                && !confirmationVisible
                && HitTestShortcutChip(eventArgs.Location))
            {
                ShortcutSetupRequested?.Invoke();
            }
            else if (eventArgs.Button == MouseButtons.Left
                && !confirmationVisible
                && pressedIndex >= 0
                && HitTestWindow(eventArgs.Location) == pressedIndex)
            {
                ActivateSelection();
            }

            pressedIndex = -1;
        }

        protected override void OnMouseWheel(MouseEventArgs eventArgs)
        {
            base.OnMouseWheel(eventArgs);
            if (eventArgs.Delta != 0)
            {
                SetInputMode(false);
                MoveSelection(eventArgs.Delta > 0 ? -1 : 1);
            }
        }

        // Hover selects a row only after a real mouse move, so a still cursor never
        // overrides keyboard or controller selection.
        private void SuppressHoverSelection()
        {
            hoverSuppressed = true;
            hoverOrigin = Cursor.Position;
        }

        private void MoveSelection(int delta)
        {
            if (windows == null || VisibleWindows.Count == 0)
            {
                return;
            }

            if (selectedIndex < 0)
            {
                SelectIndex(delta > 0 ? 0 : VisibleWindows.Count - 1);
                return;
            }

            int nextIndex = (selectedIndex + delta) % VisibleWindows.Count;
            if (nextIndex < 0)
            {
                nextIndex += VisibleWindows.Count;
            }

            SelectIndex(nextIndex);
        }

        private void SelectIndex(int index)
        {
            if (windows == null || index < 0 || index >= VisibleWindows.Count)
            {
                return;
            }

            if (selectedIndex != index)
            {
                actionMessage = null;
            }

            selectedIndex = index;
            EnsureSelectionVisible();
            SaveTabSelection();
            UpdateAccessibleDescription();
            Invalidate();
        }

        private void EnsureSelectionVisible()
        {
            int capacity = Math.Max(1, visibleCapacity);
            firstVisibleIndex = Math.Max(
                0,
                Math.Min(firstVisibleIndex, VisibleWindows.Count - capacity));
            if (selectedIndex < 0)
            {
                return;
            }

            if (selectedIndex < firstVisibleIndex)
            {
                firstVisibleIndex = selectedIndex;
            }
            else if (selectedIndex >= firstVisibleIndex + capacity)
            {
                firstVisibleIndex = selectedIndex - capacity + 1;
            }
        }

        private bool HitTestShortcutChip(Point location)
        {
            var logicalPoint = new PointF(location.X / uiScale, location.Y / uiScale);
            return shortcutChipBounds.Contains(logicalPoint);
        }

        private int HitTestTab(Point location)
        {
            var logicalPoint = new PointF(location.X / uiScale, location.Y / uiScale);
            for (int index = 0; index < tabs.Length; index++)
            {
                if (GetTabBounds(index, ClientSize.Width / uiScale)
                    .Contains(logicalPoint))
                {
                    return index;
                }
            }

            return -1;
        }

        private int HitTestWindow(Point location)
        {
            if (windows == null)
            {
                return -1;
            }

            float logicalY = location.Y / uiScale;
            if (logicalY < HeaderHeight
                || logicalY >= HeaderHeight + visibleCapacity * ItemHeight)
            {
                return -1;
            }

            int slot = (int)((logicalY - HeaderHeight) / ItemHeight);
            int index = firstVisibleIndex + slot;
            return index < VisibleWindows.Count ? index : -1;
        }
    }
}
