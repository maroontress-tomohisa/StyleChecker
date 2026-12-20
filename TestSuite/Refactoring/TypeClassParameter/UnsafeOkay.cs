namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public sealed class UnsafeOkay
{
    public class IncludesPointer
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public unsafe void Invoke()
        {
            Print(typeof(string));
            Print(typeof(int*));
        }
    }

    public class IncludesFunctionPointer
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public unsafe void Invoke()
        {
            Print(typeof(string));
            Print(typeof(delegate*<void>));
        }
    }
}
