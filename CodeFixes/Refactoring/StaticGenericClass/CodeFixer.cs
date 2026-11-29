namespace StyleChecker.CodeFixes.Refactoring.StaticGenericClass;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Maroontress.Roastery;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using StyleChecker.Analyzers;
using StyleChecker.Analyzers.Refactoring.StaticGenericClass;
using StyleChecker.CodeFixes;
using R = Resources;

/// <summary>
/// StaticGenericClass CodeFix provider.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CodeFixer))]
[Shared]
public sealed class CodeFixer : AbstractCodeFixProvider
{
    private const string TypeparamName = "typeparam";

    private const string SldcPrefix = "/// ";

    private const string SldcExteriorSuffix = "///";

    private const SyntaxKind MldcTriviaKind
        = SyntaxKind.MultiLineDocumentationCommentTrivia;

    private const SyntaxKind SldcTriviaKind
        = SyntaxKind.SingleLineDocumentationCommentTrivia;

    private const SyntaxKind DceTriviaKind
        = SyntaxKind.DocumentationCommentExteriorTrivia;

    private static readonly XmlTextSyntax XmlEol
        = SyntaxFactory.XmlText(
            SyntaxFactory.XmlTextNewLine(Platforms.NewLine(), false));

    private static readonly XmlTextSyntax XmlSldcPrefix
        = SyntaxFactory.XmlText(SldcPrefix);

    private static readonly IReadOnlyDictionary<SyntaxKind, CommentKit>
        CommentKitMap = new Dictionary<SyntaxKind, CommentKit>()
        {
            [SldcTriviaKind] = NewSldcLeadingTrivia,
            [MldcTriviaKind] = NewMldcLeadingTrivia,
            [default] = NewLeadingTriviaFromScratch,
        };

    private delegate SyntaxTriviaList CommentKit(
        SyntaxToken token,
        IEnumerable<XmlElementSyntax> documentComments);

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

        if (await context.Document
            .GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false) is not {} root)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var diagnosticSpan = diagnostic.Location.SourceSpan;

        var token = root.FindToken(diagnosticSpan.Start);
        if (token.Parent is not ClassDeclarationSyntax node)
        {
            return;
        }

        var action = CodeAction.Create(
            title: title,
            createChangedSolution: c => Move(context.Document, node, c),
            equivalenceKey: title);
        context.RegisterCodeFix(action, diagnostic);
    }

    private static IEnumerable<XmlElementSyntax> GetTypeParamComments(
        SyntaxNode node)
    {
        return node.GetFirstToken()
            .LeadingTrivia
            .Where(t => t.IsKindOneOf(SldcTriviaKind, MldcTriviaKind))
            .Select(t => t.GetStructure())
            .FilterNonNullReference()
            .SelectMany(n => n.DescendantNodes())
            .OfType<XmlElementSyntax>()
            .Where(n => n.StartTag.Name.LocalName.Text == TypeparamName);
    }

    private static string BestIndentOfMldc(StructuredTriviaSyntax node)
    {
        return node.DescendantTokens()
            .SelectMany(token => token.LeadingTrivia)
            .Where(trivia => trivia.IsKind(DceTriviaKind))
            .OrderByDescending(trivia => trivia.Span.Length)
            .Select(trivia => trivia.ToString())
            .FirstOrDefault() ?? "";
    }

    private static IEnumerable<XmlElementSyntax> PureExteriorTrivia(
        IEnumerable<XmlElementSyntax> documentComments,
        SyntaxTrivia newDceTrivia)
    {
        SyntaxToken ToNewToken(SyntaxToken token)
            => token.WithLeadingTrivia(token.LeadingTrivia
                .Select(t => t.IsKind(DceTriviaKind) ? newDceTrivia : t)
                .ToList());

        XmlElementSyntax NewComment(XmlElementSyntax c)
        {
            var p = c.WithLeadingTrivia(c.GetLeadingTrivia()
                .Where(t => !t.IsKind(DceTriviaKind))
                .ToList());

            var changeSet = p.DescendantTokens()
                .Where(token => token.LeadingTrivia
                    .Any(t => t.IsKind(DceTriviaKind)))
                .ToDictionary(token => token, ToNewToken);

            return p.ReplaceTokens(
                changeSet.Keys, (original, token) => changeSet[original]);
        }
        return documentComments.Select(NewComment);
    }

    private static MethodDeclarationSyntax AddTypeParamComment(
        MethodDeclarationSyntax newMethod,
        IEnumerable<XmlElementSyntax> documentComments)
    {
        var oldFirstToken = newMethod.GetFirstToken();
        var oldLeadingTrivia = oldFirstToken.LeadingTrivia;
        var kind = oldLeadingTrivia.Select(t => t.Kind())
            .Where(k => k is SldcTriviaKind || k is MldcTriviaKind)
            .FirstOrDefault();
        var newLeadingTrivia
            = CommentKitMap[kind](oldFirstToken, documentComments);
        var newFirstToken = oldFirstToken.WithLeadingTrivia(newLeadingTrivia);
        return newMethod.ReplaceToken(oldFirstToken, newFirstToken);
    }

    private static SyntaxTriviaList NewMldcLeadingTrivia(
        SyntaxToken oldFirstToken,
        IEnumerable<XmlElementSyntax> documentComments)
    {
        IEnumerable<SyntaxNode>
            NewNodeList(StructuredTriviaSyntax structureNode)
        {
            var indent = BestIndentOfMldc(structureNode);
            var n = indent.Length;
            var exteriorString = n > 0 && indent[n - 1] is not ' '
                ? indent + " "
                : indent;
            var exterior = SyntaxFactory.XmlText(exteriorString);
            var pureComments = PureExteriorTrivia(
                documentComments,
                SyntaxFactory.DocumentationCommentExterior(indent));
            return pureComments.SelectMany(
                    c => new XmlNodeSyntax[] { exterior, c, XmlEol })
                .ToList();
        }
        return NewDocumentCommentLeadingTrivia(
            oldFirstToken, MldcTriviaKind, NewNodeList);
    }

    private static string Indent(int width)
    {
        return new string(' ', width);
    }

    private static SyntaxTriviaList NewSldcLeadingTrivia(
        SyntaxToken oldFirstToken,
        IEnumerable<XmlElementSyntax> documentComments)
    {
        var indentWidth = oldFirstToken.GetLocation()
            .GetLineSpan()
            .StartLinePosition
            .Character;
        var indentString = Indent(indentWidth);
        var exteriorString = indentString + SldcPrefix;
        var exterior = SyntaxFactory.XmlText(exteriorString);
        var newDceTrivia = indentString + SldcExteriorSuffix;

        IEnumerable<SyntaxNode> NewNodeList()
        {
            var pureComments = PureExteriorTrivia(
                documentComments,
                SyntaxFactory.DocumentationCommentExterior(newDceTrivia));
            return pureComments.SelectMany(
                    c => new XmlNodeSyntax[] { exterior, c, XmlEol })
                .ToList();
        }
        return NewDocumentCommentLeadingTrivia(
            oldFirstToken, SldcTriviaKind, s => NewNodeList());
    }

    private static SyntaxTriviaList NewDocumentCommentLeadingTrivia(
        SyntaxToken oldFirstToken,
        SyntaxKind kind,
        Func<StructuredTriviaSyntax, IEnumerable<SyntaxNode>> nodeList)
    {
        var oldLeadingTrivia = oldFirstToken.LeadingTrivia;
        if (oldLeadingTrivia.Where(t => t.IsKind(kind))
                .FirstValue() is not {} triviaNode
            || triviaNode.GetStructure() is not StructuredTriviaSyntax node
            || node.DescendantNodes()
                .LastOrDefault() is not {} end)
        {
            return oldLeadingTrivia;
        }
        var newNode = node.InsertNodesAfter(end, nodeList(node));
        var newTriviaNode = SyntaxFactory.Trivia(newNode);
        return oldLeadingTrivia.Replace(triviaNode, newTriviaNode);
    }

    private static SyntaxTriviaList NewLeadingTriviaFromScratch(
        SyntaxToken oldFirstToken,
        IEnumerable<XmlElementSyntax> documentComments)
    {
        var oldLeadingTrivia = oldFirstToken.LeadingTrivia;
        var indentWidth = oldFirstToken.GetLocation()
            .GetLineSpan()
            .StartLinePosition
            .Character;
        var indentString = Indent(indentWidth);
        var exteriorString = indentString + SldcPrefix;
        var exterior = SyntaxFactory.XmlText(exteriorString);
        var newDceTrivia = indentString + SldcExteriorSuffix;
        var pureComments = PureExteriorTrivia(
            documentComments,
            SyntaxFactory.DocumentationCommentExterior(newDceTrivia));
        var list = pureComments.SelectMany(
                c => new XmlNodeSyntax[] { exterior, c, XmlEol })
            .ToList();
        list[0] = XmlSldcPrefix;
        var triviaSyntax = SyntaxFactory.DocumentationCommentTrivia(
            SldcTriviaKind, [.. list]);
        return oldLeadingTrivia.Add(SyntaxFactory.Trivia(triviaSyntax));
    }

    private static ClassDeclarationSyntax
        RemoveTypeParamComment(ClassDeclarationSyntax node)
    {
        static (SyntaxTrivia Node, StructuredTriviaSyntax Trivia)?
                ToTuple(SyntaxTrivia triviaNode)
            => triviaNode.GetStructure() is not StructuredTriviaSyntax trivia
                ? null
                : (triviaNode, trivia);

        static SyntaxTriviaList ToNewLeadingTrivia(
            SyntaxTrivia triviaNode,
            StructuredTriviaSyntax trivia,
            SyntaxTriviaList leadingTrivia)
        {
            var list = trivia.DescendantNodes()
                .OfType<XmlElementSyntax>()
                .Where(n => n.StartTag.Name.LocalName.Text
                    is TypeparamName)
                .ToList();
            if (trivia.RemoveNodes(list, SyntaxRemoveOptions.KeepEndOfLine)
                is not {} newTrivia)
            {
                return leadingTrivia.Remove(triviaNode);
            }
            var newTriviaNode = SyntaxFactory.Trivia(newTrivia);
            return leadingTrivia.Replace(triviaNode, newTriviaNode);
        }

        var firstToken = node.GetFirstToken();
        var leadingTrivia = firstToken.LeadingTrivia;
        var newLeadingTrivia = leadingTrivia;
        var targetTrivias = leadingTrivia.Where(
                t => t.IsKindOneOf(SldcTriviaKind, MldcTriviaKind))
            .Select(ToTuple)
            .FilterNonNullValue()
            .ToList();
        foreach (var (triviaNode, trivia) in targetTrivias)
        {
            newLeadingTrivia = ToNewLeadingTrivia(
                triviaNode, trivia, newLeadingTrivia);
        }
        var newFirstToken = firstToken.WithLeadingTrivia(newLeadingTrivia)
            .WithAdditionalAnnotations(Formatter.Annotation);
        return node.ReplaceToken(firstToken, newFirstToken);
    }

    private static async Task<Solution> Move(
        Document document,
        ClassDeclarationSyntax node,
        CancellationToken cancellationToken)
    {
        static Func<MethodDeclarationSyntax, MethodDeclarationSyntax>
                NewToNewMethod(
            TypeParameterListSyntax baseTypeParameters,
            SyntaxList<TypeParameterConstraintClauseSyntax> baseConstraints,
            IReadOnlyList<XmlElementSyntax> documentComments)
        {
            return method =>
            {
                var typeParameterList = method.TypeParameterList;
                var newTypeParameterList = typeParameterList is null
                    ? baseTypeParameters
                    : baseTypeParameters.AddParameters(
                        [.. typeParameterList.Parameters]);

                var constraintClauses = method.ConstraintClauses;
                var newConstraintClauses
                    = baseConstraints.AddRange(constraintClauses);

                var newParameterList = method.ParameterList
                    .WithoutTrailingTrivia()
                    .WithAdditionalAnnotations(Formatter.Annotation);

                var m = method.WithTypeParameterList(newTypeParameterList)
                    .WithParameterList(newParameterList)
                    .WithConstraintClauses(newConstraintClauses);
                var newMethod = documentComments.Count > 0
                    ? AddTypeParamComment(m, documentComments)
                    : m;
                return newMethod;
            };
        }

        var solution = document.Project
            .Solution;
        if (await document.GetSyntaxRootAsync(cancellationToken)
                .ConfigureAwait(false) is not {} root
            || await document.GetSemanticModelAsync(cancellationToken)
                .ConfigureAwait(false) is not {} model
            || model.GetDeclaredSymbol(node, cancellationToken)
                is not {} symbol)
        {
            return solution;
        }

        async Task<SyntaxToken> GetNewUniqueId(SyntaxToken original)
        {
            var baseText = original.ValueText;
            var id = original;
            var count = 0;
            for (;;)
            {
                var all = await SymbolFinder.FindDeclarationsAsync(
                        document.Project,
                        id.ValueText,
                        false,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (all.All(s => Symbols.AreEqual(s, symbol)))
                {
                    return id.WithAdditionalAnnotations(Formatter.Annotation);
                }
                ++count;
                id = SyntaxFactory.Identifier(baseText + "_" + count);
            }
        }

        var newIdentifier = await GetNewUniqueId(node.Identifier)
            .ConfigureAwait(false);
        var allReferences = await SymbolFinder.FindReferencesAsync(
                symbol, solution, cancellationToken)
            .ConfigureAwait(false);
        var documentGroups = allReferences.SelectMany(r => r.Locations)
            .GroupBy(w => w.Document);
        var changeMap = new Dictionary<SyntaxNode, SyntaxNode>();
        root = root.TrackNodes(node);
        var rootModel = new RootModel(cancellationToken, root, model);
        UpdateMainDocument(
            changeMap,
            document,
            rootModel,
            newIdentifier,
            documentGroups);
        root = root.ReplaceNodes(
            changeMap.Keys, (original, n) => changeMap[original]);

        if (root.GetCurrentNode(node) is not {} currentNode)
        {
            return solution;
        }
        var childNodes = currentNode.ChildNodes();
        var typeParameters = childNodes.OfType<TypeParameterListSyntax>()
            .First()
            .WithoutTrivia();
        var constraintClauseList
                = childNodes.OfType<TypeParameterConstraintClauseSyntax>()
            .Select(n => n.WithAdditionalAnnotations(Formatter.Annotation));
        var constraintClauses
            = new SyntaxList<TypeParameterConstraintClauseSyntax>(
                constraintClauseList);
        var documentComments = GetTypeParamComments(currentNode).ToList();
        var toNewMethod = NewToNewMethod(
            typeParameters, constraintClauses, documentComments);
        var methodList = childNodes.Where(
                n => n.IsKind(SyntaxKind.MethodDeclaration))
            .OfType<MethodDeclarationSyntax>()
            .ToList();
        foreach (var m in methodList)
        {
            changeMap[m] = toNewMethod(m);
        }

        var empty = Array.Empty<TypeParameterConstraintClauseSyntax>();
        var emptyClause
            = new SyntaxList<TypeParameterConstraintClauseSyntax>(empty);
        var fixedNode = currentNode.ReplaceNodes(
                changeMap.Keys, (original, n) => changeMap[original])
            .WithTypeParameterList(null)
            .WithIdentifier(newIdentifier)
            .WithConstraintClauses(emptyClause);
        var newNode = documentComments.Count > 0
            ? RemoveTypeParamComment(fixedNode)
            : fixedNode;

        var workspace = solution.Workspace;
        var formattedNode = Formatter.Format(
           newNode,
           Formatter.Annotation,
           workspace,
           workspace.Options,
           cancellationToken);
        var newRoot = root.ReplaceNode(currentNode, formattedNode);
        solution = solution.WithDocumentSyntaxRoot(document.Id, newRoot);
        solution = await UpdateReferencingDocumentsAsync(
                document,
                documentGroups,
                newIdentifier,
                solution,
                cancellationToken)
            .ConfigureAwait(false);
        var documentIds = documentGroups.Select(g => g.Key.Id)
            .Append(document.Id)
            .Distinct();
        foreach (var id in documentIds)
        {
            if (solution.GetDocument(id) is not {} changedDocument)
            {
                continue;
            }
            solution = changedDocument.Project.Solution;
        }
        return solution;
    }

    private static void UpdateMainDocument(
        Dictionary<SyntaxNode, SyntaxNode> changeMap,
        Document document,
        RootModel rootModel,
        SyntaxToken newNameToken,
        IEnumerable<IGrouping<Document, ReferenceLocation>> documentGroups)
    {
        if (documentGroups.FirstOrDefault(g => g.Key.Equals(document))
            is not {} mainDocumentGroup)
        {
            return;
        }
        UpdateReferences(
            changeMap,
            rootModel,
            newNameToken,
            mainDocumentGroup);
    }

    private static void UpdateReferences(
        Dictionary<SyntaxNode, SyntaxNode> changeMap,
        RootModel rootModel,
        SyntaxToken newNameToken,
        IEnumerable<ReferenceLocation> references)
    {
        var semanticRoot = rootModel.GetModelRoot();
        /*
            - `rootModel.Model`: The semantic model corresponding to the
              original syntax tree
            - `rootModel.Root`: The syntax tree containing the replacement
              targets, used to retrieve nodes for registration in `changeMap`
            - `semanticRoot`: The original syntax tree corresponding to
              `model`, used to inspect methods and types

            ### Why separate them?

            A `SemanticModel` corresponds to a specific `SyntaxTree`. Nodes
            passed to methods such as `GetSymbolInfo` must generally belong to
            that syntax tree. Even if the text is identical, nodes from a
            different syntax tree cannot be used.

            The calling `Move` method, however, performs the following
            operation:

            ```csharp
            root = root.TrackNodes(node);
            ```

            This creates a new root with tracking annotations. Although the
            source text remains unchanged, it must be distinguished from the
            syntax tree referenced by the original model.

            ### How they are used in this process

            ```csharp
            var semanticRoot = model.SyntaxTree.GetRoot(cancellationToken);
            ```

            The `n` and `access` nodes obtained from this tree are used for
            semantic analysis.

            In contrast, the replacement targets are retrieved from `root` as
            the nodes at the corresponding locations.

            ```csharp
            var className = root.FindNode(n.Span);
            var methodName = root.FindNode(access.Name.Span);
            ```

            By using these nodes as keys in `changeMap`, the subsequent
            `root.ReplaceNodes(...)` call replaces the correct nodes.

            In short, the original tree is used to analyze semantics, and the
            target tree is used for replacement.

            This `Span`-based matching assumes that the target positions have
            not changed in either tree. It works here because `TrackNodes` does
            not change the source text, but it cannot be used unchanged if an
            earlier edit changes the text length.
        */
        var nodes = references.Select(
                w => semanticRoot.FindNode(w.Location.SourceSpan))
            .OfType<GenericNameSyntax>();
        var id = SyntaxFactory.IdentifierName(newNameToken);
        foreach (var n in nodes)
        {
            var className = rootModel.FindNode(n.Span);
            changeMap[className] = id.WithTriviaFrom(className);
            /*
                `n` is the `GenericNameSyntax` corresponding to the class name,
                such as `C<string>`. Regardless of whether a namespace
                qualifier is present, we need to obtain the member access for
                the method.

                - Without a namespace qualifier: `C<string>.Method(...)`
                - With a namespace qualifier: `Namespace.C<string>.Method(...)`

                ### 1. Without a namespace qualifier

                The syntax tree relationships are as follows:

                ```plaintext
                MemberAccessExpression <- n.Parent
                ├─ Expression: C<string> <- n
                └─ Name: Method
                ```

                In this case, `n.Parent` is already the desired
                `C<string>.Method`.

                ### 2. With a namespace qualifier

                In this case, the member accesses are nested, and the syntax
                tree relationships are as follows:

                ```plaintext
                MemberAccessExpression <- This is the desired access
                ├─ Expression:
                │  MemberAccessExpression <- n.Parent
                │  ├─ Expression: Namespace
                │  └─ Name: C<string> <- n
                └─ Name: Method
                ```

                In this case, `n.Parent.Parent` is the desired
                `Namespace.C<string>.Method`.

                The initial `n.Parent` is not access to the method; it is
                `Namespace.C<string>`.
            */
            var access = n.Parent as MemberAccessExpressionSyntax;
            if (access?.Name == n)
            {
                access = access.Parent as MemberAccessExpressionSyntax;
            }
            if (access is null
                || rootModel.GetSymbol(access) is not IMethodSymbol method)
            {
                continue;
            }
            /*
                This determines whether the type arguments are explicitly
                specified at the call site.

                | Call syntax                  | `access.Name` type                   |
                | :---                         | :---                                 |
                | `C<string>.Method<int>(...)` | `GenericNameSyntax` (`Method<int>`)  |
                | `C<string>.Method(...)`      | `IdentifierNameSyntax` (`Method`)    |

                ### Why the syntax is checked instead of `method`

                `IMethodSymbol` represents the meaning of a method and contains
                both explicitly specified and inferred type arguments. For
                example, if the method is `Method<U>(U value)`,
                `method.TypeArguments` is `int` in both of the following calls:

                ```csharp
                // Explicit
                C<string>.Method<int>(42);

                // Inferred
                C<string>.Method(42);
                ```

                Therefore, `method.IsGenericMethod` and `method.TypeArguments`
                cannot distinguish whether the type arguments were written in
                the source.

                ### Purpose of this branch

                - If type arguments are explicit: reuse the existing
                  `TypeArgumentList.Arguments`.
                - If type arguments are not explicit: generate syntax for the
                  inferred types from `method.TypeArguments`. The result is
                  empty for a non-generic method.

                It would also be possible to generate everything from
                `method.TypeArguments`, but reusing the existing syntax
                preserves the original notation, such as type aliases and
                comments.

                This branch does not check whether the method is generic; it
                checks whether reusable syntax for explicitly specified type
                arguments exists.
            */
            var methodTypeArguments = access.Name is GenericNameSyntax generic
                ? generic.TypeArgumentList.Arguments
                : SyntaxFactory.SeparatedList(method.TypeArguments.Select(
                    t => SyntaxFactory.ParseTypeName(t.ToDisplayString(
                            SymbolDisplayFormat.FullyQualifiedFormat))
                        .WithAdditionalAnnotations(Simplifier.Annotation)));
            var typeArguments = n.TypeArgumentList.Arguments
                .AddRange(methodTypeArguments);
            var methodName = rootModel.FindNode(access.Name.Span);
            /*
                Mark simplification targets with `Simplifier.Annotation`. When
                `Simplifier.ReduceAsync(...)` is called later, Roslyn
                determines, based on semantic analysis, whether the type
                arguments can be omitted safely.

                ```csharp
                // -> Method("hello", 42)
                Method<string, int>("hello", 42)

                // -> Preserve the type arguments (string cannot be inferred)
                Method<string, int>(null, 42)
                ```

                This implementation explicitly specifies all correct type
                arguments first and leaves removal of unnecessary type
                arguments to Roslyn.
            */
            changeMap[methodName] = SyntaxFactory.GenericName(
                    access.Name.Identifier,
                    SyntaxFactory.TypeArgumentList(typeArguments))
                .WithTriviaFrom(methodName)
                .WithAdditionalAnnotations(
                    Simplifier.Annotation, Formatter.Annotation);
        }
    }

    private static async Task<Solution> UpdateReferencingDocumentsAsync(
        Document document,
        IEnumerable<IGrouping<Document, ReferenceLocation>> documentGroups,
        SyntaxToken newNameToken,
        Solution solution,
        CancellationToken cancellationToken)
    {
        var newSolution = solution;
        var groups = documentGroups.Where(g => !g.Key.Equals(document))
            .ToList();
        foreach (var g in groups)
        {
            var factory = new RootModelFactory(cancellationToken);
            if (newSolution.GetDocument(g.Key.Id) is not {} d
                || await factory.New(g.Key) is not {} rootModel)
            {
                continue;
            }
            var root = rootModel.Root;
            var changeMap = new Dictionary<SyntaxNode, SyntaxNode>();
            UpdateReferences(
                changeMap,
                rootModel,
                newNameToken,
                g);
            var newRoot = root.ReplaceNodes(
                changeMap.Keys,
                (original, node) => changeMap[original]);
            newSolution = newSolution.WithDocumentSyntaxRoot(d.Id, newRoot);
        }
        return newSolution;
    }
}
