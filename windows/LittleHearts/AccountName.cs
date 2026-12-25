using System.Runtime.InteropServices;
using System.Text;

namespace LittleHearts;

/// <summary>The signed-in account's full name, or "" if Windows has none.</summary>
internal static class AccountName
{
    public static string FullName()
    {
        // Local and Microsoft accounts: the "Full Name" of the user account.
        if (NetUserGetInfo(null, Environment.UserName, 10, out var buffer) == 0)
        {
            try
            {
                var name = Marshal.PtrToStructure<UserInfo10>(buffer).FullName;
                if (!string.IsNullOrWhiteSpace(name))
                    return name;
            }
            finally { _ = NetApiBufferFree(buffer); }
        }
        // Work and school accounts.
        var display = new StringBuilder(256);
        var size = (uint)display.Capacity;
        return GetUserNameEx(3 /* NameDisplay */, display, ref size) ? display.ToString() : "";
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct UserInfo10
    {
        public string Name;
        public string Comment;
        public string UserComment;
        public string FullName;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetUserGetInfo(string? server, string user, int level, out IntPtr buffer);

    [DllImport("netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);

    [DllImport("secur32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool GetUserNameEx(int format, StringBuilder name, ref uint size);
}
