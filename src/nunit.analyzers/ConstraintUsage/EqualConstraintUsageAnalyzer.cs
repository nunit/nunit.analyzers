using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using static NUnit.Analyzers.Constants.NUnitFrameworkConstants;

namespace NUnit.Analyzers.ConstraintUsage
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class EqualConstraintUsageAnalyzer : BaseConditionConstraintAnalyzer
    {
        private const string IsEqualTo = $"{NameOfIs}.{NameOfIsEqualTo}";
        private const string IsNotEqualTo = $"{NameOfIs}.{NameOfIsNot}.{NameOfIsEqualTo}";

        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.EqualConstraintUsage,
            title: EqualConstraintUsageConstants.Title,
            messageFormat: EqualConstraintUsageConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Info,
            description: EqualConstraintUsageConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override (DiagnosticDescriptor? descriptor, string? suggestedConstraint) GetDiagnosticData(
            OperationAnalysisContext context, IOperation actual, bool negated)
        {
            var shouldReport = false;

            // 'actual == expected', 'Equals(actual, expected)' or 'actual.Equals(expected)'
            if (IsBinaryOperationNotUsingRefStructOperands(actual, BinaryOperatorKind.Equals)
                || IsStaticObjectEquals(actual)
                || IsInstanceObjectEquals(actual))
            {
                shouldReport = true;
            }

            // 'actual != expected'
            else if (IsBinaryOperationNotUsingRefStructOperands(actual, BinaryOperatorKind.NotEquals))
            {
                shouldReport = true;
                negated = !negated;
            }
            else if (actual is IIsPatternOperation { Syntax: IsPatternExpressionSyntax syntax } isPatternOperation
                && CanConvertPattern(isPatternOperation.Pattern, syntax.Pattern))
            {
                // A pattern matches the contained value, but Is.EqualTo would compare the union itself.
                if (isPatternOperation.Pattern.InputType.IsUnion(context.CancellationToken))
                    return (null, null);

                shouldReport = true;
                if (isPatternOperation.Pattern is INegatedPatternOperation)
                    negated = true;
            }

            if (shouldReport)
            {
                var suggestedConstraint = negated ? IsNotEqualTo : IsEqualTo;
                return (descriptor, suggestedConstraint);
            }

            return (null, null);
        }

        // Match the syntax supported by EqualConstraintUsageCodeFix.ConvertPattern.
        // A name parsed as a constant pattern can bind to a type instead.
        private static bool CanConvertPattern(IPatternOperation operation, PatternSyntax syntax) =>
            (operation, syntax) switch
            {
                (IConstantPatternOperation, ConstantPatternSyntax) => true,
                (IRelationalPatternOperation, RelationalPatternSyntax) => true,
                (INegatedPatternOperation negated, UnaryPatternSyntax unary) =>
                    unary.IsKind(SyntaxKind.NotPattern)
                    && CanConvertPattern(negated.Pattern, unary.Pattern),
                (IBinaryPatternOperation binary, BinaryPatternSyntax pair) =>
                    pair.Kind() is SyntaxKind.AndPattern or SyntaxKind.OrPattern
                    && CanConvertPattern(binary.LeftPattern, pair.Left)
                    && CanConvertPattern(binary.RightPattern, pair.Right),
                _ => false
            };

        private static bool IsStaticObjectEquals(IOperation operation)
        {
            if (operation is not IInvocationOperation invocation)
                return false;

            var methodSymbol = invocation.TargetMethod;

            return methodSymbol is not null
                && methodSymbol.IsStatic
                && methodSymbol.Parameters.Length == 2
                && methodSymbol.Name == nameof(object.Equals)
                && methodSymbol.ContainingType.SpecialType == SpecialType.System_Object;
        }

        private static bool IsInstanceObjectEquals(IOperation operation)
        {
            if (operation is not IInvocationOperation invocation)
                return false;

            var methodSymbol = invocation.TargetMethod;

            if (methodSymbol is not null
                && !methodSymbol.IsStatic
                && methodSymbol.Parameters.Length == 1
                && methodSymbol.Name == nameof(object.Equals)
                && invocation.Arguments.Length == 1
                && !IsRefStruct(invocation.Arguments[0])
                && invocation.Instance is not null
                && !IsRefStruct(invocation.Instance))
            {
                // Not all Equals qualify
                if (methodSymbol.Parameters[0].Type.SpecialType == SpecialType.System_Object)
                {
                    // object.Equals(object)
                    return true;
                }

                foreach (var implementedInterface in methodSymbol.ContainingType.Interfaces)
                {
                    if (implementedInterface.TypeArguments.Length == 1
                        && implementedInterface.Name == "IEquatable"
                        && SymbolEqualityComparer.Default.Equals(implementedInterface.TypeArguments[0], invocation.Arguments[0].Parameter?.Type))
                    {
                        // IEquality<T>.Equals(T)
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
