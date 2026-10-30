<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# TypeClassParameter

<div class="horizontal-scroll">

![TypeClassParameter][fig-TypeClassParameter]

</div>

## Summary

Replace a `System.Type` parameter in a method or local function with a generic
type parameter when all the arguments corresponding to that parameter are
`typeof(…)` expressions.

## Default severity

Warning

## Description

This rule reports a diagnostic for a `System.Type` parameter of a method or
local function if the method or local function is _always_ invoked with a
`typeof(…)` expression for that parameter. In such cases, the parameter can be
replaced with a generic type parameter `T`, which improves type safety and
readability.

For example, consider the following code:

```csharp
public void PrintTypes()
{
    void Print(Type type)
    {
        Console.WriteLine(type.FullName);
    }

    Print(typeof(string));
    Print(typeof(int));
    ⋮
```

All calls to `Print` use `typeof(…)`. Therefore, you can refactor it using a
generic type parameter:

```csharp
public void PrintTypes()
{
    void Print<T>()
    {
        var type = typeof(T);
        Console.WriteLine(type.FullName);
    }

    Print<string>();
    Print<int>();
    ⋮
```

A parameter is a candidate only if it is a non-optional `System.Type` parameter
passed by value (that is, not `ref`, `out`, or `in`), and the method or local
function is invoked at least once. Each candidate parameter is examined
independently of the other parameters.

> 🚧 **Restriction**
>
> In the Visual Studio IDE, this rule only reports diagnostics for:
>
> - Local functions
> - Private methods
>
> To analyze non-private methods, you must build the solution or run Analyze ➜
> Run Code Analysis.

### Scope of the call sites

This rule examines the invocations in the compilation being analyzed. This rule
does not report a diagnostic for a parameter if any of them passes an argument
other than a `typeof(…)` expression for that parameter. For a method that can
be accessed from other assemblies, the callers in other assemblies are not
examined, and changing the signature of the method is a breaking change for
them.

The code fix updates the invocations in the current solution whose
corresponding argument is a `typeof(…)` expression and that are written in a
supported form. The following callers are not updated, so you must update them
manually:

- Callers in other assemblies that are not in the solution.
- Invocations in the other projects of the solution that pass an argument other
  than a `typeof(…)` expression for the parameter.
- Invocations in the other projects of the solution that are written in an
  unsupported form (see [_Unsupported invocation
  forms_](#unsupported_invocation_forms)).
- Invocations through reflection.

## Excluded Cases

### Types that cannot be type arguments

This rule does **not** report a parameter if any of the corresponding arguments
is a `typeof(…)` expression of a type that cannot be used as a type argument,
because replacing `System.Type` with a type parameter would be invalid. Such
types include:

- Static classes
- `void`
- Pointer types and function pointer types
- Ref structs (e.g., `Span<int>`)
- Unbound generic types (e.g., `List<>`)

```csharp
public static class SomeStaticClass;

// ❌ Skipped — static classes are not allowed as type arguments
Print(typeof(SomeStaticClass));
```

### Method references prevent replacement

This rule does **not** report a diagnostic if the method or local function is
passed as a method group (method reference) to a delegate (e.g.,
`Action<Type>`).

```csharp
void DoAction(Action<Type> action)
{
    ⋮
}

// ❌ Skipped — cannot convert generic method to Action<Type>
DoAction(Print);
```

Replacing `Print(Type)` with a generic method `Print<T>()` would break this
usage, so this rule conservatively does not report a diagnostic in such cases.

<a name="unsupported_invocation_forms"></a>
### Unsupported invocation forms

The code fix rewrites an invocation only if the method or local function is
designated by a simple name (e.g., `Print(…)`), a member access (e.g.,
`obj.Print(…)`), or a conditional member access (e.g., `obj?.Print(…)`). This
rule does **not** report a diagnostic if the method or local function is
invoked in any other form, such as a parenthesized method expression (e.g.,
`(this.Print)(typeof(string))`), because the code fix could not update that
invocation.

### Methods whose signatures cannot be changed

This rule does **not** report a diagnostic for a parameter of a method that is
`virtual`, that overrides another method, or that implements an interface
member, because changing the signature of such a method would break the
relationship with the other methods.

### Methods that the compiler may call implicitly

A method named `Add` that is declared in a type implementing `IEnumerable`, or
an extension method named `Add`, may be called implicitly from a collection
initializer or a collection expression. The code fix cannot rewrite such calls,
so this rule does **not** report a diagnostic for a parameter of such methods.

## Code fix

The code fix will:

- Replace the `Type` parameter with a generic type parameter.
- Insert a local variable declaration `var … = typeof(T);` at the beginning of
  the method or local function.
- Update the invocations in the solution that pass a `typeof(…)` expression and
  are written in a supported form (see [_Unsupported invocation
  forms_](#unsupported_invocation_forms)) to use generic method syntax (e.g.,
  `DoSomething<string>()`).

The new local variable will reuse the original parameter name for consistency.

## Example

### Diagnostic

```csharp
private void DoSomething(Type type)
{
    ⋮
}

public void Invoke()
{
    DoSomething(typeof(string));
}
```

### Code fix

```csharp
private void DoSomething<T>()
{
    var type = typeof(T);
    ⋮
}

public void Invoke()
{
    DoSomething<string>();
}
```

> 🚨 **Remarks**
>
> If the type already contains both `DoSomething(Type)` and `DoSomething<T>()`,
> the code fix first **renames the existing `DoSomething<T>()` method (e.g., to
> `DoSomething_0<T>`) to avoid a name conflict**. Then it replaces the
> `DoSomething(Type)` method with the new generic version using the original
> name (`DoSomething<T>()`). This ensures that call sites referring to
> `DoSomething(Type)` can be safely updated to use the generic method.

[fig-TypeClassParameter]:
  https://maroontress.github.io/StyleChecker/images/TypeClassParameter.png
