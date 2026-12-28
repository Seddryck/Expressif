using Expressif.Functions;
using Expressif.Library.Text.Character;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Text.Character;

public class TrailingCharactersTest
{
    [Conformance]
    public void RemoveLastChar_Valid(string? value, string? expected)
        => Assert.That(new RemoveLastChar().Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void RemoveLineEnd_Valid(string? value, string? expected)
        => Assert.That(new RemoveLineEnd().Evaluate(value), Is.EqualTo(expected));

    [TestCase("remove-last-char", "hell")]
    [TestCase("chop", "hell")]
    [TestCase("remove-line-end", "hello")]
    [TestCase("chomp", "hello")]
    public void Evaluate_ResolvesNames(string name, string expected)
    {
        var expression = TestExpression.Create(name);
        Assert.That(expression.Evaluate("hello"), Is.EqualTo(expected));
        Assert.That(expression.Evaluate("hello\r\n\r\n"), Is.EqualTo("hello\r\n"));
    }

    [Test]
    public void Evaluate_UnsupportedInput_ReturnsNull()
    {
        Assert.That(((IFunction)new RemoveLastChar()).Evaluate(42), Is.Null);
        Assert.That(((IFunction)new RemoveLineEnd()).Evaluate(42), Is.Null);
    }
}
