using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;

namespace NUnit.Analyzers.DoNotUseNullForgivenessOperator
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class DoNotUseNullForgivenessOperatorAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.DoNotUseNullForgivenessOperator,
            title: DoNotUseNullForgivenessOperatorConstants.Title,
            messageFormat: DoNotUseNullForgivenessOperatorConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Error,
            description: DoNotUseNullForgivenessOperatorConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSyntaxNodeAction(this.AnalyzeNullForgivenessOperator, SyntaxKind.SuppressNullableWarningExpression);
        }

        private void AnalyzeNullForgivenessOperator(SyntaxNodeAnalysisContext context)
        {
            var node = (PostfixUnaryExpressionSyntax)context.Node;
            var operand = node.Operand;

            if (operand is DefaultExpressionSyntax ||
               (operand is LiteralExpressionSyntax literalExpression && literalExpression.IsKind(SyntaxKind.NullLiteralExpression)))
            {
                // Allow `default(TYPE)` and `null!` to enable testing for `ArgumentNullExceptions`
                return;
            }

            MethodDeclarationSyntax? methodDeclaration = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
            if (methodDeclaration is null)
                return;

            IMethodSymbol? methodSymbol = context.SemanticModel.GetDeclaredSymbol(methodDeclaration);
            if (methodSymbol is null)
                return;

            if (methodSymbol.IsTestRelatedMethod(context.SemanticModel.Compilation) ||
                methodSymbol.ContainingType.IsTestFixture(context.SemanticModel.Compilation))
            {
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, node.GetLocation()));
            }
        }
    }
}
