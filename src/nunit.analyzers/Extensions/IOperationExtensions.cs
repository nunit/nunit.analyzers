using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace NUnit.Analyzers.Extensions
{
    public static class IOperationExtensions
    {
        public static string? GetName(this IOperation @this)
        {
            return @this switch
            {
                IMemberReferenceOperation memberReference => memberReference.Member.Name,
                IInvocationOperation invocation => invocation.TargetMethod?.Name,
                _ => null
            };
        }

        public static IOperation? GetInstance(this IOperation @this)
        {
            // For an extension method on a constraint expression, e.g. 'Has.Property("Name").MyConstraint()',
            // the instance is its 'this' argument.
            return @this switch
            {
                IMemberReferenceOperation memberReference => memberReference.Instance,
                IInvocationOperation { TargetMethod: { IsExtensionMethod: true } method } invocation
                    when method.Parameters[0].Type.IsConstraintExpression()
                    => invocation.GetArgumentOperation(method.Parameters[0].Name),
                IInvocationOperation invocation => invocation.Instance,
                _ => null
            };
        }

        public static IEnumerable<IOperation> SplitCallChain(this IOperation @this)
        {
            var stack = new Stack<IOperation>();

            var current = @this;
            while (current is not null)
            {
                stack.Push(current);
                current = current.GetInstance();
            }

            return stack;
        }

        public static IOperation? GetArgumentOperation(this IInvocationOperation @this, string parameterName)
        {
            var argument = @this.Arguments.FirstOrDefault(a => a.Parameter?.Name == parameterName)?.Value;

            if (argument is IConversionOperation { IsImplicit: true, Conversion: { IsUserDefined: false } } conversionOperation)
                argument = conversionOperation.Operand;

            return argument;
        }
    }
}
