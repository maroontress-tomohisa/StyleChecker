namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public sealed class RecursiveCode
{
    private void Print(Type type, int depth)
    //@                     ^type,M,Print
    {
        Console.WriteLine(type.FullName);
        if (depth > 0)
        {
            Print(typeof(string), depth - 1);
        }
    }

    public void Invoke()
    {
        Print(typeof(string), 3);
    }
}
