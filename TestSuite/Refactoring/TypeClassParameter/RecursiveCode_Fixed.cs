namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public sealed class RecursiveCode
{
    private void Print<T>(int depth)
    {
        var type = typeof(T);
        Console.WriteLine(type.FullName);
        if (depth > 0)
        {
            Print<string>(depth - 1);
        }
    }

    public void Invoke()
    {
        Print<string>(3);
    }
}
