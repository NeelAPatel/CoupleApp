import Foundation
import XCTest

@testable import LittleHeartsCore

final class InstallGuardTests: XCTestCase {
    func testInstallLocation() {
        let home = URL(fileURLWithPath: "/Users/example")
        XCTAssertTrue(
            InstallGuard.installed(bundle: URL(fileURLWithPath: "/Applications/Little Hearts.app"), home: home))
        XCTAssertTrue(InstallGuard.installed(bundle: home.appendingPathComponent("Applications/Test.app"), home: home))
        XCTAssertFalse(InstallGuard.installed(bundle: home.appendingPathComponent("Downloads/Test.app"), home: home))
    }
    func testDowngrade() {
        XCTAssertTrue(InstallGuard.isDowngrade(current: "1.0.3", marker: "1.0.4"))
        XCTAssertFalse(InstallGuard.isDowngrade(current: "1.0.4", marker: "bad"))
        XCTAssertFalse(InstallGuard.isDowngrade(current: "1.1.0", marker: "1.0.4"))
    }
    func testLoginDecision() {
        XCTAssertTrue(InstallGuard.shouldRegister(choice: true, versionChanged: true, missing: true, installed: true))
        XCTAssertFalse(InstallGuard.shouldRegister(choice: false, versionChanged: true, missing: true, installed: true))
        XCTAssertFalse(InstallGuard.shouldRegister(choice: true, versionChanged: true, missing: false, installed: true))
    }
}
