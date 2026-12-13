using System;
using Python.Runtime;

class Program {
    static void Main() {
        Runtime.PythonDLL = @"Python\python313.dll";
        PythonEngine.PythonHome = @"Python";

        PythonEngine.Initialize();

        try {

            OSInfo.Run();
            CredEnum.Run();
            PuttySessionsEnum.Run();
            PowershellHistoryEnum.Run();


        } finally {
            PythonEngine.Shutdown();
        }
    }
}