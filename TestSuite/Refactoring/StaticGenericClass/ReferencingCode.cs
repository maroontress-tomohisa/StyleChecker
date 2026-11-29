#pragma warning disable CS0693

namespace StyleChecker.Test.Refactoring.StaticGenericClass;

using System.Linq;

public static class ReferencingCode
{
    public static void Method()
    {
        ReferencedCode<string>.Method("string");
        ReferencedCode<string>.Method(null);
        ReferencedCode<object>.Method("string");
        ReferencedCode<System.Type>.Method(typeof(string));
        ReferencedCode<string>.Pair<string>(null, null);
        ReferencedCode<string>.Pair(null, typeof(string));
        ReferencedCode<string>.Pair("string", typeof(string));
        var type = typeof(ReferencedCode<object>);
        System.Action<string> m = ReferencedCode<string>.Method;
        System.Action<string, string> pair = ReferencedCode<string>.Pair<string>;

        string[] inArray = { "a", "b", "c" };
        var outArray = inArray.Select(ReferencedCode<string>.Identity)
            .ToArray();
    }
}
