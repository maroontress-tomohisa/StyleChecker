namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public class QualifiedPrinter
{
    public void Print(Type type)
    //@                    ^type,M,Print
    {
        Console.WriteLine(type.FullName);
    }

    public void Invoke()
    {
        this.Print(typeof(string));
    }
}

public class QualifiedCaller
{
    public void Invoke(QualifiedPrinter printer)
    {
        printer.Print(typeof(int));
    }
}

public class ConditionalAccessCaller
{
    public void Invoke(QualifiedPrinter printer)
    {
        printer?.Print(typeof(long));
    }
}
