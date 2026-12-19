import AppKit
import Carbon
import Darwin
import ServiceManagement
import SwiftUI

final class OverlayPanel: NSPanel {
    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { false }
}

final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    private var panel: OverlayPanel!
    private var statusItem: NSStatusItem!
    private let shortcut = GlobalShortcut()
    private var model: SwitcherModel!
    private var keyMonitor: Any?
    private var clickMonitor: Any?
    private var scrollMonitor: Any?
    private var lastScrollMove = Date.distantPast
    private var resignObserver: Any?
    private var shortcutObserver: Any?
    private var setupObserver: Any?
    private var shortcutSetup: ShortcutSetupController?
    private var loginItem: NSMenuItem?
    private var shortcutMenuItem: NSMenuItem?
    private var appearanceMenu: NSMenu?
    private var isShowing = false
    private var commandObserver: NSObjectProtocol?
    private var instanceLock: FileHandle?
    private var updater: UpdatesController?
    private let demo = CommandLine.arguments.contains("--demo")
    private let languageRelaunch = CommandLine.arguments.contains("--language-restart")
    private var restartingForLanguage = false
    private var stoppedForExit = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
        guard demo || acquireInstance() else { NSApp.terminate(nil); return }
        let store: StateStore = demo ? StateStore(directory: FileManager.default.temporaryDirectory.appendingPathComponent("VerticalAppSwitcher-demo-\(UUID().uuidString)")) : .standard
        let firstRun = !demo && !FileManager.default.fileExists(atPath: store.file.path)
        model = SwitcherModel(store: store, demo: demo)
        model.dismiss = { [weak self] in self?.hide() }
        panel = OverlayPanel(contentRect: NSRect(x: 0, y: 0, width: 520, height: model.overlayHeight),
            styleMask: [.borderless, .nonactivatingPanel, .fullSizeContentView], backing: .buffered, defer: false)
        panel.title = "Vertical App Switcher"
        panel.isReleasedWhenClosed = false
        panel.isFloatingPanel = true
        panel.level = .floating
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        panel.backgroundColor = .clear
        panel.isOpaque = false
        panel.hasShadow = true
        panel.isMovableByWindowBackground = true
        panel.hidesOnDeactivate = false
        panel.delegate = self
        panel.contentView = NSHostingView(rootView: SwitcherView(model: model))
        panel.appearance = model.state.appearance.appKitAppearance
        setupStatusItem()
        shortcut.onPress = { [weak self] in self?.toggle() }
        let shortcutUnavailable = !demo && !shortcut.register(model.state.shortcut)
        if shortcutUnavailable {
            model.message = L10n.text("The global shortcut is unavailable. Choose another in shortcut setup.")
        }
        shortcutObserver = NotificationCenter.default.addObserver(forName: .changeShortcut, object: nil, queue: .main) { [weak self] notification in
            guard let value = notification.object as? Shortcut else { return }
            self?.changeShortcut(value)
        }
        setupObserver = NotificationCenter.default.addObserver(forName: .setupShortcut, object: nil, queue: .main) { [weak self] _ in
            self?.configureShortcut()
        }
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self, self.isShowing, event.window === self.panel else { return event }
            return self.handleKey(event) ? nil : event
        }
        scrollMonitor = NSEvent.addLocalMonitorForEvents(matching: .scrollWheel) { [weak self] event in
            guard let self, self.isShowing, event.window === self.panel,
                  !self.model.searchFocused, !self.model.confirmingAction,
                  abs(event.scrollingDeltaY) > 0.1 else { return event }
            if Date().timeIntervalSince(self.lastScrollMove) >= 0.1 {
                self.model.move(event.scrollingDeltaY < 0 ? 1 : -1)
                self.lastScrollMove = Date()
            }
            return nil
        }
        clickMonitor = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { [weak self] _ in self?.hide() }
        resignObserver = NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main) { [weak self] _ in
            self?.hide()
        }
        model.start()
        if !demo {
            updater?.start()
            UpdatesInstaller.confirmStartup()
        }
        let launchEvent = NSAppleEventManager.shared().currentAppleEvent
        let launchedAtLogin = launchEvent?.paramDescriptor(forKeyword: AEKeyword(keyAEPropData))?
            .paramDescriptor(forKeyword: AEKeyword(keyAELaunchedAsLogInItem))?.booleanValue == true
            || launchEvent?.paramDescriptor(forKeyword: AEKeyword(keyAELaunchedAsLogInItem))?.booleanValue == true
        if !languageRelaunch {
            if demo || (!CommandLine.arguments.contains("--background") && !launchedAtLogin) || !WindowCatalog.isTrusted { show() }
            if shortcutUnavailable || firstRun { configureShortcut() }
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        stopForExit()
    }

    @MainActor
    private func stopForExit() {
        guard !stoppedForExit else { return }
        stoppedForExit = true
        if let commandObserver {
            DistributedNotificationCenter.default().removeObserver(commandObserver)
            self.commandObserver = nil
        }
        updater?.applicationWillTerminate()
        model?.stop()
        shortcut.invalidate()
        if !demo { DiagnosticLog.shared.write("Application stopped") }
        try? instanceLock?.close()
        instanceLock = nil
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        guard !restartingForLanguage else { return false }
        show()
        return true
    }

    @MainActor
    private func setupStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        statusItem.button?.image = NSImage(systemSymbolName: "rectangle.stack", accessibilityDescription: "Vertical App Switcher")
        let menu = NSMenu()
        menu.addItem(withTitle: L10n.text("Open Switcher"), action: #selector(openOverlay), keyEquivalent: "")
        menu.addItem(.separator())
        let shortcutItem = NSMenuItem(title: L10n.text("Shortcut…"), action: #selector(configureShortcut), keyEquivalent: "")
        menu.addItem(shortcutItem)
        shortcutMenuItem = shortcutItem
        updateShortcutMenuLabel()
        let appearanceItem = NSMenuItem(title: L10n.text("Appearance"), action: nil, keyEquivalent: "")
        let appearances = NSMenu(title: L10n.text("Appearance"))
        for value in SwitcherAppearance.allCases {
            let item = NSMenuItem(title: value.title, action: #selector(changeAppearance(_:)), keyEquivalent: "")
            item.representedObject = value.rawValue
            item.target = self
            item.state = value == model.state.appearance ? .on : .off
            appearances.addItem(item)
        }
        appearanceItem.submenu = appearances
        appearanceMenu = appearances
        menu.addItem(appearanceItem)
        menu.addItem(makeLanguageMenu())
        let login = NSMenuItem(title: L10n.text("Launch at Login"), action: #selector(toggleLogin), keyEquivalent: "")
        login.state = SMAppService.mainApp.status == .enabled ? .on : .off
        menu.addItem(login)
        loginItem = login
        if !WindowCatalog.isTrusted {
            menu.addItem(withTitle: L10n.text("Allow Accessibility…"), action: #selector(accessibilitySettings), keyEquivalent: "")
        }
        menu.addItem(.separator())
        let aboutItem = menu.addItem(withTitle: L10n.text("About…"), action: #selector(about), keyEquivalent: "")
        menu.addItem(withTitle: L10n.text("Quit"), action: #selector(quit), keyEquivalent: "q")
        for item in menu.items { item.target = self }
        statusItem.menu = menu
        if !demo {
            updater = UpdatesController(menu: menu, before: aboutItem, canShow: { [weak self] in
                guard let self, !self.restartingForLanguage else { return false }
                return !self.model.confirmingAction && NSApp.modalWindow == nil
            }, requestExit: { [weak self] in
                self?.hide()
                NSApp.terminate(nil)
            }, log: { DiagnosticLog.shared.write($0) })
        }
    }

    private func makeLanguageMenu() -> NSMenuItem {
        let title = L10n.text("Language")
        let languageItem = NSMenuItem(title: title, action: nil, keyEquivalent: "")
        let menu = NSMenu(title: title)
        for (preference, label) in [("system", L10n.text("System")), ("en", "English"), ("zh-Hans", "简体中文")] {
            let item = NSMenuItem(title: label, action: #selector(changeLanguage(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = preference
            item.state = preference == L10n.preference ? .on : .off
            menu.addItem(item)
        }
        languageItem.submenu = menu
        return languageItem
    }

    @MainActor
    @objc private func changeLanguage(_ sender: NSMenuItem) {
        guard !restartingForLanguage, updater?.installing != true,
              let preference = sender.representedObject as? String, preference != L10n.preference else { return }
        guard L10n.savePreference(preference) else {
            DiagnosticLog.shared.write("Language preference synchronization failed")
            showLanguageError(L10n.text("Could not save the language"),
                              L10n.text("The language preference is unchanged. Details are in the diagnostic log."))
            return
        }
        restartingForLanguage = true
        // Finish tracking the status menu before removing its status item.
        DispatchQueue.main.async { self.restartInBackground() }
    }

    @MainActor
    private func restartInBackground() {
        NSStatusBar.system.removeStatusItem(statusItem)
        shortcutSetup?.close()
        isShowing = false
        panel.orderOut(nil)
        // The replacement can register the shortcut as soon as it acquires the lock.
        stopForExit()

        let configuration = NSWorkspace.OpenConfiguration()
        configuration.activates = false
        configuration.createsNewApplicationInstance = true
        configuration.arguments = ["--language-restart"] + (demo ? ["--demo"] : [])
        NSWorkspace.shared.openApplication(at: Bundle.main.bundleURL, configuration: configuration) { application, error in
            DispatchQueue.main.async {
                if let error {
                    self.reportLanguageRestartFailure(error.localizedDescription)
                } else if application == nil || application?.processIdentifier == ProcessInfo.processInfo.processIdentifier {
                    self.reportLanguageRestartFailure("No replacement process was started")
                }
                NSApp.terminate(nil)
            }
        }
    }

    private func reportLanguageRestartFailure(_ detail: String) {
        DiagnosticLog.shared.write("Language restart failed: \(detail)")
        showLanguageError(L10n.text("Could not restart Vertical App Switcher"),
                          L10n.text("The language was saved. Open Vertical App Switcher again to use the selected language. Details are in the diagnostic log."))
    }

    private func showLanguageError(_ title: String, _ detail: String) {
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = title
        alert.informativeText = detail
        alert.addButton(withTitle: L10n.text("OK"))
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }

    private func updateShortcutMenuLabel() {
        guard let item = shortcutMenuItem else { return }
        item.attributedTitle = nil
        item.keyEquivalent = ""
        item.keyEquivalentModifierMask = []
        guard let combination = model.state.shortcut.combination else { return }
        let flags = combination.modifiers
        var modifiers: NSEvent.ModifierFlags = []
        if flags & UInt32(controlKey) != 0 { modifiers.insert(.control) }
        if flags & UInt32(optionKey) != 0 { modifiers.insert(.option) }
        if flags & UInt32(shiftKey) != 0 { modifiers.insert(.shift) }
        if flags & UInt32(cmdKey) != 0 { modifiers.insert(.command) }
        item.keyEquivalentModifierMask = modifiers
        item.keyEquivalent = combination.keyCode == UInt32(kVK_Space) ? " "
            : String(model.state.shortcut.title.drop(while: { "⌃⌥⇧⌘".contains($0) })).lowercased()
    }

    @discardableResult
    private func changeShortcut(_ value: Shortcut) -> Bool {
        if value == model.state.shortcut {
            guard demo || shortcut.register(value) else { return false }
            let saved = model.setShortcut(value)
            if saved { updateShortcutMenuLabel() }
            return saved
        }
        guard demo || shortcut.register(value) else {
            if !demo { DiagnosticLog.shared.write("Shortcut registration failed for \(value.title)") }
            model.message = L10n.text("%@ is already reserved. The previous shortcut is still active.", value.title)
            show()
            return false
        }
        let previous = model.state.shortcut
        guard model.setShortcut(value) else {
            if !demo { _ = shortcut.register(previous) }
            return false
        }
        updateShortcutMenuLabel()
        if !demo { DiagnosticLog.shared.write("Shortcut registered: \(value.title)") }
        return true
    }

    @objc private func changeAppearance(_ sender: NSMenuItem) {
        guard let rawValue = sender.representedObject as? String,
              let value = SwitcherAppearance(rawValue: rawValue) else { return }
        guard model.setAppearance(value) else { show(); return }
        panel.appearance = value.appKitAppearance
        for item in appearanceMenu?.items ?? [] {
            item.state = item.representedObject as? String == value.rawValue ? .on : .off
        }
    }

    @objc private func configureShortcut() {
        hide()
        shortcutSetup = ShortcutSetupController(shortcut: shortcut, current: model.state.shortcut) { [weak self] value in
            guard let self else { return false }
            return self.changeShortcut(value)
        }
        shortcutSetup?.show()
    }

    private func acquireInstance() -> Bool {
        do {
            let directory = StateStore.standard.directory
            try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            let url = directory.appendingPathComponent("instance.lock")
            // Open or create the same inode atomically; concurrent launches must all lock it.
            let descriptor = Darwin.open(url.path, O_CREAT | O_RDWR | O_CLOEXEC, mode_t(0o600))
            guard descriptor >= 0 else { throw NSError(domain: NSPOSIXErrorDomain, code: Int(errno)) }
            let handle = FileHandle(fileDescriptor: descriptor, closeOnDealloc: true)
            if flock(descriptor, LOCK_EX | LOCK_NB) != 0 {
                let code = errno
                try handle.close()
                guard code == EWOULDBLOCK else { throw NSError(domain: NSPOSIXErrorDomain, code: Int(code)) }
                if !languageRelaunch {
                    DistributedNotificationCenter.default().postNotificationName(.init("VerticalAppSwitcher.command"), object: NSUserName(),
                        userInfo: ["command": CommandLine.arguments.contains("--shutdown") ? "shutdown" : "show"], deliverImmediately: true)
                }
                return false
            }
            if CommandLine.arguments.contains("--shutdown") { try handle.close(); return false }
            instanceLock = handle
            commandObserver = DistributedNotificationCenter.default().addObserver(forName: .init("VerticalAppSwitcher.command"), object: NSUserName(), queue: .main) { [weak self] event in
                guard let self, !self.restartingForLanguage else { return }
                if event.userInfo?["command"] as? String == "shutdown" { NSApp.terminate(nil) }
                else { self.show() }
            }
            DiagnosticLog.shared.write("Application started")
            return true
        } catch {
            let alert = NSAlert()
            alert.messageText = L10n.text("Unable to start Vertical App Switcher")
            alert.informativeText = error.localizedDescription
            alert.addButton(withTitle: L10n.text("OK"))
            alert.runModal()
            return false
        }
    }

    @objc private func openOverlay() { show() }
    @objc private func accessibilitySettings() { openAccessibilitySettings() }
    @objc private func quit() { NSApp.terminate(nil) }
    @objc private func about() {
        let alert = NSAlert()
        alert.messageText = "Vertical App Switcher"
        alert.addButton(withTitle: L10n.text("OK"))
        alert.informativeText = L10n.text("A native macOS window switcher.\n\nCopyright 2026 ness001. GNU GPL 3.0 only.\nSee LICENSE and NOTICE inside the app’s Resources folder.\n\nNative keyboard and mouse controls. Controller input is intentionally unsupported. Uses Accessibility and dynamically loaded macOS Spaces interfaces. Compatibility with future macOS releases is best-effort.")
        alert.runModal()
    }

    @objc private func toggleLogin() {
        guard !demo else { return }
        do {
            if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() }
            else { try SMAppService.mainApp.register() }
            loginItem?.state = SMAppService.mainApp.status == .enabled ? .on : .off
            if SMAppService.mainApp.status == .requiresApproval { SMAppService.openSystemSettingsLoginItems() }
        } catch {
            model.message = L10n.text("Launch at login could not be changed: %@", error.localizedDescription)
            show()
        }
    }

    private func toggle() { isShowing ? hide() : show() }

    private func show() {
        guard !isShowing, !restartingForLanguage else { return }
        model.prepareToOpen()
        let point = NSEvent.mouseLocation
        let screen = NSScreen.screens.first { $0.frame.contains(point) } ?? NSScreen.main
        if let frame = screen?.visibleFrame {
            model.overlayWidth = min(520, max(1, frame.width - 40))
            model.overlayHeight = min(680, max(1, frame.height - 40))
            panel.setContentSize(NSSize(width: model.overlayWidth, height: model.overlayHeight))
            panel.setFrameOrigin(NSPoint(x: frame.midX - panel.frame.width / 2, y: frame.midY - panel.frame.height / 2))
        }
        isShowing = true
        model.overlayVisible = true
        panel.makeKeyAndOrderFront(nil)
    }

    private func hide() {
        guard isShowing, !model.confirmingAction else { return }
        isShowing = false
        model.overlayVisible = false
        panel.orderOut(nil)
    }

    func windowDidResignKey(_ notification: Notification) { hide() }

    enum BrowsingShortcut: Equatable {
        case closeOrRemove, removeRecent, forceQuit, shortcutSetup, suppressRepeat

        static func match(keyCode: Int, character: String, modifiers: NSEvent.ModifierFlags,
                          isEditing: Bool, isRepeat: Bool) -> Self? {
            guard !isEditing, modifiers.intersection([.command, .option, .control, .shift]).isEmpty else { return nil }
            let action: Self
            switch keyCode {
            case kVK_Delete, kVK_ForwardDelete: action = .removeRecent
            case kVK_F2: action = .shortcutSetup
            default:
                switch character {
                case "c": action = .closeOrRemove
                case "q": action = .forceQuit
                default: return nil
                }
            }
            return isRepeat ? .suppressRepeat : action
        }
    }

    private func handleKey(_ event: NSEvent) -> Bool {
        guard !model.confirmingAction else { return false }
        let flags = event.modifierFlags.intersection([.command, .option, .control, .shift])
        let character = event.charactersIgnoringModifiers?.lowercased() ?? ""
        let editor = panel.firstResponder as? NSTextView
        let isEditing = model.searchFocused || editor != nil
        if editor?.hasMarkedText() == true { return false }
        if event.keyCode == UInt16(kVK_Escape) {
            if !event.isARepeat {
                if model.searchVisible || model.searchFocused || !model.query.isEmpty {
                    model.dismissSearch()
                } else {
                    hide()
                }
            }
            return true
        }
        if flags == .command && character == "f" { model.focusSearch(); return true }
        if let editor, ["a", "c", "v", "x", "z"].contains(character),
           flags == .command || (flags == [.command, .shift] && character == "z") {
            switch character {
            case "a": editor.selectAll(nil)
            case "c": editor.copy(nil)
            case "v": editor.paste(nil)
            case "x": editor.cut(nil)
            case "z":
                if flags.contains(.shift) { editor.undoManager?.redo() }
                else { editor.undoManager?.undo() }
            default: return false
            }
            return true
        }
        if flags == .command, let number = Int(character), (1...9).contains(number) {
            model.activateNumber(number - 1); return true
        }
        guard flags.isEmpty else { return false }
        let keyCode = Int(event.keyCode)
        if keyCode == kVK_Tab { return false }
        if !model.searchFocused && (panel.firstResponder is NSControl || editor != nil) { return false }
        if keyCode == kVK_DownArrow { model.move(1); return true }
        if keyCode == kVK_UpArrow { model.move(-1); return true }
        if let action = BrowsingShortcut.match(keyCode: keyCode, character: character, modifiers: flags,
                                               isEditing: isEditing, isRepeat: event.isARepeat) {
            switch action {
            case .closeOrRemove: model.closeOrRemove()
            case .removeRecent:
                if let entry = model.selected, model.isRecent(entry) { model.closeOrRemove(entry) }
            case .forceQuit:
                if let entry = model.selected { model.forceStop(entry) }
            case .shortcutSetup: configureShortcut()
            case .suppressRepeat: break
            }
            return true
        }
        guard !isEditing else { return false }
        if let number = Int(character), (1...9).contains(number) {
            model.activateNumber(number - 1); return true
        }
        switch keyCode {
        case kVK_LeftArrow: model.moveTab(-1)
        case kVK_RightArrow: model.moveTab(1)
        case kVK_Return, kVK_ANSI_KeypadEnter, kVK_Space: model.activate()
        case kVK_Home: model.selectedID = model.entries.first?.id
        case kVK_End: model.selectedID = model.entries.last?.id
        default:
            switch character {
            case "s": model.focusSearch()
            case "p":
                if !event.isARepeat { model.togglePin() }
            default: return false
            }
        }
        return true
    }
}

if UpdatesInstaller.runHelperIfRequested() { exit(0) }

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
