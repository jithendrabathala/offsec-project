using System;
using Python.Runtime;

public static class EnvVars
{
    public static void Run() {
        using (Py.GIL())
        using (var scope = Py.CreateScope()) {

            scope.Exec(@"
import os

print('====== EnvironmentVariables ======')
for key, value in os.environ.items():
    print(f'{key}={value}')
");
        }
    }
}