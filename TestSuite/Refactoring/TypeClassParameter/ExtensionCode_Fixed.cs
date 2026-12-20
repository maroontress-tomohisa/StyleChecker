namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public static class StringExtensions
{
    public static void Print<T>(this string s, Type first)
    {
        var second = typeof(T);
        Console.WriteLine(s + first.FullName + second.FullName);
    }
}

public class ExtensionMethodCaller
{
    public void Invoke()
    {
        "x".Print<string>(GetType());
        StringExtensions.Print<int>("y", GetType());
    }
}
