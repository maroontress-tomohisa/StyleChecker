namespace StyleChecker.Test.Refactoring.TypeClassParameter;

using System;

public static class StringExtensions
{
    public static void Print(this string s, Type first, Type second)
    //@                                                      ^second,M,Print
    {
        Console.WriteLine(s + first.FullName + second.FullName);
    }
}

public class ExtensionMethodCaller
{
    public void Invoke()
    {
        "x".Print(GetType(), typeof(string));
        StringExtensions.Print("y", GetType(), typeof(int));
    }
}
