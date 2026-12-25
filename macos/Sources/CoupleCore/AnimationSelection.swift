import Foundation

public enum MessageAnimation: String, CaseIterable, Codable {
    case hearts, letter, spray, confetti, peek, beat, land, ripple, draw
}

/// State is serializable so the caller can persist it after each new message.
public struct AnimationSelection: Codable {
    public var first: MessageAnimation?
    public var randomSet: Set<MessageAnimation>
    public private(set) var lastDate: Date?
    public private(set) var previous: MessageAnimation?

    public init(
        first: MessageAnimation? = .letter,
        randomSet: Set<MessageAnimation> = [.hearts, .draw, .land],
        lastDate: Date? = nil, previous: MessageAnimation? = nil
    ) {
        self.first = first
        self.randomSet = randomSet
        self.lastDate = lastDate
        self.previous = previous
    }

    public mutating func select<R: RandomNumberGenerator>(
        at date: Date = Date(),
        calendar: Calendar = .current, using generator: inout R
    ) -> MessageAnimation? {
        let isFirst = lastDate.map { !calendar.isDate($0, inSameDayAs: date) } ?? true
        lastDate = date
        let selected: MessageAnimation?
        if isFirst {
            selected = first
        } else {
            let candidates = MessageAnimation.allCases.filter {
                randomSet.contains($0) && (randomSet.count == 1 || $0 != previous)
            }
            selected = candidates.randomElement(using: &generator)
        }
        if let selected { previous = selected }
        return selected
    }
}
