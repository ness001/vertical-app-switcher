using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Security;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherApplicationContext
    {
        private void OnActivationFailed(string message)
        {
            DiagnosticLog.Write("Window activation failed.");
            ShowNotification(L10n.Text("SwitchFailed"), message, ToolTipIcon.Warning);
        }

        private void OnActivationSucceeded(AppWindow window)
        {
            if (!window.IsRecent)
            {
                return;
            }

            try
            {
                stateStore.RemoveRecent(window);
            }
            catch (Exception exception) when (IsStateError(exception))
            {
                ShowStateError(L10n.Text("RecentUpdateFailed"), exception);
            }
        }

        private void OnPinToggleRequested(AppWindow window)
        {
            try
            {
                bool pinned = stateStore.TogglePin(window);
                overlay.ApplyPinState(window, pinned);
            }
            catch (InvalidOperationException exception)
            {
                ShowStateError(L10n.Text("PinFailed"), exception);
            }
            catch (Exception exception) when (IsStateError(exception))
            {
                ShowStateError(L10n.Text("SavePinnedFailed"), exception);
            }
        }

        private void OnCloseRequested(
            AppWindow window,
            CloseRequestSource source)
        {
            if ((source == CloseRequestSource.KeyboardC
                    || source == CloseRequestSource.KeyboardDelete)
                && !overlay.CanUseBrowsingHotKeys)
            {
                return;
            }

            if (source == CloseRequestSource.KeyboardDelete
                && (window.IsOpen || !window.IsRecent))
            {
                return;
            }

            if (!window.IsOpen)
            {
                if (window.IsRecent)
                {
                    try
                    {
                        stateStore.RemoveRecent(window);
                        overlay.RemoveEntry(window);
                        overlay.SetActionStatus(new LocalizedText("RemovedRecent"));
                    }
                    catch (Exception exception) when (IsStateError(exception))
                    {
                        ShowStateError(L10n.Text("RecentRemoveFailed"), exception);
                    }
                }
                else
                {
                    overlay.SetActionStatus(new LocalizedText("PinnedNotRunningStatus"));
                }

                return;
            }

            closedAppTracker.ObserveWindow(window);
            if (!window.TryRequestClose(out LocalizedText error))
            {
                DiagnosticLog.Write("Window close request failed.");
                overlay.SetActionStatus(error);
                return;
            }

            overlay.SetActionStatus(new LocalizedText(window.IsTray && window.Handle == IntPtr.Zero
                ? "CloseRequestedForceQuitHint"
                : "WindowCloseRequested"));
        }

        private void OnForceStopRequested(AppWindow window)
        {
            if (!window.IsOpen)
            {
                overlay.SetActionStatus(new LocalizedText("AppNotRunning"));
                return;
            }

            bool confirmed;
            forceStopConfirmationVisible = true;
            overlay.SetConfirmationVisible(true);
            OnOverlayVisibilityChanged(overlay, EventArgs.Empty);
            try
            {
                var forceQuitButton = new TaskDialogButton(L10n.Text("ForceQuit"));
                var cancelButton = new TaskDialogButton(L10n.Text("Cancel"));
                var page = new TaskDialogPage
                {
                    Caption = "Vertical App Switcher",
                    Heading = L10n.Text("ForceQuitHeading", window.Title),
                    Text = L10n.Text("ForceQuitWarning"),
                    Icon = TaskDialogIcon.Warning,
                    AllowCancel = true,
                    Buttons = { forceQuitButton, cancelButton },
                    DefaultButton = cancelButton
                };
                confirmed = TaskDialog.ShowDialog(overlay, page) == forceQuitButton;
            }
            finally
            {
                forceStopConfirmationVisible = false;
                overlay.SetConfirmationVisible(false);
                OnOverlayVisibilityChanged(overlay, EventArgs.Empty);
            }

            if (confirmed)
            {
                ForceStop(window);
            }
        }

        private void ForceStop(AppWindow window)
        {
            closedAppTracker.ObserveWindow(window);
            string error;
            if (!window.ForceStop(out error))
            {
                ShowNotification(L10n.Text("ForceQuitFailed"), error, ToolTipIcon.Warning);
                return;
            }

            overlay.SetActionStatus(new LocalizedText("ForceQuitComplete"));
        }

        private void OnClosedAppTrackerError(string message)
        {
            DiagnosticLog.Write(message);
            ShowNotification(
                L10n.Text("RecentUnavailable"),
                message,
                ToolTipIcon.Warning);
        }

        private void OnWindowsClosed(IList<ClosedWindowUpdate> updates)
        {
            if (overlay.Visible)
            {
                overlay.ApplyClosedWindows(updates);
            }
        }

        private static bool IsStateError(Exception exception)
        {
            return exception is IOException
                || exception is UnauthorizedAccessException
                || exception is SecurityException
                || exception is SerializationException;
        }

        private void ShowStateError(string title, Exception exception)
        {
            string message = title + ": " + exception.Message;
            DiagnosticLog.Write(message);
            ShowNotification(title, exception.Message, ToolTipIcon.Warning);
        }
    }
}
