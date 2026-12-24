using LittleHearts;
using Xunit;

public class AvatarEmojiTests
{
    [Theory]
    [InlineData("🐱")]
    [InlineData("👍🏽")]
    [InlineData("👨‍👩‍👧‍👦")]
    [InlineData("👩🏽‍⚕️")]
    [InlineData("🏳️‍🌈")]
    [InlineData("1️⃣")]
    [InlineData("❤️")]
    [InlineData("👩🏽‍❤️‍💋‍👨🏻")]
    [InlineData("🫱🏽‍🫲🏻")]
    public void SupportedEmojiAreDisplayed(string value) => Assert.True(AvatarEmoji.CanDisplay(value));

    [Fact]
    public void MissingGlyphUsesDefault() => Assert.False(AvatarEmoji.CanDisplay("\U0010FFFF"));

    [Theory]
    [InlineData("🐱‍🚀‍🍕")]
    [InlineData("🐱🏽")]
    [InlineData("\U0001F1FA\U0001F1F8")]
    public void SplitEmojiUsesDefault(string value) => Assert.False(AvatarEmoji.CanDisplay(value));

    [Fact]
    public void EmptyUsesDefault() => Assert.False(AvatarEmoji.CanDisplay(""));
}

