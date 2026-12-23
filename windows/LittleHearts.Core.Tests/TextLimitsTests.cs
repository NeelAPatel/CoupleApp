using System.Text.Json;
using LittleHearts.Core;
using Xunit;

public class TextLimitsTests
{
    [Fact]
    public void SharedTextVectorsMatch()
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../shared/testvectors.json"));
        using var vectors = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var item in vectors.RootElement.GetProperty("textLimits").EnumerateArray())
            Assert.Equal(item.GetProperty("valid").GetBoolean(), TextLimits.IsValid(item.GetProperty("text").GetString()!));
    }

    [Fact]
    public void NameLimitsUseTrimmedGraphemeClusters()
    {
        var twentyFourFlags = string.Concat(Enumerable.Repeat("🇺🇸", 24));
        var twentyFiveFlags = string.Concat(Enumerable.Repeat("🇺🇸", 25));
        Assert.Equal(twentyFourFlags, Crypto.NormalizeName($"  {twentyFourFlags}  "));
        Assert.Null(Crypto.NormalizeName(twentyFiveFlags));
        Assert.True(Crypto.NameWithinLimits(twentyFourFlags));
        Assert.False(Crypto.NameWithinLimits(twentyFiveFlags));
        Assert.False(Crypto.NameWithinLimits("Alex\n"));
    }
}
