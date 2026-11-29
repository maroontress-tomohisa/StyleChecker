namespace StyleChecker.CodeFixes.Refactoring.StaticGenericClass;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

/// <summary>
/// Creates <see cref="RootModel"/> instances from documents.
/// </summary>
public sealed class RootModelFactory
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RootModelFactory"/>
    /// class.
    /// </summary>
    /// <param name="cancellationToken">
    /// The token used to cancel document operations.
    /// </param>
    public RootModelFactory(CancellationToken cancellationToken)
    {
        CancellationToken = cancellationToken;
    }

    private CancellationToken CancellationToken { get; }

    /// <summary>
    /// Gets the syntax root of the specified document.
    /// </summary>
    /// <param name="d">
    /// The document whose syntax root is to be retrieved.
    /// </param>
    /// <returns>
    /// The syntax root, or <see langword="null"/> if it is unavailable.
    /// </returns>
    public async Task<SyntaxNode?> GetSyntaxRootAsync(Document d)
        => await d.GetSyntaxRootAsync(CancellationToken)
            .ConfigureAwait(false);

    /// <summary>
    /// Gets the semantic model of the specified document.
    /// </summary>
    /// <param name="d">
    /// The document whose semantic model is to be retrieved.
    /// </param>
    /// <returns>
    /// The semantic model, or <see langword="null"/> if it is unavailable.
    /// </returns>
    public async Task<SemanticModel?> GetSemanticModelAsync(Document d)
        => await d.GetSemanticModelAsync(CancellationToken)
                .ConfigureAwait(false);

    /// <summary>
    /// Creates a root model for the specified document.
    /// </summary>
    /// <param name="d">
    /// The document to use for creating the root model.
    /// </param>
    /// <returns>
    /// A root model containing the document's syntax root and semantic model,
    /// or <see langword="null"/> if either is unavailable.
    /// </returns>
    public async Task<RootModel?> New(Document d)
    {
        return (await GetSyntaxRootAsync(d) is not {} root
                || await GetSemanticModelAsync(d) is not {} model)
            ? null
            : new RootModel(CancellationToken, root, model);
    }
}
