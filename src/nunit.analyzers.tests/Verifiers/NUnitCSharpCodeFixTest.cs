using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Testing;

namespace NUnit.Analyzers.Tests.Verifiers
{
    internal class NUnitCSharpCodeFixTest<TAnalyzer, TCodeFix> : CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        public NUnitCSharpCodeFixTest()
        {
            this.OptionsTransforms.Add(options =>
            options.WithChangedOption(
                FormattingOptions.NewLine,
                LanguageNames.CSharp,
                "\n"));

            this.ReferenceAssemblies = TestSetup.ReferenceAssemblies;
            TestSetup.Configure(this.TestState);
        }

        protected override ParseOptions CreateParseOptions()
        {
            return TestSetup.AugmentParseOptions(base.CreateParseOptions());
        }

        protected override CompilationOptions CreateCompilationOptions()
        {
            return TestSetup.AugmentCompilationOptions(base.CreateCompilationOptions());
        }
    }
}
