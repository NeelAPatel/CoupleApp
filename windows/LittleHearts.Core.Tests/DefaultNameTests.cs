using LittleHearts.Core;
using Xunit;

public class DefaultNameTests
{
    [Fact]
    public void UsesWorktreeOrHostnameAndEnforcesLimits()
    {
        Assert.Equal("Win@feature", DefaultName.ForWindows(" (worktree: feature)", "host.example"));
        Assert.Equal("host", DefaultName.ForWindows(" (dev)", "host.example"));
        Assert.Equal("Windows", DefaultName.ForWindows("", "\u0001  .example"));
        var name = DefaultName.ForWindows("", string.Concat(Enumerable.Repeat("🇺🇸", 30)));
        Assert.Equal(24, new System.Globalization.StringInfo(name).LengthInTextElements);
        Assert.Equal(name, Crypto.NormalizeName(name));
        Assert.Equal("Windows", DefaultName.ForWindows("", "a" + new string('\u0301', 200)));
    }
}
