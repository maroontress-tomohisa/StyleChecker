namespace StyleChecker.CodeFixes.Refactoring;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Rename;
using StyleChecker.Analyzers;

/// <summary>
/// Represents a Chore operation associated with a cancellation token.
/// </summary>
/// <param name="cancelee">
/// The cancellation token.
/// </param>
public sealed class Chore(CancellationToken cancelee)
{
    /// <summary>
    /// Gets the cancellation token.
    /// </summary>
    public CancellationToken Cancelee { get; } = cancelee;

    /// <summary>
    /// Gets the semantic model for the specified document.
    /// </summary>
    /// <param name="document">
    /// The document for which to get the semantic model.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the result being the semantic model or <c>null</c> if it could
    /// not be obtained.
    /// </returns>
    public async Task<SemanticModel?> GetSemanticModelAsync(Document document)
        => await document.GetSemanticModelAsync(Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Renames the specified symbol and updates the solution accordingly.
    /// </summary>
    /// <param name="solution">
    /// The solution containing the symbol to rename.
    /// </param>
    /// <param name="symbol">
    /// The symbol to rename.
    /// </param>
    /// <param name="options">
    /// The options that control symbol renaming.
    /// </param>
    /// <param name="newName">
    /// The new name for the symbol.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the updated solution as its result.
    /// </returns>
    public async Task<Solution> RenameSymbolAsync(
            Solution solution,
            ISymbol symbol,
            SymbolRenameOptions options,
            string newName)
        => await Renamer.RenameSymbolAsync(
                solution, symbol, options, newName, Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Gets the root syntax node for the specified syntax tree.
    /// </summary>
    /// <param name="tree">
    /// The syntax tree for which to get the root node.
    /// </param>
    /// <returns>
    /// The root syntax node of the specified syntax tree.
    /// </returns>
    public SyntaxNode GetRoot(SyntaxTree tree)
        => tree.GetRoot(Cancelee);

    /// <summary>
    /// Gets the syntax root for the specified document.
    /// </summary>
    /// <param name="document">
    /// The document for which to get the syntax root.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the syntax root or <c>null</c> if it could not be obtained.
    /// </returns>
    public async Task<SyntaxNode?> GetSyntaxRootAsync(Document document)
        => await document.GetSyntaxRootAsync(Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Gets the compilation for the specified project.
    /// </summary>
    /// <param name="project">
    /// The project for which to get the compilation.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the compilation or <c>null</c> if it could not be obtained.
    /// </returns>
    public async Task<Compilation?> GetCompilationAsync(Project project)
        => await project.GetCompilationAsync(Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Finds the first symbol in the specified compilation that is similar to
    /// the given symbol.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the symbol.
    /// </typeparam>
    /// <param name="symbol">
    /// The symbol for which to find a similar symbol.
    /// </param>
    /// <param name="compilation">
    /// The compilation in which to search for a similar symbol.
    /// </param>
    /// <returns>
    /// The first similar symbol, or <c>null</c> if no matching symbol is
    /// found.
    /// </returns>
    public T FindFirstSimilarSymbol<T>(T symbol, Compilation compilation)
            where T : ISymbol
        => SymbolFinder.FindSimilarSymbols(symbol, compilation, Cancelee)
            .FirstOrDefault();

    /// <summary>
    /// Finds references to the specified symbol in the given solution.
    /// </summary>
    /// <param name="symbol">
    /// The symbol for which to find references.
    /// </param>
    /// <param name="solution">
    /// The solution to search for references.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the symbols that reference the specified symbol.
    /// </returns>
    public async Task<IEnumerable<ReferencedSymbol>> FindReferencesAsync(
            ISymbol symbol, Solution solution)
        => await SymbolFinder.FindReferencesAsync(symbol, solution, Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Gets the syntax node represented by the specified syntax reference.
    /// </summary>
    /// <param name="reference">
    /// The syntax reference to resolve.
    /// </param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// with the referenced syntax node.
    /// </returns>
    public async Task<SyntaxNode> GetSyntaxAsync(SyntaxReference reference)
        => await reference.GetSyntaxAsync(Cancelee)
            .ConfigureAwait(false);

    /// <summary>
    /// Creates a symbolizer for the specified semantic model.
    /// </summary>
    /// <param name="model">
    /// The semantic model used to resolve symbols.
    /// </param>
    /// <returns>
    /// A symbolizer configured with the specified semantic model.
    /// </returns>
    public Symbolizer ToSymbolizer(SemanticModel model)
        => new Symbolizer(model, Cancelee);
}
