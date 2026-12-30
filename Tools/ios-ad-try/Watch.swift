import XCTest
// 시험 광고를 끝까지 보고 닫아서 보상 신호가 오는지 본다
final class Watch: XCTestCase {
    func shot(_ n: String) {
        let i = XCUIScreen.main.screenshot().image, s = CGSize(width: 200, height: 200 * i.size.height / i.size.width), f = UIGraphicsImageRendererFormat(); f.scale = 1
        let d = UIGraphicsImageRenderer(size: s, format: f).image { _ in i.draw(in: CGRect(origin: .zero, size: s)) }.jpegData(compressionQuality: 0.5)!; print("SHOT \(n) \(d.base64EncodedString())")
    }
    func testReward() {
        let a = XCUIApplication(); a.launch(); let say = a.staticTexts["say"]
        XCTAssertTrue(say.wait(for: \.exists, toEqual: true, timeout: 20)); sleep(35); shot("1"); sleep(30); shot("2")
        for t in 0..<8 {
            if say.exists && say.isHittable { break }
            print("HAEDAM buttons", a.buttons.allElementsBoundByIndex.prefix(8).map { "\($0.label) \($0.frame)" })
            let b = a.buttons.matching(NSPredicate(format: "label CONTAINS[c] 'close' OR label CONTAINS '닫기'")).firstMatch
            if b.exists && b.isHittable { b.tap() } else { a.coordinate(withNormalizedOffset: CGVector(dx: t % 2 == 0 ? 0.93 : 0.07, dy: 0.09)).tap() }
            sleep(4)
        }
        shot("3"); print("HAEDAM label", say.label.replacingOccurrences(of: "\n", with: " ")); XCTAssertTrue(say.label.contains("done"))
    }
}
