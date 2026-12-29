namespace NUnit.Analyzers.NullConstraintUsage
{
    internal static class NullConstraintUsageAnalyzerConstants
    {
        internal const string Title = "Invalid NullConstraint usage";
        internal const string Message = "The type of the actual argument - '{0}' - can never be null";
        internal const string Description = "NullConstraint is allowed for reference types, nullable value types and, from NUnit 5.1, union types.";
    }
}
