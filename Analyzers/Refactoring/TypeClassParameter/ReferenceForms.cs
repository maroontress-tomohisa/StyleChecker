namespace StyleChecker.Analyzers.Refactoring.TypeClassParameter;

using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Defines the forms of invocations that the code fix can rewrite.
/// </summary>
public static class ReferenceForms
{
    /// <summary>
    /// Gets the simple name that designates the method in the specified
    /// invocation, if the form of the invocation is supported.
    /// </summary>
    /// <param name="invocation">
    /// The invocation expression.
    /// </param>
    /// <returns>
    /// The simple name of the method, or <c>null</c> if the form is not
    /// supported.
    /// </returns>
    public static SimpleNameSyntax? GetMethodName(
            InvocationExpressionSyntax invocation)
    {
        /*
            1. Method(typeof(...))

            InvocationExpression
            ├─ Expression: IdentifierName (Method)
            └─ ArgumentList: (typeof(...))

            - IdentifierNameSyntax -> SimpleNameSyntax

            2. instance.Method(typeof(...))

            InvocationExpression
            ├─ Expression: MemberAccessExpression (SimpleMemberAccessExpression)
            │  ├─ Expression: IdentifierName (instance)
            │  ├─ OperatorToken: DotToken (.)
            │  └─ Name: IdentifierName (Method)
            └─ ArgumentList: (typeof(...))

            3. instance?.Method(typeof(...))

            ConditionalAccessExpression
            ├─ Expression: IdentifierName (instance)
            ├─ OperatorToken: QuestionToken (?)
            └─ WhenNotNull: InvocationExpression
               ├─ Expression: MemberBindingExpression
               │  ├─ OperatorToken: DotToken (.)
               │  └─ Name: IdentifierName (Method)
               └─ ArgumentList: (typeof(...))
        */
        return invocation.Expression switch
        {
            SimpleNameSyntax name => name,
            MemberAccessExpressionSyntax access => access.Name,
            MemberBindingExpressionSyntax binding => binding.Name,
            _ => null,
        };
    }
}
