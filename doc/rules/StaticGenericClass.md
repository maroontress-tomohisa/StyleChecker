<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# StaticGenericClass

<div class="horizontal-scroll">

![StaticGenericClass][fig-StaticGenericClass]

</div>

## Summary

Move type parameters from the static class to its methods if possible.

## Default severity

Warning

## Description

Replace `Class<T>.Method()` with `Class.Method<T>()` if `T` appears in the
parameter types of every method, so that the compiler can infer `T` from the
arguments.

This rule does not report the class in the following cases, because the code
fix would break the code or change its meaning:

- The class has no methods.
- A method has no parameters, or its parameter types do not contain every type
  parameter of the class.
- A method has a type parameter of its own that does not appear in its
  parameter types.
- The class has a member that is neither a method nor a constant field. Static
  members of a generic class belong to each constructed type, so removing the
  type parameters from the class changes their meaning.
- A constant field or an attribute of the class refers to a type parameter of
  the class.
- The class is declared with the `partial` modifier.

Note that the code fix removes the type arguments from the call sites, so the
compiler infers them from the arguments. The inferred types may differ from the
ones you specified explicitly.

## Code fix

The code fix provides an option to move the type parameters from the static
class to its methods.

## Example

### Diagnostic

```csharp
/// <summary>Class Summary.</summary>
/// <typeparam name="T">Type parameter.</typeparam>
public static class Code<T> where T : class
{
    /// <summary>Method summary.</summary>
    /// <param name="instance">Parameter.</param>
    public static void Method(T instance)
    {
        ⋮
    }
}

public class AnotherClass
{
    public void AnotherMethod()
    {
        Code<string>.Method("...");
    }
}
```

### Code fix

```csharp
/// <summary>Class Summary.</summary>
public static class Code
{
    /// <summary>Method summary.</summary>
    /// <param name="instance">Parameter.</param>
    /// <typeparam name="T">Type parameter.</typeparam>
    public static void Method<T>(T instance) where T : class
    {
        ⋮
    }
}

public class AnotherClass
{
    public void AnotherMethod()
    {
        Code.Method("...");
    }
}
```

[fig-StaticGenericClass]:
  https://maroontress.github.io/StyleChecker/images/StaticGenericClass.png
