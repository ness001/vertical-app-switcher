using System;
using System.Collections.Generic;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        public void ApplyPinState(AppWindow window, bool pinned)
        {
            if (windows == null)
            {
                return;
            }

            int newestPinOrder = -1;
            if (pinned)
            {
                foreach (AppWindow item in windows)
                {
                    if (item.IsPinned)
                    {
                        newestPinOrder = Math.Min(newestPinOrder, item.PinOrder - 1);
                    }
                }
            }

            foreach (AppWindow item in windows)
            {
                if (!string.IsNullOrEmpty(window.IdentityKey)
                    && string.Equals(
                        item.IdentityKey,
                        window.IdentityKey,
                        StringComparison.OrdinalIgnoreCase))
                {
                    item.IsPinned = pinned;
                    item.PinOrder = pinned ? newestPinOrder : int.MaxValue;
                }
            }

            if (!pinned && !window.IsOpen && !window.IsRecent)
            {
                windows.Remove(window);
            }

            RebuildTabs();
            SetActionStatus(new LocalizedText(pinned ? "PinnedStatus" : "UnpinnedStatus"));
        }

        public void RemoveEntry(AppWindow window)
        {
            if (windows == null || windows.IndexOf(window) < 0)
            {
                return;
            }

            ClearSelectionForWindow(window);
            if (window.IsPinned && window.IsRecent && !window.IsOpen)
            {
                window.IsRecent = false;
            }
            else
            {
                windows.Remove(window);
            }

            RebuildTabs();
            Invalidate();
        }

        private void RebuildTabs()
        {
            SaveTabSelection();
            foreach (TabView tab in tabs)
            {
                tab.Windows.Clear();
            }

            if (windows != null)
            {
                foreach (AppWindow window in windows)
                {
                    if (window.IsPinned)
                    {
                        tabs[PinnedTab].Windows.Add(window);
                    }

                    if (window.IsRecent)
                    {
                        tabs[RecentTab].Windows.Add(window);
                    }
                    else if (window.IsTray)
                    {
                        tabs[TrayTab].Windows.Add(window);
                    }
                    else if (window.Handle != IntPtr.Zero)
                    {
                        tabs[window.IsOnAnotherDesktop ? DesktopsTab : OpenTab]
                            .Windows.Add(window);
                    }
                }
            }

            ForegroundWindowOrder.Apply(tabs[OpenTab].Windows);
            tabs[PinnedTab].Windows.Sort(
                (left, right) => left.PinOrder.CompareTo(right.PinOrder));
            ApplySearchFilter();
            UpdateAccessibleDescription();
        }

        private void ApplySearchFilter()
        {
            string query = searchBox.Text;
            foreach (TabView tab in tabs)
            {
                tab.FilteredWindows.Clear();
                foreach (AppWindow window in tab.Windows)
                {
                    if (string.IsNullOrEmpty(query)
                        || ContainsSearchText(window.Title, query)
                        || ContainsSearchText(window.ProcessName, query))
                    {
                        tab.FilteredWindows.Add(window);
                    }
                }

                if (tab.SelectedWindow != null
                    && !tab.FilteredWindows.Contains(tab.SelectedWindow))
                {
                    tab.SelectedWindow = null;
                }
            }

            RestoreTabSelection();
        }

        private static bool ContainsSearchText(string text, string query)
        {
            return !string.IsNullOrEmpty(text)
                && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ClearSelectionForWindow(AppWindow window)
        {
            if (ReferenceEquals(GetSelectedWindow(), window))
            {
                selectedIndex = -1;
                if (itemMenu.Visible)
                {
                    itemMenu.Close();
                }
            }

            foreach (TabView tab in tabs)
            {
                if (ReferenceEquals(tab.SelectedWindow, window))
                {
                    tab.SelectedWindow = null;
                }
            }
        }

        private void SaveTabSelection()
        {
            TabView tab = tabs[activeTab];
            tab.SelectedWindow = GetSelectedWindow();
            tab.FirstVisibleIndex = firstVisibleIndex;
        }

        private void RestoreTabSelection()
        {
            TabView tab = tabs[activeTab];
            selectedIndex = tab.SelectedWindow == null
                ? -1
                : VisibleWindows.IndexOf(tab.SelectedWindow);
            if (selectedIndex < 0 && VisibleWindows.Count > 0)
            {
                selectedIndex = 0;
            }

            firstVisibleIndex = tab.FirstVisibleIndex;
            EnsureSelectionVisible();
            SaveTabSelection();
        }

        private void SwitchTab(int delta)
        {
            SelectTab((activeTab + delta + tabs.Length) % tabs.Length);
        }

        private void SelectTab(int index)
        {
            if (index < 0 || index >= tabs.Length)
            {
                return;
            }

            if (index == activeTab)
            {
                if (selectedIndex < 0 && VisibleWindows.Count > 0)
                {
                    SelectIndex(0);
                }

                return;
            }

            if (itemMenu.Visible)
            {
                itemMenu.Close();
            }

            SaveTabSelection();
            activeTab = index;
            RestoreTabSelection();
            if (selectedIndex < 0 && VisibleWindows.Count > 0)
            {
                selectedIndex = 0;
                EnsureSelectionVisible();
            }

            actionMessage = null;
            SaveTabSelection();
            UpdateAccessibleDescription();
            Invalidate();
        }

        private sealed class TabView
        {
            private readonly string titleKey;
            private readonly string descriptionKey;
            private readonly string emptyTextKey;

            public TabView(string titleKey, string descriptionKey, string emptyTextKey)
            {
                this.titleKey = titleKey;
                this.descriptionKey = descriptionKey;
                this.emptyTextKey = emptyTextKey;
            }

            public string Title => L10n.Text(titleKey);
            public string Description => descriptionKey == null ? string.Empty : L10n.Text(descriptionKey);
            public string EmptyText => L10n.Text(emptyTextKey);
            public readonly List<AppWindow> Windows = new List<AppWindow>();
            public readonly List<AppWindow> FilteredWindows = new List<AppWindow>();
            public AppWindow SelectedWindow;
            public int FirstVisibleIndex;
        }
    }
}
