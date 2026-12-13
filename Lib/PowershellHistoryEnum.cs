using System;
using System.IO;
using System.Linq;
using System.Text;

public static class PowershellHistoryEnum
{
    public static void Run()
    {
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData)) return;

            string path = Path.Combine(appData, @"Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt");
            if (!File.Exists(path)) return;

            Console.WriteLine("\n====== Powershell history ======\n");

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
}