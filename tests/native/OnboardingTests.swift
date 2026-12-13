import XCTest
import Vision

final class OnboardingTests: XCTestCase {
    let game = XCUIApplication(bundleIdentifier: "com.complexsource.echoheist")

    func waitForScreen(_ label: String, _ terms: [String]) throws {
        let deadline = Date().addingTimeInterval(70)
        var seen = ""
        repeat {
            let screenshot = game.screenshot()
            let request = VNRecognizeTextRequest()
            request.recognitionLevel = .accurate
            try VNImageRequestHandler(cgImage: XCTUnwrap(screenshot.image.cgImage)).perform([request])
            seen = (request.results ?? []).compactMap { $0.topCandidates(1).first?.string }.joined(separator: " ").lowercased()
            if terms.contains(where: { seen.contains($0) }) {
                let artifact = XCTAttachment(screenshot: screenshot)
                artifact.name = label
                artifact.lifetime = .keepAlways
                add(artifact)
                return
            }
            Thread.sleep(forTimeInterval: 1)
        } while Date() < deadline
        let failure = XCTAttachment(screenshot: game.screenshot())
        failure.name = label
        failure.lifetime = .keepAlways
        add(failure)
        XCTFail("Missing \(label). Final text: \(seen)")
    }

    func tap(_ x: CGFloat, _ y: CGFloat) {
        let frame = game.frame
        let scale = min(frame.width / 1672, frame.height / 941)
        let point = CGVector(dx: frame.width / 2 + (x - 836) * scale,
                             dy: frame.height / 2 + (y - 470.5) * scale)
        game.coordinate(withNormalizedOffset: .zero).withOffset(point).tap()
        Thread.sleep(forTimeInterval: 0.5)
    }

    func testFirstLaunchAndGuestResume() throws {
        continueAfterFailure = false
        XCUIDevice.shared.orientation = .landscapeLeft
        game.launch()
        try waitForScreen("Age", ["how old", "age in years"])
        tap(800, 490)
        let prompt = game.alerts.firstMatch
        let field = prompt.textFields["echo.profile.entry"]
        XCTAssertTrue(field.waitForExistence(timeout: 15))
        field.tap()
        field.typeText("26")
        XCTAssertEqual(field.value as? String, "26")
        prompt.buttons["Done"].tap()
        tap(836, 685)
        try waitForScreen("Choice", ["choose how", "as a guest"])
        tap(545, 650)
        try waitForScreen("Guest", ["guest profile", "continue solo", "recheck connection", "profiles are paused"])
        tap(1110, 638)
        try waitForScreen("Home", ["daily heist", "guest progress stays", "locker"])
        game.terminate()
        game.launch()
        try waitForScreen("Remembered", ["daily heist", "guest progress stays", "locker"])
        tap(360, 625)
        try waitForScreen("Campaign", ["lives", "training", "move", "jump", "crystal", "skip"])
    }
}
