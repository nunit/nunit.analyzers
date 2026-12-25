using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using static NUnit.Analyzers.Constants.NUnitFrameworkConstants;

namespace NUnit.Analyzers.ConstraintUsage
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class SomeItemsConstraintUsageAnalyzer : BaseConditionConstraintAnalyzer
    {
        private const string DoesContain = $"{NameOfDoes}.{NameOfDoesContain}";
        private const string DoesNotContain = $"{NameOfDoes}.{NameOfDoesNot}.{NameOfDoesContain}";

        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.CollectionContainsConstraintUsage,
            title: SomeItemsConstraintUsageConstants.Title,
            messageFormat: SomeItemsConstraintUsageConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Info,
            description: SomeItemsConstraintUsageConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override (DiagnosticDescriptor? descriptor, string? suggestedConstraint) GetDiagnosticData(
            OperationAnalysisContext context, IOperation actual, bool negated)
        {
            if (actual is IInvocationOperation invocationOperation)
            {
                var symbol = invocationOperation.TargetMethod;
                var argumentCount = invocationOperation.Arguments.Length;

                if ((argumentCount == 1 && IsCollectionContains(symbol))
                    || (argumentCount == 2 && IsExtensionContains(invocationOperation)))
                {
                    var suggestedConstraint = negated ? DoesNotContain : DoesContain;
                    return (descriptor, suggestedConstraint);
                }
            }

            return (null, null);
        }

        private static bool IsExtensionContains(IInvocationOperation invocation)
        {
            var method = invocation.TargetMethod;
            if (!method.IsExtensionMethod || method.Name != "Contains")
                return false;

            var containingType = method.ContainingType.GetFullMetadataName();
            if (containingType == typeof(Enumerable).FullName)
                return true;

            // C# 14 can implicitly convert an array to a span for Contains.
            // Assert.That can take the original array, but cannot take a span.
            return containingType == typeof(MemoryExtensions).FullName
                && invocation.Arguments.Any(a => a.Parameter?.Ordinal == 0
                    && a.Value is IConversionOperation { IsImplicit: true, Operand.Type: IArrayTypeSymbol });
        }

        private static bool IsCollectionContains(IMethodSymbol methodSymbol)
        {
            return methodSymbol.Name == "Contains"
                && (methodSymbol.IsInterfaceImplementation(typeof(ICollection<>).FullName!)
                    || methodSymbol.IsInterfaceImplementation(typeof(ICollection).FullName!));
        }
    }
}
