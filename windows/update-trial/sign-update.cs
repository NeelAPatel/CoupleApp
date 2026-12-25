#:property PublishAot=false
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length == 2 && args[0] == "keygen")
{
    using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    using var file = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None);
    using var writer = new StreamWriter(file, new UTF8Encoding(false));
    writer.Write(Convert.ToBase64String(key.ExportPkcs8PrivateKey()));
    Console.WriteLine(Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
    return;
}
if (args.Length == 5 && args[0] == "sign")
{
    if (!System.Text.RegularExpressions.Regex.IsMatch(args[3], @"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$") || !Version.TryParse(args[3], out _))
        throw new ArgumentException("Invalid version.");
    using var key = ECDsa.Create();
    var privateBytes = Convert.FromBase64String(File.ReadAllText(args[1]));
    key.ImportPkcs8PrivateKey(privateBytes, out var consumed);
    if (consumed != privateBytes.Length || key.ExportParameters(false).Curve.Oid.Value != "1.2.840.10045.3.1.7")
        throw new ArgumentException("Invalid key.");
    var info = new FileInfo(args[2]);
    if (info.Length <= 0 || info.Length > 300L * 1024 * 1024)
        throw new ArgumentException("Invalid installer size.");
    Directory.CreateDirectory(args[4]);
    var target = Path.Combine(args[4], info.Name);
    File.Copy(info.FullName, target);
    using var installer = File.OpenRead(target);
    var bytes = JsonSerializer.SerializeToUtf8Bytes(new
    {
        version = args[3],
        file = info.Name,
        size = info.Length,
        sha256 = Convert.ToHexString(SHA256.HashData(installer)).ToLowerInvariant()
    });
    File.WriteAllBytes(Path.Combine(args[4], "update.json"), bytes);
    File.WriteAllText(Path.Combine(args[4], "update.json.sig"), Convert.ToBase64String(key.SignData(bytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)), new UTF8Encoding(false));
    return;
}
throw new ArgumentException("Use keygen <privateKeyPath> or sign <privateKeyPath> <installerPath> <version> <outDir>.");
