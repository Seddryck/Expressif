using System.Text.RegularExpressions;
using Expressif.Functions;
using Expressif.Library.Text.Concatenation;
using Expressif.Testing.Conformance;

namespace Expressif.Testing.Text.Concatenation;

public class ReplacementFunctionsTest
{
    [Conformance]
    public void ReplaceRegex_Valid(string? value, string pattern, string replacement, string? expected)
        => Assert.That(new ReplaceRegex(() => pattern, () => replacement).Evaluate(value), Is.EqualTo(expected));

    [Conformance]
    public void ReplaceSubstring_Valid(string? value, string pattern, string replacement, string? expected)
        => Assert.That(new ReplaceSubstring(() => pattern, () => replacement).Evaluate(value), Is.EqualTo(expected));

    [TestCase("replace-substring")]
    [TestCase("replace-regex")]
    public void Evaluate_NamedArgumentsReadEnclosingRecord(string name)
    {
        var expression = TestExpression.Create($".text | {name}(replacement := .target, pattern := .source)");
        Assert.That(expression.Evaluate(new { text = "aba", source = "a", target = "x" }), Is.EqualTo("xbx"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Evaluate_ReadsArgumentsOnceInOrder(bool regex)
    {
        var calls = new List<string>();
        string Read(string text)
        {
            calls.Add(text);
            return text;
        }

        IFunction<string?, string?> function = regex
            ? new ReplaceRegex(() => Read("a"), () => Read("b"))
            : new ReplaceSubstring(() => Read("a"), () => Read("b"));
        Assert.That(function.Evaluate("aaa"), Is.EqualTo("bbb"));
        Assert.That(function.Evaluate("x"), Is.EqualTo("x"));
        Assert.That(((IFunction)function).Evaluate(42), Is.Null);
        Assert.That(calls, Is.EqualTo(new[] { "a", "b", "a", "b" }));
    }

    [Test]
    public void Evaluate_InvalidPattern_Throws()
        => Assert.Throws<RegexParseException>(() => new ReplaceRegex(() => "[", () => "x").Evaluate("abc"));

    [Test]
    public void Evaluate_PathologicalPattern_TimesOut()
        => Assert.Throws<RegexMatchTimeoutException>(() => new ReplaceRegex(() => "(a+)+$", () => "x")
            .Evaluate(new string('a', 10000) + "!"));
}
