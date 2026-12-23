import Foundation

public protocol RelayTransport: Sendable {
    func connect(to url: URL) async throws
    func send(_ text: String) async throws
    func receive() async throws -> String
    func close(code: Int) async
}

public enum RelayTransportError: Swift.Error, Equatable, Sendable {
    case notConnected
    case nonTextFrame
    case replaced
}

public actor URLSessionWebSocketTransport: RelayTransport {
    private let session: URLSession
    private var task: URLSessionWebSocketTask?

    public init(configuration: URLSessionConfiguration = .default) {
        session = URLSession(configuration: configuration)
    }

    public func connect(to url: URL) async throws {
        task?.cancel(with: .goingAway, reason: nil)
        let socket = session.webSocketTask(with: url)
        task = socket
        socket.resume()
    }

    public func send(_ text: String) async throws {
        guard let task else { throw RelayTransportError.notConnected }
        try await task.send(.string(text))
    }

    public func receive() async throws -> String {
        guard let task else { throw RelayTransportError.notConnected }
        do {
            switch try await task.receive() {
            case .string(let text): return text
            case .data: throw RelayTransportError.nonTextFrame
            @unknown default: throw RelayTransportError.nonTextFrame
            }
        } catch {
            if task.closeCode.rawValue == 4000 { throw RelayTransportError.replaced }
            throw error
        }
    }

    public func close(code: Int) async {
        guard let task else { return }
        let closeCode = URLSessionWebSocketTask.CloseCode(rawValue: Int(code)) ?? .normalClosure
        task.cancel(with: closeCode, reason: nil)
        self.task = nil
    }
}
