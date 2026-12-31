using System.Collections.Immutable;
using System.Composition;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using NUnit.Analyzers.Helpers;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NUnit.Analyzers.TypeOfConstraint
{
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    [Shared]
    public sealed class TypeOfConstraintCodeFix : CodeFixProvider
    {
        private const string UseTypeOfConstraint = "Use Is.TypeOf constraint";

        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(AnalyzerIdentifiers.TypeOfConstraint);

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root?.FindNode(context.Span, getInnermostNodeForTie: true) is not InvocationExpressionSyntax
                { Expression: MemberAccessExpressionSyntax member } getType
                || getType.FirstAncestorOrSelf<ArgumentListSyntax>()?.Parent is not InvocationExpressionSyntax assertion
                || model?.GetOperation(assertion, context.CancellationToken) is not IInvocationOperation operation
                || !AssertHelper.TryGetActualAndConstraintOperations(operation, out var actual, out var constraint)
                || actual is not IInvocationOperation { Instance.Type: { } receiverType }
                || constraint.ConstraintParts.Length != 1
                || constraint.ConstraintParts[0].Root?.Syntax is not InvocationExpressionSyntax equalTo)
            {
                return;
            }

            // The analyzer only accepts Not prefixes. An odd number would let null pass after removing GetType().
            var part = constraint.ConstraintParts[0];
            bool requireNonNull = part.Prefixes.Count % 2 != 0 &&
                (!receiverType.IsValueType || receiverType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T);
            var typeOf = CreateTypeOfConstraint(equalTo, part.GetExpectedArgument(), model.Compilation, requireNonNull);
            var receiver = member.Expression is PostfixUnaryExpressionSyntax postfix && postfix.IsSuppressNullableWarning()
                ? postfix.Operand
                : member.Expression;
            var newRoot = root.ReplaceNodes(new[] { getType, equalTo },
                (node, _) => node == getType ? receiver.WithTriviaFrom(getType) : typeOf);

            context.RegisterCodeFix(CodeAction.Create(
                UseTypeOfConstraint,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)),
                UseTypeOfConstraint), context.Diagnostics);
        }

        private static InvocationExpressionSyntax CreateTypeOfConstraint(
            InvocationExpressionSyntax equalTo, IOperation? expected, Compilation compilation, bool requireNonNull)
        {
            SimpleNameSyntax name;
            var arguments = equalTo.ArgumentList;
            if (expected is ITypeOfOperation { Syntax: TypeOfExpressionSyntax typeOf } operand
                && operand.TypeOperand.CanBeUsedAsTypeArgument(compilation))
            {
                name = GenericName(NUnitFrameworkConstants.NameOfIsTypeOf)
                    .WithTypeArgumentList(TypeArgumentList(SingletonSeparatedList(typeOf.Type)));
                arguments = arguments.WithArguments(default);
            }
            else
            {
                name = IdentifierName(NUnitFrameworkConstants.NameOfIsTypeOf);
                var argument = arguments.Arguments[0];
                arguments = arguments.WithArguments(SingletonSeparatedList(argument.WithNameColon(null)));
            }

            if (equalTo.Expression is not MemberAccessExpressionSyntax access)
                return equalTo.WithExpression(name.WithTriviaFrom(equalTo.Expression)).WithArgumentList(arguments);

            if (requireNonNull)
            {
                var notNull = MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    access.Expression, IdentifierName(NUnitFrameworkConstants.NameOfIsNull));
                var and = MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    notNull, IdentifierName(NUnitFrameworkConstants.NameOfConstraintExpressionAnd));
                access = access.WithExpression(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                    and, IdentifierName(NUnitFrameworkConstants.NameOfIsNot)));
            }

            return equalTo.WithExpression(access.WithName(name.WithTriviaFrom(access.Name))).WithArgumentList(arguments);
        }
    }
}
