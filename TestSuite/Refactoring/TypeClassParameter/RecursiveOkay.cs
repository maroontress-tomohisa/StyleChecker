namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public class RecursiveWithParameter
{
    public void Print(Type type, int depth)
    {
        Console.WriteLine(type.FullName);
        if (depth > 0)
        {
            Print(type, depth - 1);
        }
    }

    public void Invoke()
    {
        Print(typeof(string), 3);
    }
}
