using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using LittleHearts.Core;
using Xunit;

public class SignedUpdateTests
{
    private sealed class Handler : HttpMessageHandler
    {
        public byte[] Manifest = [];
        public byte[] Signature = [];
        public byte[] Installer = [1, 2, 3];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var data = request.RequestUri!.AbsolutePath.EndsWith(".sig") ? Signature : request.RequestUri.AbsolutePath.EndsWith("update.json") ? Manifest : Installer;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(data) });
        }
        public void Sign(ECDsa key, string version = "1.1.1", string file = "Setup.exe")
        {
            Manifest = JsonSerializer.SerializeToUtf8Bytes(new
            {
                version,
                file,
                size = Installer.Length,
                sha256 = Convert.ToHexString(SHA256.HashData(Installer))
            });
            Signature = System.Text.Encoding.ASCII.GetBytes(Convert.ToBase64String(key.SignData(Manifest, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        }
    }

    [Fact]
    public async Task SignedUpdateValidAndTamperedInstaller()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var handler = new Handler();
        handler.Sign(key);
        using var http = new HttpClient(handler);
        var client = new SignedUpdateClient(new Uri("https://example.com/update.json"), Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), http);
        var update = await client.CheckAsync(new Version(1, 1, 0));
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            using (var file = await client.DownloadAsync(update!, root))
                Assert.Equal(3, file.Length);
            handler.Installer[0] = 9;
            await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadAsync(update!, root));
            Assert.Empty(Directory.GetFiles(Path.Combine(root, "update")));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task SignedUpdateRejectsTamperingAndWrongKey()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var handler = new Handler();
        handler.Sign(key);
        using var http = new HttpClient(handler);
        var client = new SignedUpdateClient(new Uri("https://example.com/update.json"), Convert.ToBase64String(other.ExportSubjectPublicKeyInfo()), http);
        await Assert.ThrowsAsync<InvalidDataException>(() => client.CheckAsync(new Version(1, 1, 0)));
        client = new SignedUpdateClient(new Uri("https://example.com/update.json"), Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), http);
        handler.Manifest[0] ^= 1;
        await Assert.ThrowsAsync<InvalidDataException>(() => client.CheckAsync(new Version(1, 1, 0)));
    }

    [Theory]
    [InlineData("1.1.0")]
    [InlineData("1.0.9")]
    public async Task SignedUpdateIgnoresNonNewer(string version)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var handler = new Handler();
        handler.Sign(key, version);
        using var http = new HttpClient(handler);
        var client = new SignedUpdateClient(new Uri("https://example.com/update.json"), Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), http);
        Assert.Null(await client.CheckAsync(new Version(1, 1, 0)));
    }

    [Theory]
    [InlineData("../Setup.exe")]
    [InlineData("dir\\Setup.exe")]
    public async Task SignedUpdateRejectsPaths(string file)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var handler = new Handler();
        handler.Sign(key, file: file);
        using var http = new HttpClient(handler);
        var client = new SignedUpdateClient(new Uri("https://example.com/update.json"), Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), http);
        await Assert.ThrowsAsync<InvalidDataException>(() => client.CheckAsync(new Version(1, 1, 0)));
    }
}
