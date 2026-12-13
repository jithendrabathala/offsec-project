using System;
using System.Linq;
using System.Management;
using Microsoft.Win32;
using Python.Runtime;

public static class OSInfo
{
    public static void Run() {
        using (Py.GIL())
        using (var scope = Py.CreateScope()) {

            scope.Set("hostname", Environment.MachineName.ToPython());
            scope.Set("domain", Environment.UserDomainName.ToPython());
            scope.Set("username", Environment.UserName.ToPython());
            scope.Set("processors", Environment.ProcessorCount.ToPython());

            string[] keys = {
                "ProductName", "EditionID", "DisplayVersion",
                "ReleaseId", "CurrentBuildNumber", "UBR",
                "BuildBranch", "CurrentVersion", "InstallDate",
                "RegisteredOwner", "RegisteredOrganization"
            };

            using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                foreach (var name in keys)
                {
                    scope.Set(name, Convert.ToString(
                        key == null ? "Unknown" :
                        key.GetValue(name, "Unknown")).ToPython());
                }
            }

            scope.Set("bootTime", "Unknown".ToPython());
            scope.Set("uptime", "Unknown".ToPython());

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Caption, LastBootUpTime FROM Win32_OperatingSystem"))
                using (var results = searcher.Get())
                using (var os = results.Cast<ManagementObject>().FirstOrDefault())
                {
                    if (os != null)
                    {
                        var boot = ManagementDateTimeConverter
                            .ToDateTime(os["LastBootUpTime"].ToString());

                        scope.Set("ProductName", os["Caption"].ToString().ToPython());
                        scope.Set("bootTime", boot.ToString("G").ToPython());
                        scope.Set("uptime", (DateTime.Now - boot).ToString(@"d\.hh\:mm\:ss").ToPython());
                    }
                }
            }
            catch {}

            scope.Exec(@"
import platform
import sys
from datetime import datetime

try:
    timestamp = int(InstallDate)
    installed = datetime.fromtimestamp(timestamp).strftime('%m/%d/%Y %I:%M:%S %p') if timestamp > 0 else 'Unknown'
except (ValueError, TypeError, OverflowError, OSError):
    installed = 'Unknown'

fields = {
    'Hostname': hostname,
    'Domain': domain,
    'Username': domain + '\\' + username,
    'ProductName': ProductName,
    'EditionID': EditionID,
    'ReleaseId': DisplayVersion if DisplayVersion != 'Unknown' else ReleaseId,
    'Build': CurrentBuildNumber + '.' + UBR if UBR != 'Unknown' else CurrentBuildNumber,
    'BuildBranch': BuildBranch,
    'CurrentVersion': CurrentVersion,
    'Architecture': platform.machine(),
    'ProcessorCount': processors,
    'IsVirtualMachine': 'Unknown',
    'BootTime (approx)': f'{bootTime} (Total uptime: {uptime})' if bootTime != 'Unknown' else 'Unknown',
    'InstallDate': installed,
    'RegisteredOwner': RegisteredOwner,
    'RegisteredOrganization': RegisteredOrganization
}

print('====== OSInfo ======\n')

for name, value in fields.items():
    print('{:<28}: {}'.format(name, value or 'Unknown'))

");
        }
    }
}