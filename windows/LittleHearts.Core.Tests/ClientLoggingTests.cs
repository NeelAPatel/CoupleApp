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
            logger.Write(new(now, ClientLogEvent.PairCreateRequested, "user"));
            logger.Write(new(now, ClientLogEvent.PairCreateRequested, "secret"));
            logger.Write(new(now, ClientLogEvent.PairCreateClick, "OnNewCodeClick Pointer pointer"));
            logger.Write(new(now, ClientLogEvent.PairCreateClick, "OnCreateCodeClick Keyboard Enter"));
            logger.Write(new(now, ClientLogEvent.PairCreateClick, "OnNewCodeClick Keyboard Space"));
            logger.Write(new(now, ClientLogEvent.PairCreateClick, "OnNewCodeClick Unfocused none"));
            logger.Write(new(now, ClientLogEvent.PairCreateClick, "OnNewCodeClick Keyboard secret"));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived, "secret", ExpiresAt: 1234, LocalTime: 1000, Wait: 234));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived, ExpiresAt: null, LocalTime: 1000, Wait: 0));
            logger.Write(new(now, ClientLogEvent.PairCodeReceived));
            logger.Write(new(now, ClientLogEvent.PairExpiryFired, "secret"));
            logger.Write(new(now, ClientLogEvent.PairExpiryCancelled, "secret"));

            var lines = File.ReadAllLines(path);
            Assert.Equal(11, lines.Length);
            Assert.EndsWith("pair.create sent by=user", lines[0]);
            Assert.EndsWith("pair.create sent by=timer", lines[1]);
            Assert.EndsWith("pair.create requested by=user", lines[2]);
            Assert.EndsWith("pair.create click OnNewCodeClick Pointer pointer", lines[3]);
            Assert.EndsWith("pair.create click OnCreateCodeClick Keyboard Enter", lines[4]);
            Assert.EndsWith("pair.create click OnNewCodeClick Keyboard Space", lines[5]);
            Assert.EndsWith("pair.create click OnNewCodeClick Unfocused none", lines[6]);
            Assert.EndsWith("pair.code received expires_at=1234 local_time=1000 wait_ms=234", lines[7]);
            Assert.EndsWith("pair.code received expires_at=none local_time=1000 wait_ms=0", lines[8]);
            Assert.EndsWith("pair.expiry fired", lines[9]);
            Assert.EndsWith("pair.expiry cancelled", lines[10]);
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
