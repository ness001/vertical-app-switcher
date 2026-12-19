import AppKit
import SwiftUI

enum SwitcherAppearance: String, Codable, CaseIterable, Identifiable {
    case system
    case light
    case dark
    case midnight

    var id: String { rawValue }

    var title: String {
        switch self {
        case .system: return L10n.text("System")
        case .light: return L10n.text("Light")
        case .dark: return L10n.text("Dark")
        case .midnight: return L10n.text("Midnight")
        }
    }

    var preferredColorScheme: ColorScheme? {
        switch self {
        case .system: return nil
        case .light: return .light
        case .dark, .midnight: return .dark
        }
    }

    var appKitAppearance: NSAppearance? {
        switch self {
        case .system: return nil
        case .light: return NSAppearance(named: .aqua)
        case .dark, .midnight: return NSAppearance(named: .darkAqua)
        }
    }

    var accent: Color {
        switch self {
        case .system: return Color(nsColor: .controlAccentColor)
        case .light: return Color(red: 0.145, green: 0.388, blue: 0.922)
        case .dark, .midnight: return Color(red: 0.376, green: 0.647, blue: 0.980)
        }
    }

    var backgroundTint: Color {
        switch self {
        case .system: return .clear
        case .light: return .white.opacity(0.22)
        case .dark: return .black.opacity(0.14)
        case .midnight: return Color(red: 0.043, green: 0.067, blue: 0.118).opacity(0.90)
        }
    }

    var selectionFill: Color {
        switch self {
        case .system, .light: return accent.opacity(0.12)
        case .dark: return accent.opacity(0.18)
        case .midnight: return accent.opacity(0.20)
        }
    }

    var selectionStroke: Color {
        switch self {
        case .system, .light: return accent.opacity(0.42)
        case .dark: return accent.opacity(0.50)
        case .midnight: return accent.opacity(0.56)
        }
    }
}
