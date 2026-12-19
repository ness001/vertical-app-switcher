using System;
using System.Globalization;
using System.Resources;

namespace VerticalAppSwitcher
{
    internal static class L10n
    {
        internal const string SystemLanguage = "system";
        internal const string English = "en";
        internal const string SimplifiedChinese = "zh-Hans";

        private static readonly ResourceManager Resources = new("VerticalAppSwitcher.Strings", typeof(L10n).Assembly);
        private static volatile CultureInfo culture = ResolveCulture(SystemLanguage, CultureInfo.CurrentUICulture);

        internal static string Normalize(string preference) => preference switch
        {
            English => English,
            SimplifiedChinese => SimplifiedChinese,
            _ => SystemLanguage
        };

        internal static CultureInfo ResolveCulture(string preference, CultureInfo systemCulture)
        {
            switch (Normalize(preference))
            {
                case English: return CultureInfo.GetCultureInfo(English);
                case SimplifiedChinese: return CultureInfo.GetCultureInfo(SimplifiedChinese);
            }

            for (CultureInfo candidate = systemCulture; candidate.Name.Length != 0; candidate = candidate.Parent)
            {
                if (candidate.Name == SimplifiedChinese) return candidate;
            }

            return CultureInfo.GetCultureInfo(English);
        }

        internal static void Configure(string preference) =>
            culture = ResolveCulture(preference, CultureInfo.CurrentUICulture);

        internal static bool IsSimplifiedChinese => culture.Name == SimplifiedChinese;

        internal static string Text(string key) => Resources.GetString(key, culture) ?? key;

        internal static string Text(string key, params object[] arguments) =>
            Format(culture, key, arguments);

        private static string Format(CultureInfo selected, string key, object[] arguments) =>
            string.Format(selected, Resources.GetString(key, selected) ?? key, arguments);
    }

    // Keep resource keys and data for text that survives a language change.
    internal sealed class LocalizedText(string key, params object[] arguments)
    {
        public string Text => arguments.Length == 0 ? L10n.Text(key) : L10n.Text(key, arguments);

        public override string ToString() => Text;
    }
}
