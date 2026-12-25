import Foundation

public struct ReleaseVersion: Comparable, Equatable, Sendable {
    public let major: Int
    public let minor: Int
    public let patch: Int

    public init?(_ value: String) {
        let components = value.split(separator: ".", omittingEmptySubsequences: false)
        guard components.count == 3,
            components.allSatisfy({ !$0.isEmpty && $0.allSatisfy(\.isNumber) }),
            let major = Int(components[0]), let minor = Int(components[1]), let patch = Int(components[2])
        else { return nil }
        self.major = major
        self.minor = minor
        self.patch = patch
    }

    public static func < (lhs: ReleaseVersion, rhs: ReleaseVersion) -> Bool {
        if lhs.major != rhs.major { return lhs.major < rhs.major }
        if lhs.minor != rhs.minor { return lhs.minor < rhs.minor }
        return lhs.patch < rhs.patch
    }
}

public enum ReleaseVersionComparison {
    /// Returns nil when either version is malformed.
    public static func isNewerRelease(tagName: String, than appVersion: String) -> Bool? {
        guard tagName.first == "v",
            let latest = ReleaseVersion(String(tagName.dropFirst())),
            let current = ReleaseVersion(appVersion)
        else { return nil }
        return latest > current
    }
}
