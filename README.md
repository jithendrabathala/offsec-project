# Hybrid C# / Embedded Python Seatbelt Enumeration Tool

A **standalone Windows host enumeration binary** built in **C#** with an **in-process embedded Python 3.13 runtime** via [Python.Runtime.dll](Python.Runtime.dll) (Python.NET). Designed around OPSEC-conscious enumeration, it replicates **5 Seatbelt functionalities** without spawning noisy child processes (`cmd.exe`, `powershell.exe`, `wmic.exe`, `cmdkey.exe`, `reg.exe`, or `python.exe`), shipping a self-contained Python runtime alongside the binary so no host installation is required.

---

## Table of Contents
1. [Overview & Implemented Modules](#1-overview--implemented-modules)
2. [Setup, Building & Running](#2-setup-building--running)
3. [Project Structure & Hybrid Architecture](#3-project-structure--hybrid-architecture)
4. [Step-by-Step Code Walkthrough](#4-step-by-step-code-walkthrough)
5. [OPSEC & Design Notes](#5-opsec--design-notes)
6. [Build & Execution Screenshots](#6-build--execution-screenshots)

---

## 1. Overview & Implemented Modules

| # | Seatbelt Equivalent | CLI Command | Source | Class | Execution Model | Status |
|---|---|---|---|---|---|---|
| 1 | `OSInfo` | `OSInfo` | [Lib/OSInfo.cs](Lib/OSInfo.cs) | `OSInfo` | **Hybrid (C# collection + embedded Python)** | Completed |
| 2 | `CredEnum` | `CredEnum` | [Lib/CredEnum.cs](Lib/CredEnum.cs) | `CredEnum` | **Pure C# (Win32 P/Invoke `advapi32.dll`)** | Completed |
| 3 | `PuttySessions` | `PuttySessionsEnum` | [Lib/PuttySessions.cs](Lib/PuttySessions.cs) | `PuttySessionsEnum` | **Pure C# (`Microsoft.Win32` Registry)** | Completed |
| 4 | `PowershellHistory` | `PowershellHistoryEnum` | [Lib/PowershellHistoryEnum.cs](Lib/PowershellHistoryEnum.cs) | `PowershellHistoryEnum` | **Pure C# (`System.IO` FileStream)** | Completed |
| 5 | `EnvironmentVariables` | `EnvVars` | [Lib/EnvVars.cs](Lib/EnvVars.cs) | `EnvVars` | **Embedded Python (`os.environ`)** | Completed |

---

## 2. Setup, Building & Running

### Prerequisites
- **Operating System**: Windows (targets Windows Registry hives, WMI `Win32_OperatingSystem`, `advapi32.dll`, PSReadLine history, and the bundled Windows CPython 3.13 DLLs).
- **Compiler**: Microsoft .NET Framework Visual C# Compiler (`csc.exe`, e.g., `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` or Developer PowerShell / Command Prompt).
- **Runtime Dependencies** *(already included in this repository)*:
  - [Python.Runtime.dll](Python.Runtime.dll) (Python.NET assembly)
  - `Python\` directory (standalone CPython 3.13 distribution containing `python313.dll`, `python3.dll`, `vcruntime140.dll`, `vcruntime140_1.dll`, `Lib\`, and `DLLs\`)

### Step 1: Clone & Enter the Project Directory
```powershell
git clone <repository-url>
cd offsec-project
```

### Step 2: Build the Binary
Compile [Program.cs](Program.cs) and all module files in [Lib/](Lib) using the built-in .NET Framework `csc.exe` compiler (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`):

**Using full `csc.exe` path (PowerShell — works without modifying `PATH`):**
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /r:Python.Runtime.dll /r:netstandard.dll Program.cs .\Lib\OSInfo.cs .\Lib\CredEnum.cs .\Lib\PuttySessions.cs .\Lib\EnvVars.cs .\Lib\PowershellHistoryEnum.cs
```

**Or if `C:\Windows\Microsoft.NET\Framework64\v4.0.30319` is already in your `PATH` (or from Developer Command Prompt):**
```powershell
csc /r:Python.Runtime.dll /r:netstandard.dll Program.cs .\Lib\OSInfo.cs .\Lib\CredEnum.cs .\Lib\PuttySessions.cs .\Lib\EnvVars.cs .\Lib\PowershellHistoryEnum.cs
```

> **Note:** Depending on your `.NET Framework` / `csc.exe` environment, if the compiler requests `System.Xml.dll` for `netstandard` facade resolution, add `/r:System.Xml.dll` (as shown in the compilation screenshot in Section 6.1).

This produces `Program.exe` in the project root directory.

### Step 3: Standalone Deployment Requirements
Keep the following items together in the **same working directory** when moving or executing the compiled tool on a target/test host:
- `Program.exe`
- `Python.Runtime.dll`
- `Python\` (full bundled CPython 3.13 runtime directory)

Because [Program.cs](Program.cs#L29-L30) configures `Runtime.PythonDLL = @"Python\python313.dll"` and `PythonEngine.PythonHome = @"Python"`, always run `Program.exe` from the directory containing `Python.Runtime.dll` and `Python\`.

### Step 4: Running the Tool
Run `Program.exe` with no arguments to print the supported commands (without initializing Python):

```powershell
.\Program.exe
```

Run any individual enumeration module (command names are **case-insensitive**):

```powershell
# 1. Operating system, build, uptime, and install metadata
.\Program.exe OSInfo

# 2. Windows Credential Manager metadata inventory
.\Program.exe CredEnum

# 3. Saved PuTTY sessions and cached SSH host keys
.\Program.exe PuttySessionsEnum

# 4. Persistent PowerShell PSReadLine command history
.\Program.exe PowershellHistoryEnum

# 5. Process environment variables via embedded Python
.\Program.exe EnvVars
```

---

## 3. Project Structure & Hybrid Architecture

```text
offsec-project/
├── Program.cs                     # Entry point: CLI dispatch, Python.NET init/shutdown
├── Python.Runtime.dll             # Python.NET managed assembly (bridges .NET CLR <-> CPython)
├── README.md                      # Project documentation and walkthrough
├── screenshots/                   # Build and module execution output screenshots
├── Python/                        # Shipped standalone Windows CPython 3.13 runtime
│   ├── python313.dll              # Core CPython 3.13 shared library loaded by Python.Runtime.dll
│   ├── python3.dll                # Stable ABI wrapper DLL
│   ├── vcruntime140.dll           # MSVC runtime dependency (bundled for standalone execution)
│   ├── vcruntime140_1.dll         # MSVC runtime dependency
│   ├── python.exe / pythonw.exe   # Python executables
│   ├── DLLs/                      # Standard C extension modules (.pyd/.dll)
│   ├── Lib/                       # Python standard library
│   ├── include/                   # CPython header files
│   └── libs/                      # Static/import libraries
└── Lib/                           # Enumeration modules (Seatbelt replicas)
    ├── OSInfo.cs
    ├── CredEnum.cs
    ├── PuttySessions.cs
    ├── PowershellHistoryEnum.cs
    └── EnvVars.cs
```

### How the Hybrid Execution Flow Works
1. `Program.Main(string[] args)` validates the requested command against a case-insensitive dispatch table before loading any Python runtime components.
2. Only when a valid command is provided does the binary configure `Python.Runtime.dll` to load the bundled `Python\python313.dll` and set `PythonHome` to the local `Python` folder—avoiding any dependency on a target machine having Python installed.
3. `PythonEngine.Initialize()` embeds CPython in-process inside the C# process (no child `python.exe` process is spawned, avoiding suspicious process-creation telemetry).
4. The selected enumeration module runs (`run()`), and `PythonEngine.Shutdown()` cleanly tears down the embedded interpreter in a `finally` block.

---

## 4. Step-by-Step Code Walkthrough

### 4.1 Entry Point, CLI Dispatch & Python Runtime Bootstrap — [Program.cs](Program.cs)

#### Step 1: Namespaces & Command Dispatch Table ([Program.cs](Program.cs#L1-L17))
```csharp
using System;
using System.Collections.Generic;
using Python.Runtime;

class Program
{
    static void Main(string[] args)
    {
        var commands = new Dictionary<string, Action>(
            StringComparer.OrdinalIgnoreCase)
        {
            { "OSInfo", OSInfo.Run },
            { "CredEnum", CredEnum.Run },
            { "PuttySessionsEnum", PuttySessionsEnum.Run },
            { "PowershellHistoryEnum", PowershellHistoryEnum.Run },
            { "EnvVars", EnvVars.Run }
        };
```
- Imports `Python.Runtime` from `Python.Runtime.dll` to access `Runtime` and `PythonEngine`.
- Maps each CLI command name to its module's `Run` delegate using `StringComparer.OrdinalIgnoreCase` so operators can invoke commands regardless of casing (e.g., `osinfo` or `OSInfo`).

#### Step 2: Argument Validation & Usage Help ([Program.cs](Program.cs#L19-L27))
```csharp
        Action run;

        if (args.Length == 0 ||
            !commands.TryGetValue(args[0], out run))
        {
            Console.WriteLine("Usage: Program.exe <command>\n");
            Console.WriteLine(string.Join("\n", commands.Keys));
            return;
        }
```
- Checks whether at least one argument was supplied and matches a key in `commands`.
- If missing or unknown, prints the usage banner and available commands, then exits immediately—**before** loading `python313.dll` or initializing the Python engine.

#### Step 3: Standalone Python Runtime Configuration & Execution ([Program.cs](Program.cs#L29-L35))
```csharp
        Runtime.PythonDLL = @"Python\python313.dll";
        PythonEngine.PythonHome = @"Python";
        PythonEngine.Initialize();

        try { run(); }
        catch { }
        finally { PythonEngine.Shutdown(); }
```
- **`Runtime.PythonDLL`**: Explicitly tells Python.NET which native CPython DLL to load (`Python\python313.dll` relative to the working directory), preventing Python.NET from searching system `PATH` or failing on hosts without Python.
- **`PythonEngine.PythonHome`**: Sets `PYTHONHOME` to the local `Python` directory so CPython locates its bundled `Lib/` standard library and `DLLs/` without touching host environment variables.
- **`PythonEngine.Initialize()`**: Loads `python313.dll` into the current process and starts the embedded CPython interpreter.
- **`try { run(); } catch { } finally { PythonEngine.Shutdown(); }`**: Runs only the requested module, silently suppresses top-level unhandled exceptions to avoid noisy crash dialogs/stack traces, and guarantees clean CPython teardown.

---

### 4.2 Module 1: Operating System Information — [Lib/OSInfo.cs](Lib/OSInfo.cs)

This module demonstrates the **hybrid C# + Python** architecture: C# performs Windows-native collection (`Environment`, Registry, WMI), injects variables into an isolated Python scope, and lets Python handle timestamp conversion, architecture lookup, and output formatting.

#### Step 1: Acquiring the GIL & Creating an Isolated Scope ([Lib/OSInfo.cs](Lib/OSInfo.cs#L9-L11))
```csharp
    public static void Run() {
        using (Py.GIL())
        using (var scope = Py.CreateScope()) {
```
- **`using (Py.GIL())`**: Acquires CPython's Global Interpreter Lock (GIL). Every interaction with Python objects or execution from .NET must hold the GIL; disposing it releases the lock cleanly.
- **`using (var scope = Py.CreateScope())`**: Creates a dedicated Python module/variable namespace (`PyModule`) so variables set here do not pollute the global Python namespace.

#### Step 2: Collecting Basic Host & User Context via `.NET Environment` ([Lib/OSInfo.cs](Lib/OSInfo.cs#L13-L16))
```csharp
            scope.Set("hostname", Environment.MachineName.ToPython());
            scope.Set("domain", Environment.UserDomainName.ToPython());
            scope.Set("username", Environment.UserName.ToPython());
            scope.Set("processors", Environment.ProcessorCount.ToPython());
```
- Reads basic host metadata directly from in-memory .NET `Environment` properties (no external commands like `hostname.exe` or `whoami.exe`, which generate process-creation logs).
- `.ToPython()` marshals the C# `string` / `int` values into Python objects (`PyObject`) and binds them into `scope`.

#### Step 3: Reading Windows Build & Registration Keys from the Registry ([Lib/OSInfo.cs](Lib/OSInfo.cs#L18-L33))
```csharp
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
```
- Opens `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` read-only via `Microsoft.Win32.Registry`.
- Iterates over the 11 target value names (`ProductName`, `EditionID`, `DisplayVersion`, `ReleaseId`, `CurrentBuildNumber`, `UBR` [Update Build Revision], `BuildBranch`, `CurrentVersion`, `InstallDate`, `RegisteredOwner`, `RegisteredOrganization`).
- Falls back to `"Unknown"` if the registry key cannot be opened or an individual value is absent, then binds each value as a string into the Python `scope`.

#### Step 4: Querying WMI for Caption & Boot Time / Uptime ([Lib/OSInfo.cs](Lib/OSInfo.cs#L35-L55))
```csharp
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
```
- Initializes `bootTime` and `uptime` in Python scope to `"Unknown"` before attempting WMI.
- Uses `System.Management.ManagementObjectSearcher` to run a narrow WQL query (`SELECT Caption, LastBootUpTime FROM Win32_OperatingSystem`), avoiding `SELECT *` or spawning `wmic.exe` / `systeminfo.exe`.
- **`ManagementDateTimeConverter.ToDateTime(...)`** converts WMI's DMTF timestamp string into a `.NET DateTime`.
- Updates `ProductName` with `os["Caption"]` (often more accurate than the registry `ProductName` on Windows 11), formats `bootTime` with `"G"` (general long date/time), and calculates `uptime` as `days.hh:mm:ss`.
- Wrapped in an empty `catch {}` so WMI access restrictions or failures never crash the tool.

#### Step 5: Embedded Python Processing & Output Formatting ([Lib/OSInfo.cs](Lib/OSInfo.cs#L57-L92))
```python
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
```
- **`scope.Exec(...)`** executes the Python block inside the scope populated by C#:
  1. **InstallDate Conversion**: Windows stores `InstallDate` in the registry as a Unix epoch integer (seconds since 1970-01-01). Python converts it via `datetime.fromtimestamp(timestamp).strftime('%m/%d/%Y %I:%M:%S %p')`, safely catching invalid/non-numeric values (`"Unknown"`).
  2. **Field Normalization**:
     - `ReleaseId`: Prefers `DisplayVersion` (e.g., `23H2`/`24H2`) and falls back to `ReleaseId` if `DisplayVersion` is `'Unknown'`.
     - `Build`: Combines `CurrentBuildNumber` and `UBR` (e.g., `22631.4169`) when `UBR` is available.
     - `Architecture`: Uses Python's `platform.machine()`.
     - `IsVirtualMachine`: Currently set to `'Unknown'` as a placeholder.
  3. **Aligned Printing**: Prints `====== OSInfo ======` followed by left-aligned 28-character keys and values (defaulting empty/falsy values to `'Unknown'`).

---

### 4.3 Module 2: Windows Credential Manager Enumeration — [Lib/CredEnum.cs](Lib/CredEnum.cs)

This module enumerates stored Windows Credential Manager entries directly via **Win32 API P/Invoke (`advapi32.dll`)** instead of running `cmdkey /list` (which spawns `cmdkey.exe` and produces noisy process-creation events).

#### Step 1: Constants & Native `CREDENTIAL` Struct Definition ([Lib/CredEnum.cs](Lib/CredEnum.cs#L7-L21))
```csharp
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
```
- **`CRED_ENUM_ALL_CREDENTIALS = 1`**: Flag passed to `CredEnumerate` to return all credentials (instead of filtering by prefix).
- **`ERROR_NOT_FOUND = 1168`**: Win32 error code returned when the credential vault has zero stored credentials.
- **`MaxEntries = 100000`**: Safety upper bound against corrupted counts/excessive memory iteration.
- **`CREDENTIAL`**: Exact sequential memory layout matching the Win32 `CREDENTIALW` structure so `Marshal.PtrToStructure` can decode unmanaged memory returned by Windows.

#### Step 2: P/Invoke Signatures for `advapi32.dll` ([Lib/CredEnum.cs](Lib/CredEnum.cs#L23-L27))
```csharp
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredEnumerate(string filter, uint flags, out uint count, out IntPtr creds);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern void CredFree(IntPtr cred);
```
- **`CredEnumerate`**: Queries the Windows Credential Manager using Unicode (`CharSet.Unicode`) and enables Win32 error retrieval (`SetLastError = true`).
- **`CredFree`**: Frees the unmanaged array buffer allocated by `CredEnumerate`.

#### Step 3: Calling `CredEnumerate` & Handling Win32 Errors ([Lib/CredEnum.cs](Lib/CredEnum.cs#L33-L58))
```csharp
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
```
- Passes `null` for `filter` and `CRED_ENUM_ALL_CREDENTIALS` (`1`).
- Distinguishes the benign `ERROR_NOT_FOUND` (`1168`) state from genuine API errors, and enforces null/bounds guards before reading unmanaged pointers.

#### Step 4: Unmanaged Pointer Array Marshaling ([Lib/CredEnum.cs](Lib/CredEnum.cs#L60-L67))
```csharp
            string[] types = { "", "Generic", "DomainPassword", "DomainCertificate", "DomainVisiblePassword", "GenericCertificate", "DomainExtended" };
            string[] persists = { "", "Session", "LocalMachine", "Enterprise" };

            var creds = Enumerable.Range(0, (int)count)
                .Select(i => Marshal.ReadIntPtr(credPtr, i * IntPtr.Size))
                .Where(ptr => ptr != IntPtr.Zero)
                .Select(ptr => (CREDENTIAL)Marshal.PtrToStructure(ptr, typeof(CREDENTIAL)))
                .ToList();
```
- `CredEnumerate` returns `credPtr` pointing to an array of `PCREDENTIAL` pointers (`count` elements, each `IntPtr.Size` bytes apart: 8 bytes on x64, 4 bytes on x86).
- `Marshal.ReadIntPtr(credPtr, i * IntPtr.Size)` reads each element's address, skips null pointers, and marshals each target block into a managed `CREDENTIAL` struct.
- Lookup arrays `types` and `persists` map numeric Win32 `CRED_TYPE_*` and `CRED_PERSIST_*` enums to human-readable strings.

#### Step 5: Timestamp Conversion, String Extraction & Output ([Lib/CredEnum.cs](Lib/CredEnum.cs#L69-L90))
```csharp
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
                    target, type, user, written, persist,
                    string.IsNullOrEmpty(comment) ? "" : "\n  Comment           : " + comment));
            }

            Console.WriteLine(string.Format("  Total Entries     : {0}\n", creds.Count));
```
- Reconstructs the 64-bit Windows `FILETIME` from `dwHighDateTime` and `(uint)dwLowDateTime` (casting `dwLowDateTime` to `uint` avoids sign-extension bugs) and converts UTC `FILETIME` to local time.
- Extracts `TargetName`, `UserName`, and `Comment` using `Marshal.PtrToStringUni` (Unicode).
- **OPSEC / Scope Note**: Prints credential metadata (`Target`, `Type`, `UserName`, `LastWritten`, `Persistence`, `Comment`) while intentionally **not** reading or printing `CredentialBlob` secret material, mirroring Seatbelt's `CredEnum` behavior.

#### Step 6: Unmanaged Memory Cleanup ([Lib/CredEnum.cs](Lib/CredEnum.cs#L91-L99))
```csharp
        catch (Exception ex)
        {
            Console.Error.WriteLine(string.Format("Credential inventory failed: {0}", ex.GetType().Name));
        }
        finally
        {
            if (credPtr != IntPtr.Zero)
                CredFree(credPtr);
        }
```
- Prints only the exception type name on managed failure and ensures `CredFree(credPtr)` always releases the native buffer.

---

### 4.4 Module 3: Saved PuTTY Sessions & Host Keys — [Lib/PuttySessions.cs](Lib/PuttySessions.cs)

This module inspects the current user's Windows Registry to extract saved PuTTY connection profiles and correlate cached SSH host keys—avoiding `reg.exe query` process spawning.

#### Step 1: Proxy Mapping & 64-Bit Registry View Setup ([Lib/PuttySessions.cs](Lib/PuttySessions.cs#L5-L16))
```csharp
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
```
- Uses `RegistryView.Registry64` explicitly so even if compiled/run as 32-bit (WoW64), it reads the native 64-bit `HKCU` hive.
- Opens two PuTTY registry locations read-only (`writable: false`):
  - `Software\SimonTatham\PuTTY\Sessions` — saved session profiles.
  - `Software\SimonTatham\PuTTY\SshHostKeys` — known SSH server fingerprints (`keytype@port:host`).
- Returns quietly if the `Sessions` key does not exist (PuTTY not used).

#### Step 2: Enumerating Sessions & Extracting Properties ([Lib/PuttySessions.cs](Lib/PuttySessions.cs#L17-L26))
```csharp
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
```
- Iterates all session subkeys in alphabetical order.
- Reads `HostName`, `PortNumber` (defaults to `22`), `ProxyMethod` (defaults to `0` -> `"None"`), `ProxyHost`, and `ProxyPort`.
- Correlates against `SshHostKeys` by finding any value name ending with `"@" + port + ":" + host` (case-insensitive), matching PuTTY's naming convention (e.g., `rsa2@22:10.0.0.5`).

#### Step 3: Formatting & Unescaping Session Names ([Lib/PuttySessions.cs](Lib/PuttySessions.cs#L28-L35))
```csharp
                    Console.WriteLine("\n  Session: " + Uri.UnescapeDataString(s));
                    Console.WriteLine("    HostName          : " + h);
                    Console.WriteLine("    Port              : " + p);
                    Console.WriteLine("    Protocol          : " + ((sk.GetValue("Protocol") as string ?? "").ToUpperInvariant()));
                    Console.WriteLine("    UserName          : " + (sk.GetValue("UserName") as string ?? ""));
                    Console.WriteLine("    ProxyType         : " + (pm >= 0 && pm < proxies.Length ? proxies[pm] : pm.ToString()));
                    if (pm != 0 && ph.Length > 0) Console.WriteLine("    ProxyHost         : " + ph + (pp != null ? ":" + pp : ""));
                    if (key != null) Console.WriteLine("    HostKey           : " + key.Split('@')[0] + " " + hk.GetValue(key));
```
- **`Uri.UnescapeDataString(s)`**: PuTTY URL-encodes special characters in registry session subkey names (e.g., `Default%20Settings` -> `Default Settings`).
- Uppercases `Protocol` (e.g., `SSH`, `TELNET`), maps `ProxyMethod` via `proxies[]`, conditionally prints `ProxyHost:ProxyPort` when a proxy is configured (`pm != 0 && ph.Length > 0`), and splits `key` on `@` to display the host key algorithm alongside its cached public key fingerprint value.

---

### 4.5 Module 4: PowerShell PSReadLine History — [Lib/PowershellHistoryEnum.cs](Lib/PowershellHistoryEnum.cs)

This module reads the user's persistent PowerShell command history directly from disk via .NET file streams instead of spawning `powershell.exe` or `type`/`Get-Content`.

#### Step 1: Resolving the PSReadLine History File Path ([Lib/PowershellHistoryEnum.cs](Lib/PowershellHistoryEnum.cs#L8-L18))
```csharp
    public static void Run()
    {
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData)) return;

            string path = Path.Combine(appData, @"Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt");
            if (!File.Exists(path)) return;

            Console.WriteLine("\n====== Powershell history ======\n");
```
- Resolves `%APPDATA%` using `Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)` (no environment-variable string expansion needed).
- Targets `Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt`.
- Exits silently if the file does not exist.

#### Step 2: Non-Locking Stream Reading & Lazy Line Numbering ([Lib/PowershellHistoryEnum.cs](Lib/PowershellHistoryEnum.cs#L20-L34))
```csharp
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                var entries = Enumerable.Range(1, int.MaxValue)
                    .Select(lineNo => new { LineNo = lineNo, Line = reader.ReadLine() })
                    .TakeWhile(x => x.Line != null)
                    .Where(x => !string.IsNullOrWhiteSpace(x.Line));

                foreach (var entry in entries)
                {
                    Console.WriteLine(entry.LineNo + ": " + entry.Line);
                }
            }
        }
        catch { }
    }
```
- **`FileShare.ReadWrite`**: Crucial for OPSEC and reliability—allows reading `ConsoleHost_history.txt` even if an interactive `powershell.exe` session currently has the file open for writing, avoiding sharing-violation errors.
- **`StreamReader(..., Encoding.UTF8, true)`**: Reads UTF-8 with BOM auto-detection (`detectEncodingFromByteOrderMarks: true`).
- **Lazy LINQ Pipeline**: Generates 1-based line numbers via `Enumerable.Range(1, int.MaxValue)`, reads line-by-line until `reader.ReadLine()` returns `null` (`TakeWhile`), skips blank lines (`!string.IsNullOrWhiteSpace`), and prints `<LineNo>: <Command>`.
- Empty `catch { }` suppresses I/O or permission errors silently.

---

### 4.6 Module 5: Environment Variables — [Lib/EnvVars.cs](Lib/EnvVars.cs)

This module replicates Seatbelt's `EnvironmentVariables` check directly through **embedded Python** (`os.environ`) inside the Python.NET scope instead of spawning `cmd.exe /c set` or `powershell.exe Get-ChildItem Env:`.

#### Step 1: Acquiring the GIL & Creating an Isolated Scope ([Lib/EnvVars.cs](Lib/EnvVars.cs#L1-L8))
```csharp
using System;
using Python.Runtime;

public static class EnvVars
{
    public static void Run() {
        using (Py.GIL())
        using (var scope = Py.CreateScope()) {
```
- **`using (Py.GIL())`**: Acquires CPython's Global Interpreter Lock before executing Python code from .NET.
- **`using (var scope = Py.CreateScope())`**: Isolates the execution namespace (`PyModule`) so `import os` and loop variables (`key`, `value`) remain scoped to this call.

#### Step 2: Enumerating `os.environ` via Embedded Python ([Lib/EnvVars.cs](Lib/EnvVars.cs#L10-L16))
```python
import os

print('====== EnvironmentVariables ======')
for key, value in os.environ.items():
    print(f'{key}={value}')
```
- **`scope.Exec(...)`** runs pure Python in-process using Python's standard `os.environ` mapping, which reads the current process's inherited environment block (`USERPROFILE`, `PATH`, `COMPUTERNAME`, `LOGONSERVER`, proxy/API variables, etc.) without invoking any external shell or native binary.
- Prints the `====== EnvironmentVariables ======` header followed by each `KEY=VALUE` pair.

---

## 5. OPSEC & Design Notes

1. **No Child Process Spawning**: None of the 5 modules shell out to `cmd.exe`, `powershell.exe`, `whoami.exe`, `systeminfo.exe`, `wmic.exe`, `cmdkey.exe`, or `reg.exe`. All operations occur in-process via `.NET` APIs, Win32 P/Invoke (`CredEnumerate`), WMI (`ManagementObjectSearcher`), and embedded CPython (`python313.dll`).
2. **Selective On-Demand Execution & Lazy Runtime Init**: `Program.cs` dispatches only one requested module per invocation (rather than dumping all 5 checks blindly, which creates excessive registry/file/WMI telemetry at once) and skips Python engine initialization altogether if no valid command is supplied.
3. **C# vs. Embedded Python Split**:
   - **2 of 5 modules** use embedded Python (`OSInfo` uses a hybrid C# collection + Python formatting model; `EnvVars` executes entirely in embedded Python via `os.environ`).
   - **3 of 5 modules** use native .NET / Win32 APIs (`CredEnum` via `advapi32.dll` P/Invoke, `PuttySessionsEnum` via `RegistryView.Registry64`, `PowershellHistoryEnum` via `FileStream` with `FileShare.ReadWrite`) where .NET provides direct, low-noise OS primitives without third-party Python packages like `pywin32`.
4. **Minor Code Observations**:
   - [Lib/OSInfo.cs](Lib/OSInfo.cs#L59): `import sys` is imported inside the Python snippet in `OSInfo.cs` but is not used.
   - [Lib/OSInfo.cs](Lib/OSInfo.cs#L80): `'IsVirtualMachine': 'Unknown'` is currently a static placeholder.
   - [Lib/OSInfo.cs](Lib/OSInfo.cs#L49): `os["Caption"]` is dereferenced directly inside `try` after `boot` is parsed on line 46; if `os["Caption"]` were null, the `catch {}` block suppresses the exception and preserves the registry `ProductName`, though `bootTime`/`uptime` wouldn't be updated since they appear on lines 50–51.
   - The repository uses direct `csc` CLI compilation rather than a `.csproj`/`.sln` file (see [Section 2](#2-setup-building--running)).

---

## 6. Build & Execution Screenshots

### 6.1 Compilation (`csc`)
Compiled directly with the .NET Framework Visual C# Compiler (`csc.exe` v4.8.9221.0, C# 5):

```powershell
csc /r:Python.Runtime.dll /r:netstandard.dll /r:System.Xml.dll Program.cs .\Lib\OSInfo.cs .\Lib\CredEnum.cs .\Lib\PuttySessions.cs .\Lib\EnvVars.cs .\Lib\PowershellHistoryEnum.cs
```

![Compilation Output](screenshots/compilation.png)

### 6.2 CLI Help / Usage Menu (`.\Program.exe`)
Invoking `Program.exe` with no arguments (or an unrecognized command) displays available subcommands without initializing the Python runtime:

![CLI Help Menu](screenshots/help-menu.png)

### 6.3 Feature 1 — `OSInfo` (`.\Program.exe OSInfo`)
Hybrid C# (`Environment`, Registry, WMI) + embedded Python formatting output:

![OSInfo Execution Output](screenshots/feat1-osinfo.png)

### 6.4 Feature 2 — `CredEnum` (`.\Program.exe CredEnum`)
Windows Credential Manager metadata enumeration via `advapi32.dll` P/Invoke:

![CredEnum Execution Output](screenshots/feat2-cred-enum.png)

### 6.5 Feature 3 — `PuttySessionsEnum` (`.\Program.exe PuttySessionsEnum`)
Saved PuTTY session enumeration from `HKCU\Software\SimonTatham\PuTTY\Sessions`:

![PuttySessionsEnum Execution Output](screenshots/feat3-putty-sessions.png)

### 6.6 Feature 4 — `PowershellHistoryEnum` (`.\Program.exe PowershellHistoryEnum`)
PSReadLine `ConsoleHost_history.txt` line-numbered output (head and tail views):

![PowershellHistoryEnum Execution Output (Head)](screenshots/feat4-powershell-history.png)

![PowershellHistoryEnum Execution Output (Tail)](screenshots/feat4-powershell-history-tail.png)

### 6.7 Feature 5 — `EnvVars` (`.\Program.exe EnvVars`)
Embedded Python (`os.environ`) environment variable enumeration:

![EnvVars Execution Output](screenshots/feat5-env-vars.png)
