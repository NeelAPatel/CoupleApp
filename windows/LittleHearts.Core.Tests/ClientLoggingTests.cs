using LittleHearts.Core;
using Xunit;

public sealed class ClientLoggingTests
{
    [Fact]
    public void PairTimingLogsUseAllowListedFields()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "app.log");
            var logger = new RotatingFileClientLogger(path);
            var now = DateTimeOffset.UnixEpoch;
            logger.Write(new(now, ClientLogEvent.PairCreateSent, "user"));
            logger.Write(new(now, ClientLogEvent.PairCreateSent, "timer"));
            logger.Write(new(now, ClientLogEvent.PairCreateSent, "secret"));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived, "secret", ExpiresAt: 1234, LocalTime: 1000, Wait: 234));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived, ExpiresAt: null, LocalTime: 1000, Wait: 0));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived));
            logger.Write(new(now, ClientLogEvent.PairExpiryFired, "secret"));
            logger.Write(new(now, ClientLogEvent.PairExpiryCancelled, "secret"));

            var lines = File.ReadAllLines(path);
            Assert.Equal(6, lines.Length);
            Assert.EndsWith("pair.create sent by=user", lines[0]);
            Assert.EndsWith("pair.create sent by=timer", lines[1]);
            Assert.EndsWith("pair.code received expires_at=1234 local_time=1000 wait_ms=234", lines[2]);
            Assert.EndsWith("pair.code received expires_at=none local_time=1000 wait_ms=0", lines[3]);
            Assert.EndsWith("pair.expiry fired", lines[4]);
            Assert.EndsWith("pair.expiry cancelled", lines[5]);
            Assert.DoesNotContain("secret", File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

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
