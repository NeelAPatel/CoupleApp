// swift-tools-version: 5.9
import PackageDescription
let package = Package(
    name: "LittleHearts",
    platforms: [.macOS("26.0")],
    products: [
        .library(name: "LittleHeartsCore", targets: ["LittleHeartsCore"]),
        .executable(name: "LittleHearts", targets: ["LittleHearts"])
    ],
    targets: [
        .target(name: "LittleHeartsCore", path: "Sources/CoupleCore"),
        .executableTarget(name: "LittleHearts", dependencies: ["LittleHeartsCore"], path: "Sources/CoupleApp"),
        .testTarget(name: "LittleHeartsCoreTests", dependencies: ["LittleHeartsCore"], path: "Tests/CoupleCoreTests")
    ]
)
