<div class="project-logo">StyleChecker</div>
<div id="toc-level" data-values="H2,H3"></div>

# StrayText

<div class="horizontal-scroll">

![StrayText][fig-StrayText]

</div>

## Summary

Text in the [Documentation Comments][microsoft:csharp-documentation-comments]
\[[1](#ref1)\] must be inside an XML element.

## Default severity

Warning

## Description

Documentation comments must not contain top-level text outside an XML element.
Such stray text should be fixed.

For example, the following code appeared in a certain OSS project:

```csharp
/// This class is...
public class DocumentCommentIsNotInsideTag
{
    ⋮
}
```

The author probably missed the `summary` element.

Code like the following also occurs in practice:

```csharp
/// <summary>
/// ...
/// </summary>
/// public
public void TextIsOutsideTag()
{
    ⋮
}
```

The text '`public`' in the documentation comments is outside the tags.
Perhaps the author forgot to delete the text.

## Code fix

The code fix is not provided. Surround the text with the proper tags, or move
the text to the right location.

## Example

### Diagnostic

```csharp
/// Not in the tag.
private void NotInTheTag()
{
}

/// Before the tag.
/// <summary>
/// </summary>
/// After the tag.
private void OutsideTheTag()
{
}

/// <summary>
/// </summary>
/// Between tags.
/// <param name="x">
/// </param>
private void BetweenTags(int x)
{
}
```

## References

<a id="ref1"></a>
[1] [Microsoft, _C# Language Reference_][microsoft:csharp-documentation-comments]

[fig-StrayText]:
  https://maroontress.github.io/StyleChecker/images/StrayText.png
[microsoft:csharp-documentation-comments]:
  https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/documentation-comments
