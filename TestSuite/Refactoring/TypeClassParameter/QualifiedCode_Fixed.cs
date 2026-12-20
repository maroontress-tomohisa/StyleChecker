namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public class QualifiedPrinter
{
    public void Print<T>()
    {
        var type = typeof(T);
        Console.WriteLine(type.FullName);
    }

    public void Invoke()
    {
        this.Print<string>();
    }
}

public class QualifiedCaller
{
    public void Invoke(QualifiedPrinter printer)
    {
        printer.Print<int>();
    }
}

public class ConditionalAccessCaller
{
    public void Invoke(QualifiedPrinter printer)
    {
        printer?.Print<long>();
    }
}
