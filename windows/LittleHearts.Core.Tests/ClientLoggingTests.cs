using LittleHearts.Core;
using Xunit;

public sealed class ClientLoggingTests
{
    [Fact]
    public void LogRotatesAtSizeLimitAndKeepsOnlyOneOldFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "app.log");
            var logger = new RotatingFileClientLogger(path);
            var id = Guid.NewGuid().ToString("D");
            for (var index = 0; index < 7000; index++)
            {
                logger.Write(new(DateTimeOffset.UtcNow, ClientLogEvent.MessageSent, id));
            }

            Assert.True(File.Exists(path + ".1"));
            Assert.InRange(new FileInfo(path).Length, 1, RotatingFileClientLogger.MaxBytes);
            Assert.InRange(new FileInfo(path + ".1").Length, 1, RotatingFileClientLogger.MaxBytes);
            Assert.False(File.Exists(path + ".2"));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
