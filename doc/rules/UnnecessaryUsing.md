<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# UnnecessaryUsing

<div class="horizontal-scroll">

![UnnecessaryUsing][fig-UnnecessaryUsing]

</div>

## Summary

Unnecessary `using` statements must be removed.

## Default severity

Warning

## Description

[StringReader][system.io.stringreader],
[StringWriter][system.io.stringwriter],
[MemoryStream][system.io.memorystream],
[UnmanagedMemoryStream][system.io.unmanagedmemorystream], and
[UnmanagedMemoryAccessor][system.io.unmanagedmemoryaccessor]
implement [IDisposable][system.idisposable] but dispose of nothing.
See the note of these types in \[[1](#ref1)\], which states:

> **Note**
>
> This type implements the `IDisposable` interface, but does not actually
> have any resources to dispose. This means that disposing it by directly
> calling `Dispose()` or by using a language construct such as `using`
> (in C#) or `Using` (in Visual Basic) is not necessary.

So, creating an instance of these classes with `using` statements doesn't make
sense. You should create them without `using` statements.

This rule reports only when a `using` statement has a variable declaration
containing an eligible initializer; it does not analyze expression-form
statements such as `using (s)`.

This analyzer does not check _using declarations_ (e.g., `using var s = new
MemoryStream();`), which were introduced in C# 8.0. To convert a `using`
statement into a using declaration, which avoids deep nesting, use the
[IDE0063][] diagnostic.

### Remarks

This makes a difference only if the instance is referenced outside the `using`
statement (e.g., it is returned or assigned to a field). For example, the
following code returns a stream that has already been disposed of, so reading
from or writing to the returned stream throws `ObjectDisposedException`:

```csharp
using System.IO;

public class Main
{
    public Stream ReturnDisposedStream()
    {
        using (var s = new MemoryStream())
        {
            return s;
        }
    }
}
```

After applying the code fix, the stream is no longer disposed of when the
method returns, so the same operations on the returned stream succeed:

```csharp
using System.IO;

public class Main
{
    public Stream ReturnDisposedStream()
    {
        {
            var s = new MemoryStream();
            {
                return s;
            }
        }
    }
}
```

In other words, code that was supposed to throw `ObjectDisposedException` no
longer throws it. Such code is almost always a bug, and the code fix turns it
into code that works, but you should check the behavior when you apply the code
fix to code that lets the instance escape.

## Code fix

The code fix provides an option to eliminate the unnecessary resource
declarations from `using` statements. Declarations of other resources in the
same `using` statement are left as they are.

## Example

### Diagnostic

```csharp
using System.IO;

public class Main
{
    public void Method()
    {
        using (var s = new MemoryStream())
        {
            ⋮
        }
    }
}
```

### Code fix

```csharp
using System.IO;

public class Main
{
    public void Method()
    {
        {
            var s = new MemoryStream();
            {
                ⋮
            }
        }
    }
}
```

## References

<a id="ref1"></a>
[1] [Microsoft, _.NET API Browser_][dot-net-api-browser-microsoft]

[dot-net-api-browser-microsoft]:
  https://docs.microsoft.com/en-us/dotnet/api/
[system.io.memorystream]:
  https://docs.microsoft.com/en-us/dotnet/api/system.io.memorystream?view=netstandard-1.0
[system.io.unmanagedmemorystream]:
  https://docs.microsoft.com/en-us/dotnet/api/system.io.unmanagedmemorystream?view=netstandard-2.0
[system.io.unmanagedmemoryaccessor]:
  https://docs.microsoft.com/en-us/dotnet/api/system.io.unmanagedmemoryaccessor?view=netstandard-2.0
[system.io.stringreader]:
  https://docs.microsoft.com/en-us/dotnet/api/system.io.stringreader?view=netstandard-1.0
[system.io.stringwriter]:
  https://docs.microsoft.com/en-us/dotnet/api/system.io.stringwriter?view=netstandard-1.0
[system.idisposable]:
  https://docs.microsoft.com/en-us/dotnet/api/system.idisposable?view=netstandard-1.0
[fig-UnnecessaryUsing]:
  https://maroontress.github.io/StyleChecker/images/UnnecessaryUsing.png
[IDE0063]:
  https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0063
