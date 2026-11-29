namespace StyleChecker.CodeFixes.Refactoring.StaticGenericClass;

using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Provides access to a syntax root and its semantic model.
/// </summary>
public sealed class RootModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RootModel"/> class.
    /// </summary>
    /// <param name="cancellationToken">
    /// The token used to cancel semantic operations.
    /// </param>
    /// <param name="root">
    /// The syntax root associated with the model.
    /// </param>
    /// <param name="model">
    /// The semantic model associated with the syntax root.
    /// </param>
    public RootModel(
        CancellationToken cancellationToken,
        SyntaxNode root,
        SemanticModel model)
    {
        CancellationToken = cancellationToken;
        Root = root;
        Model = model;
    }

    /// <summary>
    /// Gets the syntax root supplied to this model.
    /// </summary>
    public SyntaxNode Root { get; }

    /// <summary>
    /// Gets the semantic model supplied to this model.
    /// </summary>
    public SemanticModel Model { get; }

    private CancellationToken CancellationToken { get; }

    /// <summary>
    /// Gets the root node of the model's syntax tree.
    /// </summary>
    /// <returns>
    /// The root syntax node.
    /// </returns>
    public SyntaxNode GetModelRoot()
        => Model.SyntaxTree.GetRoot(CancellationToken);

    /// <summary>
    /// Gets the symbol associated with a member access expression.
    /// </summary>
    /// <param name="s">
    /// The member access expression to resolve.
    /// </param>
    /// <returns>
    /// The resolved symbol, or <see langword="null"/> if no symbol was found.
    /// </returns>
    public ISymbol? GetSymbol(MemberAccessExpressionSyntax s)
        => Model.GetSymbolInfo(s, CancellationToken).Symbol;

    /// <summary>
    /// Finds a syntax node within the root node.
    /// </summary>
    /// <param name="span">
    /// The text span to locate.
    /// </param>
    /// <returns>
    /// The syntax node contained by the specified text span.
    /// </returns>
    public SyntaxNode FindNode(TextSpan span)
        => Root.FindNode(span);
}
