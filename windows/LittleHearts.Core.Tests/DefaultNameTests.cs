using LittleHearts.Core;
using Xunit;

public class DefaultNameTests
{
    [Fact]
    public void UsesWorktreeOrFirstNameAndEnforcesLimits()
    {
        Assert.Equal("Win@feature", DefaultName.ForWindows(" (worktree: feature)", "Alex Smith", "asmit"));
        Assert.Equal("Alex", DefaultName.ForWindows(" (dev)", "  Alex  Smith ", "asmit"));
        Assert.Equal("asmit", DefaultName.ForWindows("", "  ", "asmit"));
        Assert.Equal("Windows", DefaultName.ForWindows("", "", "\u0001  "));
        var name = DefaultName.ForWindows("", string.Concat(Enumerable.Repeat("🇺🇸", 30)), "");
        Assert.Equal(24, new System.Globalization.StringInfo(name).LengthInTextElements);
        Assert.Equal(name, Crypto.NormalizeName(name));
        Assert.Equal("Windows", DefaultName.ForWindows("", "a" + new string('\u0301', 200), ""));
    }
}
