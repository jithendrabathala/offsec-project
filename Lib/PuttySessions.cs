using System;
using System.Linq;
using Microsoft.Win32;

public static class PuttySessionsEnum
{
    public static void Run()
    {
        string[] proxies = { "None", "SOCKS 4", "SOCKS 5", "HTTP", "Telnet", "Local" };
        Console.WriteLine("\n====== PuttySessions ======\n");

        using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
        using (var k = root.OpenSubKey(@"Software\SimonTatham\PuTTY\Sessions", false))
        using (var hk = root.OpenSubKey(@"Software\SimonTatham\PuTTY\SshHostKeys", false))
        {
            if (k == null) return;
            foreach (var s in k.GetSubKeyNames().OrderBy(n => n))
                using (var sk = k.OpenSubKey(s, false))
                {
                    if (sk == null) continue;
                    string h = sk.GetValue("HostName") as string ?? "";
                    string p = (sk.GetValue("PortNumber") ?? 22).ToString();
                    int pm = Convert.ToInt32(sk.GetValue("ProxyMethod") ?? 0);
                    string ph = sk.GetValue("ProxyHost") as string ?? "";
                    var pp = sk.GetValue("ProxyPort");
                    string key = hk == null ? null : hk.GetValueNames().FirstOrDefault(v => v.EndsWith("@" + p + ":" + h, StringComparison.OrdinalIgnoreCase));

                    Console.WriteLine("\n  Session: " + Uri.UnescapeDataString(s));
                    Console.WriteLine("    HostName          : " + h);
                    Console.WriteLine("    Port              : " + p);
                    Console.WriteLine("    Protocol          : " + ((sk.GetValue("Protocol") as string ?? "").ToUpperInvariant()));
                    Console.WriteLine("    UserName          : " + (sk.GetValue("UserName") as string ?? ""));
                    Console.WriteLine("    ProxyType         : " + (pm >= 0 && pm < proxies.Length ? proxies[pm] : pm.ToString()));
                    if (pm != 0 && ph.Length > 0) Console.WriteLine("    ProxyHost         : " + ph + (pp != null ? ":" + pp : ""));
                    if (key != null) Console.WriteLine("    HostKey           : " + key.Split('@')[0] + " " + hk.GetValue(key));
                }
        }
    }
}