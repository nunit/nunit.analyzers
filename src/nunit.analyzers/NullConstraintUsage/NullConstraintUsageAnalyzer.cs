using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using NUnit.Analyzers.Helpers;

namespace NUnit.Analyzers.NullConstraintUsage
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class NullConstraintUsageAnalyzer : BaseAssertionAnalyzer
    {
        private static readonly Version firstNUnitVersionWithUnionSupport = new(5, 1);

        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.NullConstraintUsage,
            title: NullConstraintUsageAnalyzerConstants.Title,
            messageFormat: NullConstraintUsageAnalyzerConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Error,
            description: NullConstraintUsageAnalyzerConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override void AnalyzeAssertInvocation(Version nunitVersion, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            if (!AssertHelper.TryGetActualAndConstraintOperations(assertOperation,
                out var actualOperation, out var constraintExpression))
            {
                return;
            }

            foreach (var constraintPart in constraintExpression.ConstraintParts)
            {
                if (!constraintPart.HasIncompatiblePrefixes()
                    && constraintPart.Root is not null
                    && constraintPart.HelperClass?.Name == NUnitFrameworkConstants.NameOfIs
                    && constraintPart.GetConstraintName() == NUnitFrameworkConstants.NameOfIsNull)
                {
                    var actualType = AssertHelper.GetUnwrappedActualType(actualOperation);

                    if (actualType is null)
                        return;

                    if (actualType.IsValueType && actualType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
                    {
                        if (nunitVersion >= firstNUnitVersionWithUnionSupport && IsUnion(actualType, context.CancellationToken))
                            return;

                        var typeDisplay = actualType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

                        context.ReportDiagnostic(Diagnostic.Create(
                            descriptor,
                            constraintPart.Root.Syntax.GetLocation(),
                            typeDisplay));
                    }
                }
            }
        }

        private static bool IsUnion(ITypeSymbol type, CancellationToken cancellationToken)
        {
            // Roslyn only exposes the synthesized UnionAttribute after the union is compiled.
            return type.DeclaringSyntaxReferences.Any(r => r.GetSyntax(cancellationToken) is TypeDeclarationSyntax { Keyword.Text: "union" })
                || type.GetAttributes().Any(a => a.AttributeClass?.GetFullMetadataName() == "System.Runtime.CompilerServices.UnionAttribute");
        }
    }
}
