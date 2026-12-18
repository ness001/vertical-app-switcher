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
            ShowNotification("Could not switch apps", message, ToolTipIcon.Warning);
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
                ShowStateError("Recently closed app could not be updated", exception);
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
                ShowStateError("This app cannot be pinned", exception);
            }
            catch (Exception exception) when (IsStateError(exception))
            {
                ShowStateError("Pinned apps could not be saved", exception);
            }
        }

        private void OnCloseRequested(
            AppWindow window,
            CloseRequestSource source)
        {
            if ((source == CloseRequestSource.KeyboardD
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
                        overlay.SetActionStatus("Removed from Recent.");
                    }
                    catch (Exception exception) when (IsStateError(exception))
                    {
                        ShowStateError("Recently closed app could not be removed", exception);
                    }
                }
                else
                {
                    overlay.SetActionStatus("This pinned app is not currently running.");
                }

                return;
            }

            closedAppTracker.ObserveWindow(window);
            string error;
            if (!window.RequestClose(out error))
            {
                DiagnosticLog.Write("Window close request failed.");
                overlay.SetActionStatus(error);
                return;
            }

            overlay.SetActionStatus("Window close requested.");
        }

        private void OnForceStopRequested(AppWindow window)
        {
            if (!window.IsOpen)
            {
                overlay.SetActionStatus("This app is not currently running.");
                return;
            }

            bool confirmed;
            forceStopConfirmationVisible = true;
            overlay.SetConfirmationVisible(true);
            OnOverlayVisibilityChanged(overlay, EventArgs.Empty);
            try
            {
                var forceStopButton = new TaskDialogButton("Force stop");
                var page = new TaskDialogPage
                {
                    Caption = "Vertical App Switcher",
                    Heading = "Force-stop \"" + window.Title + "\"?",
                    Text = "Other windows in this process may also close. Unsaved work may be lost.",
                    Icon = TaskDialogIcon.Warning,
                    Buttons = { forceStopButton, TaskDialogButton.Cancel },
                    DefaultButton = TaskDialogButton.Cancel
                };
                confirmed = TaskDialog.ShowDialog(overlay, page) == forceStopButton;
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
                ShowNotification("Could not force-stop app", error, ToolTipIcon.Warning);
                return;
            }

            overlay.SetActionStatus("Application force-stopped.");
        }

        private void OnClosedAppTrackerError(string message)
        {
            DiagnosticLog.Write(message);
            ShowNotification(
                "Recently closed apps unavailable",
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
