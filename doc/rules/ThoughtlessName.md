<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# ThoughtlessName

<div class="horizontal-scroll">

![ThoughtlessName][fig-ThoughtlessName]

</div>

## Summary

Avoid giving thoughtless names to local variables and parameters.

## Default severity

Warning

## Description

Choose a good name for each local variable and parameter. A name must not be as
thoughtless as those commonly seen in sample code. This rule reports the
following cases:

- The identifier of local variables and parameters must not be an acronym of
  the type name if it is composed of two letters or more. For example, use `b`
  or `builder` for the identifier whose type is `StringBuilder`, rather than
  `sb`.
- Hungarian notation must not be used. For example, do not use `int iResult`.
  Note that this rule detects only the prefix that consists of the first
  letter of the keyword of a built-in type (the first two letters for `sbyte`,
  `ushort`, `uint`, `ulong`, and `nuint`), such as `i` for `int`, followed by
  an uppercase letter.
- The identifiers specified with the configuration file `StyleChecker.xml` must
  not be used.

### Target parameters

This analyzer inspects parameters declared in various contexts, including:

- Method parameters
- Constructor parameters
- Local function parameters
- Lambda expression and anonymous method parameters

### Disallowed identifiers

You can specify the identifiers that must not be used with the configuration
file `StyleChecker.xml`. For example, if you would like to make sure that
`flag` and `flags` are not used for identifiers, edit the `StyleChecker.xml`
file as follows:

```xml
<?xml version="1.0" encoding="utf-8" ?>
<config xmlns="https://maroontress.com/StyleChecker/config.v1">
  ⋮
  <ThoughtlessName>
    <disallow id="flag"/>
    <disallow id="flags"/>
  </ThoughtlessName>
  ⋮
</config>
```

The `ThoughtlessName` element can have zero or more `disallow` child elements.
The `id` attribute of a `disallow` element specifies an identifier that must
not be used.

## Code fix

The code fix is not provided.

## Example

### Diagnostic

```csharp
public void Method(Stream inputStream, StringBuilder sb)
{
    var br = new BinaryReader(inputStream);
    var iResult = "hello".IndexOf('e');
    ⋮
```

## See also

- [_General Naming Conventions_][general-naming-conventions]
  \[[1](#ref1)\]

  > ### Word Choice
  >
  > - ✓ DO NOT use Hungarian notation.
  >
  > ### Using Abbreviations and Acronyms
  >
  > - X DO NOT use abbreviations or contractions as part of identifier names.
  >   For example, use `GetWindow` rather than `GetWin`.
  > - X DO NOT use any acronyms that are not widely accepted, and even if
  >   they are, only when necessary.

## References

<a id="ref1"></a>
[1] [Microsoft, _.NET Framework Design Guidelines_][framework-design-guidelines-microsoft]

[framework-design-guidelines-microsoft]:
  https://docs.microsoft.com/en-us/dotnet/standard/design-guidelines/
[general-naming-conventions]:
  https://docs.microsoft.com/en-us/dotnet/standard/design-guidelines/general-naming-conventions
[fig-ThoughtlessName]:
  https://maroontress.github.io/StyleChecker/images/ThoughtlessName.png
