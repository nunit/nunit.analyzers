using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Analyzers.Constants;
using NUnit.Analyzers.Extensions;

namespace NUnit.Analyzers.OneTimeSetUpTearDownMustBeStatic
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OneTimeSetUpTearDownMustBeStaticAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor descriptor = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.OneTimeSetUpTearDownMustBeStatic,
            title: OneTimeSetUpTearDownMustBeStaticConstants.Title,
            messageFormat: OneTimeSetUpTearDownMustBeStaticConstants.Message,
            category: Categories.Structure,
            defaultSeverity: DiagnosticSeverity.Error,
            description: OneTimeSetUpTearDownMustBeStaticConstants.Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(descriptor);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        private static void AnalyzeType(SymbolAnalysisContext context)
        {
            var typeSymbol = (INamedTypeSymbol)context.Symbol;

            if (!typeSymbol.IsInstancePerTestCaseFixture(context.Compilation))
                return;

            foreach (var method in typeSymbol.GetMembers().OfType<IMethodSymbol>())
            {
                if (!method.IsStatic && HasOneTimeSetUpOrTearDownAttribute(method, context.Compilation))
                {
                    context.ReportDiagnostic(Diagnostic.Create(descriptor, method.Locations[0]));
                }
            }
        }

        private static bool HasOneTimeSetUpOrTearDownAttribute(IMethodSymbol method, Compilation compilation)
        {
            for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod)
            {
                if (current.GetAttributes().Any(attribute =>
                    attribute.AttributeClass.IsType(NUnitFrameworkConstants.FullNameOfTypeOneTimeSetUpAttribute, compilation) ||
                    attribute.AttributeClass.IsType(NUnitFrameworkConstants.FullNameOfTypeOneTimeTearDownAttribute, compilation)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
