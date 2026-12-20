namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public class OverrideAndInterface
{
    public interface IPrinter
    {
        void Print(Type t);
    }

    public class Printer : IPrinter
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }
    }

    public class Base
    {
        public virtual void Show(Type t)
        {
            Console.WriteLine(t.FullName);
        }
    }

    public class Derived : Base
    {
        public override void Show(Type t)
        {
            Console.WriteLine(t.Name);
        }
    }

    public void InvokeImplicit()
    {
        new Printer().Print(typeof(string));
        new Base().Show(typeof(string));
        new Derived().Show(typeof(int));
    }

    public class ExplicitPrinter : IPrinter
    {
        void IPrinter.Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }
    }

    public void InvokeExplicit()
    {
        IPrinter printer = new ExplicitPrinter();
        printer.Print(typeof(string));
    }
}
