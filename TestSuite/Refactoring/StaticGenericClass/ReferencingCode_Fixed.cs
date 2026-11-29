#pragma warning disable CS0693

namespace StyleChecker.Test.Refactoring.StaticGenericClass;

using System.Linq;

public static class ReferencingCode
{
    public static void Method()
    {
        ReferencedCode.Method("string");
        ReferencedCode.Method<string>(null);
        ReferencedCode.Method<object>("string");
        ReferencedCode.Method(typeof(string));
        ReferencedCode.Pair<string, string>(null, null);
        ReferencedCode.Pair<string, System.Type>(null, typeof(string));
        ReferencedCode.Pair("string", typeof(string));
        var type = typeof(ReferencedCode);
        System.Action<string> m = ReferencedCode.Method;
        System.Action<string, string> pair = ReferencedCode.Pair;

        string[] inArray = { "a", "b", "c" };
        var outArray = inArray.Select(ReferencedCode.Identity)
            .ToArray();
    }
}
