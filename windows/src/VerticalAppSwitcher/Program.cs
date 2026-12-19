using System;
using System.Threading;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] arguments)
        {
            if (arguments.Length == 2 && arguments[0] == "--apply-update")
            {
                Environment.ExitCode = UpdateInstaller.Run(arguments[1]);
                return;
            }

            string updateReady = arguments.Length == 2 && arguments[0] == "--update-ready"
                && Guid.TryParseExact(arguments[1], "N", out _) ? arguments[1] : null;
            bool shutdownRequested = HasArgument(arguments, "--shutdown");
            if (updateReady == null && !shutdownRequested && UpdateInstaller.IsUpdateInProgress())
            {
                return;
            }
            using (var mutex = new Mutex(false, @"Local\VerticalAppSwitcher"))
            {
                if (!TryAcquireInstance(mutex))
                {
                    if (shutdownRequested)
                    {
                        if (!GlobalHotKey.RequestExitExistingInstance())
                        {
                            Environment.ExitCode = 1;
                        }

                        return;
                    }

                    if (!GlobalHotKey.RequestShowExistingInstance())
                    {
                        MessageBox.Show(
                            L10n.Text("AlreadyRunning"),
                            "Vertical App Switcher",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }

                    return;
                }

                try
                {
                    if (shutdownRequested || (updateReady == null && UpdateInstaller.IsUpdateInProgress()))
                    {
                        return;
                    }

                    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    bool showImmediately = !HasArgument(arguments, "--background");

                    DiagnosticLog.Write("Application started.");
                    using var context = new SwitcherApplicationContext(showImmediately);
                    EventHandler readyHandler = null;
                    if (updateReady != null)
                    {
                        readyHandler = delegate
                        {
                            Application.Idle -= readyHandler;
                            try
                            {
                                using EventWaitHandle ready = EventWaitHandle.OpenExisting(UpdateInstaller.ReadyPrefix + updateReady);
                                ready.Set();
                            }
                            catch (WaitHandleCannotBeOpenedException) { }
                        };
                        Application.Idle += readyHandler;
                    }

                    try { Application.Run(context); }
                    finally { if (readyHandler != null) Application.Idle -= readyHandler; }
                }
                catch (Exception exception)
                {
                    Environment.ExitCode = 1;
                    DiagnosticLog.Write("Fatal error: " + exception);
                    if (updateReady != null) return;
                    MessageBox.Show(
                        L10n.Text("StartupFatalDetail"),
                        L10n.Text("AppFailed"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }

        private static bool TryAcquireInstance(Mutex mutex)
        {
            try { return mutex.WaitOne(0); }
            catch (AbandonedMutexException) { return true; }
        }

        private static bool HasArgument(string[] arguments, string expected)
        {
            foreach (string argument in arguments)
            {
                if (string.Equals(
                    argument,
                    expected,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
