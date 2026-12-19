using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed class ShortcutSettingsStore
    {
        private readonly string settingsPath;

        public ShortcutSettingsStore()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VerticalAppSwitcher",
                "settings.json"))
        {
        }

        internal ShortcutSettingsStore(string settingsPath)
        {
            this.settingsPath = settingsPath;
        }

        public ShortcutSettingsData Load()
        {
            if (!File.Exists(settingsPath))
            {
                return new ShortcutSettingsData
                {
                    ShortcutId = ShortcutDefinition.Default.Id,
                    SetupCompleted = false,
                    Theme = DarkHudTheme.ToSettingValue(AppThemeMode.Dark),
                    Language = L10n.SystemLanguage
                };
            }

            try
            {
                using (var stream = new FileStream(
                    settingsPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read))
                {
                    var serializer =
                        new DataContractJsonSerializer(typeof(ShortcutSettingsData));
                    var settings =
                        (ShortcutSettingsData)serializer.ReadObject(stream);
                    if (settings == null)
                    {
                        throw new SerializationException(
                            "The shortcut settings file contained no data.");
                    }

                    if (ShortcutDefinition.Find(settings.ShortcutId) == null)
                    {
                        throw new SerializationException(
                            "The shortcut settings file contains an unknown shortcut.");
                    }

                    settings.Theme = DarkHudTheme.NormalizeThemeName(settings.Theme);
                    settings.Language = L10n.Normalize(settings.Language);
                    return settings;
                }
            }
            catch (SerializationException exception)
            {
                DiagnosticLog.Write(
                    "Invalid shortcut settings file preserved; using defaults: "
                    + exception.Message);
                PreserveCorruptFile(settingsPath);
                return new ShortcutSettingsData
                {
                    ShortcutId = ShortcutDefinition.Default.Id,
                    SetupCompleted = false,
                    Theme = DarkHudTheme.ToSettingValue(AppThemeMode.Dark),
                    Language = L10n.SystemLanguage
                };
            }
        }

        private static void PreserveCorruptFile(string path)
        {
            try
            {
                string backupPath = path + ".corrupt";
                if (File.Exists(path))
                {
                    File.Move(path, backupPath, true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        internal bool SaveLanguage(ShortcutSettingsData settings, string preference)
        {
            preference = L10n.Normalize(preference);
            string previous = settings.Language;
            if (previous == preference) return false;

            settings.Language = preference;
            try
            {
                Save(settings);
                return true;
            }
            catch
            {
                settings.Language = previous;
                throw;
            }
        }

        public void Save(ShortcutSettingsData settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            if (ShortcutDefinition.Find(settings.ShortcutId) == null)
            {
                throw new InvalidOperationException(
                    "The selected shortcut cannot be saved.");
            }

            settings.Theme = DarkHudTheme.NormalizeThemeName(settings.Theme);
            settings.Language = L10n.Normalize(settings.Language);

            string directory = Path.GetDirectoryName(settingsPath);
            Directory.CreateDirectory(directory);
            string temporaryPath = settingsPath + ".tmp";

            try
            {
                using (var stream = new FileStream(
                    temporaryPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None))
                {
                    var serializer =
                        new DataContractJsonSerializer(typeof(ShortcutSettingsData));
                    serializer.WriteObject(stream, settings);
                    stream.Flush();
                }

                if (File.Exists(settingsPath))
                {
                    File.Replace(temporaryPath, settingsPath, null);
                }
                else
                {
                    File.Move(temporaryPath, settingsPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
    }
}
