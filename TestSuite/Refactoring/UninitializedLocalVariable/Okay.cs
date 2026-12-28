#pragma warning disable CS0219

namespace StyleChecker.Test.Refactoring.UninitializedLocalVariable;

using System;

public sealed class Okay
{
    public static void Main()
    {
        int foo = 0;
        int bar = foo, baz = 1;
    }

    public static void ForLoop()
    {
        int Next() => 0;

        for (int n; (n = Next()) > 0;)
        {
            Console.WriteLine(n);
        }
    }
}
