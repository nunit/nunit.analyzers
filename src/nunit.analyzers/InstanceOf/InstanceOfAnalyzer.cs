using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using NUnit.Analyzers.Helpers;
using NUnit.Analyzers.Operations;

namespace NUnit.Analyzers.InstanceOf
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class InstanceOfAnalyzer : BaseAssertionAnalyzer
    {
        internal const string IsConstraintIsTrue = nameof(IsConstraintIsTrue);

        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.InstanceOf,
            title: InstanceOfConstants.Title,
            messageFormat: InstanceOfConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Info,
            description: InstanceOfConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override void AnalyzeAssertInvocation(Version nunitVersion, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            if (!AssertHelper.TryGetActualAndConstraintOperations(assertOperation,
                out var actualOperation, out var constraintExpression))
            {
                return;
            }

            // Roslyn binds 'union is T' as a type pattern, but the syntax is still a binary 'is' expression.
            var (input, matchedType) = actualOperation switch
            {
                IIsTypeOperation isType => (isType.ValueOperand, isType.TypeOperand),
                IIsPatternOperation { Syntax: BinaryExpressionSyntax, Pattern: ITypePatternOperation pattern } isPattern => (isPattern.Value, pattern.MatchedType),
                _ => (null, null)
            };

            if (input is null || matchedType is null)
                return;

            // C# matches the contained value only for a statically typed union.
            // NUnit 5.1 also unwraps a union boxed as object.
            if (nunitVersion >= FirstNUnitVersionWithUnionSupport
                ? input.IsBoxedUnion(context.CancellationToken)
                : input.Type?.IsUnion(context.CancellationToken) == true)
            {
                return;
            }

            var isConstraintTrue = constraintExpression.IsTrueOrFalse();
            if (isConstraintTrue is not null)
            {
                var properties = ImmutableDictionary.CreateBuilder<string, string?>();
                properties.Add(IsConstraintIsTrue, isConstraintTrue.ToString());

                context.ReportDiagnostic(Diagnostic.Create(
                    descriptor,
                    actualOperation.Syntax.GetLocation(),
                    properties.ToImmutable(),
                    matchedType.ToString()));
            }
        }
    }
}
