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
}
