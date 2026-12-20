namespace StyleChecker.CodeFixes.Refactoring.TypeClassParameter;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Maroontress.Roastery;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Rename;
using StyleChecker.Analyzers;

/// <summary>
/// A kit to create a new solution for refactoring type class parameters.
/// </summary>
/// <param name="solution">
/// The solution.
/// </param>
/// <param name="document">
/// The document.
/// </param>
/// <param name="typeName">
/// The type name such as "T", "T0", "T1", and so on.
/// </param>
/// <param name="chore">
/// The chore.
/// </param>
public sealed class SolutionKit(
    Solution solution,
    Document document,
    string typeName,
    Chore chore)
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SolutionKit"/> class
    /// using the document's project solution.
    /// </summary>
    /// <param name="document">
    /// The document associated with the solution.
    /// </param>
    /// <param name="typeName">
    /// The type name, such as "T", "T0", or "T1".
    /// </param>
    /// <param name="chore">
    /// The chore.
    /// </param>
    public SolutionKit(Document document, string typeName, Chore chore)
        : this(document.Project.Solution, document, typeName, chore)
    {
    }

    /// <summary>
    /// Gets the solution.
    /// </summary>
    private Solution Solution { get; } = solution;

    /// <summary>
    /// Gets the document.
    /// </summary>
    private Document Document { get; } = document;

    /// <summary>
    /// Gets the type name.
    /// </summary>
    private string TypeName { get; } = typeName;

    /// <summary>
    /// Gets the chore.
    /// </summary>
    private Chore Chore { get; } = chore;

    /// <summary>
    /// Gets the new solution where the specified method symbol is renamed and
    /// then the type parameter is added to the method.
    /// </summary>
    /// <param name="symbol">
    /// The method symbol to be renamed to "name_0", "name_1", and so on.
    /// </param>
    /// <param name="name">
    /// The symbol's name.
    /// </param>
    /// <param name="allSymbolNameSet">
    /// The set of all symbol names that have already been used.
    /// </param>
    /// <param name="node">
    /// The parameter syntax node (of a method or a local function).
    /// </param>
    /// <returns>
    /// The renamed solution.
    /// </returns>
    public async Task<Solution?> GetRenamedSolution(
        IMethodSymbol symbol,
        string name,
        ISet<string> allSymbolNameSet,
        ParameterSyntax node)
    {
        if (await GetSemanticModelAsync() is not {} model)
        {
            return null;
        }
        var symbolier = Chore.ToSymbolizer(model);
        if (GetRenamingIndex(allSymbolNameSet, 0, name) is not {} k
            || symbolier.ToSymbol(node) is not {} parameter)
        {
            return null;
        }
        var documentId = Document.Id;
        var options = default(SymbolRenameOptions);
        var newName = $"{name}_{k}";

        /*
            Note:

            SyntaxNode.TrackNodes() and SyntaxNode.GetCurrentNode() do not
            always work before and after a call to Renamer.RenameSymbolAsync()
            (especially not in Visual Studio IDE). Instead, use
            SymbolFinder.FindSimilarSymbols() to track nodes by their
            corresponding symbols.
        */
        var newSolution = await RenameSymbolAsync(symbol, options, newName);
        var projectId = Document.Project.Id;
        if (newSolution.GetProject(projectId) is not {} newProject
            || newProject.Documents
                .FirstOrDefault(d => d.Id == documentId) is not {} newDocument
            || await Chore.GetCompilationAsync(newProject)
                is not {} newCompilation
            || Chore.FindFirstSimilarSymbol(parameter, newCompilation)
                is not {} newParameter
            || newParameter.DeclaringSyntaxReferences
                .Select(async r => await Chore.GetSyntaxAsync(r))
                .FirstOrDefault() is not {} newNode
            || newParameter.ContainingSymbol is not IMethodSymbol newMethod)
        {
            return newSolution;
        }
        var kit = new SolutionKit(newSolution, newDocument, TypeName, Chore);
        return await kit.GetNewSolution(newParameter, newMethod);
    }

    /// <summary>
    /// Gets the new solution where the type parameter is added to the method.
    /// </summary>
    /// <param name="parameterSymbol">
    /// The parameter symbol.
    /// </param>
    /// <param name="methodSymbol">
    /// The method symbol.
    /// </param>
    /// <returns>
    /// The new solution.
    /// </returns>
    public async Task<Solution?> GetNewSolution(
        ISymbol parameterSymbol,
        IMethodSymbol methodSymbol)
    {
        if (await GetSyntaxRootAsync() is not {} root
            || methodSymbol.Parameters
                .WithIndex()
                .Where(p => Symbols.AreEqual(p.Value, parameterSymbol))
                .FirstValue() is not {} parameter)
        {
            return null;
        }
        var index = parameter.Index;
        var allReferences = await FindReferencesAsync(methodSymbol);
        var documentGroups = allReferences.SelectMany(r => r.Locations)
            .GroupBy(w => w.Document);

        if (await GetSemanticModelAsync() is not {} model
            || model.SyntaxTree != root.SyntaxTree)
        {
            return null;
        }
        if (DocumentUpdater.UpdateMainDocument(
            model,
            TypeName,
            Document,
            root,
            methodSymbol,
            index,
            documentGroups) is not {} newRoot)
        {
            return null;
        }
        var workspace = Solution.Workspace;
        var formattedNode = Formatter.Format(
           newRoot,
           Formatter.Annotation,
           workspace,
           workspace.Options);
        var newSolution = Solution.WithDocumentSyntaxRoot(
            Document.Id, formattedNode);
        return await DocumentUpdater.UpdateReferencingDocumentsAsync(
                Document,
                index,
                documentGroups,
                Solution,
                newSolution,
                Chore)
            .ConfigureAwait(false);
    }

    private static int? GetRenamingIndex(
        ISet<string> set, int start, string name)
    {
        if (start < 0)
        {
            return null;
        }
        var all = (start is 0)
            ? Enumerable.Range(1, int.MaxValue)
                .Prepend(0)
            : Enumerable.Range(start, int.MaxValue - start + 1);
        if (all.Select(i => (Index: i, Id: $"{name}_{i}"))
            .Where(s => !set.Contains(s.Id))
            .FirstValue() is not {} p)
        {
            return null;
        }
        var (index, id) = p;
        set.Add(id);
        return index;
    }

    private async Task<SyntaxNode?> GetSyntaxRootAsync()
        => await Chore.GetSyntaxRootAsync(Document);

    private async Task<IEnumerable<ReferencedSymbol>> FindReferencesAsync(
            ISymbol symbol)
        => await Chore.FindReferencesAsync(symbol, Solution);

    private async Task<SemanticModel?> GetSemanticModelAsync()
        => await Chore.GetSemanticModelAsync(Document);

    private async Task<Solution> RenameSymbolAsync(
            ISymbol symbol,
            SymbolRenameOptions options,
            string newName)
        => await Chore.RenameSymbolAsync(Solution, symbol, options, newName);
}
