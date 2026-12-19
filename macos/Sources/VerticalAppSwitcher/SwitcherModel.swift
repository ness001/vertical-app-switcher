import AppKit
import Combine

final class SwitcherModel: ObservableObject {
    enum Tab: String, CaseIterable {
        case open = "Open", pinned = "Pinned", recent = "Recent", tray = "Menu Bar", desktops = "Spaces"

        var title: String { L10n.text(rawValue) }
    }

    private static let visiblePollInterval: TimeInterval = 0.4
    private static let hiddenPollInterval: TimeInterval = 15.0

    @Published var tab: Tab = .open
    @Published var query = ""
    @Published var selectedID: String?
    @Published var searchVisible = false
    @Published var searchFocused = false
    @Published var overlayWidth: CGFloat = 520
    @Published var overlayHeight: CGFloat = 680
    @Published var overlayVisible = false {
        didSet {
            if oldValue != overlayVisible {
                scheduleRefreshTimer()
            }
        }
    }
    @Published var confirmingAction = false
    @Published var backgroundApps: [WindowEntry] = []
    @Published var desktopWindows: [WindowEntry] = []
    @Published var windows: [WindowEntry] = []
    @Published var state = SavedState()
    @Published var trusted = WindowCatalog.isTrusted
    @Published var message: String?
    @Published var scanning = false
    @Published private(set) var hasSnapshot = false
    private let store: StateStore
    private let catalog = WindowCatalog()
    private let worker = DispatchQueue(label: "app.verticalswitcher.catalog", qos: .userInitiated)
    private var timer: Timer?
    private var observerTimer: Timer?
    private var previousRunning: [SavedApp]?
    private var ranks: [String: Int] = [:]
    private var sequence = 0
    private var frontPID: pid_t?
    private var pendingOpen = false
    private var selections: [Tab: String] = [:]
    private var pendingCloses: [String: Date] = [:]
    var scrollOffsets: [Tab: CGFloat] = [:]
    private(set) var restoringTab = false
    private let demo: Bool
    var isDemo: Bool { demo }
    private var canPersist = true
    var dismiss: (() -> Void)?

    init(store: StateStore = .standard, demo: Bool = false) {
        self.store = store
        self.demo = demo
        do { state = try store.load() }
        catch {
            canPersist = false
            message = L10n.text("Saved settings could not be read: %@. The existing file will not be overwritten.", error.localizedDescription)
        }
        if demo {
            hasSnapshot = true
            trusted = true
            let samples = [("Terminal", "Terminal — frontend", "/System/Applications/Utilities/Terminal.app"),
                           ("Terminal", "Terminal — backend", "/System/Applications/Utilities/Terminal.app"),
                           ("Terminal", "Terminal — tests", "/System/Applications/Utilities/Terminal.app"),
                           ("Safari", "A little room for inspiration", "/Applications/Safari.app"),
                           ("Finder", "Projects", "/System/Library/CoreServices/Finder.app")]
            windows = samples.enumerated().map { index, item in
                WindowEntry(id: "demo-\(index)", app: SavedApp(path: item.2, name: item.0), pid: nil,
                            title: item.1, window: nil, minimized: index == 2, hidden: false)
            }
            state = SavedState(pins: [windows[3].app, windows[4].app])
            selectedID = windows.first?.id
        }
    }

    func entries(in tab: Tab) -> [WindowEntry] {
        let base: [WindowEntry]
        switch tab {
        case .open: base = windows
        case .tray: base = backgroundApps
        case .desktops: base = desktopWindows
        case .pinned:
            base = state.pins.flatMap { app -> [WindowEntry] in
                let live = (windows + backgroundApps + desktopWindows).filter { $0.app.path == app.path }
                let recent = state.closedWindows.filter { identity in
                    guard identity.app.path == app.path else { return false }
                    if let url = identity.documentURL {
                        return !live.contains { $0.documentURL == url }
                    }
                    return live.isEmpty
                }.map(WindowEntry.recent)
                let represented = live + recent
                return represented.isEmpty ? [.saved(app)] : represented
            }
        case .recent:
            base = state.closedWindows.filter { identity in
                if let url = identity.documentURL {
                    return !(windows + desktopWindows).contains { $0.app.path == identity.app.path && $0.documentURL == url }
                }
                return !(windows + desktopWindows + backgroundApps).contains { $0.app.path == identity.app.path }
            }.map(WindowEntry.recent)
        }
        let term = query.trimmingCharacters(in: .whitespacesAndNewlines)
        return term.isEmpty ? base : base.filter {
            $0.title.localizedCaseInsensitiveContains(term) || $0.app.name.localizedCaseInsensitiveContains(term)
        }
    }

    var entries: [WindowEntry] { entries(in: tab) }
    var selected: WindowEntry? { entries.first { $0.id == selectedID } }

    func isRecent(_ entry: WindowEntry) -> Bool {
        entry.window == nil && state.closedWindows.contains {
            $0.id == ClosedWindowIdentity(app: entry.app, title: entry.title, documentURL: entry.documentURL).id
        }
    }

    func focusSearch() { searchVisible = true; searchFocused = true }
    func dismissSearch() { query = ""; searchVisible = false; searchFocused = false }
    func isPinned(_ entry: WindowEntry) -> Bool { state.pins.contains { $0.path == entry.app.path } }

    deinit {
        timer?.invalidate()
        observerTimer?.invalidate()
    }

    func start() {
        guard !demo else { return }
        catalog.observeFocusChanges { [weak self] _ in self?.refresh() }
        refresh()
        scheduleRefreshTimer()
        observerTimer = Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { [weak self] _ in
            self?.catalog.synchronizeFocusObservers()
        }
    }

    private var stopped = false

    func stop() {
        stopped = true
        timer?.invalidate()
        observerTimer?.invalidate()
    }

    private func scheduleRefreshTimer() {
        timer?.invalidate()
        guard !demo, !stopped else { return }
        let interval = overlayVisible ? Self.visiblePollInterval : Self.hiddenPollInterval
        timer = Timer.scheduledTimer(withTimeInterval: interval, repeats: true) { [weak self] _ in
            self?.refresh()
        }
    }

    func prepareToOpen() {
        query = ""
        searchVisible = false
        searchFocused = false
        frontPID = NSWorkspace.shared.frontmostApplication?.processIdentifier
        tab = .open
        pendingOpen = true
        if demo { reconcileSelection(); return }
        refresh()
    }

    func refresh() {
        guard !scanning, !demo, !stopped else { return }
        scanning = true
        let pid = NSWorkspace.shared.frontmostApplication?.processIdentifier
        worker.async { [weak self] in
            guard let self else { return }
            let snapshot = self.catalog.snapshot()
            let focused = pid.flatMap { self.catalog.focusedWindowID(pid: $0) }
            DispatchQueue.main.async { self.apply(snapshot, focusedID: focused, scannedPID: pid) }
        }
    }

    private func apply(_ snapshot: CatalogSnapshot, focusedID: String?, scannedPID: pid_t?) {
        scanning = false
        guard !stopped else { return }
        let oldIndex = entries.firstIndex { $0.id == selectedID } ?? 0
        trusted = WindowCatalog.isTrusted
        if let focusedID { sequence += 1; ranks[focusedID] = sequence }
        if let previousRunning {
            let closed = previousRunning.filter { app in
                !snapshot.running.contains(where: { $0.path == app.path })
            }
            for app in closed where !snapshot.closedWindows.contains(where: { $0.app.path == app.path }) { state.recordClosed(app) }
            for identity in snapshot.closedWindows { state.recordClosedWindow(identity) }
            if !closed.isEmpty || !snapshot.closedWindows.isEmpty {
                if !demo { DiagnosticLog.shared.write("Recent history updated: \(closed.count) exited apps, \(snapshot.closedWindows.count) closed identities") }
                persist()
            }
        }
        previousRunning = snapshot.running
        for (id, requested) in pendingCloses {
            if !snapshot.windows.contains(where: { $0.id == id }) {
                pendingCloses.removeValue(forKey: id)
            } else if Date().timeIntervalSince(requested) >= 3 {
                message = L10n.text("The window is still open. The app may need confirmation or may not support closing through Accessibility. Open it and close it there.")
                pendingCloses.removeValue(forKey: id)
            }
        }
        backgroundApps = snapshot.windows.filter(\.appOnly)
        desktopWindows = snapshot.windows.filter { !$0.appOnly && $0.otherDesktop }
        windows = snapshot.windows.filter { !$0.appOnly && !$0.otherDesktop }.enumerated().sorted {
            let left = ranks[$0.element.id] ?? 0
            let right = ranks[$1.element.id] ?? 0
            return left == right ? $0.offset < $1.offset : left > right
        }.map(\.element)
        let ids = Set((windows + desktopWindows).map(\.id))
        ranks = ranks.filter { ids.contains($0.key) }
        if pendingOpen {
            pendingOpen = false
            selectedID = Self.openingSelection(in: windows, focusedID: focusedID,
                                               scannedPID: scannedPID, frontPID: frontPID)
        }
        reconcileSelection(preferredIndex: oldIndex)
        hasSnapshot = true
    }

    static func openingSelection(in windows: [WindowEntry], focusedID: String?,
                                 scannedPID: pid_t?, frontPID: pid_t?) -> String? {
        // A scan already in flight may describe a different foreground app.
        let matchingFocus = scannedPID == frontPID ? focusedID : nil
        let foregroundIndex = windows.firstIndex { $0.id == matchingFocus }
            ?? windows.firstIndex { $0.pid == frontPID }
        guard let index = foregroundIndex else { return windows.first?.id }
        return windows[(index + 1) % windows.count].id
    }

    func changeTab(_ next: Tab) {
        pendingOpen = false
        restoringTab = true
        DispatchQueue.main.async { [weak self] in self?.restoringTab = false }
        if let selectedID { selections[tab] = selectedID }
        tab = next
        selectedID = selections[next]
        searchFocused = false
        reconcileSelection()
    }

    func moveTab(_ delta: Int) {
        let all = Tab.allCases
        let index = all.firstIndex(of: tab) ?? 0
        changeTab(all[(index + delta + all.count) % all.count])
    }

    func reconcileSelection(preferredIndex: Int = 0) {
        if !entries.contains(where: { $0.id == selectedID }) {
            selectedID = entries.isEmpty ? nil : entries[min(max(preferredIndex, 0), entries.count - 1)].id
        }
    }

    func move(_ delta: Int) {
        guard !entries.isEmpty else { return }
        if searchFocused { searchFocused = false; reconcileSelection(); return }
        let index = entries.firstIndex { $0.id == selectedID } ?? 0
        selectedID = entries[(index + delta + entries.count) % entries.count].id
    }

    func activate(_ entry: WindowEntry? = nil) {
        guard !demo, let entry = entry ?? selected else { return }
        dismiss?()
        catalog.activate(entry) { [weak self] error in
            if let error { self?.showActionError(error) }
        }
    }

    func activateNumber(_ number: Int) {
        guard entries.indices.contains(number) else { return }
        activate(entries[number])
    }

    func togglePin(_ entry: WindowEntry? = nil) {
        guard let entry = entry ?? selected else { return }
        guard canPersist || demo else {
            message = L10n.text("Pinned apps could not be saved because the settings file could not be read.")
            return
        }
        var next = state
        next.togglePin(entry.app)
        do {
            if !demo { try store.save(next) }
            state = next
            reconcileSelection()
        } catch {
            DiagnosticLog.shared.write("Pin persistence failed: \(error.localizedDescription)")
            message = L10n.text("Pinned apps could not be saved: %@", error.localizedDescription)
        }
    }

    func closeOrRemove(_ entry: WindowEntry? = nil) {
        guard !demo, let entry = entry ?? selected else { return }
        if entry.window != nil {
            if let error = catalog.close(entry) {
                DiagnosticLog.shared.write("Window close failed: \(error)")
                message = error
            } else {
                pendingCloses[entry.id] = Date()
                message = L10n.text("Close requested for %@.", entry.app.name)
            }
            refresh()
        } else if state.closedWindows.contains(where: {
            $0.id == ClosedWindowIdentity(app: entry.app, title: entry.title, documentURL: entry.documentURL).id
        }) {
            guard canPersist else {
                message = L10n.text("Recent apps could not be saved because the settings file could not be read.")
                return
            }
            let identity = ClosedWindowIdentity(app: entry.app, title: entry.title, documentURL: entry.documentURL)
            var next = state
            next.closedWindows.removeAll { $0.id == identity.id }
            next.recent.removeAll { $0.path == entry.app.path }
            do {
                try store.save(next)
                state = next
                reconcileSelection()
            } catch {
                DiagnosticLog.shared.write("Recent persistence failed: \(error.localizedDescription)")
                message = L10n.text("Recent apps could not be saved: %@", error.localizedDescription)
            }
        } else {
            message = L10n.text("This app has no window to close.")
        }
    }

    func quitApp(_ entry: WindowEntry? = nil) {
        guard !demo, !searchFocused, !confirmingAction, let entry = entry ?? selected else { return }
        guard let pid = entry.pid, pid != ProcessInfo.processInfo.processIdentifier,
              let app = NSRunningApplication(processIdentifier: pid),
              app.bundleURL?.path == entry.app.path, !app.isTerminated else {
            message = L10n.text("This app is not running or can no longer be identified.")
            return
        }
        if app.terminate() {
            message = L10n.text("Quit requested for %@.", entry.app.name)
        } else {
            message = L10n.text("macOS did not allow %@ to quit.", entry.app.name)
        }
        refresh()
    }

    func forceStop(_ entry: WindowEntry) {
        guard !demo, !confirmingAction else { return }
        guard let pid = entry.pid, pid != ProcessInfo.processInfo.processIdentifier,
              let app = NSRunningApplication(processIdentifier: pid),
              app.bundleURL?.path == entry.app.path, !app.isTerminated else {
            message = L10n.text("This app is not running or can no longer be identified.")
            return
        }
        confirmingAction = true
        defer { confirmingAction = false }
        let alert = NSAlert()
        alert.alertStyle = .warning
        alert.messageText = L10n.text("Force quit %@?", entry.app.name)
        alert.informativeText = L10n.text("Unsaved work in all of this app’s windows may be lost. A normal close is safer.")
        alert.addButton(withTitle: L10n.text("Cancel"))
        alert.addButton(withTitle: L10n.text("Force Quit"))
        guard alert.runModal() == .alertSecondButtonReturn else { return }
        guard app.bundleURL?.path == entry.app.path, !app.isTerminated else { return }
        if !app.forceTerminate() { message = L10n.text("macOS did not allow this app to be force quit.") }
        DiagnosticLog.shared.write("User-confirmed force quit requested for process \(pid)")
        refresh()
    }

    @discardableResult
    func setShortcut(_ shortcut: Shortcut) -> Bool {
        guard canPersist || demo else { return false }
        var next = state
        next.shortcut = shortcut
        do {
            if !demo { try store.save(next) }
            state = next
            return true
        } catch {
            DiagnosticLog.shared.write("Shortcut persistence failed: \(error.localizedDescription)")
            message = L10n.text("The shortcut could not be saved: %@", error.localizedDescription)
            return false
        }
    }

    @discardableResult
    func setAppearance(_ appearance: SwitcherAppearance) -> Bool {
        guard canPersist || demo else { return false }
        var next = state
        next.appearance = appearance
        do {
            if !demo { try store.save(next) }
            state = next
            return true
        } catch {
            DiagnosticLog.shared.write("Appearance persistence failed: \(error.localizedDescription)")
            message = L10n.text("The appearance could not be saved: %@", error.localizedDescription)
            return false
        }
    }

    private func persist() {
        guard !demo, canPersist else { return }
        do { try store.save(state) }
        catch {
            DiagnosticLog.shared.write("State persistence failed: \(error.localizedDescription)")
            message = L10n.text("Settings could not be saved: %@", error.localizedDescription)
        }
    }

    private func showActionError(_ text: String) {
        if !demo { DiagnosticLog.shared.write("Window activation failed: \(text)") }
        let alert = NSAlert()
        alert.messageText = L10n.text("Unable to switch windows")
        alert.addButton(withTitle: L10n.text("OK"))
        alert.informativeText = text
        alert.runModal()
    }
}
