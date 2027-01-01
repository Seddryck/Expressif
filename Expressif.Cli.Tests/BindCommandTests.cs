using System.Text.Json;
using Expressif.Cli.Commands;

namespace Expressif.Cli.Tests;

[NonParallelizable]
public class BindCommandTests
{
    private const string BoundaryPipeline = "{1, 2, 3} | map(add(1)) | reverse | map(multiply(2))";

    [TestCase("^^^$1")]
    [TestCase("add(^^^$1)")]
    public async Task Bind_TupleRoot_PreservesScope(string source)
    {
        var result = await InvokeAsync("bind", source);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("ScopedTupleProjection"));
            Assert.That(result.StdOut, Does.Contain("^^^$1"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("tree", "Function: map [Streaming]", "Function: reverse [Materializing]")]
    [TestCase("yaml", "arrayEvaluationBehavior: \"Streaming\"", "arrayEvaluationBehavior: \"Materializing\"")]
    public async Task Bind_MapAroundReverse_PreservesBoundaries(string output, string streaming, string materializing)
    {
        var result = await InvokeAsync("bind", BoundaryPipeline, "--output", output);

        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success), result.StdErr);
        var annotations = result.StdOut.Split('\n')
            .Where(line => line.Contains(streaming) || line.Contains(materializing))
            .Select(line => line.Trim().TrimStart('├', '└', '─', ' '));
        Assert.That(annotations, Is.EqualTo(new[] { streaming, materializing, streaming }));
    }

    [Test]
    public async Task Bind_Json_AttachesBehaviorOnlyToApplicableFunctions()
    {
        var result = await InvokeAsync("bind", BoundaryPipeline, "--output", "json");
        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success), result.StdErr);
        using var document = JsonDocument.Parse(result.StdOut);
        var nodes = document.RootElement.GetProperty("Children");

        Assert.That(nodes[0].TryGetProperty("ArrayEvaluationBehavior", out _), Is.False);
        Assert.That(nodes.EnumerateArray().Skip(1).Select(node => (
            node.GetProperty("Name").GetString(), node.GetProperty("ArrayEvaluationBehavior").GetString())),
            Is.EqualTo(new[] { ("map", "Streaming"), ("reverse", "Materializing"), ("map", "Streaming") }));
        var add = nodes[1].GetProperty("Children")[0].GetProperty("Children")[0];
        Assert.That(add.GetProperty("Name").GetString(), Is.EqualTo("add"));
        Assert.That(add.TryGetProperty("ArrayEvaluationBehavior", out _), Is.False);
    }

    [TestCase("map(add(1)) | map(multiply(2))", "map [Streaming]", 2)]
    [TestCase("map(pairwise)", "pairwise [Buffering]", 1)]
    [TestCase("fold(sum)", "fold [Reducing]", 1)]
    public async Task Bind_Tree_AnnotatesEachCall(string expression, string annotation, int count)
    {
        var result = await InvokeAsync("bind", expression);
        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success), result.StdErr);
        Assert.That(result.StdOut.Split('\n').Count(line => line.Contains($"Function: {annotation}")), Is.EqualTo(count));
    }

    [TestCase("tree")]
    [TestCase("json")]
    [TestCase("yaml")]
    public async Task Parse_DoesNotIncludeArrayBehavior(string output)
    {
        var result = await InvokeAsync("parse", BoundaryPipeline, "--output", output);
        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success), result.StdErr);
        Assert.That(result.StdOut, Does.Not.Contain("ArrayEvaluationBehavior").IgnoreCase);
        Assert.That(result.StdOut, Does.Not.Contain("[Streaming]").And.Not.Contain("[Materializing]"));
    }

    [Test]
    public async Task Bind_ValidExpression_DefaultsToHumanReadableTree()
    {
        var result = await InvokeAsync("bind", "trim | multiply(1.21) | round(2)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith("OpenExpression"));
            Assert.That(result.StdOut, Does.Contain("Function: trim"));
            Assert.That(result.StdOut, Does.Contain("Arg[0]: Literal = 1.21"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_TypedPipeline_UsesLogicalPlanCoercions()
    {
        var result = await InvokeAsync("bind", "1 | upper | add(2)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Match(
                "Function: coerce-text[\\s\\S]*Function: upper[\\s\\S]*Function: coerce-numeric"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_PredicateOnlyExpression_IsValid()
    {
        var result = await InvokeAsync("bind", "even");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Function: is-even"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_BinaryPredicate_PreservesBothOperands()
    {
        var result = await InvokeAsync("bind", "even |AND greater-than(5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Function: and"));
            Assert.That(result.StdOut, Does.Contain("Arg[0]: OpenExpression"));
            Assert.That(result.StdOut, Does.Contain("Arg[1]: OpenExpression"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_ClosedFunctionPredicateArgument_ResolvesNestedFunction()
    {
        var result = await InvokeAsync("bind", "even |or greater-than(45 | add(17))");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Arg[0]: InputExpression"));
            Assert.That(result.StdOut, Does.Contain("Function: add"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_FieldShorthand_ShowsBinderGeneratedFunction()
    {
        var result = await InvokeAsync("bind", ".name");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Function: field (from CurrentField)"));
            Assert.That(result.StdOut, Does.Contain("Arg[0]: Literal = \"name\""));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_JsonOutput_IsMachineReadable()
    {
        var result = await InvokeAsync("bind", "add(2)", "--output", "json");
        using var document = JsonDocument.Parse(result.StdOut);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(document.RootElement.GetProperty("Kind").GetString(), Is.EqualTo("OpenExpression"));
            Assert.That(document.RootElement.GetProperty("Children")[0].GetProperty("Name").GetString(), Is.EqualTo("add"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_YamlOutput_IsStructured()
    {
        var result = await InvokeAsync("bind", "add(2)", "--output", "yaml");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith("kind: \"OpenExpression\""));
            Assert.That(result.StdOut, Does.Contain("name: \"add\""));
            Assert.That(result.StdOut, Does.Contain("children:"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Bind_UnknownFunction_ReturnsBindingDiagnosticAndNonZeroExitCode()
    {
        var result = await InvokeAsync("bind", "does-not-exist");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("Unknown function 'system::does-not-exist'."));
        });
    }

    [Test]
    public async Task Bind_InvalidSyntax_ReturnsParserDiagnosticAndNonZeroExitCode()
    {
        var result = await InvokeAsync("bind", "add(");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("Syntax error"));
        });
    }

    [Test]
    public async Task Bind_UnsupportedOutput_ReturnsClearError()
    {
        var result = await InvokeAsync("bind", "trim", "--output", "xml");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("tree, json, yaml"));
        });
    }

    private static async Task<InvocationResult> InvokeAsync(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        Console.SetOut(stdout);
        Console.SetError(stderr);

        try
        {
            var exitCode = await CliInvoker.InvokeAsync(args);
            return new InvocationResult(exitCode, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    private sealed record InvocationResult(int ExitCode, string StdOut, string StdErr);
}
