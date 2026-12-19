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
    internal static class DiagnosticLog
    {
        internal const long MaximumLogBytes = 1024 * 1024;
        private static readonly object SyncRoot = new object();

        public static void Write(string message)
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VerticalAppSwitcher");
            WriteToPath(Path.Combine(directory, "switcher.log"), message, MaximumLogBytes);
        }

        internal static void WriteToPath(string logPath, string message, long maxBytes)
        {
            string line = DateTimeOffset.Now.ToString("o") + " " + message + Environment.NewLine;

            try
            {
                string directory = Path.GetDirectoryName(logPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                lock (SyncRoot)
                {
                    if (File.Exists(logPath) && new FileInfo(logPath).Length >= maxBytes)
                    {
                        string backupPath = logPath + ".1";
                        File.Move(logPath, backupPath, true);
                    }

                    File.AppendAllText(logPath, line);
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.WriteLine("Could not write switcher log: " + exception.Message);
            }
            catch (IOException exception)
            {
                Debug.WriteLine("Could not write switcher log: " + exception.Message);
            }
        }
    }
}
