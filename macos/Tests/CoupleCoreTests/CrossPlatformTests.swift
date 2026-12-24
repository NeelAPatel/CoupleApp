import Foundation
import XCTest
import LittleHeartsCore

/// The Mac half of the Mac-to-Windows test. The Windows half is CrossPlatformTests.cs.
/// .github/scripts/cross-platform.sh runs both at once; they meet through files in LITTLEHEARTS_CROSS_DIR.
final class CrossPlatformTests: XCTestCase {
    func testMacCreatesAndWindowsJoins() async throws { try await run(round: "mac-creates", creates: true) }
    func testWindowsCreatesAndMacJoins() async throws { try await run(round: "windows-creates", creates: false) }

    private func run(round: String, creates: Bool) async throws {
        let environment = ProcessInfo.processInfo.environment
        guard let directory = environment["LITTLEHEARTS_CROSS_DIR"],
              let rawURL = environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL) else {
            throw XCTSkip("Run .github/scripts/cross-platform.sh")
        }
        let folder = URL(fileURLWithPath: directory).appendingPathComponent(round)
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)

        let client = try Client(configuration: ClientConfiguration(relayURL: url), secrets: MemorySecretStore(),
                                stateStore: MemoryClientStateStore(), transport: URLSessionWebSocketTransport())
        await client.start()
        try await waitFor("relay") { await client.state.serverOnline }

        if creates {
            try await client.createPairing()
            try await waitFor("pairing code") { await client.state.pairingCode != nil }
            let code = await client.state.pairingCode
            try write(XCTUnwrap(code), to: folder, "code")
        } else {
            try await client.joinPairing(code: read(folder, "code"))
        }

        try await waitFor("check emoji") { await !client.state.pairingEmojis.isEmpty }
        let emoji = await client.state.pairingEmojis.joined(separator: " ")
        try write(emoji, to: folder, "mac-emoji")
        let windowsEmoji = try await read(folder, "windows-emoji")
        XCTAssertEqual(emoji, windowsEmoji)
        try await client.confirmPairing()
        try await waitFor("pairing") { await client.state.isPaired }

        try await client.completeOwnProfile(name: "Zoë Mac", avatar: "🐱")
        try await waitFor("Windows profile") {
            let state = await client.state
            return state.partnerName == "Renée Windows" && state.avatar == "🐰"
        }

        try await client.send("Hello from Mac ❤️ é")
        try await waitFor("message from Windows") { await client.state.message?.text == "Hello from Windows ❤️ é" }
        try await waitFor("delivery to the relay") { await !client.state.hasPendingSend }
        try write("done", to: folder, "mac-done")
        _ = try await read(folder, "windows-done")

        if creates { try await client.unlink() }
        try await waitFor("unlink") { await !client.state.isPaired }
        await client.stop()
    }

    private func write(_ text: String, to folder: URL, _ name: String) throws {
        try text.write(to: folder.appendingPathComponent(name), atomically: true, encoding: .utf8)
    }

    private func read(_ folder: URL, _ name: String) async throws -> String {
        let file = folder.appendingPathComponent(name)
        try await waitFor("\(name) from the Windows test") { FileManager.default.fileExists(atPath: file.path) }
        return try String(contentsOf: file, encoding: .utf8)
    }

    private func waitFor(_ what: String, _ condition: () async -> Bool) async throws {
        for _ in 0..<1_200 {
            if await condition() { return }
            try await Task.sleep(for: .milliseconds(50))
        }
        XCTFail("Timed out waiting for \(what)")
        throw URLError(.timedOut)
    }
}
