using System;
using System.Linq;
using System.Runtime.InteropServices;

public static class CredEnum
{
    private const uint CRED_ENUM_ALL_CREDENTIALS = 1;
    private const int ERROR_NOT_FOUND = 1168;
    private const int MaxEntries = 100000;

    [StructLayout(LayoutKind.Sequential)]
    private struct CREDENTIAL
    {
        public uint Flags, Type;
        public IntPtr TargetName, Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes, TargetAlias, UserName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredEnumerate(string filter, uint flags, out uint count, out IntPtr creds);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern void CredFree(IntPtr cred);

    public static void Run()
    {
        Console.WriteLine("====== CredEnum ======\n");

        IntPtr credPtr = IntPtr.Zero;
        uint count = 0;

        try
        {
            if (!CredEnumerate(null, CRED_ENUM_ALL_CREDENTIALS, out count, out credPtr))
            {
                int errorCode = Marshal.GetLastWin32Error();
                if (errorCode == ERROR_NOT_FOUND)
                {
                    Console.WriteLine("  No stored credentials found.\n");
                    return;
                }

                Console.Error.WriteLine(string.Format("Credential inventory failed: Win32Error_{0}", errorCode));
                return;
            }

            if (count == 0 || credPtr == IntPtr.Zero)
                return;

            if (count > MaxEntries)
            {
                Console.Error.WriteLine("Credential inventory failed: EntryLimitExceeded");
                return;
            }

            string[] types = { "", "Generic", "DomainPassword", "DomainCertificate", "DomainVisiblePassword", "GenericCertificate", "DomainExtended" };
            string[] persists = { "", "Session", "LocalMachine", "Enterprise" };

            var creds = Enumerable.Range(0, (int)count)
                .Select(i => Marshal.ReadIntPtr(credPtr, i * IntPtr.Size))
                .Where(ptr => ptr != IntPtr.Zero)
                .Select(ptr => (CREDENTIAL)Marshal.PtrToStructure(ptr, typeof(CREDENTIAL)))
                .ToList();

            foreach (var c in creds)
            {
                long ft = (((long)c.LastWritten.dwHighDateTime) << 32) | (uint)c.LastWritten.dwLowDateTime;
                string type = c.Type < types.Length ? types[c.Type] : c.Type.ToString();
                string written = ft > 0 ? DateTime.FromFileTimeUtc(ft).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "N/A";
                string persist = c.Persist < persists.Length ? persists[c.Persist] : c.Persist.ToString();
                string target = c.TargetName != IntPtr.Zero ? Marshal.PtrToStringUni(c.TargetName) : "";
                string user = c.UserName != IntPtr.Zero ? Marshal.PtrToStringUni(c.UserName) : "";
                string comment = c.Comment != IntPtr.Zero ? Marshal.PtrToStringUni(c.Comment) : "";

                Console.WriteLine(string.Format(
                    "  Target            : {0}\n  Type              : {1}\n  UserName          : {2}\n  LastWritten       : {3}\n  Persistence       : {4}{5}\n",
                    target,
                    type,
                    user,
                    written,
                    persist,
                    string.IsNullOrEmpty(comment) ? "" : "\n  Comment           : " + comment));
            }

            Console.WriteLine(string.Format("  Total Entries     : {0}\n", creds.Count));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(string.Format("Credential inventory failed: {0}", ex.GetType().Name));
        }
        finally
        {
            if (credPtr != IntPtr.Zero)
                CredFree(credPtr);
        }
    }
}