using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Analyzers.Constants;

namespace NUnit.Analyzers.ConstraintUsage
{
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    [Shared]
    public class SomeItemsConstraintUsageCodeFix : BaseConditionConstraintCodeFix
    {
        public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(AnalyzerIdentifiers.CollectionContainsConstraintUsage);

        protected override (ExpressionSyntax? actual, ExpressionSyntax? constraintExpression) GetActualAndConstraintExpression(ExpressionSyntax conditionNode, string suggestedConstraintString)
        {
            if (conditionNode is not InvocationExpressionSyntax invocation)
                return (null, null);

            var arguments = invocation.ArgumentList.Arguments;

            // Enumerable.Contains(actual, expected) or MemoryExtensions.Contains(actual, expected)
            if (arguments.Count == 2)
            {
                var valueFirst = arguments[0].NameColon?.Name.Identifier.ValueText == "value";
                var actual = arguments[valueFirst ? 1 : 0].Expression;
                var expected = arguments[valueFirst ? 0 : 1].Expression;
                return (actual, GetConstraintExpression(suggestedConstraintString, expected));
            }

            // actual.Contains(expected)
            if (arguments.Count == 1 && invocation.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                var actual = memberAccess.Expression;
                var expected = arguments[0].Expression;
                return (actual, GetConstraintExpression(suggestedConstraintString, expected));
            }

            return (null, null);
        }
    }
}
