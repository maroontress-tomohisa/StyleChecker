<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# UninitializedLocalVariable

<div class="horizontal-scroll">

![UninitializedLocalVariable][fig-UninitializedLocalVariable]

</div>

## Summary

Initialize local variables when they are declared.

## Default severity

Warning

## Description

You should assign an initial value to a local variable whenever it is declared.

This rule checks local variable declaration statements. It does not check the
declaration in the initializer of a `for` statement, nor whether the variable
is assigned before it is used.

## Code fix

The code fix is not provided.

## Example

### Diagnostic

```csharp
int foo;
string bar;
```

[fig-UninitializedLocalVariable]:
  https://maroontress.github.io/StyleChecker/images/UninitializedLocalVariable.png
