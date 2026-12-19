import AppKit
import Carbon
import Foundation
import XCTest
@testable import VerticalAppSwitcher

final class StateTests: XCTestCase {
    func testLocalizedResources() {
        XCTAssertEqual(L10n.text("Open", in: "zh-Hans"), "打开")
        XCTAssertEqual(L10n.text("Open", in: "en"), "Open")
        XCTAssertEqual(L10n.text("Open", in: "fr"), "Open")
        XCTAssertEqual(L10n.text("Unknown test label", in: "zh-Hans"), "Unknown test label")
        XCTAssertEqual(L10n.text("C Close", in: "zh-Hans"), "C 关闭")
        XCTAssertEqual(L10n.text("C Remove", in: "zh-Hans"), "C 移除")
        XCTAssertEqual(L10n.text("Q Force quit…", in: "zh-Hans"), "Q 强制退出…")
        XCTAssertEqual(L10n.text("F2 Shortcut setup", in: "zh-Hans"), "F2 快捷键设置")
    }

    func testBrowsingShortcutsIgnoreEditingModifiersAndRepeat() {
        typealias ShortcutAction = AppDelegate.BrowsingShortcut
        let shortcuts: [(Int, String, ShortcutAction)] = [
            (kVK_ANSI_C, "c", .closeOrRemove),
            (kVK_ANSI_Q, "q", .forceQuit),
            (kVK_Delete, "", .removeRecent),
            (kVK_ForwardDelete, "", .removeRecent),
            (kVK_F2, "", .shortcutSetup)
        ]
        for (code, character, action) in shortcuts {
            func match(_ flags: NSEvent.ModifierFlags = [], editing: Bool = false,
                       repeated: Bool = false) -> ShortcutAction? {
                ShortcutAction.match(keyCode: code, character: character, modifiers: flags,
                                     isEditing: editing, isRepeat: repeated)
            }
            XCTAssertEqual(match(), action)
            XCTAssertEqual(match(.capsLock), action)
            XCTAssertEqual(match(repeated: true), .suppressRepeat)
            XCTAssertNil(match(editing: true))
            let modifiers: [NSEvent.ModifierFlags] = [.command, .control, .option, .shift]
            for flag in modifiers {
                XCTAssertNil(match(flag))
            }
        }
        XCTAssertNil(ShortcutAction.match(keyCode: kVK_ANSI_D, character: "d", modifiers: [],
                                          isEditing: false, isRepeat: false))
    }

    private let first = SavedApp(path: "/Applications/First.app", name: "First")
    private let second = SavedApp(path: "/Applications/Second.app", name: "Second")

    func testOpeningIgnoresFocusFromAnotherForegroundApp() {
        let windows = [
            WindowEntry(id: "A", app: first, pid: 101, title: "A", window: nil, minimized: false, hidden: false),
            WindowEntry(id: "B", app: second, pid: 102, title: "B", window: nil, minimized: false, hidden: false)
        ]
        XCTAssertEqual(SwitcherModel.openingSelection(in: windows, focusedID: "A", scannedPID: 101, frontPID: 102), "A")
        XCTAssertEqual(SwitcherModel.openingSelection(in: windows, focusedID: "A", scannedPID: 101, frontPID: 101), "B")
        XCTAssertNil(SwitcherModel.openingSelection(in: [], focusedID: nil, scannedPID: nil, frontPID: nil))
    }

    func testPinOrderAndRemoval() {
        var state = SavedState()
        state.togglePin(first)
        state.togglePin(second)
        XCTAssertEqual(state.pins, [first, second])
        state.togglePin(first)
        XCTAssertEqual(state.pins, [second])
    }

    func testRecentDeduplicationLimitAndPinIndependence() {
        var state = SavedState(pins: [first])
        for index in 0..<15 {
            state.recordClosed(SavedApp(path: "/Applications/\(index).app", name: "App \(index)"))
        }
        XCTAssertEqual(state.recent.count, 12)
        XCTAssertEqual(state.recent.first?.name, "App 14")
        state.recordClosed(first)
        state.recordClosed(first)
        XCTAssertEqual(state.recent.filter { $0.path == first.path }.count, 1)
        state.recent.removeAll { $0.path == first.path }
        XCTAssertEqual(state.pins, [first])
    }

    func testTemporaryStoreRoundTripAndInvalidData() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: directory) }
        let store = StateStore(directory: directory)
        XCTAssertTrue(try store.load().pins.isEmpty)
        let state = SavedState(pins: [first], recent: [second], shortcut: .controlShiftSpace)
        try store.save(state)
        let restored = try store.load()
        XCTAssertEqual(restored.pins, state.pins)
        XCTAssertEqual(restored.recent, state.recent)
        XCTAssertEqual(restored.shortcut, .controlShiftSpace)
        try Data("invalid JSON".utf8).write(to: store.file)
        XCTAssertThrowsError(try store.load())
    }

    func testUnreadableSettingsDoNotShowUnsavedPin() throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let store = StateStore(directory: directory)
        try Data("invalid JSON".utf8).write(to: store.file)
        let model = SwitcherModel(store: store)
        let entry = WindowEntry.saved(first)
        model.message = nil
        model.togglePin(entry)
        XCTAssertTrue(model.state.pins.isEmpty)
        XCTAssertNotNil(model.message)
        XCTAssertEqual(try Data(contentsOf: store.file), Data("invalid JSON".utf8))
    }

    func testSubtitleOmitsRepeatedAppNameAndRetainsStatus() {
        let plain = WindowEntry(id: "first", app: first, pid: nil, title: "First", window: nil, minimized: false, hidden: false)
        let minimized = WindowEntry(id: "minimized", app: first, pid: nil, title: "First", window: nil, minimized: true, hidden: false)
        XCTAssertEqual(plain.subtitle, "")
        XCTAssertEqual(minimized.subtitle, L10n.text("Minimized"))
    }

    func testModelFilteringAndMissingNumberDoNotActivateAnotherEntry() {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        let model = SwitcherModel(store: StateStore(directory: directory), demo: true)
        model.query = "SAFARI"
        XCTAssertEqual(model.entries.count, 1)
        model.reconcileSelection()
        let selection = model.selectedID
        model.activateNumber(8)
        XCTAssertEqual(model.selectedID, selection)
        model.query = "no matching fixture"
        model.reconcileSelection()
        XCTAssertTrue(model.entries.isEmpty)
        XCTAssertNil(model.selectedID)
    }
}
