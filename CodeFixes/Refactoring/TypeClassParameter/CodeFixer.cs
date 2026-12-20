namespace StyleChecker.CodeFixes.Refactoring.TypeClassParameter;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using StyleChecker.Analyzers;
using StyleChecker.Analyzers.Refactoring.TypeClassParameter;
using StyleChecker.CodeFixes;
using R = Resources;

/// <summary>
/// TypeClassParameter CodeFix provider.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CodeFixer))]
[Shared]
public sealed class CodeFixer : AbstractCodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds
        => [Analyzer.DiagnosticId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var localize = Localizers.Of<R>(R.ResourceManager);
        var title = localize(nameof(R.FixTitle))
            .ToString(CompilerCulture);

        var document = context.Document;
        var chore = new Chore(context.CancellationToken);
        if (await chore.GetSyntaxRootAsync(document) is not {} root)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var diagnosticSpan = diagnostic.Location.SourceSpan;
        if (root.FindNodeOfType<ParameterSyntax>(diagnosticSpan)
            is not {} node)
        {
            return;
        }

        var action = CodeAction.Create(
            title: title,
            createChangedSolution: c => Replace(document, node, c),
            equivalenceKey: title);
        context.RegisterCodeFix(action, diagnostic);
    }

    private static async Task<Solution> Replace(
        Document document,
        ParameterSyntax node,
        CancellationToken cancellationToken)
    {
        var chore = new Chore(cancellationToken);
        var solution = await Replace(document, node, chore)
            .ConfigureAwait(false);
        return solution ?? document.Project.Solution;
    }

    private static async Task<Solution?> Replace(
        Document document, ParameterSyntax node, Chore chore)
    {
        var root = chore.GetRoot(node.SyntaxTree);
        if (await chore.GetSemanticModelAsync(document) is not {} model)
        {
            return null;
        }
        var symbolizer = chore.ToSymbolizer(model);
        if (symbolizer.ToSymbol(node) is not {} parameterSymbol
            || parameterSymbol.ContainingSymbol
                is not IMethodSymbol methodSymbol
            || node.Parent is not {} parent)
        {
            return null;
        }
        /*
            The kind of symbols to look up could be restricted to several
            types, but for safety, it is not restricted.
        */
        var allSymbols = model.LookupSymbols(parent.SpanStart)
            .Select(s => s.Name);
        var symbolNameSet = new HashSet<string>(allSymbols);
        if (GetTypeName(symbolNameSet) is not {} typeName)
        {
            return null;
        }
        var kit = new SolutionKit(document, typeName, chore);
        var name = methodSymbol.Name;
        var maybeNamesake = GetNamesakes(name, methodSymbol, parameterSymbol)
            .FirstOrDefault();
        return maybeNamesake is {} namesake
            ? await kit.GetRenamedSolution(namesake, name, symbolNameSet, node)
            : await kit.GetNewSolution(parameterSymbol, methodSymbol);
    }

    private static IEnumerable<IMethodSymbol> GetNamesakes(
        string name, IMethodSymbol method, ISymbol parameter)
    {
        if (method.ContainingSymbol is not INamedTypeSymbol namedType)
        {
            return [];
        }
        var newTypeParameterLength = method.TypeParameters.Length + 1;
        var newParameters = method.Parameters
            .Where(p => !Symbols.AreEqual(p, parameter));
        return namedType.GetMembers()
            .OfType<IMethodSymbol>()
            .Where(m => m.Name == name
                && m.TypeParameters.Length == newTypeParameterLength
                && IsSameTypes(m.Parameters, newParameters));
    }

    private static string? GetTypeName(ISet<string> set)
    {
        var name = "T";
        var all = Enumerable.Range(1, int.MaxValue)
            .Prepend(0)
            .Select(i => $"{name}{i}")
            .Prepend(name)
            .FirstOrDefault(n => !set.Contains(n));
        if (all is not {} found)
        {
            return null;
        }
        set.Add(found);
        return found;
    }

    private static bool IsSameTypes(
        IEnumerable<IParameterSymbol> p1, IEnumerable<IParameterSymbol> p2)
    {
        static ITypeSymbol ToType(IParameterSymbol s) => s.Type;

        static IReadOnlyList<ITypeSymbol> ToList(
                IEnumerable<IParameterSymbol> p)
            => [.. p.Select(ToType)];

        var t1 = ToList(p1);
        var t2 = ToList(p2);
        var n = t1.Count;
        return n == t2.Count
            && Enumerable.Range(0, n)
                .All(k => Symbols.AreEqual(t1[k], t2[k]));
    }
}
