import Foundation
import XCTest
import LittleHeartsCore

final class IntegrationTests: XCTestCase {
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
}
