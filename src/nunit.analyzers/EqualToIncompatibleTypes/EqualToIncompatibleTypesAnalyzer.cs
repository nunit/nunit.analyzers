using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;
using NUnit.Analyzers.Helpers;
using NUnit.Analyzers.Operations;

namespace NUnit.Analyzers.EqualToIncompatibleTypes
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public class EqualToIncompatibleTypesAnalyzer : BaseAssertionAnalyzer<NUnitNumericTypes>
    {
        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.EqualToIncompatibleTypes,
            title: EqualToIncompatibleTypesConstants.Title,
            messageFormat: EqualToIncompatibleTypesConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Error,
            description: EqualToIncompatibleTypesConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override NUnitNumericTypes GetAdditionalInfoAtCompilationStart(Compilation compilation) => new(compilation);

        protected override void AnalyzeAssertInvocation(Version nunitVersion, NUnitNumericTypes? info, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            if (nunitVersion < NUnitNumericTypes.FirstVersionWithExtendedNumericComparison)
                info = null;

            IOperation? actualOperation;
            IOperation? expectedOperation;

            if (assertOperation.TargetMethod.Name.Equals(NUnitLegacyFrameworkConstants.NameOfAssertAreEqual, StringComparison.Ordinal) ||
                assertOperation.TargetMethod.Name.Equals(NUnitLegacyFrameworkConstants.NameOfAssertAreNotEqual, StringComparison.Ordinal))
            {
                actualOperation = assertOperation.GetArgumentOperation(NUnitFrameworkConstants.NameOfActualParameter);
                expectedOperation = assertOperation.GetArgumentOperation(NUnitFrameworkConstants.NameOfExpectedParameter);

                if (actualOperation is not null && expectedOperation is not null)
                {
                    ITypeSymbol? actualType = AssertHelper.GetUnwrappedActualType(actualOperation);
                    CheckActualVsExpectedOperation(context, actualType, expectedOperation, info);
                }
            }
            else
            {
                if (!AssertHelper.TryGetActualAndConstraintOperations(assertOperation,
                    out actualOperation, out var constraintExpression))
                {
                    return;
                }

                var actualType = AssertHelper.GetUnwrappedActualType(actualOperation);

                if (actualType is null)
                    return;

                if (actualType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                    actualType = ((INamedTypeSymbol)actualType).TypeArguments[0];

                foreach (var constraintPartExpression in constraintExpression.ConstraintParts)
                {
                    if (constraintPartExpression.HasIncompatiblePrefixes()
                        || constraintPartExpression.HasCustomComparer()
                        || constraintPartExpression.HasUnknownExpressions())
                    {
                        return;
                    }

                    // Check for Assert.That(..., Throws)
                    // Here the actualType has nothing to do with the delegate.
                    if (constraintPartExpression.HelperClass?.GetFullMetadataName() == NUnitFrameworkConstants.FullNameOfThrows)
                    {
                        if (constraintPartExpression.Root is IInvocationOperation invocationOperation)
                        {
                            if (invocationOperation.Arguments.Length == 1)
                            {
                                var argument = invocationOperation.Arguments[0].Value;
                                if (argument is ITypeOfOperation typeOfOperation)
                                {
                                    actualType = typeOfOperation.TypeOperand;
                                }
                                else
                                {
                                    // The actualType is the result of a runtime operation not know at analyzer time.
                                    // But at least it must be an exception.
                                    actualType = context.Compilation.GetTypeByMetadataName("System.Exception");
                                }
                            }
                            else if (invocationOperation.TargetMethod.TypeArguments.Length == 1)
                            {
                                actualType = invocationOperation.TargetMethod.TypeArguments[0];
                            }
                        }
                        else if (constraintPartExpression.Root is IPropertyReferenceOperation propertyReferenceOperation)
                        {
                            string typeName = propertyReferenceOperation.Property.Name switch
                            {
                                NUnitFrameworkConstants.NameOfThrowsArgumentException => "System.ArgumentException",
                                NUnitFrameworkConstants.NameOfThrowsArgumentNullException => "System.ArgumentNullException",
                                NUnitFrameworkConstants.NameOfThrowsInvalidOperationException => "System.InvalidOperationException",
                                NUnitFrameworkConstants.NameOfThrowsTargetInvocationException => "System.Reflection.TargetInvocationException",
                                _ => "System.Exception",
                            };

                            actualType = context.Compilation.GetTypeByMetadataName(typeName);
                        }

                        continue;
                    }

                    if (actualType is not null &&
                        actualType.SpecialType is not SpecialType.System_Single and not SpecialType.System_Double &&
                        constraintPartExpression.GetConstraintName() == NUnitFrameworkConstants.NameOfIsNaN &&
                        !SymbolEqualityComparer.Default.Equals(actualType, context.Compilation.GetTypeByMetadataName("System.Half")))
                    {
                        context.ReportDiagnostic(Diagnostic.Create(
                            descriptor,
                            constraintPartExpression.GetLocation()));

                        continue;
                    }

                    var constraintMethod = constraintPartExpression.GetConstraintMethod();

                    if (constraintMethod?.Name != NUnitFrameworkConstants.NameOfIsEqualTo
                        || constraintMethod.ReturnType?.GetFullMetadataName().StartsWith(
                                NUnitFrameworkConstants.PrefixOfAllEqualToConstraints, StringComparison.Ordinal) != true)
                    {
                        continue;
                    }

                    if (constraintPartExpression.HasAnySuffixWithUsingPropertiesComparerWithArgument())
                    {
                        continue;
                    }

                    expectedOperation = constraintPartExpression.GetExpectedArgument();

                    if (expectedOperation is not null)
                    {
                        CheckActualVsExpectedOperation(context, actualType, expectedOperation, info);
                    }
                }
            }
        }

        private static void CheckActualVsExpectedOperation(
            OperationAnalysisContext context,
            ITypeSymbol? actualType,
            IOperation expectedOperation,
            NUnitNumericTypes? numericTypes)
        {
            ITypeSymbol? expectedType = expectedOperation.Type;

            if (actualType is null || expectedType is null)
                return;

            if (!NUnitEqualityComparerHelper.CanBeEqual(actualType, expectedType, context.Compilation, numericTypes))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    descriptor,
                    expectedOperation.Syntax.GetLocation()));
            }
        }
    }
}
