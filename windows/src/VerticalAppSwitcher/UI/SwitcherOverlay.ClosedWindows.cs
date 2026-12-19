using System;
using System.Collections.Generic;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        public void ApplyClosedWindows(IList<ClosedWindowUpdate> updates)
        {
            if (windows == null || updates == null)
            {
                return;
            }

            AppWindow selectedBeforeUpdate = GetSelectedWindow();
            int previousSelectedIndex = selectedIndex;
            bool changed = false;
            bool recentChanged = false;
            foreach (ClosedWindowUpdate update in updates)
            {
                AppWindow closedEntry = FindSnapshotEntry(
                    update.ClosedWindow);
                if (update.ReplacementWindow != null)
                {
                    if (closedEntry == null)
                    {
                        continue;
                    }

                    AppWindow replacementEntry = FindSnapshotEntry(
                        update.ReplacementWindow);
                    if (replacementEntry == null)
                    {
                        ClearSelectionForWindow(closedEntry);
                        closedEntry.ApplySnapshot(update.ReplacementWindow);
                    }
                    else if (!ReferenceEquals(closedEntry, replacementEntry))
                    {
                        ClearSelectionForWindow(closedEntry);
                        windows.Remove(closedEntry);
                    }

                    changed = true;
                    continue;
                }

                if (update.AddToRecent)
                {
                    if (closedEntry == null)
                    {
                        closedEntry = FindSavedEntry(update.ClosedWindow.IdentityKey);
                    }

                    if (closedEntry != null)
                    {
                        ClearSelectionForWindow(closedEntry);
                        closedEntry.MarkRecentlyClosed();
                        windows.MoveToFront(closedEntry);
                        changed = true;
                        recentChanged = true;
                    }
                    else if (!ContainsIdentity(
                        update.ClosedWindow.IdentityKey))
                    {
                        windows.Insert(
                            0,
                            CreateRecentWindow(update.ClosedWindow));
                        changed = true;
                        recentChanged = true;
                    }
                }
                else if (closedEntry != null)
                {
                    ClearSelectionForWindow(closedEntry);
                    if (closedEntry.IsPinned)
                    {
                        closedEntry.MarkRecentlyClosed();
                        closedEntry.IsRecent = false;
                    }
                    else
                    {
                        windows.Remove(closedEntry);
                    }

                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }

            RebuildTabs();
            int remainingSelectedIndex = VisibleWindows.IndexOf(selectedBeforeUpdate);
            if (remainingSelectedIndex >= 0)
            {
                SelectIndex(remainingSelectedIndex);
            }
            else if (VisibleWindows.Count > 0)
            {
                SelectIndex(Math.Max(0, Math.Min(previousSelectedIndex, VisibleWindows.Count - 1)));
            }

            actionStatus = recentChanged
                ? "Closed. Open the Recent tab to reopen."
                : "Application closed.";
            Invalidate();
        }

        private AppWindow FindSnapshotEntry(WindowSnapshot snapshot)
        {
            foreach (AppWindow window in windows)
            {
                if (window.TrackingKey == snapshot.TrackingKey
                    && window.ProcessId == snapshot.ProcessId
                    && (!window.ProcessStartTimeUtc.HasValue
                        || !snapshot.ProcessStartTimeUtc.HasValue
                        || window.ProcessStartTimeUtc.Value == snapshot.ProcessStartTimeUtc.Value)
                    && string.Equals(
                        window.IdentityKey,
                        snapshot.IdentityKey,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return window;
                }
            }

            return null;
        }

        private AppWindow FindSavedEntry(string identityKey)
        {
            if (string.IsNullOrEmpty(identityKey))
            {
                return null;
            }

            foreach (AppWindow window in windows)
            {
                if (window.Handle == IntPtr.Zero && !window.IsTray
                    && string.Equals(
                        window.IdentityKey,
                        identityKey,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return window;
                }
            }

            return null;
        }

        private bool ContainsIdentity(string identityKey)
        {
            if (string.IsNullOrEmpty(identityKey))
            {
                return false;
            }

            foreach (AppWindow window in windows)
            {
                if (string.Equals(
                    window.IdentityKey,
                    identityKey,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static AppWindow CreateRecentWindow(WindowSnapshot snapshot)
        {
            return new AppWindow(
                IntPtr.Zero,
                0,
                snapshot.Title,
                snapshot.ProcessName,
                snapshot.ExecutablePath,
                snapshot.LaunchTarget,
                WindowCatalog.GetExecutableIcon(snapshot.ExecutablePath),
                false)
            {
                AppUserModelId = snapshot.AppUserModelId,
                IsRecent = true
            };
        }
    }
}
