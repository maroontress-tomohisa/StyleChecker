#pragma warning disable CS8019

namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public sealed class Code
{
    public static void Log(string message)
    {
    }

    public void NG()
    {
        void Print<T>()
        {
            var type = typeof(T);
            Log(type.FullName);
        }

        Print<string>();
        Print<int>();
    }

    public void NGExpression()
    {
        void PrintExpression<T>()
        {
            var type = typeof(T);
            Log(type.FullName);
        }

        PrintExpression<string>();
        PrintExpression<int>();
    }

    public void NGGenerics()
    {
        void PrintGenerics<T, T0>()
        {
            var type = typeof(T0);
            Log(type.FullName);
        }

        PrintGenerics<object, string>();
        PrintGenerics<object, int>();
    }

    public void PrintMethod<T>()
    {
        var type = typeof(T);
        Log(type.FullName);
    }

    public void PrintMethodExpression<T>()
    {
        var type = typeof(T);
        Log(type.FullName);
    }

    public void PrintGenericsMethod<T, T0>()
    {
        var type = typeof(T0);
        Log(type.FullName);
    }

    public void CallWithStringType()
    {
        PrintMethod<string>();
        PrintMethodExpression<string>();
        PrintGenericsMethod<object, string>();
    }

    public void CallWithIntType()
    {
        PrintMethod<int>();
        PrintMethodExpression<int>();
        PrintGenericsMethod<object, int>();
    }

    public void CallWithTypeParameter<T>()
    {
        PrintMethod<T>();
        PrintMethodExpression<T>();
        PrintGenericsMethod<object, T>();
        PrintGenericsMethod<T, T>();
    }

    public class ValidTypeArguments
    {
        private void Print<T>()
        {
            var type = typeof(T);
            Console.WriteLine(type.FullName);
        }

        public void Invoke()
        {
            Print<int?>();
            Print<int[]>();
            Print<System.Collections.Generic.List<int>>();
            Print<Action<string>>();
        }
    }

    public static class StaticClass;

    public class OneOfTwoParametersIsExcluded
    {
        private void Print<T>(Type first)
        {
            var second = typeof(T);
            Console.WriteLine(first.FullName + second.FullName);
        }

        public void Invoke()
        {
            Print<string>(typeof(StaticClass));
        }
    }

    public class NamedArgumentsOutOfOrder
    {
        private void M<T>(Type type)
        {
            var other = typeof(T);
            Console.WriteLine(type.FullName + other.FullName);
        }

        public void Invoke()
        {
            M<string>(type: GetType());
        }
    }

    public class NotACollection
    {
        private void Add<T>()
        {
            var type = typeof(T);
            Console.WriteLine(type.FullName);
        }

        public void Invoke()
        {
            Add<string>();
        }
    }
}
