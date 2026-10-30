<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# StinkyBooleanExpression

<div class="horizontal-scroll">

![StinkyBooleanExpression][fig-StinkyBooleanExpression]

</div>

## Summary

Do not use the conditional operator (`?:`) where either the second or third
operand is a `bool` literal (`true` or `false`), resulting in `bool` values.

## Default severity

Warning

## Description

There are some stinky boolean expressions with a conditional operator that can
be replaced with the `&&` (conditional logical AND) or `||` (conditional logical
OR) operator, as follows:

| Conditional expression | Replacement |
| :--- | :--- |
| `(b1 ? b2 : false)` | `b1 && b2` |
| `(b1 ? false : b2)` | `!b1 && b2` |
| `(b1 ? true : b2)`  | `b1 \|\| b2` |
| `(b1 ? b2 : true)`  | `!b1 \|\| b2` |

In these expressions, the type of `b1` and `b2` is `bool`.

Conditional expressions where both the second and third operands are `bool`
literals (e.g., `b ? true : false`) are not covered.

### Throw expression

Conditional expressions where the second or third operand is a
[_throw expression_][ThrowExpression] are not covered, as follows:

```csharp
(b ? true : throw new Exception(…))
```

### Remarks

The [IDE0075][] diagnostic provides the same feature as this analyzer. Its
code fix is available as the _Simplify conditional expression_ refactoring.

## Code fix

The code fix provides an option to replace the conditional operator with the
`&&` or `||` operator. If your IDE offers the "Simplify conditional
expression" fix for IDE0075, you should use it instead.

## Example

### Diagnostic

```csharp
_ = (b1 ? b2 : false);
_ = (b1 ? false : b2);

_ = (b1 ? true : b2);
_ = (b1 ? b2 : true);
```

### Code fix

```csharp
_ = ((b1) && (b2));
_ = (!(b1) && (b2));

_ = ((b1) || (b2));
_ = (!(b1) || (b2));
```

[IDE0075]:
  https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0075
[fig-StinkyBooleanExpression]:
  https://maroontress.github.io/StyleChecker/images/StinkyBooleanExpression.png
[ThrowExpression]:
  https://github.com/dotnet/csharplang/blob/main/proposals/csharp-7.0/throw-expression.md
