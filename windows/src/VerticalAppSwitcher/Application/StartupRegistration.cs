using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization;
using System.Security;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VerticalAppSwitcher
{
    internal static class StartupRegistration
    {
        private const string RunKeyPath =
            @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "VerticalAppSwitcher";

        public static bool TryGetEnabled(out bool enabled, out string error)
        {
            enabled = false;
            error = null;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return true;
                    }

                    string value = Convert.ToString(key.GetValue(ValueName));
                    enabled = string.Equals(
                        value,
                        GetStartupCommand(),
                        StringComparison.OrdinalIgnoreCase);
                    return true;
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                error = L10n.Text("StartupDenied", exception.Message);
                return false;
            }
            catch (SecurityException exception)
            {
                error = L10n.Text("StartupBlocked", exception.Message);
                return false;
            }
            catch (IOException exception)
            {
                error = L10n.Text("StartupReadFailed", exception.Message);
                return false;
            }
        }

        public static bool TrySetEnabled(bool enabled, out string error)
        {
            error = null;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        error = L10n.Text("NoStartupSettings");
                        return false;
                    }

                    if (enabled)
                    {
                        key.SetValue(ValueName, GetStartupCommand(), RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }

                    return true;
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                error = L10n.Text("StartupDenied", exception.Message);
                return false;
            }
            catch (SecurityException exception)
            {
                error = L10n.Text("StartupBlocked", exception.Message);
                return false;
            }
            catch (IOException exception)
            {
                error = L10n.Text("StartupWriteFailed", exception.Message);
                return false;
            }
        }

        private static string GetStartupCommand()
        {
            return "\"" + Application.ExecutablePath + "\" --background";
        }
    }
}
