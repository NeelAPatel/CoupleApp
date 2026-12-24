using LittleHearts.Core;
using Xunit;

public class NotificationDecisionTests
{
    [Fact]
    public void DefaultsAndPrivacyAreApplied()
    {
        Assert.Equal(new NotificationContent("Alex", "Hello", "🐱"), NotificationDecision.Decide(new(), false, false, "Alex", "Hello", "🐱"));
        Assert.Equal(new NotificationContent("Your partner", "wants to say something!", null), NotificationDecision.Decide(new(HideMessage: true, HidePartnerName: true), false, false, "Alex", "Hello", "🐱"));
    }

    [Fact]
    public void NoEmojiUsesEmptyAvatarUnlessPartnerNameIsHidden()
    {
        Assert.Equal("", NotificationDecision.Decide(new(), false, false, "Alex", "Hello", null)!.Avatar);
        Assert.Equal("", NotificationDecision.Decide(new(), false, false, "Alex", "Hello", "", true)!.Avatar);
        Assert.Null(NotificationDecision.Decide(new(HidePartnerName: true), false, false, "Alex", "Hello", "")!.Avatar);
    }

    [Fact]
    public void SuppressionAndTestBehavior()
    {
        Assert.Null(NotificationDecision.Decide(new(Notifications: false), false, false, "A", "B", null, true));
        Assert.Null(NotificationDecision.Decide(new(), true, false, "A", "B", null));
        Assert.Null(NotificationDecision.Decide(new(), false, true, "A", "B", null));
        Assert.NotNull(NotificationDecision.Decide(new(), true, true, "A", "B", null, true));
    }
}
