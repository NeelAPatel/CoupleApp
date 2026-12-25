using LittleHearts.Core;
using System.Security.Cryptography;
namespace LittleHearts;

public static class DpapiStorage
{
    public static AtomicFileStorage Create(string path) => new AtomicFileStorage(path, b => ProtectedData.Protect(b, null, DataProtectionScope.CurrentUser), b => ProtectedData.Unprotect(b, null, DataProtectionScope.CurrentUser));
}
