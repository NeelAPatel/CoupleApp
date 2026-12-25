using System.Security.Cryptography;
using System.Text.Json;

namespace LittleHearts.Core;

public sealed record UpdateManifest(string Version, string File, long Size, string Sha256);

public sealed class SignedUpdateClient
{
    public const long MaxSize = 300L * 1024 * 1024;
    private readonly Uri feed;
    private readonly byte[] publicKey;
    private readonly HttpClient http;
    private readonly bool allowLoopback;

    public SignedUpdateClient(Uri feed, string publicKey, HttpClient http, bool allowLoopback = false)
    {
        this.feed = feed;
        this.publicKey = Convert.FromBase64String(publicKey);
        this.http = http;
#if LITTLEHEARTS_UPDATE_TRIAL
        this.allowLoopback = allowLoopback;
#else
        this.allowLoopback = false;
#endif
        ValidateUri(feed);
        if (feed.Query.Length != 0 || feed.Fragment.Length != 0 || !feed.AbsolutePath.EndsWith("/update.json", StringComparison.Ordinal))
            throw new ArgumentException("Invalid feed URL.");
    }

    private void ValidateUri(Uri uri)
    {
        if (!uri.IsAbsoluteUri || !string.IsNullOrEmpty(uri.UserInfo) ||
            (uri.Scheme != Uri.UriSchemeHttps && !(allowLoopback && uri.Scheme == Uri.UriSchemeHttp && uri.Host == "127.0.0.1")))
            throw new InvalidOperationException("Invalid update URL.");
    }

    private async Task<HttpResponseMessage> GetAsync(Uri uri)
    {
        for (var redirects = 0; redirects <= 5; redirects++)
        {
            ValidateUri(uri);
            var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                var location = response.Headers.Location;
                response.Dispose();
                if (location is null || redirects == 5)
                    throw new InvalidOperationException("Invalid redirect.");
                var previous = uri;
                uri = new Uri(uri, location);
                if (previous.Scheme == Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidOperationException("Invalid redirect.");
                ValidateUri(uri);
                continue;
            }
            response.EnsureSuccessStatusCode();
            return response;
        }
        throw new InvalidOperationException("Too many redirects.");
    }

    private async Task<byte[]> ReadSmallAsync(Uri uri, int limit)
    {
        using var response = await GetAsync(uri);
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var output = new MemoryStream();
        var buffer = new byte[4096];
        int count;
        while ((count = await stream.ReadAsync(buffer)) > 0)
        {
            if (output.Length + count > limit)
                throw new InvalidDataException("Update metadata too large.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }

    public async Task<UpdateManifest?> CheckAsync(Version current)
    {
        var bytes = await ReadSmallAsync(feed, 65536);
        var signature = Convert.FromBase64String(System.Text.Encoding.ASCII.GetString(await ReadSmallAsync(new Uri(feed.AbsoluteUri + ".sig"), 4096)));
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(publicKey, out var consumed);
        if (consumed != publicKey.Length || key.ExportParameters(false).Curve.Oid.Value != "1.2.840.10045.3.1.7" || !key.VerifyData(bytes, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            throw new InvalidDataException("Invalid update signature.");
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(bytes, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Invalid update.");
        var newer = ReleaseVersion.IsNewer("v" + manifest.Version, current);
        if (string.IsNullOrEmpty(manifest.File) || manifest.File is "." or ".." || manifest.File.IndexOfAny(['/', (char)92, ':', '?', '#', '%', '*', (char)34, '<', '>', '|']) >= 0 ||
            manifest.File.Any(char.IsControl) || manifest.File.EndsWith(' ') || manifest.File.EndsWith('.') ||
            manifest.Size <= 0 || manifest.Size > MaxSize || manifest.Sha256 is null || manifest.Sha256.Length != 64 || !manifest.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Invalid update fields.");
        return newer ? manifest : null;
    }

    public async Task<FileStream> DownloadAsync(UpdateManifest manifest, string dataRoot)
    {
        var directory = Path.Combine(dataRoot, "update");
        if (Directory.Exists(directory))
            Directory.Delete(directory, true);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, manifest.File);
        try
        {
            using var response = await GetAsync(new Uri(feed, Uri.EscapeDataString(manifest.File)));
            await using (var input = await response.Content.ReadAsStreamAsync())
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                long size = 0;
                int count;
                while ((count = await input.ReadAsync(buffer)) > 0)
                {
                    size += count;
                    if (size > manifest.Size || size > MaxSize)
                        throw new InvalidDataException("Invalid update size.");
                    await output.WriteAsync(buffer.AsMemory(0, count));
                }
            }
            // Verify through a read-only handle: Windows will not start a file that is still open for writing.
            var verified = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                if (verified.Length != manifest.Size || !CryptographicOperations.FixedTimeEquals(await SHA256.HashDataAsync(verified), Convert.FromHexString(manifest.Sha256)))
                    throw new InvalidDataException("Invalid update download.");
                return verified;
            }
            catch
            {
                verified.Dispose();
                throw;
            }
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }
}
