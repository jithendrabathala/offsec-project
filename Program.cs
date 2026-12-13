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

        Action run;

        if (args.Length == 0 ||
            !commands.TryGetValue(args[0], out run))
        {
            Console.WriteLine("Usage: Program.exe <command>\n");
            Console.WriteLine(string.Join("\n", commands.Keys));
            return;
        }

        Runtime.PythonDLL = @"Python\python313.dll";
        PythonEngine.PythonHome = @"Python";
        PythonEngine.Initialize();

        try { run(); }
        catch { }
        finally { PythonEngine.Shutdown(); }
    }
}
