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

namespace NUnit.Analyzers.TypeOfConstraint
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TypeOfConstraintAnalyzer : BaseAssertionAnalyzer
    {
        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.TypeOfConstraint,
            title: TypeOfConstraintConstants.Title,
            messageFormat: TypeOfConstraintConstants.Message,
            category: Categories.Assertion,
            defaultSeverity: DiagnosticSeverity.Info,
            description: TypeOfConstraintConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

        protected override void AnalyzeAssertInvocation(Version nunitVersion, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            if (!AssertHelper.TryGetActualAndConstraintOperations(assertOperation, out var actual, out var constraint)
                || actual is not IInvocationOperation getType
                || getType.TargetMethod.Name != nameof(object.GetType)
                || getType.TargetMethod.ContainingType.SpecialType != SpecialType.System_Object
                || getType.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member }
                || member.Expression is BaseExpressionSyntax)
            {
                return;
            }

            // Assert.That<T> will infer T from the receiver once GetType() is removed.
            if (assertOperation.Syntax is InvocationExpressionSyntax
                { Expression: GenericNameSyntax or MemberAccessExpressionSyntax { Name: GenericNameSyntax } }
                || getType.Instance?.Type is not { } receiverType
                || receiverType.TypeKind == TypeKind.Delegate
                || !receiverType.CanBeUsedAsTypeArgument())
            {
                return;
            }

            // Every part of a compound constraint would now apply to the object itself.
            if (constraint.ConstraintParts.Length != 1)
                return;

            var part = constraint.ConstraintParts[0];
            if (!part.HelperClass.IsType(NUnitFrameworkConstants.FullNameOfTypeIs, context.Compilation)
                || part.HasIncompatiblePrefixes()
                || part.Suffixes.Count != 0
                || part.GetConstraintName() != NUnitFrameworkConstants.NameOfIsEqualTo)
            {
                return;
            }

            var expected = part.GetExpectedArgument();
            if (expected?.Type is null || expected.Type.NullableAnnotation == NullableAnnotation.Annotated
                || !SymbolEqualityComparer.Default.Equals(expected.Type, getType.Type))
            {
                return;
            }

            // GetType() sees the union itself, but NUnit 5.1 unwraps it for Is.TypeOf.
            if (nunitVersion >= FirstNUnitVersionWithUnionSupport &&
                (receiverType.IsUnion(context.CancellationToken) || IsBoxedUnion(getType.Instance, context.CancellationToken)))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(descriptor, getType.Syntax.GetLocation()));
        }

        private static bool IsBoxedUnion(IOperation receiver, CancellationToken cancellationToken)
        {
            if (receiver.Type?.IsReferenceType != true)
                return false;

            // A local declared as object can hide the boxing conversion in its initializer.
            if (receiver is ILocalReferenceOperation local &&
                local.Local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken)
                    is VariableDeclaratorSyntax { Initializer: { } initializer } &&
                receiver.SemanticModel?.GetOperation(initializer, cancellationToken) is IVariableInitializerOperation operation)
            {
                receiver = operation.Value;
            }

            return receiver is IConversionOperation { Conversion.IsUserDefined: false, Operand.Type: { } sourceType } &&
                sourceType.IsUnion(cancellationToken);
        }
    }
}
