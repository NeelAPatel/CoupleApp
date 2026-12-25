using System.Security.Cryptography;
using System.Text;
using LittleHearts;
using LittleHearts.Core;
using Xunit;

// Pins how the app protects its saved pairing: DPAPI, current user, no extra entropy.
// A DPAPI blob only opens for the user who made it, so it is made here, not committed.
public class DpapiStorageTests
{
    [Fact]
    public async Task ReadsAndWritesTheSameFormatAsThisVersion()
    {
        var path = Path.Combine(Path.GetTempPath(), "littlehearts-" + Guid.NewGuid());
        try
        {
            await File.WriteAllBytesAsync(path, ProtectedData.Protect(Encoding.UTF8.GetBytes("{\"PrivateKey\":null,\"PublicKey\":null,\"PartnerKey\":null,\"Token\":\"token\",\"Confirmed\":false}"), null, DataProtectionScope.CurrentUser));
            var storage = DpapiStorage.Create(path);
            Assert.Equal("token", (await storage.LoadAsync())?.Token);
            await storage.SaveAsync(new ClientData { Token = "next" });
            var plain = ProtectedData.Unprotect(await File.ReadAllBytesAsync(path), null, DataProtectionScope.CurrentUser);
            Assert.Contains("\"Token\":\"next\"", Encoding.UTF8.GetString(plain));
        }
        finally { File.Delete(path); }
    }
}
