using LittleHearts.Core;
using Xunit;

public class ReleaseVersionTests
{
    [Theory]
    [InlineData("v1.0.1", true)]
    [InlineData("v1.1.0", true)]
    [InlineData("v2.0.0", true)]
    [InlineData("v1.0.0", false)]
    [InlineData("v0.9.9", false)]
    public void ComparesVersions(string tag, bool expected) => Assert.Equal(expected, ReleaseVersion.IsNewer(tag, new Version(1, 0, 0)));

    [Theory]
    [InlineData("1.0.1")]
    [InlineData("v1.0.1-beta")]
    [InlineData("v01.0.0")]
    public void RejectsInvalidTags(string tag) => Assert.Throws<FormatException>(() => ReleaseVersion.IsNewer(tag, new Version(1, 0, 0)));
}
