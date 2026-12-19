import CoreFoundation
import Foundation

enum L10n {
    private static let preferenceKey = "AppLanguage" as CFString
    private static var resources: Bundle {
        #if SWIFT_PACKAGE
        return Bundle.module
        #else
        return Bundle.main
        #endif
    }

    static var preference: String {
        switch CFPreferencesCopyAppValue(preferenceKey, kCFPreferencesCurrentApplication) as? String {
        case "en": return "en"
        case "zh-Hans": return "zh-Hans"
        default: return "system"
        }
    }

    static func savePreference(_ preference: String) -> Bool {
        let app = kCFPreferencesCurrentApplication
        let previous = CFPreferencesCopyAppValue(preferenceKey, app)
        CFPreferencesSetAppValue(preferenceKey, preference == "system" ? nil : preference as CFString, app)
        // The replacement reads the preference in a different process. Wait for a confirmed write.
        guard CFPreferencesAppSynchronize(app) else {
            CFPreferencesSetAppValue(preferenceKey, previous, app)
            _ = CFPreferencesAppSynchronize(app)
            return false
        }
        return true
    }

    static func language(preference: String, preferredLanguages: [String]) -> String {
        if preference == "en" || preference == "zh-Hans" { return preference }
        for identifier in preferredLanguages {
            let parts = identifier.replacingOccurrences(of: "_", with: "-").lowercased().split(separator: "-")
            if parts.first == "en" { return "en" }
            guard parts.first == "zh" else { continue }
            if parts.contains("hans") { return "zh-Hans" }
            if parts.contains("hant") { continue }
            if parts == ["zh"] || parts.contains("cn") || parts.contains("sg") || parts.contains("my") { return "zh-Hans" }
        }
        return "en"
    }

    private static let selectedLanguage = language(preference: preference, preferredLanguages: Locale.preferredLanguages)
    private static let locale = Locale(identifier: selectedLanguage)
    private static let bundle = localizedBundle(for: selectedLanguage)
    private static let englishBundle = localizedBundle(for: "en")

    private static func localizedBundle(for language: String) -> Bundle? {
        guard let url = resources.resourceURL?.appendingPathComponent("\(language).lproj", isDirectory: true) else { return nil }
        return Bundle(url: url)
    }

    static func text(_ english: String, in language: String) -> String {
        message(english, from: localizedBundle(for: language))
    }

    private static func message(_ english: String, from localized: Bundle?) -> String {
        let fallback = englishBundle?.localizedString(forKey: english, value: english, table: nil) ?? english
        return localized?.localizedString(forKey: english, value: fallback, table: nil) ?? fallback
    }

    static func text(_ english: String, _ arguments: CVarArg...) -> String {
        let value = message(english, from: bundle)
        return arguments.isEmpty ? value : String(format: value, locale: locale, arguments: arguments)
    }
}
