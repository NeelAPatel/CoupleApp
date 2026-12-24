import Foundation
import XCTest
import LittleHeartsCore

final class IntegrationTests: XCTestCase {
    func testPartnerOfflineWhenAboutYouCompletesReceivesProfileAfterReconnect() async throws {
        let pair = try await pairedRealClients()
        await pair.b.stop()

        try await pair.a.completeOwnProfile(name: "Alice", avatar: "🐱")
        let sender = await pair.a.state
        XCTAssertTrue(sender.partnerNameComplete)
        XCTAssertNil(sender.lastSentStatus)
        XCTAssertFalse(sender.hasPendingSend)

        let restartedB = try Client(configuration: pair.configuration, secrets: pair.secretsB,
                                    stateStore: pair.storeB, transport: URLSessionWebSocketTransport())
        await restartedB.start()
        try await waitFor { let state = await restartedB.state; return state.partnerName == "Alice" && state.avatar == "🐱" }
        let received = await restartedB.state
        XCTAssertNil(received.message)
        let stored = try pair.storeB.load()
        XCTAssertNotNil(stored.partnerProfileAt)
        XCTAssertEqual(received.partnerProfileAt, stored.partnerProfileAt)
        await pair.a.stop(); await restartedB.stop()
    }

    func testRelayDeliversHeldProfileAfterSenderRestart() async throws {
        let pair = try await pairedRealClients()
        await pair.b.stop()
        try await pair.a.completeOwnProfile(name: "Restarted Alice", avatar: "🐰")
        await pair.a.stop()

        let restartedA = try Client(configuration: pair.configuration, secrets: pair.secretsA,
                                    stateStore: pair.storeA, transport: URLSessionWebSocketTransport())
        await restartedA.start()
        try await waitFor { await restartedA.state.serverOnline }
        await restartedA.stop()

        // Both sender instances are offline while the relay delivers its stored profile.
        let restartedB = try Client(configuration: pair.configuration, secrets: pair.secretsB,
                                    stateStore: pair.storeB, transport: URLSessionWebSocketTransport())
        await restartedB.start()
        try await waitFor { let state = await restartedB.state; return state.partnerName == "Restarted Alice" }
        let received = await restartedB.state
        XCTAssertEqual(received.avatar, "🐰")
        XCTAssertNil(received.message)
        await restartedB.stop()
    }

    func testRejectedCodeThenGoodCodeConnects() async throws {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL) else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }
        let config = ClientConfiguration(relayURL: url)
        let a = try Client(configuration: config, secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: URLSessionWebSocketTransport())
        let b = try Client(configuration: config, secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(), transport: URLSessionWebSocketTransport())
        await a.start(); await b.start()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.serverOnline && sb.serverOnline }
        try await a.createPairing()
        try await waitFor { (await a.state).pairingCode != nil }
        let created = await a.state
        let code = try XCTUnwrap(created.pairingCode)

        try await b.joinPairing(code: code.hasPrefix("AAA") ? "BBBBBB" : "AAAAAA")
        try await waitFor { (await b.state).error == "Code not valid" }
        try await b.joinPairing(code: code)
        try await waitFor { let sb = await b.state; return !sb.pairingEmojis.isEmpty || sb.error == "Connection error" }
        let joined = await b.state
        XCTAssertNil(joined.error)
        XCTAssertFalse(joined.pairingEmojis.isEmpty)
        try await waitFor { !(await a.state).pairingEmojis.isEmpty }
        try await a.confirmPairing(); try await b.confirmPairing()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.isPaired && sb.isPaired }
        try await a.unlink()
        try await waitFor { let sa = await a.state; let sb = await b.state; return !sa.isPaired && !sb.isPaired }
        await a.stop(); await b.stop()
    }

    func testTwoRealClientsPairExchangeHoldRestartAndUnlink() async throws {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL) else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }

        let storeA = MemoryClientStateStore(), storeB = MemoryClientStateStore()
        let secretsA = MemorySecretStore(), secretsB = MemorySecretStore()
        let config = ClientConfiguration(relayURL: url)
        let a = try Client(configuration: config, secrets: secretsA, stateStore: storeA, transport: URLSessionWebSocketTransport())
        let b = try Client(configuration: config, secrets: secretsB, stateStore: storeB, transport: URLSessionWebSocketTransport())
        await a.start(); await b.start()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.serverOnline && sb.serverOnline }

        try await a.createPairing()
        try await waitFor { (await a.state).pairingCode != nil }
        let creatorState = await a.state
        let code = try XCTUnwrap(creatorState.pairingCode)
        try await b.joinPairing(code: code)
        try await waitFor { let sa = await a.state; let sb = await b.state; return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty }
        try await a.confirmPairing(); try await b.confirmPairing()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.isPaired && sb.isPaired }

        try await a.send("from A")
        try await waitFor { (await b.state).message?.text == "from A" }
        try await b.send("from B")
        try await waitFor { (await a.state).message?.text == "from B" }

        await b.stop()
        let restartedB = try Client(configuration: config, secrets: secretsB, stateStore: storeB,
                                    transport: URLSessionWebSocketTransport())
        let restartedState = await restartedB.state
        XCTAssertEqual(restartedState.message?.text, "from A")
        try await a.send("held while offline")
        try await waitFor { !(await a.state).hasPendingSend }
        await restartedB.start()
        try await waitFor { (await restartedB.state).message?.text == "held while offline" }

        try await a.unlink()
        try await waitFor { let sa = await a.state; let sb = await restartedB.state; return !sa.isPaired && !sb.isPaired }
        await a.stop(); await restartedB.stop()
    }

    private func waitFor(_ condition: () async -> Bool) async throws {
        for _ in 0..<1_000 {
            if await condition() { return }
            try await Task.sleep(for: .milliseconds(20))
        }
        XCTFail("Timed out waiting for integration state")
        throw URLError(.timedOut)
    }

    private struct RealPair {
        let configuration: ClientConfiguration
        let a: Client
        let b: Client
        let secretsA: MemorySecretStore
        let secretsB: MemorySecretStore
        let storeA: MemoryClientStateStore
        let storeB: MemoryClientStateStore
    }

    private func pairedRealClients() async throws -> RealPair {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL) else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }
        let config = ClientConfiguration(relayURL: url)
        let secretsA = MemorySecretStore(), secretsB = MemorySecretStore()
        let storeA = MemoryClientStateStore(), storeB = MemoryClientStateStore()
        let a = try Client(configuration: config, secrets: secretsA, stateStore: storeA, transport: URLSessionWebSocketTransport())
        let b = try Client(configuration: config, secrets: secretsB, stateStore: storeB, transport: URLSessionWebSocketTransport())
        await a.start(); await b.start()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.serverOnline && sb.serverOnline }
        try await a.createPairing()
        try await waitFor { await a.state.pairingCode != nil }
        let creatorState = await a.state
        let code = try XCTUnwrap(creatorState.pairingCode)
        try await b.joinPairing(code: code)
        try await waitFor { let sa = await a.state; let sb = await b.state; return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty }
        try await a.confirmPairing(); try await b.confirmPairing()
        try await waitFor { let sa = await a.state; let sb = await b.state; return sa.isPaired && sb.isPaired }
        return RealPair(configuration: config, a: a, b: b, secretsA: secretsA, secretsB: secretsB,
                        storeA: storeA, storeB: storeB)
    }
}
