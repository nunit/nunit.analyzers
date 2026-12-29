using System;

namespace NUnit.Analyzers
{
    public abstract class BaseAssertionAnalyzer : BaseAssertionAnalyzer<object>
    {
        private protected static readonly Version FirstNUnitVersionWithUnionSupport = new(5, 1);
    }
}
