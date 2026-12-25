import Foundation
import XCTest
import LittleHeartsCore

/// Old version pairs, new version opens the same files and must still be paired.
/// .github/scripts/upgrade-test.sh copies this file into each release's source and into the current source,
/// so it may only use what every released version already has.
final class UpgradeTests: XCTestCase {
    func testPairingSurvivesUpgrade() async throws {
        let environment = ProcessInfo.processInfo.environment
        let phase = environment["LITTLEHEARTS_UPGRADE_PHASE"] ?? ""
        guard let root = environment["LITTLEHEARTS_UPGRADE_DIR"], ["old", "new"].contains(phase),
              let url = environment["COUPLE_RELAY_TEST"].flatMap(URL.init(string:)) else {
            return XCTFail("Run .github/scripts/upgrade-test.sh")
        }
        let a = try client(root, "a", url)
        let b = try client(root, "b", url)
        await a.start()
        await b.start()
        try await waitFor("relay") {
            let first = await a.state.serverOnline
            let second = await b.state.serverOnline
            return first && second
        }

        if phase == "old" {
            try await a.createPairing()
            try await waitFor("pairing code") { await a.state.pairingCode != nil }
            let code = await a.state.pairingCode
            try await b.joinPairing(code: XCTUnwrap(code))
            try await waitFor("check emoji A") { await !a.state.pairingEmojis.isEmpty }
            try await waitFor("check emoji B") { await !b.state.pairingEmojis.isEmpty }
            try await a.confirmPairing()
            try await b.confirmPairing()
            try await waitFor("pairing A") { await a.state.isPaired }
            try await waitFor("pairing B") { await b.state.isPaired }
            try await a.completeOwnProfile(name: "Alice", avatar: "🐱")
            try await b.completeOwnProfile(name: "Bob", avatar: "🐰")
            try await a.send("before upgrade")
            try await waitFor("first message") { await b.state.message?.text == "before upgrade" }
        } else {
            let pairedA = await a.state.isPaired
            let pairedB = await b.state.isPaired
            let kept = await b.state.message?.text
            XCTAssertTrue(pairedA)
            XCTAssertTrue(pairedB)
            XCTAssertEqual(kept, "before upgrade")
            try await a.send("after upgrade")
            try await waitFor("message to B") { await b.state.message?.text == "after upgrade" }
            try await b.send("reply")
            try await waitFor("reply to A") { await a.state.message?.text == "reply" }
        }
        try await waitFor("delivery") {
            let first = await a.state.hasPendingSend
            let second = await b.state.hasPendingSend
            return !first && !second
        }
        await a.stop()
        await b.stop()
    }

    private func client(_ root: String, _ side: String, _ url: URL) throws -> Client {
        let folder = URL(fileURLWithPath: root).appendingPathComponent(side, isDirectory: true)
        return try Client(configuration: ClientConfiguration(relayURL: url),
                          secrets: FileSecretStore(profile: "default", directory: folder),
                          stateStore: FileClientStateStore(profile: "default", directory: folder),
                          transport: URLSessionWebSocketTransport())
    }

    private func waitFor(_ what: String, _ condition: () async -> Bool) async throws {
        for _ in 0..<600 {
            if await condition() { return }
            try await Task.sleep(for: .milliseconds(50))
        }
        XCTFail("Timed out waiting for \(what)")
        throw URLError(.timedOut)
    }
}
