import Foundation
import XCTest

@testable import LittleHeartsCore

private final class RecordingKeychainEraser: LegacyKeychainEraser, @unchecked Sendable {
    private let lock = NSLock()
    private var storedProfile: String?

    func erase(profile: String) throws {
        lock.lock()
        defer { lock.unlock() }
        storedProfile = profile
    }

    var profile: String? {
        lock.lock()
        defer { lock.unlock() }
        return storedProfile
    }
}

final class LocalDataCleanupTests: XCTestCase {
    func testPairTraceCleanupRemovesPairArtifactsAndKeepsOwnState() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let support = root.appendingPathComponent("Support", isDirectory: true)
        let caches = root.appendingPathComponent("Caches", isDirectory: true)
        let temp = root.appendingPathComponent("Temp", isDirectory: true)
        let profile = "cleanup-profile"
        let profileFolder = support.appendingPathComponent(
            "\(AppStorageIdentity.supportFolderName)/\(profile)", isDirectory: true)
        try FileManager.default.createDirectory(at: profileFolder, withIntermediateDirectories: true)
        for name in [
            "state.json", "secrets.json", "events.log", "events.log.1", "debug.log",
            ".state.json.random.tmp", "secrets.json.tmp", "unrelated.keep",
        ] {
            try Data(name.utf8).write(to: profileFolder.appendingPathComponent(name))
        }
        let faces = caches.appendingPathComponent(
            "\(AppStorageIdentity.supportFolderName)/NotificationFaces/\(profile)", isDirectory: true)
        try FileManager.default.createDirectory(at: faces, withIntermediateDirectories: true)
        try Data("face".utf8).write(to: faces.appendingPathComponent("partner.png"))
        let neighborFaces = caches.appendingPathComponent(
            "\(AppStorageIdentity.supportFolderName)/NotificationFaces/\(profile)-neighbor", isDirectory: true)
        try FileManager.default.createDirectory(at: neighborFaces, withIntermediateDirectories: true)
        try Data("keep".utf8).write(to: neighborFaces.appendingPathComponent("keep.png"))
        let privateTemp = temp.appendingPathComponent(
            "\(AppStorageIdentity.supportFolderName)-\(profile)", isDirectory: true)
        try FileManager.default.createDirectory(at: privateTemp, withIntermediateDirectories: true)
        try Data("temp".utf8).write(to: privateTemp.appendingPathComponent("leftover"))

        try FilePairTraceCleanup(
            profile: profile, applicationSupportRoot: support,
            cachesRoot: caches, temporaryRoot: temp
        ).clearPairTraces()

        for name in ["events.log", "events.log.1", "debug.log", ".state.json.random.tmp", "secrets.json.tmp"] {
            XCTAssertFalse(
                FileManager.default.fileExists(atPath: profileFolder.appendingPathComponent(name).path), name)
        }
        for name in ["state.json", "secrets.json", "unrelated.keep"] {
            XCTAssertTrue(FileManager.default.fileExists(atPath: profileFolder.appendingPathComponent(name).path), name)
        }
        XCTAssertFalse(FileManager.default.fileExists(atPath: faces.path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: neighborFaces.appendingPathComponent("keep.png").path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: privateTemp.path))
    }

    func testUninstallDeletesOnlyExactAppPathsAndErasesLegacyKeychainThroughProtocol() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let roots = ["Application Support", "Caches", "Preferences", "Saved Application State", "HTTPStorages", "Temp"]
            .map { root.appendingPathComponent($0, isDirectory: true) }
        for url in roots { try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true) }
        let bundleID = "io.example.littlehearts"
        let exactNames = [
            AppStorageIdentity.supportFolderName, bundleID, "\(bundleID).plist",
            "\(bundleID).savedState", "\(AppStorageIdentity.supportFolderName)-default", "\(bundleID)-default",
        ]
        for (index, directory) in roots.enumerated() {
            let name = exactNames[index]
            let target = directory.appendingPathComponent(name)
            try FileManager.default.createDirectory(at: target, withIntermediateDirectories: true)
            try Data("app".utf8).write(to: target.appendingPathComponent("data"))
        }
        let neighborNames = [
            "\(AppStorageIdentity.supportFolderName)X", "\(bundleID).other",
            "\(AppStorageIdentity.supportFolderName)-default-extra",
        ]
        for name in neighborNames {
            try Data("neighbor".utf8).write(to: roots[0].appendingPathComponent(name))
        }
        let keychain = RecordingKeychainEraser()
        let byHost = roots[2].appendingPathComponent("ByHost", isDirectory: true)
        try FileManager.default.createDirectory(at: byHost, withIntermediateDirectories: true)
        let hostFile = "\(bundleID).AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA.plist"
        let neighborHost = "\(bundleID).other.AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA.plist"
        try Data().write(to: byHost.appendingPathComponent(hostFile))
        try Data().write(to: byHost.appendingPathComponent(neighborHost))
        let cookies = roots[4].appendingPathComponent("\(bundleID).binarycookies")
        try Data().write(to: cookies)

        try UninstallCleanup.remove(roots: roots, bundleIdentifier: bundleID, keychain: keychain, profile: "default")

        for (index, directory) in roots.enumerated() {
            XCTAssertFalse(
                FileManager.default.fileExists(atPath: directory.appendingPathComponent(exactNames[index]).path))
        }
        for name in neighborNames {
            XCTAssertTrue(FileManager.default.fileExists(atPath: roots[0].appendingPathComponent(name).path), name)
        }
        XCTAssertEqual(keychain.profile, "default")
        XCTAssertFalse(FileManager.default.fileExists(atPath: byHost.appendingPathComponent(hostFile).path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: byHost.appendingPathComponent(neighborHost).path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: cookies.path))
    }

    func testKeepUninstallPreservesOnlyCurrentPairFilesAndPreferences() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: root) }
        let support = root.appendingPathComponent("Application Support")
        let prefs = root.appendingPathComponent("Preferences")
        let folder = support.appendingPathComponent("\(AppStorageIdentity.supportFolderName)/default")
        let other = support.appendingPathComponent("\(AppStorageIdentity.supportFolderName)/other")
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try FileManager.default.createDirectory(at: other, withIntermediateDirectories: true)
        try FileManager.default.createDirectory(at: prefs, withIntermediateDirectories: true)
        for name in ["state.json", "secrets.json", "secrets.backup.json", "secrets.json.bad", "private.log"] {
            try Data().write(to: folder.appendingPathComponent(name))
        }
        let plist = prefs.appendingPathComponent("io.example.app.plist")
        try Data().write(to: plist)
        let keychain = RecordingKeychainEraser()
        try UninstallCleanup.remove(
            roots: [support, prefs], bundleIdentifier: "io.example.app", keychain: keychain, keep: true)
        XCTAssertTrue(FileManager.default.fileExists(atPath: folder.appendingPathComponent("state.json").path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: folder.appendingPathComponent("secrets.json").path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: folder.appendingPathComponent("secrets.backup.json").path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: folder.appendingPathComponent("secrets.json.bad").path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: folder.appendingPathComponent("private.log").path))
        XCTAssertFalse(FileManager.default.fileExists(atPath: other.path))
        XCTAssertTrue(FileManager.default.fileExists(atPath: plist.path))
        XCTAssertEqual(keychain.profile, "default")
    }

    func testUnreadableExistingStateAndSecretFilesAreNotTreatedAsMissing() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let state = try FileClientStateStore(profile: "locked", directory: root)
        try FileManager.default.createDirectory(at: state.fileURL, withIntermediateDirectories: false)
        XCTAssertThrowsError(try state.load())
        XCTAssertThrowsError(
            try Client(secrets: MemorySecretStore(), stateStore: state, transport: LocalDataTestTransport()))
        XCTAssertTrue(
            (try FileManager.default.attributesOfItem(atPath: state.fileURL.path)[.type] as? FileAttributeType)
                == .typeDirectory)

        let secrets = try FileSecretStore(profile: "locked-secrets", directory: root)
        try FileManager.default.createDirectory(at: secrets.fileURL, withIntermediateDirectories: false)
        XCTAssertThrowsError(try secrets.data(forKey: "credentials"))
        XCTAssertThrowsError(try secrets.set(Data("replacement".utf8), forKey: "credentials"))
        XCTAssertTrue(
            (try FileManager.default.attributesOfItem(atPath: secrets.fileURL.path)[.type] as? FileAttributeType)
                == .typeDirectory)
    }
}

private actor LocalDataTestTransport: RelayTransport {
    func connect(to url: URL) async throws {}
    func send(_ text: String) async throws {}
    func receive() async throws -> String { throw LocalDataTestError.closed }
    func close(code: Int) async {}
}

private enum LocalDataTestError: Error { case closed }

private final class RetryCleaner: PairTraceCleanup, LegacyKeychainEraser, @unchecked Sendable {
    private let lock = NSLock()
    private var traceAttempts = 0
    private var keyAttempts = 0
    func clearPairTraces() throws {
        lock.lock()
        defer { lock.unlock() }
        traceAttempts += 1
        if traceAttempts == 1 { throw LocalDataTestError.closed }
    }
    func erase(profile: String) throws {
        lock.lock()
        defer { lock.unlock() }
        keyAttempts += 1
        if keyAttempts == 1 { throw LocalDataTestError.closed }
    }
    var attempts: (Int, Int) {
        lock.lock()
        defer { lock.unlock() }
        return (traceAttempts, keyAttempts)
    }
}

extension LocalDataCleanupTests {
    func testUnpairedStartupRetriesCleanupIncludingPendingUnlink() throws {
        for pending in [false, true] {
            let cleaner = RetryCleaner()
            let store = MemoryClientStateStore()
            try store.save(PersistedClientState(unlinkPending: pending))
            let secrets = MemorySecretStore()
            if pending { try secrets.set(Data([1]), forKey: "token") }
            _ = try Client(
                secrets: secrets, stateStore: store, transport: LocalDataTestTransport(),
                traceCleanup: cleaner, legacyKeychainEraser: cleaner)
            _ = try Client(
                secrets: secrets, stateStore: store, transport: LocalDataTestTransport(),
                traceCleanup: cleaner, legacyKeychainEraser: cleaner)
            XCTAssertEqual(cleaner.attempts.0, 2)
            XCTAssertEqual(cleaner.attempts.1, 2)
        }
    }

    func testLegacyServiceMatchingExcludesTrialAndNeighbors() {
        XCTAssertTrue(KeychainLegacySecretEraser.isLegacyService("io.github.neelapatel.littlehearts.default-2"))
        XCTAssertFalse(KeychainLegacySecretEraser.isLegacyService("io.github.neelapatel.littlehearts.trial"))
        XCTAssertFalse(KeychainLegacySecretEraser.isLegacyService("io.github.neelapatel.littlehearts.trial.default"))
        XCTAssertFalse(KeychainLegacySecretEraser.isLegacyService("io.github.neelapatel.littlehearts-test.default"))
    }

    func testNonReleaseUninstallCannotTouchReleaseNamedData() throws {
        guard !AppStorageIdentity.isRelease else { throw XCTSkip("Non-release build isolation test") }
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString, isDirectory: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let releaseID = "io.github.neelapatel.littlehearts"
        for keep in [false, true] {
            let caseRoot = root.appendingPathComponent(keep ? "keep" : "wipe", isDirectory: true)
            let support = caseRoot.appendingPathComponent("Application Support", isDirectory: true)
            let prefs = caseRoot.appendingPathComponent("Preferences", isDirectory: true)
            let caches = caseRoot.appendingPathComponent("Caches", isDirectory: true)
            for directory in [support, prefs, caches] {
                try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            }
            let releaseFolder = support.appendingPathComponent(releaseID, isDirectory: true)
            try FileManager.default.createDirectory(at: releaseFolder, withIntermediateDirectories: true)
            try Data("release data".utf8).write(to: releaseFolder.appendingPathComponent("state.json"))
            let releasePlist = prefs.appendingPathComponent("\(releaseID).plist")
            try Data("release prefs".utf8).write(to: releasePlist)

            try UninstallCleanup.remove(
                roots: [support, prefs, caches],
                bundleIdentifier: AppStorageIdentity.bundleIdentifier, keep: keep)

            XCTAssertTrue(
                FileManager.default.fileExists(atPath: releaseFolder.appendingPathComponent("state.json").path))
            XCTAssertTrue(FileManager.default.fileExists(atPath: releasePlist.path))
            XCTAssertThrowsError(
                try UninstallCleanup.remove(roots: [support, prefs, caches], bundleIdentifier: releaseID))
        }
    }
}
