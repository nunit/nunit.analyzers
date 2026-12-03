using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.DiagnosticSuppressors;
using NUnit.Analyzers.Helpers;

namespace NUnit.Analyzers.DoNotUseNullForgivenessOperator
{
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    public class DoNotUseNullForgivenessOperatorCodeFix : CodeFixProvider
    {
        internal const string RemoveNullForgivenessOperator = "Remove null forgiveness operator (!) as it is unnecessary";
        internal const string ReplaceNullForgivenessOperatorWithAssertIsNotNull = "Remove null forgiveness operator (!) and prefix with Assert.That(value, Is.Not.Null)";

        public override ImmutableArray<string> FixableDiagnosticIds
            => ImmutableArray.Create(AnalyzerIdentifiers.DoNotUseNullForgivenessOperator);

        public sealed override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

            if (root is null)
            {
                return;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            foreach (var diagnostic in context.Diagnostics)
            {
                SyntaxNode node = root.FindNode(diagnostic.Location.SourceSpan);
                if (node is ArgumentSyntax argument)
                {
                    node = argument.Expression;
                }

                PostfixUnaryExpressionSyntax postfixUnaryExpression = (PostfixUnaryExpressionSyntax)node;
                ExpressionSyntax operand = postfixUnaryExpression.Operand;
                StatementSyntax? nullSuppressionStatement = postfixUnaryExpression.FirstAncestorOrSelf<StatementSyntax>();

                // Offer to add an `Assert.That(value, Is.Not.Null)` statement in addition to removing the `!`
                // if the current statement is inside a block but not part of an Assert Multiple scope
                // and value is not a invocation expression as such a call might have side effects that should not be executed twice
                // and the null suppression operator is not determined to be unnecessary by the `DereferencePossiblyNullReferenceSuppressor`.
                if (nullSuppressionStatement is not null &&
                    nullSuppressionStatement.Parent is BlockSyntax &&
                    operand is not InvocationExpressionSyntax &&
                    !AssertHelper.IsInsideAssertMultiple(nullSuppressionStatement) &&
                    !DereferencePossiblyNullReferenceSuppressor.IfDeterminedToBeNotNull(operand))
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: ReplaceNullForgivenessOperatorWithAssertIsNotNull,
                            createChangedDocument: c => DeleteNullForgivenessOperatorAndInsertAssertIsNotNull(context.Document, node, c),
                            equivalenceKey: ReplaceNullForgivenessOperatorWithAssertIsNotNull),
                        diagnostic);
                }
                else
                {
                    // Otherwise, just offer to remove the `!` operator and let the user deal with the potential null reference exception.
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: RemoveNullForgivenessOperator,
                            createChangedDocument: c => DeleteNullForgivenessOperator(context.Document, node, c),
                            equivalenceKey: RemoveNullForgivenessOperator),
                        diagnostic);
                }
            }
        }

        private static async Task<Document> DeleteNullForgivenessOperator(Document document, SyntaxNode node, CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

            if (root is null)
            {
                return document;
            }

            if (node is ArgumentSyntax argument)
            {
                node = argument.Expression;
            }

            PostfixUnaryExpressionSyntax postfixUnaryExpression = (PostfixUnaryExpressionSyntax)node;

            SyntaxTriviaList leadingTrivia = postfixUnaryExpression.GetLeadingTrivia();

            SyntaxNode newRoot = root.ReplaceNode(postfixUnaryExpression, postfixUnaryExpression.Operand.WithLeadingTrivia(leadingTrivia));

            return document.WithSyntaxRoot(newRoot);
        }

        private static async Task<Document> DeleteNullForgivenessOperatorAndInsertAssertIsNotNull(Document document, SyntaxNode node, CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

            if (root is null)
            {
                return document;
            }

            if (node is ArgumentSyntax argument)
            {
                node = argument.Expression;
            }

            PostfixUnaryExpressionSyntax postfixUnaryExpression = (PostfixUnaryExpressionSyntax)node;

            SyntaxTriviaList leadingTrivia = postfixUnaryExpression.GetLeadingTrivia();

            SyntaxNode replacement = postfixUnaryExpression.Operand.WithLeadingTrivia(leadingTrivia);

            var annotation = new SyntaxAnnotation();
            var annotatedReplacement = replacement.WithAdditionalAnnotations(annotation);
            var rootWithAnnotatedReplacement = root.ReplaceNode(postfixUnaryExpression, annotatedReplacement);
            var replacementInUpdatedRoot = (ExpressionSyntax)rootWithAnnotatedReplacement.GetAnnotatedNodes(annotation).First();

            SyntaxNode newRoot;

            var nullSuppressionStatement = replacementInUpdatedRoot.FirstAncestorOrSelf<StatementSyntax>();
            if (nullSuppressionStatement?.Parent is BlockSyntax block)
            {
                var statements = new List<StatementSyntax>();

                foreach (var statement in block.Statements)
                {
                    if (statement == nullSuppressionStatement)
                    {
                        statements.Add(CreateAssertIsNotNullStatement(replacementInUpdatedRoot));
                    }

                    statements.Add(statement);
                }

                var updatedBlock = SyntaxFactory.Block(
                    block.OpenBraceToken,
                    SyntaxFactory.List(statements),
                    block.CloseBraceToken);

                newRoot = rootWithAnnotatedReplacement.ReplaceNode(block, updatedBlock);
            }
            else
            {
                newRoot = rootWithAnnotatedReplacement;
            }

            return document.WithSyntaxRoot(newRoot);
        }

        private static ExpressionStatementSyntax CreateAssertIsNotNullStatement(ExpressionSyntax operand)
        {
            // Add an Assert.That(value, Is.Not.Null) statement before the original statement
            return SyntaxFactory.ExpressionStatement(
                SyntaxFactory.InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(NUnitFrameworkConstants.NameOfAssert),
                        SyntaxFactory.IdentifierName(NUnitFrameworkConstants.NameOfAssertThat)),
                    SyntaxFactory.ArgumentList(
                        SyntaxFactory.SeparatedList<ArgumentSyntax>(
                             new SyntaxNodeOrToken[]
                             {
                                SyntaxFactory.Argument(operand.WithoutLeadingTrivia()),
                                SyntaxFactory.Token(SyntaxKind.CommaToken),
                                SyntaxFactory.Argument(
                                    SyntaxFactory.MemberAccessExpression(
                                        SyntaxKind.SimpleMemberAccessExpression,
                                        SyntaxFactory.MemberAccessExpression(
                                            SyntaxKind.SimpleMemberAccessExpression,
                                            SyntaxFactory.IdentifierName(NUnitFrameworkConstants.NameOfIs),
                                            SyntaxFactory.IdentifierName(NUnitFrameworkConstants.NameOfIsNot)),
                                        SyntaxFactory.IdentifierName(NUnitFrameworkConstants.NameOfIsNull)))
                             }))));
        }
    }
}
