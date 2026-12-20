namespace StyleChecker.CodeFixes.Refactoring.TypeClassParameter;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Maroontress.Roastery;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Operations;
using StyleChecker.Analyzers;
using StyleChecker.Analyzers.Invocables;
using StyleChecker.Analyzers.Refactoring.TypeClassParameter;

/// <summary>
/// Provides methods to update the main document and referencing documents.
/// </summary>
public static class DocumentUpdater
{
    private const string ParamName = "param";
    private const string TypeparamName = "typeparam";

    private const SyntaxKind MldcTriviaKind
        = SyntaxKind.MultiLineDocumentationCommentTrivia;

    private const SyntaxKind SldcTriviaKind
        = SyntaxKind.SingleLineDocumentationCommentTrivia;

    private static readonly Func<SimpleNameSyntax, ExpressionSyntax>
        Identity = s => s;

    /// <summary>
    /// Updates the main document by modifying the invocable node.
    /// </summary>
    /// <param name="model">
    /// The semantic model.
    /// </param>
    /// <param name="typeName">
    /// The name of the type parameter.
    /// </param>
    /// <param name="mainDocument">
    /// The document to update.
    /// </param>
    /// <param name="root">
    /// The root syntax node of the document.
    /// </param>
    /// <param name="targetMethod">
    /// The target method symbol.
    /// </param>
    /// <param name="index">
    /// The index of the parameter to update.
    /// </param>
    /// <param name="documentGroups">
    /// The groups of documents and reference locations.
    /// </param>
    /// <returns>
    /// The updated syntax node of the main document.
    /// </returns>
    public static SyntaxNode? UpdateMainDocument(
        SemanticModel model,
        string typeName,
        Document mainDocument,
        SyntaxNode root,
        IMethodSymbol targetMethod,
        int index,
        IEnumerable<IGrouping<Document, ReferenceLocation>> documentGroups)
    {
        static InvocableNodePod? ToPod(IMethodSymbol m)
        {
            return (m.DeclaringSyntaxReferences
                    .FirstOrDefault() is not {} reference)
                ? null
                : InvocableNodePod.Of(reference.GetSyntax());
        }

        if (ToPod(targetMethod) is not {} pod)
        {
            return null;
        }
        var changeMap = new Dictionary<SyntaxNode, SyntaxNode>();
        if (!UpdateInvocableNode(typeName, changeMap, pod, index))
        {
            return null;
        }
        var toInvocation = NewToInvocationFunction(root);
        var invocations = documentGroups.Where(g => g.Key.Equals(mainDocument))
            .Take(1)
            .SelectMany(g => g.Select(toInvocation))
            .OfType<InvocationExpressionSyntax>();
        UpdateReferencingInvocators(model, index, invocations, changeMap);

        SyntaxNode ReplaceNode(SyntaxNode original, SyntaxNode rewritten)
        {
            if (original != pod.Node)
            {
                return changeMap[original];
            }
            var temporary = new Dictionary<SyntaxNode, SyntaxNode>();
            return InvocableNodePod.Of(rewritten) is {} p
                    && UpdateInvocableNode(typeName, temporary, p, index)
                ? temporary[p.Node]
                : changeMap[original];
        }

        return root.ReplaceNodes(changeMap.Keys, ReplaceNode);
    }

    /// <summary>
    /// Updates the referencing documents asynchronously.
    /// </summary>
    /// <param name="document">
    /// The document to update.
    /// </param>
    /// <param name="index">
    /// The index of the parameter to update.
    /// </param>
    /// <param name="documentGroups">
    /// The groups of documents and reference locations.
    /// </param>
    /// <param name="originalSolution">
    /// The original solution before any modifications.
    /// </param>
    /// <param name="solution">
    /// The solution containing the documents.
    /// </param>
    /// <param name="chore">
    /// The chore.
    /// </param>
    /// <returns>
    /// The updated solution.
    /// </returns>
    public static async Task<Solution> UpdateReferencingDocumentsAsync(
        Document document,
        int index,
        IEnumerable<IGrouping<Document, ReferenceLocation>> documentGroups,
        Solution originalSolution,
        Solution solution,
        Chore chore)
    {
        static Solution ToSolution(
            Solution newSolution, (DocumentId Id, SyntaxNode Root) idRoot)
        {
            var (id, root) = idRoot;
            return newSolution.WithDocumentSyntaxRoot(id, root);
        }

        async Task<IEnumerable<(DocumentId Id, SyntaxNode Root)>>
            ToNewDocument(IGrouping<Document, ReferenceLocation> g)
        {
            var id = g.Key.Id;
            if (originalSolution.GetDocument(id) is not {} d
                || await chore.GetSyntaxRootAsync(d) is not {} root
                || await chore.GetSemanticModelAsync(d) is not {} model)
            {
                return [];
            }
            var toInvocation = NewToInvocationFunction(root);
            var invocations = g.Select(toInvocation)
                .OfType<InvocationExpressionSyntax>();
            var changeMap = new Dictionary<SyntaxNode, SyntaxNode>();
            UpdateReferencingInvocators(model, index, invocations, changeMap);
            var newRoot = root.ReplaceNodes(
                changeMap.Keys, (o, ignored) => changeMap[o]);
            return [(id, newRoot)];
        }

        var allTasks = documentGroups.Where(g => !g.Key.Equals(document))
            .Select(ToNewDocument);
        return (await Task.WhenAll(allTasks)).SelectMany(t => t)
            .Aggregate(solution, ToSolution);
    }

    private static XmlNameAttributeSyntax? GetNameAttribute(
        SyntaxNode node, string parameterId)
    {
        static string ToText(XmlNameAttributeSyntax s)
            => s.Identifier.Identifier.ValueText;

        static string GetTagName(XmlElementSyntax n)
            => n.StartTag.Name.LocalName.ValueText;

        static string GetAttributeName(XmlAttributeSyntax n)
            => n.Name.LocalName.ValueText;

        static T GetAttribute<T>(XmlElementSyntax n, string name)
                where T : XmlAttributeSyntax
            => n.StartTag.Attributes
                .Where(a => GetAttributeName(a) == name)
                .OfType<T>()
                .FirstOrDefault();

        static XmlNameAttributeSyntax? GetAttributeOf(
                XmlElementSyntax n, string name, string value)
            => (GetAttribute<XmlNameAttributeSyntax>(n, name) is not {} v
                    || ToText(v) != value)
                ? null
                : v;

        XmlNameAttributeSyntax? ToAttribute(XmlElementSyntax n)
            => GetTagName(n) is not ParamName
                ? null
                : GetAttributeOf(n, "name", parameterId);

        return node.GetFirstToken()
            .LeadingTrivia
            .Where(t => t.IsKindOneOf(SldcTriviaKind, MldcTriviaKind))
            .Select(t => t.GetStructure())
            .FilterNonNullReference()
            .SelectMany(t => t.DescendantNodes())
            .Where(n => n.IsKind(SyntaxKind.XmlElement))
            .OfType<XmlElementSyntax>()
            .Select(ToAttribute)
            .OfType<XmlNameAttributeSyntax>()
            .FirstOrDefault();
    }

    private static SyntaxNode ReplaceDocumentComment(
        SyntaxNode node, string parameterId, string typeName)
    {
        if (GetNameAttribute(node, parameterId) is not {} nameAttribute
            || nameAttribute.Parent?.Parent
                is not XmlElementSyntax paramElement)
        {
            return node;
        }
        var newNameAttribute = SyntaxFactory.XmlNameAttribute("name")
            .WithIdentifier(SyntaxFactory.IdentifierName(typeName));
        var newAttributes = paramElement.StartTag.Attributes
            .Replace(nameAttribute, newNameAttribute);
        var newTagName = SyntaxFactory.XmlName(TypeparamName);
        var newParamElement = paramElement
            .WithStartTag(SyntaxFactory.XmlElementStartTag(newTagName)
                .WithAttributes(newAttributes))
            .WithEndTag(SyntaxFactory.XmlElementEndTag(newTagName));
        return node.ReplaceNode(paramElement, newParamElement);
    }

    private static bool UpdateInvocableNode(
        string typeName,
        Dictionary<SyntaxNode, SyntaxNode> changeMap,
        InvocableNodePod nodePod,
        int index)
    {
        // Removes the parameter.
        var parameterList = nodePod.ParameterList;
        var parameterNodeList = parameterList.Parameters;
        var newParameterNodeList = parameterNodeList.RemoveAt(index);
        var newParameterList
            = parameterList.WithParameters(newParameterNodeList);

        // Adds the type parameter.
        var typeParameterList = nodePod.TypeParameterList;
        var deltaParameter = SyntaxFactory.TypeParameter(typeName);
        var newTypeParameterList = (typeParameterList is null)
            ? SyntaxFactory.TypeParameterList(
                SyntaxFactory.SingletonSeparatedList(deltaParameter))
            : typeParameterList.AddParameters(deltaParameter);

        // Add "var ID = typeof(T);"
        var parameterId = parameterNodeList[index].Identifier;
        var statement = SyntaxFactory.ParseStatement(
            $"var {parameterId.ValueText} = typeof({typeName});"
            + Platforms.NewLine());
        if (nodePod.Body is not {} body)
        {
            if (nodePod.ExpressionBody is not {} expressionBody)
            {
                return false;
            }
            var e = expressionBody.Expression;
            var s = (nodePod.ReturnType is PredefinedTypeSyntax returnType
                    && returnType.Keyword.ValueText == "void")
                ? SyntaxFactory.ExpressionStatement(e)
                : SyntaxFactory.ReturnStatement(e) as StatementSyntax;
            body = SyntaxFactory.Block(s);
        }
        var statements = body.Statements;
        var newStatements = statements.Insert(0, statement);
        var newBody = body.WithStatements(newStatements)
            .WithAdditionalAnnotations(Formatter.Annotation);

        // Replaces the old node with the new node.
        var node = nodePod.Node;
        var newNode = nodePod
            .With(newTypeParameterList)
            .With(newParameterList)
            .With(newBody)
            .WithoutArrowExpressionClauseSyntax()
            .With(default(SyntaxToken))
            .Node;
        newNode = ReplaceDocumentComment(
            newNode, parameterId.ValueText, typeName);
        changeMap[node]
            = newNode.WithAdditionalAnnotations(Formatter.Annotation);
        return true;
    }

    private static ArgumentSyntax? FindArgument(
            SemanticModel model, InvocationExpressionSyntax invocation, int index)
        => model.GetOperation(invocation) is IInvocationOperation operation
            && operation.Arguments
                .FirstOrDefault(a => a.Parameter?.Ordinal == index) is {} argument
            && argument.Value.Syntax.Parent is ArgumentSyntax syntax
            ? syntax
            : null;

    private static void UpdateReferencingInvocators(
        SemanticModel model,
        int index,
        IEnumerable<InvocationExpressionSyntax> invocations,
        Dictionary<SyntaxNode, SyntaxNode> changeMap)
    {
        foreach (var i in invocations)
        {
            if (FindArgument(model, i, index)
                    is not {} targetArgument
                || targetArgument.Expression
                    is not TypeOfExpressionSyntax typeOfExpression)
            {
                continue;
            }
            var additionalType = typeOfExpression.Type;

            var argumentList = i.ArgumentList;
            var newArguments = argumentList.Arguments.Remove(targetArgument);
            var newArgumentList
                = argumentList.WithArguments(newArguments);

            void Replace(ExpressionSyntax newExpression)
            {
                changeMap[i] = i.WithExpression(newExpression)
                    .WithArgumentList(newArgumentList);
            }

            GenericNameSyntax NewGenericName(IdentifierNameSyntax name)
            {
                var newTypeArguments = SyntaxFactory.TypeArgumentList(
                    SyntaxFactory.SingletonSeparatedList(additionalType));
                return SyntaxFactory.GenericName(name.Identifier)
                    .WithTypeArgumentList(newTypeArguments);
            }

            GenericNameSyntax AppendTypeArgument(GenericNameSyntax name)
            {
                var newTypeArguments = name.TypeArgumentList
                    .AddArguments(additionalType);
                return name.WithTypeArgumentList(newTypeArguments);
            }

            var expressionPart = i.Expression;
            var (expression, map) = expressionPart switch
            {
                MemberAccessExpressionSyntax access
                    => (access.Name, access.WithName),
                MemberBindingExpressionSyntax binding
                    => (binding.Name, binding.WithName),
                _ => (expressionPart, Identity),
            };

            if (expression is IdentifierNameSyntax nonGeneric)
            {
                Replace(map(NewGenericName(nonGeneric)));
                continue;
            }
            if (expression is GenericNameSyntax generic)
            {
                Replace(map(AppendTypeArgument(generic)));
                continue;
            }
        }
    }

    private static Func<ReferenceLocation, InvocationExpressionSyntax?>
        NewToInvocationFunction(SyntaxNode root)
    {
        return w => ToInvocation(root, w);
    }

    private static InvocationExpressionSyntax? ToInvocation(
        SyntaxNode root, ReferenceLocation location)
    {
        var node = root.FindNode(location.Location.SourceSpan);
        return ToInvocation(node);
    }

    /// <summary>
    /// Gets the supported invocation whose method name is the specified
    /// node.
    /// </summary>
    /// <param name="name">
    /// The node of the method name, such as the one that a reference
    /// location indicates.
    /// </param>
    /// <returns>
    /// The invocation expression, or <c>null</c> if the node is not the
    /// method name of a supported invocation.
    /// </returns>
    private static InvocationExpressionSyntax? ToInvocation(SyntaxNode name)
    {
        var expression = name.Parent switch
        {
            MemberAccessExpressionSyntax access
                when access.Name == name => access,
            MemberBindingExpressionSyntax binding
                when binding.Name == name => binding,
            _ => name,
        };
        return expression.Parent is InvocationExpressionSyntax invocation
                && invocation.Expression == expression
                && ReferenceForms.GetMethodName(invocation) == name
            ? invocation
            : null;
    }
}
