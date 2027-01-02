using Expressif.Bindings;
using Expressif.Syntax;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Numeric;

public sealed class ConstantsTest
{
    [Conformance]
    public void Constants_References(string source, decimal expected)
    {
        var expression = ExpressionBinder.BindClosed(ExpressionParser.Parse(source));

        Assert.That(expression.Evaluate(null), Is.EqualTo(expected));
    }
}
