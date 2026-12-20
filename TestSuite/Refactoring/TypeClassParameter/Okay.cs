#pragma warning disable CS8321

namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public sealed class Okay
{
    public class IncludesStaticClass
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            Print(typeof(string));
            Print(typeof(StaticClass));
        }
    }

    public class NotAllArgumentsAreTypeof
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            Print(typeof(string));
            Print(GetType());
        }
    }

    public void NobodyInvokes(Type type)
    {
        Console.WriteLine(type.FullName);
    }

    public class MethodReference
    {
        public string ToName(Type t)
            => t.FullName;

        void Print(Func<Type, string> toName, Type[] array)
        {
            foreach (var i in array)
            {
                Console.Write(toName(i));
            }
        }

        public void Invoke()
        {
            var name = ToName(typeof(object));
            Print(ToName, [typeof(string), typeof(int)]);
        }
    }

    public class InstanceMethodReference
    {
        public string ToName(Type t)
            => t.FullName;

        public void Invoke()
        {
            var name = ToName(typeof(object));
        }
    }

    private Func<Type, string> instanceAction
        = new InstanceMethodReference().ToName;

    public class StaticMethodReference
    {
        public static string ToName(Type t)
            => t.FullName;

        public void Invoke()
        {
            var name = ToName(typeof(object));
        }
    }

    private Func<Type, string> staticAction = StaticMethodReference.ToName;

    public static class StaticClass;

    public class IncludesVoid
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            Print(typeof(string));
            Print(typeof(void));
        }
    }

    public class IncludesRefStruct
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            Print(typeof(string));
            Print(typeof(Span<int>));
        }
    }

    public class IncludesUnboundGeneric
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            Print(typeof(string));
            Print(typeof(System.Collections.Generic.List<>));
        }
    }

    public class BothParametersAreExcluded
    {
        public void Print(Type first, Type second)
        {
            Console.WriteLine(first.FullName + second.FullName);
        }

        public void Invoke()
        {
            Print(typeof(StaticClass), typeof(void));
        }
    }

    public class NamedArgumentsNotAllTypeof
    {
        public void M(Type type, Type other)
        {
            Console.WriteLine(type.FullName + other.FullName);
        }

        public void Invoke()
        {
            M(typeof(string), GetType());
            M(other: typeof(int), type: GetType());
        }
    }

    public class ParenthesizedCall
    {
        public void Print(Type t)
        {
            Console.WriteLine(t.FullName);
        }

        public void Invoke()
        {
            (this.Print)(typeof(string));
        }
    }
}
