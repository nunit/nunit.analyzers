namespace NUnit.Analyzers.CancelAfterTokenUsage
{
    internal static class CancelAfterTokenUsageConstants
    {
        internal const string Title = "A test with CancelAfter must use its CancellationToken";
        internal const string Message = "The test method '{0}' never uses its CancellationToken, so CancelAfter can't stop it";
        internal const string Description = "CancelAfter only cancels a CancellationToken. A test that never uses the token isn't stopped.";
    }
}
