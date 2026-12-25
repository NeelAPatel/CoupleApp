import Foundation
import LittleHeartsCore
import XCTest

final class IntegrationTests: XCTestCase {
    func testPartnerOfflineWhenAboutYouCompletesReceivesProfileAfterReconnect() async throws {
        let pair = try await pairedRealClients()
        try await pair.b.completeOwnProfile(name: nil, avatar: nil)
        await pair.b.stop()

        try await pair.a.completeOwnProfile(name: "Alice", avatar: "🐱")
        let sender = await pair.a.state
        XCTAssertTrue(sender.partnerNameComplete)
        XCTAssertNil(sender.lastSentStatus)
        XCTAssertFalse(sender.hasPendingSend)

        let restartedB = try Client(
            configuration: pair.configuration, secrets: pair.secretsB,
            stateStore: pair.storeB, transport: URLSessionWebSocketTransport())
        await restartedB.start()
        try await waitFor {
            let state = await restartedB.state
            return state.partnerName == "Alice" && state.avatar == "🐱"
        }
        let received = await restartedB.state
        XCTAssertNil(received.message)
        let stored = try pair.storeB.load()
        XCTAssertNotNil(stored.partnerProfileAt)
        XCTAssertEqual(received.partnerProfileAt, stored.partnerProfileAt)
        await pair.a.stop()
        await restartedB.stop()
    }

    func testRelayDeliversHeldProfileAfterSenderRestart() async throws {
        let pair = try await pairedRealClients()
        try await pair.b.completeOwnProfile(name: nil, avatar: nil)
        await pair.b.stop()
        try await pair.a.completeOwnProfile(name: "Restarted Alice", avatar: "🐰")
        await pair.a.stop()

        let restartedA = try Client(
            configuration: pair.configuration, secrets: pair.secretsA,
            stateStore: pair.storeA, transport: URLSessionWebSocketTransport())
        await restartedA.start()
        try await waitFor { await restartedA.state.serverOnline }
        await restartedA.stop()

        // Both sender instances are offline while the relay delivers its stored profile.
        let restartedB = try Client(
            configuration: pair.configuration, secrets: pair.secretsB,
            stateStore: pair.storeB, transport: URLSessionWebSocketTransport())
        await restartedB.start()
        try await waitFor {
            let state = await restartedB.state
            return state.partnerName == "Restarted Alice"
        }
        let received = await restartedB.state
        XCTAssertEqual(received.avatar, "🐰")
        XCTAssertNil(received.message)
        await restartedB.stop()
    }

    func testRejectedCodeThenGoodCodeConnects() async throws {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL)
        else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }
        let config = ClientConfiguration(relayURL: url)
        let a = try Client(
            configuration: config, secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(),
            transport: URLSessionWebSocketTransport())
        let b = try Client(
            configuration: config, secrets: MemorySecretStore(), stateStore: MemoryClientStateStore(),
            transport: URLSessionWebSocketTransport())
        await a.start()
        await b.start()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.serverOnline && sb.serverOnline
        }
        try await a.createPairing()
        try await waitFor { (await a.state).pairingCode != nil }
        let created = await a.state
        let code = try XCTUnwrap(created.pairingCode)

        try await b.joinPairing(code: code.hasPrefix("AAA") ? "BBBBBB" : "AAAAAA")
        try await waitFor { (await b.state).error == "Code not valid" }
        try await b.joinPairing(code: code)
        try await waitFor {
            let sb = await b.state
            return !sb.pairingEmojis.isEmpty || sb.error == "Connection error"
        }
        let joined = await b.state
        XCTAssertNil(joined.error)
        XCTAssertFalse(joined.pairingEmojis.isEmpty)
        try await waitFor { !(await a.state).pairingEmojis.isEmpty }
        try await a.confirmPairing()
        try await b.confirmPairing()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.isPaired && sb.isPaired
        }
        try await a.unlink()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return !sa.isPaired && !sb.isPaired
        }
        await a.stop()
        await b.stop()
    }

    func testTwoRealClientsPairExchangeHoldRestartAndUnlink() async throws {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL)
        else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }

        let storeA = MemoryClientStateStore()
        let storeB = MemoryClientStateStore()
        let secretsA = MemorySecretStore()
        let secretsB = MemorySecretStore()
        let config = ClientConfiguration(relayURL: url)
        let a = try Client(
            configuration: config, secrets: secretsA, stateStore: storeA, transport: URLSessionWebSocketTransport())
        let b = try Client(
            configuration: config, secrets: secretsB, stateStore: storeB, transport: URLSessionWebSocketTransport())
        await a.start()
        await b.start()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.serverOnline && sb.serverOnline
        }

        try await a.createPairing()
        try await waitFor { (await a.state).pairingCode != nil }
        let creatorState = await a.state
        let code = try XCTUnwrap(creatorState.pairingCode)
        try await b.joinPairing(code: code)
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty
        }
        try await a.confirmPairing()
        try await b.confirmPairing()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.isPaired && sb.isPaired
        }

        try await a.send("from A")
        try await waitFor { (await b.state).message?.text == "from A" }
        try await b.send("from B")
        try await waitFor { (await a.state).message?.text == "from B" }

        try await b.completeOwnProfile(name: nil, avatar: nil)
        await b.stop()
        let restartedB = try Client(
            configuration: config, secrets: secretsB, stateStore: storeB,
            transport: URLSessionWebSocketTransport())
        let restartedState = await restartedB.state
        XCTAssertEqual(restartedState.message?.text, "from A")
        try await a.send("held while offline")
        try await waitFor { !(await a.state).hasPendingSend }
        await restartedB.start()
        try await waitFor { (await restartedB.state).message?.text == "held while offline" }

        try await a.unlink()
        try await waitFor {
            let sa = await a.state
            let sb = await restartedB.state
            return !sa.isPaired && !sb.isPaired
        }
        await a.stop()
        await restartedB.stop()
    }

    func testCompletedPairSurvivesQuitAndRestart() async throws {
        let pair = try await pairedRealClients()
        try await pair.a.completeOwnProfile(name: nil, avatar: nil)
        try await pair.b.completeOwnProfile(name: nil, avatar: nil)
        await pair.a.quit()
        await pair.a.stop()
        let restarted = try Client(
            configuration: pair.configuration, secrets: pair.secretsA,
            stateStore: pair.storeA, transport: URLSessionWebSocketTransport())
        await restarted.start()
        try await waitFor {
            let a = await restarted.state
            let b = await pair.b.state
            return a.isPaired && b.isPaired && a.serverOnline
        }
        await restarted.stop()
        await pair.b.stop()
    }

    func testKeepPairingThenReloadReconnects() async throws {
        let pair = try await pairedRealClients()
        try await pair.a.completeOwnProfile(name: "Alice", avatar: "🐱")
        try await pair.a.keepPairingForUninstall()
        let restarted = try Client(
            configuration: pair.configuration, secrets: pair.secretsA,
            stateStore: pair.storeA, transport: URLSessionWebSocketTransport())
        await restarted.start()
        try await waitFor {
            let state = await restarted.state
            return state.isPaired && state.serverOnline
        }
        await restarted.stop()
        await pair.b.stop()
    }

    func testPairingQuitCancelAndRestartByStage() async throws {
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL)
        else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }
        let config = ClientConfiguration(relayURL: url)
        for stage in ["code", "emojis", "creator confirmed", "joiner confirmed", "both confirmed"] {
            for action in [
                "creator quits", "joiner quits", "creator cancels", "joiner cancels", "creator crashes",
                "joiner crashes",
            ] {
                if stage == "code" && action.hasPrefix("joiner") { continue }
                if action.hasSuffix("crashes") && stage != "both confirmed" { continue }
                let context = "stage: \(stage), action: \(action)"
                let secretsA = MemorySecretStore()
                let secretsB = MemorySecretStore()
                let storeA = MemoryClientStateStore()
                let storeB = MemoryClientStateStore()
                var a = try Client(
                    configuration: config, secrets: secretsA, stateStore: storeA,
                    transport: URLSessionWebSocketTransport())
                var b = try Client(
                    configuration: config, secrets: secretsB, stateStore: storeB,
                    transport: URLSessionWebSocketTransport())
                await a.start()
                await b.start()
                try await waitFor(context) {
                    let sa = await a.state
                    let sb = await b.state
                    return sa.serverOnline && sb.serverOnline
                }
                try await a.createPairing()
                try await waitFor(context) { (await a.state).pairingCode != nil }
                let creatorState = await a.state
                let code = try XCTUnwrap(creatorState.pairingCode, context)
                if stage != "code" {
                    try await b.joinPairing(code: code)
                    try await waitFor(context) {
                        let sa = await a.state
                        let sb = await b.state
                        return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty
                    }
                    if stage == "creator confirmed" { try await a.confirmPairing() }
                    if stage == "joiner confirmed" { try await b.confirmPairing() }
                    if stage == "both confirmed" {
                        try await a.confirmPairing()
                        try await b.confirmPairing()
                        try await waitFor(context) {
                            let sa = await a.state
                            let sb = await b.state
                            return sa.isPaired && sb.isPaired
                        }
                    }
                }
                let keepsPair = stage == "both confirmed" && (action.hasSuffix("quits") || action.hasSuffix("crashes"))
                switch action {
                case "creator quits", "creator crashes":
                    if action == "creator quits" { await a.quit() }
                    if keepsPair {
                        let creator = await a.state
                        let partner = await b.state
                        XCTAssertTrue(creator.isPaired, context)
                        XCTAssertTrue(partner.isPaired, context)
                    }
                    await a.stop()
                    a = try Client(
                        configuration: config, secrets: secretsA, stateStore: storeA,
                        transport: URLSessionWebSocketTransport())
                    await a.start()
                case "joiner quits", "joiner crashes":
                    if action == "joiner quits" { await b.quit() }
                    if keepsPair {
                        let creator = await a.state
                        let partner = await b.state
                        XCTAssertTrue(creator.isPaired, context)
                        XCTAssertTrue(partner.isPaired, context)
                    }
                    await b.stop()
                    b = try Client(
                        configuration: config, secrets: secretsB, stateStore: storeB,
                        transport: URLSessionWebSocketTransport())
                    await b.start()
                case "creator cancels": try await a.cancelPairing()
                default: try await b.cancelPairing()
                }
                if keepsPair {
                    try await waitFor(context) {
                        let sa = await a.state
                        let sb = await b.state
                        return sa.isPaired && sb.isPaired && sa.serverOnline && sb.serverOnline
                    }
                    let sa = await a.state
                    let sb = await b.state
                    XCTAssertFalse(sa.partnerNameComplete, context)
                    XCTAssertFalse(sb.partnerNameComplete, context)
                    XCTAssertFalse(sa.cancelPending, context)
                    XCTAssertFalse(sb.cancelPending, context)
                    try await a.unlink()
                    try await waitFor(context) {
                        let sa = await a.state
                        let sb = await b.state
                        return !sa.isPaired && !sa.unlinkPending && !sb.isPaired
                    }
                    await a.stop()
                    await b.stop()
                    continue
                }
                try await waitFor(context) {
                    let sa = await a.state
                    let sb = await b.state
                    return !sa.isPaired && sa.pairingRole == nil && sa.pairingCode == nil && sa.pairingEmojis.isEmpty
                        && !sb.isPaired && sb.pairingRole == nil && sb.pairingCode == nil && sb.pairingEmojis.isEmpty
                }
                let sa = await a.state
                let sb = await b.state
                for state in [sa, sb] {
                    XCTAssertFalse(state.isPaired, context)
                    XCTAssertNil(state.pairingRole, context)
                    XCTAssertNil(state.pairingCode, context)
                    XCTAssertTrue(state.pairingEmojis.isEmpty, context)
                }
                await a.stop()
                await b.stop()
            }
        }
    }

    private func waitFor(_ context: String = "integration state", _ condition: () async -> Bool) async throws {
        for _ in 0..<1_000 {
            if await condition() { return }
            try await Task.sleep(for: .milliseconds(20))
        }
        XCTFail("Timed out waiting for \(context)")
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
        guard let rawURL = ProcessInfo.processInfo.environment["COUPLE_RELAY_TEST"], let url = URL(string: rawURL)
        else {
            throw XCTSkip("Set COUPLE_RELAY_TEST=ws://… to run relay integration")
        }
        let config = ClientConfiguration(relayURL: url)
        let secretsA = MemorySecretStore()
        let secretsB = MemorySecretStore()
        let storeA = MemoryClientStateStore()
        let storeB = MemoryClientStateStore()
        let a = try Client(
            configuration: config, secrets: secretsA, stateStore: storeA, transport: URLSessionWebSocketTransport())
        let b = try Client(
            configuration: config, secrets: secretsB, stateStore: storeB, transport: URLSessionWebSocketTransport())
        await a.start()
        await b.start()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.serverOnline && sb.serverOnline
        }
        try await a.createPairing()
        try await waitFor { await a.state.pairingCode != nil }
        let creatorState = await a.state
        let code = try XCTUnwrap(creatorState.pairingCode)
        try await b.joinPairing(code: code)
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return !sa.pairingEmojis.isEmpty && !sb.pairingEmojis.isEmpty
        }
        try await a.confirmPairing()
        try await b.confirmPairing()
        try await waitFor {
            let sa = await a.state
            let sb = await b.state
            return sa.isPaired && sb.isPaired
        }
        return RealPair(
            configuration: config, a: a, b: b, secretsA: secretsA, secretsB: secretsB,
            storeA: storeA, storeB: storeB)
    }
}
