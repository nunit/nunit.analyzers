using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;

namespace NUnit.Analyzers.CancelAfterTokenUsage
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CancelAfterTokenUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor cancellationTokenNotUsed = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.CancelAfterTokenUsage,
            title: CancelAfterTokenUsageConstants.Title,
            messageFormat: CancelAfterTokenUsageConstants.Message,
            category: Categories.Structure,
            defaultSeverity: DiagnosticSeverity.Warning,
            description: CancelAfterTokenUsageConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(cancellationTokenNotUsed);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(AnalyzeCompilationStart);
        }

        private static void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            // Null if this version of NUnit has no CancelAfterAttribute.
            INamedTypeSymbol? cancellationTokenType = context.Compilation.GetImplicitCancellationTokenType();
            INamedTypeSymbol? cancelAfterType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
            if (cancellationTokenType is null || cancelAfterType is null)
                return;

            context.RegisterSymbolStartAction(
                symbolContext => AnalyzeType(symbolContext, cancellationTokenType, cancelAfterType),
                SymbolKind.NamedType);
        }

        private static void AnalyzeType(
            SymbolStartAnalysisContext context,
            INamedTypeSymbol cancellationTokenType,
            INamedTypeSymbol cancelAfterType)
        {
            var type = (INamedTypeSymbol)context.Symbol;
            bool fixtureHasCancelAfter = type.GetAllAttributes().Any(IsCancelAfter);

            var testMethods = type.GetMembers().OfType<IMethodSymbol>()
                .Where(m => !m.IsAbstract
                    && (fixtureHasCancelAfter || HasAttribute(m, IsCancelAfter))
                    && HasAttribute(m, a => a.IsTestMethodAttribute(context.Compilation)))
                .ToImmutableArray();

            if (testMethods.IsEmpty)
                return;

            // A test may use the token through another method of the fixture, so look at them all.
            var usages = new ConcurrentDictionary<ISymbol, MethodUsage>(SymbolEqualityComparer.Default);

            context.RegisterOperationBlockAction(blockContext =>
            {
                if (blockContext.OwningSymbol is IMethodSymbol method &&
                    SymbolEqualityComparer.Default.Equals(method.ContainingType, type))
                {
                    // NUnit passes its token as the last argument of a test.
                    var testToken = testMethods.Contains(method, SymbolEqualityComparer.Default)
                        ? method.Parameters.LastOrDefault()
                        : null;

                    usages[method] = GetUsage(blockContext.OperationBlocks, type, cancellationTokenType, testToken);
                }
            });

            context.RegisterSymbolEndAction(endContext =>
            {
                foreach (var testMethod in testMethods)
                {
                    if (usages.ContainsKey(testMethod) && !UsesToken(testMethod, usages))
                    {
                        endContext.ReportDiagnostic(Diagnostic.Create(
                            cancellationTokenNotUsed,
                            testMethod.Locations[0],
                            testMethod.Name));
                    }
                }
            });

            bool IsCancelAfter(AttributeData attribute) => cancelAfterType.IsAssignableFrom(attribute.AttributeClass);
        }

        private static bool HasAttribute(IMethodSymbol method, Func<AttributeData, bool> predicate)
        {
            for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod)
            {
                if (current.GetAttributes().Any(predicate))
                    return true;
            }

            return false;
        }

        private static MethodUsage GetUsage(
            ImmutableArray<IOperation> blocks,
            INamedTypeSymbol type,
            INamedTypeSymbol cancellationTokenType,
            IParameterSymbol? testToken)
        {
            var calledMethods = new List<ISymbol>();

            foreach (var operation in blocks.SelectMany(GetEvaluatedOperations))
            {
                if (IsPossibleTestToken(operation, cancellationTokenType, testToken))
                    return MethodUsage.Token;

                IMethodSymbol? calledMethod = operation switch
                {
                    IInvocationOperation invocation => invocation.TargetMethod,
                    IMethodReferenceOperation reference => reference.Method,
                    IPropertyReferenceOperation reference => reference.Property.GetMethod,
                    _ => null,
                };

                if (calledMethod is null)
                    continue;

                if (SymbolEqualityComparer.Default.Equals(calledMethod.ContainingType.OriginalDefinition, type.OriginalDefinition))
                    calledMethods.Add(calledMethod.OriginalDefinition);
                else if (IsBaseType(calledMethod.ContainingType, type))
                    return MethodUsage.Token; // We can't see what a base class does, so give it the benefit of the doubt.
            }

            return new MethodUsage(calledMethods);
        }

        // Leaves out the argument of nameof, and variables that are assigned without being read.
        private static IEnumerable<IOperation> GetEvaluatedOperations(IOperation operation)
        {
            if (operation is INameOfOperation)
                yield break;

            if (!IsOnlyWritten(operation))
                yield return operation;

            foreach (var child in operation.Children)
            {
                foreach (var descendant in GetEvaluatedOperations(child))
                    yield return descendant;
            }
        }

        private static bool IsOnlyWritten(IOperation operation) => operation.Parent switch
        {
            ISimpleAssignmentOperation assignment => assignment.Target == operation,
            IArgumentOperation argument => argument.Parameter?.RefKind == RefKind.Out,
            _ => false,
        };

        // Includes fields and properties, because a SetUp method may have stored the token there.
        private static bool IsPossibleTestToken(
            IOperation operation,
            INamedTypeSymbol cancellationTokenType,
            IParameterSymbol? testToken)
        {
            if (!SymbolEqualityComparer.Default.Equals(operation.Type, cancellationTokenType))
                return false;

            return operation switch
            {
                IParameterReferenceOperation reference => SymbolEqualityComparer.Default.Equals(reference.Parameter, testToken),
                IFieldReferenceOperation => true,
                IInvocationOperation => true,
                IPropertyReferenceOperation reference =>
                    !SymbolEqualityComparer.Default.Equals(reference.Property.ContainingType, cancellationTokenType) &&
                    reference.Property.ContainingType.GetFullMetadataName() != "System.Threading.CancellationTokenSource",
                _ => false,
            };
        }

        private static bool IsBaseType(INamedTypeSymbol candidate, INamedTypeSymbol type)
        {
            for (var baseType = type.BaseType;
                baseType is not null && baseType.SpecialType != SpecialType.System_Object;
                baseType = baseType.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(baseType.OriginalDefinition, candidate.OriginalDefinition))
                    return true;
            }

            return false;
        }

        private static bool UsesToken(IMethodSymbol testMethod, ConcurrentDictionary<ISymbol, MethodUsage> usages)
        {
            var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            var toVisit = new Stack<ISymbol>();
            toVisit.Push(testMethod);

            while (toVisit.Count > 0)
            {
                var method = toVisit.Pop();
                if (!visited.Add(method) || !usages.TryGetValue(method, out var usage))
                    continue;

                if (usage.UsesToken)
                    return true;

                foreach (var calledMethod in usage.CalledMethods)
                    toVisit.Push(calledMethod);
            }

            return false;
        }

        private sealed class MethodUsage
        {
            public static readonly MethodUsage Token = new MethodUsage();

            public MethodUsage(IReadOnlyList<ISymbol> calledMethods)
            {
                this.CalledMethods = calledMethods;
            }

            private MethodUsage()
            {
                this.UsesToken = true;
                this.CalledMethods = Array.Empty<ISymbol>();
            }

            public bool UsesToken { get; }

            public IReadOnlyList<ISymbol> CalledMethods { get; }
        }
    }
}
