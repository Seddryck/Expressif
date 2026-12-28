using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using Expressif.Cli.Application;
using Expressif.Cli.Commands;
using Expressif.Cli.Expressions;
using Expressif.Cli.Infrastructure;
using Expressif.Cli.Inputs;
using Expressif.Library.Catalog;
using Expressif.Library.Composition;
using Expressif.Planning;
using Expressif.Syntax;

namespace Expressif.Cli.Tests;

[NonParallelizable]
public class CliCommandTests
{
    private readonly List<string> tempFilesToDelete = [];
    private FakeExpressionService expressions = null!;
    private Func<string, object?>? sourceResolver;

    [SetUp]
    public void SetUp()
    {
        expressions = new FakeExpressionService();
        sourceResolver = null;
    }

    [Test]
    public void DiagnosticWriter_Colorize_UsesAnsiRedOnlyWhenEnabled()
    {
        const string message = "Syntax error [EXPR1001]";

        Assert.Multiple(() =>
        {
            Assert.That(
                CommandDiagnosticWriter.Colorize(message, useColor: true),
                Is.EqualTo("\u001b[31mSyntax error [EXPR1001]\u001b[0m"));
            Assert.That(
                CommandDiagnosticWriter.Colorize(message, useColor: false),
                Is.EqualTo(message));
        });
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var path in tempFilesToDelete)
        {
            if (File.Exists(path))
                File.Delete(path);
        }

        tempFilesToDelete.Clear();
    }

    [TestCase("json", "[{\"Id\":1},\n{\"Id\":2}]", "length", "2")]
    [TestCase("csv", "\"Id\",\"Name\"\r\n\"1\",\"Ada\"\r\n\"2\",\"Bob\"\r\n", "length", "2")]
    [TestCase("csv", "Name,City\n\"Doe, Jane\",London\n", "map(.Name)", "[\"Doe, Jane\"]")]
    [TestCase("json", "{\"items\":[1,null,true]}", ".items", "[1,null,true]")]
    [TestCase("json", "12.5", "add(1)", "13.5")]
    [TestCase("json", "\"hello\"", "length", "5")]
    [TestCase("json", "null", "null-to-empty", "\"(empty)\"")]
    public async Task Evaluate_Stdin_EvaluatesOneValue(string format, string input, string expression, string expected)
    {
        var result = await InvokeWithInputAsync(input, "evaluate", expression, "--format", format, "--output", "json");

        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success), result.StdErr);
        Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
    }

    [TestCase("json", "[", "JSON")]
    [TestCase("csv", "a,b\n1\n", "fields")]
    [TestCase("xml", "", "--format")]
    public async Task Evaluate_Stdin_RejectsInvalidInput(string format, string input, string error)
    {
        var result = await InvokeWithInputAsync(input, "evaluate", "count", "--format", format);

        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
        Assert.That(result.StdOut, Is.Empty);
        Assert.That(result.StdErr, Does.Contain(error));
    }

    [TestCase("--input")]
    [TestCase("--source")]
    public async Task Evaluate_Stdin_RejectsOtherInputs(string option)
    {
        var result = await InvokeWithInputAsync("[]", "evaluate", "count", "--format", "json", option, "other");

        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
        Assert.That(result.StdErr, Does.Contain("--format").And.Contain(option));
    }

    [Test]
    public async Task Evaluate_ValidExpression_ReturnsResultAndSuccessCode()
    {
        var result = await InvokeAsync("evaluate", "absolute | add(5)", "--input", "-12");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("17"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("\"Alice\"", "\"Alice\"")]
    [TestCase("42", "42")]
    [TestCase("#true", "true")]
    [TestCase("{} | first", "null")]
    public async Task Evaluate_JsonOutput_SerializesScalarAsRootValue(string expression, string expected)
    {
        var result = await InvokeAsync("evaluate", expression, "--output", "json");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_JsonPrettyOutput_UsesExistingStyleAndIndentOptions()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--output", "json", "--pretty", "--indent", "4");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("[\n    1,\n    2\n]"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_RawShortcut_PreservesDefaultOutput()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--raw");

        Assert.That(result.StdOut.Trim(), Is.EqualTo("{1, 2}"));
    }

    [Test]
    public async Task Evaluate_OutputAndRawTogether_ReturnsError()
    {
        var result = await InvokeAsync("evaluate", "42", "--output", "json", "--raw");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Does.Contain("mutually exclusive"));
        });
    }

    [Test]
    public async Task Evaluate_PrettyOutputStyle_FormatsStructuredResultAcrossLines()
    {
        var result = await InvokeAsync("evaluate", "{1, T(2, 3)}", "--output-style", "pretty");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{\n  1,\n  T(2, 3)\n}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("raw", "T(1, 2)")]
    [TestCase("json", "[1,2]")]
    public async Task Evaluate_PrettyOutput_InlinesFittingTuple(string output, string expected)
    {
        var result = await InvokeAsync("evaluate", "T(1, 2)", "--output", output, "--pretty");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("raw", "T(\n  \"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\",\n  2\n)")]
    [TestCase("json", "[\n  \"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\",\n  2\n]")]
    public async Task Evaluate_PrettyOutput_ExpandsTupleBeyondPreferredWidth(string output, string expected)
    {
        var expression = "T(\"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\", 2)";

        var result = await InvokeAsync("evaluate", expression, "--output", output, "--pretty");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_PrettyShortcut_WithIndent_UsesRequestedSpaceCount()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--pretty", "--indent", "4");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{\n    1,\n    2\n}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_CompactShortcut_PreservesSingleLineOutput()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--compact");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{1, 2}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("--pretty", "--compact")]
    [TestCase("--pretty", "--output-style", "pretty")]
    public async Task Evaluate_MultipleOutputStyleSelectors_ReturnsError(params string[] options)
    {
        var result = await InvokeAsync(["evaluate", "{1, 2}", .. options]);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Does.Contain("mutually exclusive"));
        });
    }

    [Test]
    public async Task Evaluate_IndentWithCompactOutput_ReturnsError()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--compact", "--indent", "4");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Does.Contain("requires --output-style pretty"));
        });
    }

    [Test]
    public async Task Evaluate_UnknownOutputStyle_ReturnsParseError()
    {
        var result = await InvokeAsync("evaluate", "{1, 2}", "--output-style", "wide");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.Not.EqualTo(ExitCodes.Success));
            Assert.That(result.StdErr, Does.Contain("wide").And.Contain("--output-style"));
        });
    }

    [TestCase("even", "4", "#true")]
    [TestCase("even", "5", "#false")]
    [TestCase("is-even", "4", "#true")]
    public async Task Evaluate_PredicateOnlyExpression_ReturnsBoolean(string expression, string input, string expected)
    {
        var result = await InvokeAsync("evaluate", expression, "--input", input);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("4", "#false")]
    [TestCase("6", "#true")]
    [TestCase("7", "#false")]
    public async Task Evaluate_ComposedPredicateOnlyExpression_ReturnsBoolean(string input, string expected)
    {
        var result = await InvokeAsync("evaluate", "even |AND greater-than(5)", "--input", input);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("-1", "#true")]
    [TestCase("6", "#true")]
    [TestCase("3", "#false")]
    [TestCase("5", "#false")]
    public async Task Evaluate_NestedLowercasePredicateExpression_ReturnsBoolean(string input, string expected)
    {
        var result = await InvokeAsync(
            "evaluate",
            "(even |and greater-than(5)) |or less-than(0)",
            "--input",
            input);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("-3", "#true")]
    [TestCase("-2", "#false")]
    [TestCase("6", "#true")]
    [TestCase("7", "#false")]
    public async Task Evaluate_TwoNestedPredicateBranches_ReturnsBoolean(string input, string expected)
    {
        var result = await InvokeAsync(
            "evaluate",
            "(odd |and less-than(0)) |or (even |and greater-than(5))",
            "--input",
            input);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo(expected));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_PredicateClosedInputExpression_ResolvesNestedFunction()
    {
        var result = await InvokeAsync(
            "evaluate",
            "filter(greater-than(17 | add(17)))",
            "--input",
            "{10,12,13}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_MultipleInputOptions_ReturnsClearError()
    {
        var result = await InvokeAsync("evaluate", "absolute | add(5)", "--input", "-12", "--input", "-5");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Does.Contain("--input"));
            Assert.That(result.StdErr, Does.Contain("single argument"));
        });
    }

    [Test]
    public async Task Evaluate_EmptyStringInput_ReturnsExpectedResult()
    {
        var result = await InvokeAsync("evaluate", "null-to-empty | count-chars", "--input", string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("0"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_ArrayLiteralInput_ReturnsAggregatedResult()
    {
        var result = await InvokeAsync("evaluate", "sum", "--input", "{1,2,2}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("5"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_RecordLiteralInput_ReturnsFieldValue()
    {
        var result = await InvokeAsync("evaluate", ".loc", "--input", "{loc:=\"mons\", temp:=17.5}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("mons"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_TupleLiteralInput_ReturnsTupleField()
    {
        var result = await InvokeAsync("evaluate", "tuple-second", "--input", "T(\"mons\", 17.5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("17.5"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_MapFieldAddSum_RecordArrayLiteralInput_ReturnsExpectedValue()
    {
        var result = await InvokeAsync(
            "evaluate",
            "map(field(value) | add(1)) | sum",
            "--input",
            "{{value:=1}, {value:=2}, {value:=3}}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("9"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_NullResult_WritesLiteralNull()
    {
        var result = await InvokeAsync("evaluate", "{} | first");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("null"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_ClosedExpressionWithoutInput_EvaluatesOnce()
    {
        var result = await InvokeAsync("evaluate", "5 | add(3)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("8"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_ClosedExpressionFromFileWithoutInput_EvaluatesOnce()
    {
        var path = CreateTempFile("5\n| add(3)\n| multiply(2)");

        var result = await InvokeAsync("evaluate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("16"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_LogicalPlan_WithInput_EvaluatesImportedPlan()
    {
        var path = CreateTempFile(CreateLogicalPlanJson("trim | upper"), ".json");

        var result = await InvokeAsync("evaluate", "--plan", path, "--input", "  hello  ");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("HELLO"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_AnalyzedLogicalPlan_WithoutInput_EvaluatesClosedPlan()
    {
        var path = CreateTempFile(CreateAnalyzedLogicalPlanJson("\"hello\" | upper"), ".json");

        var result = await InvokeAsync("evaluate", "--plan", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("HELLO"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_AnalyzedLogicalPlan_IgnoresStoredSchemaAnnotations()
    {
        var json = CreateAnalyzedLogicalPlanJson("upper")
            .Replace("\"type\": \"text\"", "\"type\": 42", StringComparison.Ordinal);
        var path = CreateTempFile(json, ".json");

        var result = await InvokeAsync("evaluate", "--plan", path, "--input", "hello");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("HELLO"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_OpenExpressionWithoutInput_ReturnsInputRequiredError()
    {
        var result = await InvokeAsync("evaluate", "upper");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("The expression is valid, but it requires an input to be evaluated."));
            Assert.That(result.StdErr, Does.Contain("The expression cannot be evaluated without an input because it references 'upper'."));
            Assert.That(result.StdErr, Does.Contain("Provide an input with --input. You can load the expression with --file or a logical plan with --plan."));
        });
    }

    [Test]
    public async Task Evaluate_ClosedEvaluationInputRequired_ButInvalidOpenExpression_ReturnsValidationError()
    {
        expressions.CompileClosedHandler = static (_, _) => throw new ExpressionRequiresInputException("upper");
        expressions.CompileOpenHandler = static (_, _) => throw new NotImplementedFunctionException("unknown");

        var result = await InvokeAsync("evaluate", "upper");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Not.Contain("The expression is valid, but it requires an input to be evaluated."));
            Assert.That(result.StdErr, Does.Contain("unknown"));
        });
    }

    [Test]
    public async Task Evaluate_ClosedExpression_UnexpectedCompileException_ReturnsUnexpectedInternalErrorExitCode()
    {
        expressions.CompileClosedHandler = static (_, _) => throw new InvalidOperationException("boom closed compile");

        var result = await InvokeAsync("evaluate", "5 | add(3)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.UnexpectedInternalError));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unexpected error: boom closed compile"));
        });
    }

    [Test]
    public async Task Evaluate_OpenExpression_UnexpectedCompileException_ReturnsUnexpectedInternalErrorExitCode()
    {
        expressions.CompileOpenHandler = static (_, _) => throw new InvalidOperationException("boom open compile");

        var result = await InvokeAsync("evaluate", "trim | upper", "--input", "abc");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.UnexpectedInternalError));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unexpected error: boom open compile"));
        });
    }

    [Test]
    public async Task Evaluate_ClosedExpression_RuntimeFailure_ReturnsEvaluationExitCode()
    {
        expressions.EvaluateHandler = static (_, _) => throw new InvalidOperationException("boom closed runtime");

        var result = await InvokeAsync("evaluate", "5 | add(3)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.EvaluationFailed));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.StartWith("Evaluation error [EXPR3001]:"));
            Assert.That(result.StdErr, Does.Contain("boom closed runtime"));
        });
    }

    [Test]
    public async Task Evaluate_ExplicitEmptyInput_UsesInputBasedEvaluation()
    {
        var result = await InvokeAsync("evaluate", "trim | upper", "--input", string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("(empty)"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_EvaluationFailure_ReturnsEvaluationExitCode()
    {
        var result = await InvokeAsync("evaluate", "fold(sum)", "--input", "{1, \"abc\", 3}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.EvaluationFailed));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Is.Not.Empty);
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_ProducesSameResultAsInlineExpression()
    {
        var path = CreateTempFile("trim\n| upper\n");

        var result = await InvokeAsync("evaluate", "--file", path, "--input", "  nikola tesla  ");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("NIKOLA TESLA"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_WithUtf8Bom_IsSupported()
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-bom-{Guid.NewGuid():N}.expr");
        File.WriteAllText(path, "trim | upper", new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        try
        {
            var result = await InvokeAsync("evaluate", "--file", path, "--input", "nikola");

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
                Assert.That(result.StdOut.Trim(), Is.EqualTo("NIKOLA"));
                Assert.That(result.StdErr, Is.Empty);
            });
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [TestCase("utf-16-le")]
    [TestCase("utf-16-be")]
    [TestCase("utf-32-le")]
    [TestCase("utf-32-be")]
    public async Task Evaluate_ExpressionFile_WithNonUtf8Bom_ReturnsClearError(string encodingName)
    {
        var encoding = encodingName switch
        {
            "utf-16-le" => System.Text.Encoding.Unicode,
            "utf-16-be" => System.Text.Encoding.BigEndianUnicode,
            "utf-32-le" => new System.Text.UTF32Encoding(bigEndian: false, byteOrderMark: true),
            "utf-32-be" => new System.Text.UTF32Encoding(bigEndian: true, byteOrderMark: true),
            _ => throw new ArgumentOutOfRangeException(nameof(encodingName)),
        };
        var path = Path.Combine(Path.GetTempPath(), $"expressif-bom-{Guid.NewGuid():N}.expr");
        File.WriteAllText(path, "trim | upper", encoding);

        try
        {
            var result = await InvokeAsync("evaluate", "--file", path, "--input", "nikola");

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
                Assert.That(result.StdOut, Is.Empty);
                Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' could not be decoded as UTF-8."));
            });
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Test]
    public async Task Evaluate_ExpressionFile_RelativePath_IsResolvedFromCurrentDirectory()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"expressif-cwd-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);

        var originalDirectory = Directory.GetCurrentDirectory();
        try
        {
            var expressionDirectory = Path.Combine(tempDirectory, "expressions");
            Directory.CreateDirectory(expressionDirectory);

            var expressionPath = Path.Combine(expressionDirectory, "transform.expr");
            File.WriteAllText(expressionPath, "trim | upper");

            Directory.SetCurrentDirectory(tempDirectory);

            var result = await InvokeAsync("evaluate", "--file", Path.Combine("expressions", "transform.expr"), "--input", "nikola");

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
                Assert.That(result.StdOut.Trim(), Is.EqualTo("NIKOLA"));
                Assert.That(result.StdErr, Is.Empty);
            });
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            if (Directory.Exists(tempDirectory))
                Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [Test]
    public async Task Evaluate_BothInlineAndExpressionFile_ReturnsClearError()
    {
        var path = CreateTempFile("trim | upper");

        var result = await InvokeAsync("evaluate", "name | upper", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The expression must be supplied through exactly one source: inline, --file, or --plan."));
        });
    }

    [Test]
    public async Task Evaluate_MissingInlineAndExpressionFile_ReturnsClearError()
    {
        var result = await InvokeAsync("evaluate");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The expression must be supplied through exactly one source: inline, --file, or --plan."));
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_NotFound_ReturnsClearError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-missing-{Guid.NewGuid():N}.expr");
        var result = await InvokeAsync("evaluate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' was not found."));
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_IsDirectory_ReturnsClearError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-dir-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);

        try
        {
            var result = await InvokeAsync("evaluate", "--file", path);

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
                Assert.That(result.StdOut, Is.Empty);
                Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' is a directory."));
            });
        }
        finally
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
    }

    [Test]
    public async Task Evaluate_ExpressionFile_Empty_ReturnsClearError()
    {
        var path = CreateTempFile(" \r\n\t ");

        var result = await InvokeAsync("evaluate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' is empty."));
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_InvalidUtf8_ReturnsClearError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-invalid-utf8-{Guid.NewGuid():N}.expr");
        File.WriteAllBytes(path, [0xC3, 0x28]);

        try
        {
            var result = await InvokeAsync("evaluate", "--file", path);

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
                Assert.That(result.StdOut, Is.Empty);
                Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' could not be decoded as UTF-8."));
            });
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Test]
    public async Task Evaluate_ExpressionFile_AccessFailure_ReturnsClearError()
    {
        var path = CreateTempFile("trim | upper");
        using var lockStream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var result = await InvokeAsync("evaluate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.StartWith($"Expression file '{path}' could not be accessed:"));
        });
    }

    [Test]
    public async Task Evaluate_ExpressionFile_InvalidExpression_ReturnsSourceAwareError()
    {
        var path = CreateTempFile("trim | upper)");

        var result = await InvokeAsync("evaluate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain($"The expression loaded from '{path}' is invalid:"));
            Assert.That(result.StdErr, Does.Match("(?i)line"));
        });
    }

    [Test]
    public async Task Run_BatchEnumerable_EvaluatesEachDirectElementAndReturnsSuccess()
    {
        var result = await InvokeAsync("run", "absolute", "--batch", "{1, -2, 3}");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_JsonOutput_SerializesEachResultIndependently()
    {
        var result = await InvokeAsync("run", "record(...)", "--batch", "{{name := \"Alice\"}, {age := 42}}", "--output", "json");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Replace("\r", string.Empty), Is.EqualTo("{\"name\":\"Alice\"}\n{\"age\":42}\n"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_PrettyOutputStyle_FormatsEveryStructuredResult()
    {
        var result = await InvokeAsync("run", "reverse", "--batch", "{{1, 2}}", "--output-style", "pretty");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{\n  2,\n  1\n}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_PrettyShortcut_WithTabIndent_UsesTabs()
    {
        var result = await InvokeAsync("run", "reverse", "--batch", "{{1, 2}}", "--pretty", "--indent", "tab");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{\n\t2,\n\t1\n}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_BatchNestedEnumerable_EnumeratesOnlyOuterInput()
    {
        var result = await InvokeAsync("run", "count", "--batch", "{{1, 2, 3}, {4, 5}}");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "3", "2" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_BatchEmptyEnumerable_ProducesNoOutputAndSuccess()
    {
        var result = await InvokeAsync("run", "absolute", "--batch", "{}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_BatchSingleElementEnumerable_ProducesSingleOutput()
    {
        var result = await InvokeAsync("run", "absolute", "--batch", "{5}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("5"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ScalarInput_IsAcceptedAsSingleElementSequence()
    {
        var result = await InvokeAsync("run", "add(1)", "--input", "42");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("43"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ScalarInput_WithWhitespaceWordSequence_IsAcceptedWithoutManualQuoting()
    {
        var result = await InvokeAsync("run", "upper", "--input", "nikola tesla");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("NIKOLA TESLA"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ScalarInput_WithBacktickAndWhitespace_IsAcceptedWithoutManualQuoting()
    {
        var result = await InvokeAsync("run", "count-chars", "--input", "nik`ola tesla");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("13"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ExplicitNullToken_RemainsTypedNull()
    {
        var result = await InvokeAsync("run", "null-to-empty | count-chars", "--input", "#null");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("0"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_MultipleInputOptions_EachOccurrenceDefinesOneRow()
    {
        var result = await InvokeAsync("run", "null-to-empty | count-chars", "--input", "1", "--input", "{2, 3}", "--input", "4");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "1", "0", "1" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_InputRecordWithDuplicateFields_ReturnsClearError()
    {
        var result = await InvokeAsync("run", "count", "--input", "{name := \"alice\", name := \"bob\"}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.EvaluationFailed));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.StartWith("Runtime error [EXPR4001]:"));
            Assert.That(result.StdErr, Does.Contain("Duplicate field 'name' in record literal."));
            Assert.That(result.StdErr, Does.Contain("Input row: 1"));
        });
    }

    [Test]
    public async Task Run_BatchOption_ScalarValue_ReturnsClearEnumerableError()
    {
        var result = await InvokeAsync("run", "add(1)", "--batch", "42");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The --batch option requires an enumerable value."));
        });
    }

    [Test]
    public async Task Run_BatchOption_RecordValue_ReturnsClearEnumerableError()
    {
        var result = await InvokeAsync("run", "count", "--batch", "{name := \"alice\", age := 32}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The --batch option requires an enumerable value."));
        });
    }

    [Test]
    public async Task Run_BatchOption_RepeatedEqualsSyntax_ReturnsDuplicateError()
    {
        var result = await InvokeAsync("run", "trim", "--batch=a", "--batch=b");

        Assert.That(result.StdErr, Does.Contain("The --batch option can only be specified once."));
    }

    [Test]
    public async Task Run_BatchOption_RepeatedBareTokens_DoesNotReturnDuplicateError()
    {
        var result = await InvokeAsync("run", "trim", "--batch", "--batch");

        Assert.That(result.StdErr, Does.Not.Contain("The --batch option can only be specified once."));
    }

    [Test]
    public async Task Run_SourceEnumerableExpression_EvaluatesEachRow()
    {
        var sourcePath = CreateTempFile("{1, -2, 3}");

        var result = await InvokeAsync("run", "absolute", "--source", sourcePath);

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_SourceCsv_EvaluatesCompleteRecordArrayOnce()
    {
        var sourcePath = CreateTempFile($"name,age{Environment.NewLine}Alice,32{Environment.NewLine}Bob,41", ".csv");
        var result = await InvokeAsync("evaluate", "count", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("2"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_SourceCsvScalar_EvaluatesCompleteValueArrayOnce()
    {
        var sourcePath = CreateTempFile($"value{Environment.NewLine}10{Environment.NewLine}20{Environment.NewLine}30", ".csv");
        var result = await InvokeAsync("evaluate", "sum", "--source", sourcePath, "--scalar");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("60"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_SourceCsv_WithSourceOptions_UsesConfiguredProfile()
    {
        var sourcePath = CreateTempFile($"value;ignored{Environment.NewLine}10;x{Environment.NewLine}20;y", ".csv");
        var result = await InvokeAsync(
            "evaluate", "count", "--source", sourcePath,
            "--source-option", "delimiter=\";\"");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("2"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("name,age", false)]
    [TestCase("name", true)]
    public async Task Evaluate_SourceCsvHeaderOnly_EvaluatesEmptyArray(string header, bool scalar)
    {
        var sourcePath = CreateTempFile(header, ".csv");
        var arguments = scalar
            ? new[] { "evaluate", "count", "--source", sourcePath, "--scalar" }
            : new[] { "evaluate", "count", "--source", sourcePath };
        var result = await InvokeAsync(arguments);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("0"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_CollectRepeatedSources_PreservesDocumentRootsAndNulls()
    {
        var arrayPath = CreateTempFile("[1, 2]", ".json");
        var objectPath = CreateTempFile("{\"name\":\"Alice\"}", ".json");
        var nullPath = CreateTempFile("null", ".json");

        var countResult = await InvokeAsync(
            "evaluate", "count",
            "--source", arrayPath,
            "--source", objectPath,
            "--source", nullPath,
            "--collect");
        var nestedArrayResult = await InvokeAsync(
            "evaluate", "first | count",
            "--source", arrayPath,
            "--source", objectPath,
            "--collect");

        Assert.Multiple(() =>
        {
            Assert.That(countResult.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(countResult.StdOut.Trim(), Is.EqualTo("3"));
            Assert.That(countResult.StdErr, Is.Empty);
            Assert.That(nestedArrayResult.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(nestedArrayResult.StdOut.Trim(), Is.EqualTo("2"));
            Assert.That(nestedArrayResult.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_CollectRepeatedSources_PreservesSourceOrder()
    {
        var firstPath = CreateTempFile("2", ".json");
        var secondPath = CreateTempFile("1", ".json");

        var result = await InvokeAsync(
            "evaluate", "first",
            "--source", firstPath,
            "--source", secondPath,
            "--collect");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("2"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_CollectWildcard_OrdersMatchesOrdinally()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"expressif-collect-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "b.json"), "2");
            File.WriteAllText(Path.Combine(directory, "a.json"), "1");

            var result = await InvokeAsync(
                "evaluate", "first",
                "--source", Path.Combine(directory, "*.json"),
                "--collect");

            Assert.Multiple(() =>
            {
                Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
                Assert.That(result.StdOut.Trim(), Is.EqualTo("1"));
                Assert.That(result.StdErr, Is.Empty);
            });
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Test]
    public async Task Evaluate_CollectInvalidJson_IdentifiesSource()
    {
        var sourcePath = CreateTempFile("{", ".json");

        var result = await InvokeAsync("evaluate", "count", "--source", sourcePath, "--collect");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain($"Invalid JSON syntax in '{sourcePath}':"));
        });
    }

    [Test]
    public async Task Evaluate_CollectUnmatchedWildcard_ReturnsClearError()
    {
        var pattern = Path.Combine(Path.GetTempPath(), $"expressif-{Guid.NewGuid():N}-*.json");

        var result = await InvokeAsync("evaluate", "count", "--source", pattern, "--collect");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo($"Source pattern '{pattern}' did not match any files."));
        });
    }

    [Test]
    public async Task Evaluate_CollectNonJsonSource_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("1", ".txt");

        var result = await InvokeAsync("evaluate", "count", "--source", sourcePath, "--collect");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo(
                $"The source '{sourcePath}' is not a JSON document. The --collect option only supports JSON sources."));
        });
    }

    [TestCase(new[] { "--collect" }, "The --collect option requires --source.")]
    [TestCase(new[] { "--source", "first.json", "--source", "second.json" }, "The --source option can only be repeated with --collect.")]
    [TestCase(new[] { "--source", "source.json", "--collect", "--scalar" }, "The --scalar option cannot be combined with --collect.")]
    [TestCase(new[] { "--source", "source.json", "--collect", "--source-option", "header=#true" }, "The --source-option option cannot be combined with --collect.")]
    public async Task Evaluate_InvalidCollectionOptionCombination_ReturnsClearError(string[] options, string expectedError)
    {
        var result = await InvokeAsync(["evaluate", "count", .. options]);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo(expectedError));
        });
    }

    [Test]
    public async Task Evaluate_SourceAndInputTogether_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("name", ".csv");
        var result = await InvokeAsync("evaluate", "count", "--source", sourcePath, "--input", "value");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The --source option cannot be combined with --input."));
        });
    }

    [TestCase("--scalar", "The --scalar option requires --source.")]
    [TestCase("--source-option", "The --source-option option requires --source.")]
    public async Task Evaluate_SourceDependentOptionWithoutSource_ReturnsClearError(string option, string expectedError)
    {
        var arguments = option == "--source-option"
            ? new[] { "evaluate", "count", option, "header=#true" }
            : new[] { "evaluate", "count", option };
        var result = await InvokeAsync(arguments);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr.Trim(), Is.EqualTo(expectedError));
        });
    }

    [Test]
    public async Task Run_SourceCsvScalar_EvaluatesEachValue()
    {
        var sourcePath = CreateTempFile($"name{Environment.NewLine}Alice{Environment.NewLine}Bob", ".csv");
        var result = await InvokeAsync("run", "upper", "--source", sourcePath, "--scalar");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_HeaderlessSourceCsvScalar_EvaluatesFirstAndFollowingValues()
    {
        var sourcePath = CreateTempFile($"12{Environment.NewLine}5{Environment.NewLine}42{Environment.NewLine}17", ".csv");
        var result = await InvokeAsync(
            "run", "add(5)", "--source", sourcePath, "--scalar",
            "--source-option", "header=#false");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "17", "10", "47", "22" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_HeaderlessSourceCsv_UsesGeneratedColumnNames()
    {
        var sourcePath = CreateTempFile($"Alice,32{Environment.NewLine}Bob,41", ".csv");
        var result = await InvokeAsync(
            "run", ".column1 | upper", "--source", sourcePath,
            "--source-option", "header=#false");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_HeaderlessSourceCsvInconsistentFields_ReturnsClearError()
    {
        var sourcePath = CreateTempFile($"Alice,32{Environment.NewLine}Bob", ".csv");
        var result = await InvokeAsync(
            "run", ".column1 | upper", "--source", sourcePath,
            "--source-option", "header=#false");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("ALICE"));
            Assert.That(result.StdErr, Does.Contain("CSV record 2").And.Contain("contains 1 fields, but 2 fields were expected"));
        });
    }

    [Test]
    public async Task Run_SourceCsv_EvaluatesEachRecord()
    {
        var sourcePath = CreateTempFile($"name,age,country{Environment.NewLine}Alice,32,Belgium{Environment.NewLine}Bob,41,France{Environment.NewLine}Charlie,27,Germany", ".csv");

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath);

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB", "CHARLIE" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ExplicitCsvFormat_OverridesFileExtension()
    {
        var sourcePath = CreateTempFile($"name{Environment.NewLine}Alice{Environment.NewLine}Bob", ".json");

        var result = await InvokeAsync("run", "upper", "--source", sourcePath, "--format", "csv", "--scalar");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries),
                Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsv_PassesRecordValueToExpression()
    {
        var sourcePath = CreateTempFile($"name,age{Environment.NewLine}Alice,32", ".csv");

        var result = await InvokeAsync("run", "record(...)", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{name := \"Alice\", age := \"32\"}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceJson_ArrayOfRecords_EvaluatesEachRecord()
    {
        var sourcePath = CreateTempFile(
            """
            [
              {
                "firstName": "John",
                "lastName": "Doe",
                "orders": [
                  { "amount": 10, "active": true },
                  { "amount": 25, "active": false }
                ]
              }
            ]
            """,
            ".json");

        var nameResult = await InvokeAsync("run", ".lastName | upper", "--source", sourcePath);
        var orderResult = await InvokeAsync(
            "run", ".orders | filter(.active) | map(.amount) | sum", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(nameResult.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(nameResult.StdOut.Trim(), Is.EqualTo("DOE"));
            Assert.That(nameResult.StdErr, Is.Empty);
            Assert.That(orderResult.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(orderResult.StdOut.Trim(), Is.EqualTo("10"));
            Assert.That(orderResult.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_ExplicitJsonFormat_OverridesMissingExtension()
    {
        var sourcePath = CreateTempFile("""[{ "name": "Alice" }, { "name": "Bob" }]""", string.Empty);

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath, "--format", "json");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries),
                Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_UnknownSourceExtensionWithoutFormat_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("name", ".data");

        var result = await InvokeAsync("run", ".name", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Does.Contain("input format").And.Contain("--format csv or --format json"));
        });
    }

    [Test]
    public async Task Run_InvalidFormat_ReturnsOptionValidationError()
    {
        var sourcePath = CreateTempFile("name", ".csv");

        var result = await InvokeAsync("run", ".name", "--source", sourcePath, "--format", "xml");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.Not.EqualTo(ExitCodes.Success));
            Assert.That(result.StdErr, Does.Contain("xml").And.Contain("--format"));
        });
    }

    [Test]
    public async Task Run_SourceJson_NestedRecordAndArray_ArePreserved()
    {
        var sourcePath = CreateTempFile(
            """{ "customer": { "name": "Alice" }, "values": [1, 2, 3] }""",
            ".json");

        var result = await InvokeAsync(
            "run", "record(name := .customer | .name, total := .values | sum)", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{name := \"Alice\", total := 6}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("42", "is-type(:numeric)")]
    [TestCase("\"hello\"", "is-type(:text)")]
    [TestCase("true", "is-type(:boolean)")]
    [TestCase("null", "is-null")]
    public async Task Run_SourceJson_ScalarRoot_IsEvaluatedAsOneRow(string json, string expression)
    {
        var sourcePath = CreateTempFile(json, ".json");

        var result = await InvokeAsync("run", expression, "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("#true"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("\"2025-12-10\"")]
    [TestCase("\"06:44:00\"")]
    [TestCase("\"2025-12-10T06:44:00\"")]
    [TestCase("\"P1D\"")]
    public async Task Run_SourceJson_TemporalLookingString_RemainsText(string json)
    {
        var sourcePath = CreateTempFile(json, ".json");

        var result = await InvokeAsync("run", "is-type(:text)", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("#true"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceJson_WithSourceOption_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("[]", ".json");

        var result = await InvokeAsync("run", "upper", "--source", sourcePath, "--source-option", "header=#false");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr.Trim(), Is.EqualTo($"Source options are not supported for source '{sourcePath}'."));
        });
    }
    public async Task Run_SourceCsv_WithRepeatedSourceOptions_UsesConfiguredProfile()
    {
        var sourcePath = CreateTempFile($"name;country{Environment.NewLine} Alice;Belgium{Environment.NewLine} Bob;France", ".csv");

        var result = await InvokeAsync(
            "run", ".name | upper", "--source", sourcePath,
            "--source-option", "delimiter=\";\"",
            "--source-option", "skip-initial-space=#true");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsv_WithExplicitHeader_UsesPocketCsvHeaderNames()
    {
        var sourcePath = CreateTempFile($"name,country{Environment.NewLine}Alice,Belgium{Environment.NewLine}Bob,France", ".csv");

        var result = await InvokeAsync(
            "run", ".name | upper", "--source", sourcePath,
            "--source-option", "header=#true");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsv_WithMultipleHeaderRows_DoesNotEmitAdditionalHeaders()
    {
        var sourcePath = CreateTempFile($"person{Environment.NewLine}name{Environment.NewLine}Alice{Environment.NewLine}Bob", ".csv");

        var result = await InvokeAsync(
            "run", "upper", "--source", sourcePath, "--scalar",
            "--source-option", "header-rows={1, 2}");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsv_WithRepeatedHeaders_DoesNotEmitRepeatedHeader()
    {
        var sourcePath = CreateTempFile($"name{Environment.NewLine}Alice{Environment.NewLine}name{Environment.NewLine}Bob", ".csv");

        var result = await InvokeAsync(
            "run", "upper", "--source", sourcePath, "--scalar",
            "--source-option", "header-repeat=#true");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceOption_WithoutSource_ReturnsClearError()
    {
        var result = await InvokeAsync("run", "absolute", "--input", "1", "--source-option", "header=#true");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The --source-option option requires --source."));
        });
    }

    [Test]
    public async Task Run_SourceCsv_InvalidSourceOption_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("name,age", ".csv");

        var result = await InvokeAsync("run", ".name", "--source", sourcePath, "--source-option", "delimiter=\"long\"");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("Invalid CSV source option 'delimiter' with value '\"long\"'"));
        });
    }

    [Test]
    public async Task Run_SourceCsv_UnknownSourceOption_ListsValidOptions()
    {
        var sourcePath = CreateTempFile("12", ".csv");

        var result = await InvokeAsync(
            "run", "add(5)", "--source", sourcePath, "--scalar",
            "--source-option", "headers=#false");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("Unknown CSV source option 'headers' with value '#false'."));
            Assert.That(result.StdErr, Does.Contain("Valid source options: delimiter, line-terminator"));
            Assert.That(result.StdErr, Does.Contain("array-prefix, array-suffix."));
        });
    }

    [Test]
    public async Task Run_SourceCsvHeaderOnly_ProducesNoOutputAndSuccess()
    {
        var sourcePath = CreateTempFile("name,age,country", ".csv");

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsvEmpty_ReturnsClearError()
    {
        var sourcePath = CreateTempFile(string.Empty, ".csv");

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("is empty. A header row is required."));
        });
    }

    [Test]
    public async Task Run_SourceCsvDuplicateHeaders_ReturnsClearError()
    {
        var sourcePath = CreateTempFile($"name,name,country{Environment.NewLine}Alice,32,Belgium", ".csv");

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("contains duplicate column name 'name'"));
        });
    }

    [Test]
    public async Task Run_SourceCsvInconsistentFields_ReturnsClearError()
    {
        var sourcePath = CreateTempFile($"name,age,country{Environment.NewLine}Alice,32,Belgium{Environment.NewLine}Bob,41", ".csv");

        var result = await InvokeAsync("run", ".name | upper", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("ALICE"));
            Assert.That(result.StdErr, Does.Contain("contains 2 fields, but 3 fields were expected"));
        });
    }

    [Test]
    public async Task Run_SourceScalar_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("42");

        var result = await InvokeAsync("run", "add(1)", "--source", sourcePath);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("returned a scalar value"));
            Assert.That(result.StdErr, Does.Contain("Expected an IEnumerable or IDataReader"));
        });
    }

    [Test]
    public async Task Run_SourceNull_ReturnsClearError()
    {
        sourceResolver = static _ => null;

        var result = await InvokeAsync("run", "add(1)", "--source", "source.expr");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("returned null"));
            Assert.That(result.StdErr, Does.Contain("Expected an IEnumerable or IDataReader"));
        });
    }

    [Test]
    public async Task Run_SourceDataReader_EvaluatesEachRecord()
    {
        sourceResolver = static _ =>
        {
            var dataTable = new DataTable();
            dataTable.Columns.Add("name", typeof(string));
            dataTable.Rows.Add("Alice");
            dataTable.Rows.Add("Bob");
            return dataTable.CreateDataReader();
        };

        var result = await InvokeAsync("run", ".name | upper", "--source", "customers.sql");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceDataReader_PassesRecordValueToExpression()
    {
        sourceResolver = static _ =>
        {
            var dataTable = new DataTable();
            dataTable.Columns.Add("name", typeof(string));
            dataTable.Rows.Add("Alice");
            return dataTable.CreateDataReader();
        };

        var result = await InvokeAsync("run", "record(...)", "--source", "customers.sql");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{name := \"Alice\"}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceCsvPathWithGenericDataReader_DoesNotSkipFirstRow()
    {
        sourceResolver = static _ =>
        {
            var dataTable = new DataTable();
            dataTable.Columns.Add("name", typeof(string));
            dataTable.Rows.Add("Alice");
            dataTable.Rows.Add("Bob");
            return dataTable.CreateDataReader();
        };

        var result = await InvokeAsync("run", ".name | upper", "--source", "customers.csv");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "ALICE", "BOB" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_SourceAndInputOptionsTogether_ReturnsClearError()
    {
        var sourcePath = CreateTempFile("{1,2,3}");

        var result = await InvokeAsync("run", "add(1)", "--source", sourcePath, "--input", "1");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The --source option cannot be combined with --input or --batch."));
        });
    }

    [Test]
    public async Task Run_MissingInputOption_ReturnsClearError()
    {
        var result = await InvokeAsync("run", "absolute");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The run command requires inputs. Provide --input, --batch, or --source."));
        });
    }

    [Test]
    public async Task Run_ExpressionFile_UsesSameExpressionLoadingRules()
    {
        var path = CreateTempFile("absolute");

        var result = await InvokeAsync("run", "--file", path, "--batch", "{1, -2, 3}");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_AnalyzedLogicalPlan_EvaluatesEachInputRow()
    {
        var path = CreateTempFile(CreateAnalyzedLogicalPlanJson("trim | upper"), ".json");

        var result = await InvokeAsync("run", "--plan", path, "--input", " hello ", "--input", " world ");

        var outputs = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(outputs, Is.EqualTo(new[] { "HELLO", "WORLD" }));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Run_LogicalPlan_PreservesOutputOptions()
    {
        var path = CreateTempFile(CreateLogicalPlanJson("record(name := @_)"), ".json");

        var result = await InvokeAsync("run", "--plan", path, "--input", "hello", "--output", "json");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("{\"name\":\"hello\"}"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Evaluate_PlanAndExpressionFile_ReturnsSourceSelectionError()
    {
        var plan = CreateTempFile(CreateLogicalPlanJson(), ".json");
        var expression = CreateTempFile("upper");

        var result = await InvokeAsync("evaluate", "--plan", plan, "--file", expression, "--input", "hello");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo(
                "The expression must be supplied through exactly one source: inline, --file, or --plan."));
        });
    }

    [TestCase("{")]
    [TestCase("{\"format\":\"expressif.source\",\"version\":1}")]
    public async Task Evaluate_InvalidPlanFile_WritesPlanDiagnostic(string json)
    {
        var path = CreateTempFile(json, ".json");

        var result = await InvokeAsync("evaluate", "--plan", path, "--input", "hello");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.StartWith($"The plan loaded from '{path}' is invalid:"));
        });
    }

    [TestCase("version", "2", "Unsupported analyzed logical-plan version")]
    [TestCase("catalogCompatibility", "\"4.0\"", "Unsupported catalog compatibility")]
    [TestCase("plan", "[]", "Property 'plan' must be an object")]
    public async Task Evaluate_InvalidAnalyzedPlanMetadata_WritesSpecificDiagnostic(
        string property,
        string replacement,
        string expected)
    {
        var document = JsonNode.Parse(CreateAnalyzedLogicalPlanJson("upper"))!.AsObject();
        document[property] = JsonNode.Parse(replacement);
        var json = document.ToJsonString();
        var path = CreateTempFile(json, ".json");

        var result = await InvokeAsync("evaluate", "--plan", path, "--input", "hello");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain(expected));
        });
    }

    [Test]
    public async Task Run_EvaluationFailure_StopsEnumerationAndReturnsFailure()
    {
        var result = await InvokeAsync("run", "fold(sum)", "--batch", "{{1}, {\"unknown\"}, {3}}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.EvaluationFailed));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("1"));
            Assert.That(result.StdErr, Does.Contain("Evaluation error [EXPR3001]:"));
            Assert.That(result.StdErr, Does.Contain("Input row: 2"));
        });
    }

    [Test]
    public async Task Validate_ValidExpression_ReturnsSuccessAndMessage()
    {
        var result = await InvokeAsync("validate", "absolute | add(5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_ExpressionFile_ValidExpression_ReturnsSuccessAndMessage()
    {
        var path = CreateTempFile("absolute | add(5)");

        var result = await InvokeAsync("validate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_ExpressionFile_ValidExpressionWithShortAlias_ReturnsSuccessAndMessage()
    {
        var path = CreateTempFile("absolute | add(5)");

        var result = await InvokeAsync("validate", "-f", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_OpenExpressionRequiringInput_RemainsValid()
    {
        var result = await InvokeAsync("validate", "upper");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_OpenOption_OpenExpressionRequiringInput_RemainsValid()
    {
        var result = await InvokeAsync("validate", "upper", "--open");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_InvalidExpression_ReturnsValidationExitCode()
    {
        var result = await InvokeAsync("validate", "absolute | unknown(5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unknown function 'system::unknown'."));
        });
    }

    [Test]
    public async Task ValidateEvaluateAndRun_InvalidSyntax_RenderEquivalentDiagnostics()
    {
        const string expression = "lower | add(,)";

        var validateResult = await InvokeAsync("validate", expression);
        var evaluateResult = await InvokeAsync("evaluate", expression, "--input", "value");
        var runResult = await InvokeAsync("run", expression, "--input", "value");

        Assert.Multiple(() =>
        {
            Assert.That(validateResult.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(evaluateResult.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(runResult.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(validateResult.StdErr, Is.EqualTo(evaluateResult.StdErr));
            Assert.That(validateResult.StdErr, Is.EqualTo(runResult.StdErr));
            Assert.That(validateResult.StdErr, Does.Contain("Syntax error [EXPR1001] at line 1, column"));
            Assert.That(validateResult.StdErr, Does.Contain(expression));
            Assert.That(validateResult.StdErr, Does.Contain("^"));
        });
    }

    [Test]
    public async Task Validate_ExpressionFile_InvalidExpression_ReturnsSourceAwareError()
    {
        var path = CreateTempFile("absolute | unknown(5)");

        var result = await InvokeAsync("validate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain($"The expression loaded from '{path}' is invalid:"));
            Assert.That(result.StdErr, Does.Contain("Unknown function 'system::unknown'."));
        });
    }

    [Test]
    public async Task Validate_DefaultOpen_IgnoresClosedValidationHook()
    {
        expressions.CompileClosedHandler = static (_, _) => throw new NotImplementedFunctionException("close-only-unknown");

        var result = await InvokeAsync("validate", "absolute | add(5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut.Trim(), Is.EqualTo("Expression is valid."));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_ClosedValidationError_WithClosedOption_ReturnsValidationExitCode()
    {
        expressions.CompileClosedHandler = static (_, _) => throw new NotImplementedFunctionException("close-only-unknown");

        var result = await InvokeAsync("validate", "absolute | add(5)", "--closed");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unknown function 'close-only-unknown'."));
        });
    }

    [Test]
    public async Task Validate_ClosedValidationUnexpectedException_WithClosedOption_ReturnsUnexpectedInternalErrorExitCode()
    {
        expressions.CompileClosedHandler = static (_, _) => throw new InvalidOperationException("boom validate closed");

        var result = await InvokeAsync("validate", "absolute | add(5)", "--closed");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.UnexpectedInternalError));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unexpected error: boom validate closed"));
        });
    }

    [Test]
    public async Task Validate_ClosedOption_OpenExpression_ReturnsInputRequiredError()
    {
        var result = await InvokeAsync("validate", "upper", "--closed");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The expression cannot be evaluated without an input because it references 'upper'."));
        });
    }

    [Test]
    public async Task Validate_OpenAndClosedFlagsTogether_ReturnsClearError()
    {
        var result = await InvokeAsync("validate", "absolute | add(5)", "--open", "--closed");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Options --open and --closed cannot be used together."));
        });
    }

    [Test]
    public async Task Version_ReturnsBothVersions()
    {
        var result = await InvokeAsync("version");
        var lines = result.StdOut.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(lines, Has.Length.EqualTo(2));
            Assert.That(lines[0], Does.StartWith("Expressif CLI "));
            Assert.That(lines[1], Does.StartWith("Expressif "));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Root_HelpOutput_ListsCommands()
    {
        var result = await InvokeAsync("--help");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("evaluate"));
            Assert.That(result.StdOut, Does.Contain("run"));
            Assert.That(result.StdOut, Does.Contain("validate"));
            Assert.That(result.StdOut, Does.Contain("plan"));
            Assert.That(result.StdOut, Does.Contain("help"));
            Assert.That(result.StdOut, Does.Contain("repl"));
            Assert.That(result.StdOut, Does.Contain("version"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Plan_Expression_DisplaysAnnotatedLogicalTree()
    {
        var result = await InvokeAsync("plan", "trim | upper");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Pipeline [text -> text] (known)"));
            Assert.That(result.StdOut, Does.Contain("Call: text::trim [text -> text]"));
            Assert.That(result.StdOut, Does.Contain("Call: text::upper [text -> text]"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task PlanLogical_JsonOutput_ReturnsVersionedPortablePlan()
    {
        var result = await InvokeAsync("plan", "logical", "trim | upper", "--output", "json");
        using var document = JsonDocument.Parse(result.StdOut);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(document.RootElement.GetProperty("format").GetString(), Is.EqualTo("expressif.logical-plan"));
            Assert.That(document.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(LogicalPlanJson.FormatVersion));
            Assert.That(document.RootElement.GetProperty("plan").GetProperty("items")[0]
                .GetProperty("operator").GetProperty("name").GetString(), Is.EqualTo("trim"));
            Assert.That(document.RootElement.GetProperty("plan").GetProperty("items")[0]
                .GetProperty("operator").GetProperty("kind").GetString(), Is.EqualTo("function"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task PlanSchema_Expression_DisplaysOverallAndStepSchemas()
    {
        var result = await InvokeAsync("plan", "schema", "upper | first-chars(5)");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Schema: text -> text (known)"));
            Assert.That(result.StdOut, Does.Contain("Step 1: text::upper [text -> text]"));
            Assert.That(result.StdOut, Does.Contain("Step 2: text::first-chars [text -> text]"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task PlanSchema_JsonOutput_ReturnsSchemaAnalysis()
    {
        var result = await InvokeAsync("plan", "schema", "trim | upper", "--output", "json");
        using var document = JsonDocument.Parse(result.StdOut);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(document.RootElement.GetProperty("format").GetString(),
                Is.EqualTo(SchemaAnalysisJson.FormatName));
            Assert.That(document.RootElement.GetProperty("input").GetProperty("type").GetString(),
                Is.EqualTo("text"));
            Assert.That(document.RootElement.GetProperty("output").GetProperty("type").GetString(),
                Is.EqualTo("text"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task PlanSchema_LogicalFile_AnalyzesImportedPlan()
    {
        var path = CreateTempFile(CreateLogicalPlanJson("upper | first-chars(5)"), ".json");

        var result = await InvokeAsync("plan", "schema", "--logical", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Schema: text -> text (known)"));
            Assert.That(result.StdOut, Does.Contain("Step 1: text::upper [text -> text]"));
            Assert.That(result.StdOut, Does.Contain("Step 2: text::first-chars [text -> text]"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task PlanSchema_Stdin_AnalyzesImportedPlan()
    {
        var result = await InvokeWithInputAsync(
            CreateLogicalPlanJson(),
            "plan", "schema", "--stdin", "--output", "json");

        using var document = JsonDocument.Parse(result.StdOut);
        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(document.RootElement.GetProperty("format").GetString(),
                Is.EqualTo(SchemaAnalysisJson.FormatName));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [TestCase("expression-and-file")]
    [TestCase("expression-and-stdin")]
    [TestCase("file-and-stdin")]
    [TestCase("missing")]
    public async Task PlanSchema_InvalidSourceSelection_WritesUsageDiagnostic(string scenario)
    {
        var path = CreateTempFile(CreateLogicalPlanJson(), ".json");
        var args = scenario switch
        {
            "expression-and-file" => new[] { "plan", "schema", "trim", "--logical", path },
            "expression-and-stdin" => new[] { "plan", "schema", "trim", "--stdin" },
            "file-and-stdin" => new[] { "plan", "schema", "--logical", path, "--stdin" },
            _ => new[] { "plan", "schema" },
        };

        var result = await InvokeWithInputAsync(CreateLogicalPlanJson(), args);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("requires exactly one source"));
        });
    }

    [Test]
    public async Task Plan_JsonOutput_AttachesSchemasToLogicalNodes()
    {
        var result = await InvokeAsync("plan", "trim | upper", "--output", "json");
        using var document = JsonDocument.Parse(result.StdOut);
        var plan = document.RootElement.GetProperty("plan");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(document.RootElement.GetProperty("format").GetString(),
                Is.EqualTo(AnalyzedLogicalPlanJson.FormatName));
            Assert.That(plan.GetProperty("input").GetProperty("type").GetString(), Is.EqualTo("text"));
            Assert.That(plan.GetProperty("output").GetProperty("type").GetString(), Is.EqualTo("text"));
            Assert.That(plan.GetProperty("items")[0].GetProperty("input").GetProperty("type").GetString(),
                Is.EqualTo("text"));
            Assert.That(plan.GetProperty("items")[1].GetProperty("output").GetProperty("type").GetString(),
                Is.EqualTo("text"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Repl_EndOfInput_ReturnsSuccessCode()
    {
        var result = await InvokeAsync("repl");

        Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
    }

    [TestCase("mutually exclusive", "--pretty", "--compact")]
    [TestCase("mutually exclusive", "--style-output", "pretty", "--compact")]
    [TestCase("requires --output-style pretty", "--indent", "4")]
    [TestCase("requires --output-style pretty", "--compact", "--indent", "tab")]
    [TestCase("from 0 to 8", "--pretty", "--indent", "9")]
    [TestCase("from 0 to 8", "--pretty", "--indent", "-1")]
    [TestCase("from 0 to 8", "--pretty", "--indent", "spaces")]
    [TestCase("wide", "--style-output", "wide")]
    public async Task Repl_InvalidFormattingOptions_ReturnsError(string error, params string[] options)
    {
        var result = await InvokeAsync(["repl", .. options]);

        Assert.That(result.ExitCode, Is.Not.EqualTo(ExitCodes.Success));
        Assert.That(result.StdErr, Does.Contain(error));
        if (error != "wide")
            Assert.That(result.StdOut, Is.Empty);
    }

    [Test]
    public async Task Help_CanonicalName_DisplaysFunctionDocumentation()
    {
        var result = await InvokeAsync("help", "reverse");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith($"array →{Environment.NewLine}reverse() → array"));
            Assert.That(result.StdOut, Does.Contain("Scope:   array"));
            Assert.That(result.StdOut, Does.Contain("Aliases: reverse"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_Alias_DisplaysCanonicalFunctionAndAlias()
    {
        var result = await InvokeAsync("help", "array-to-broadcast");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith(
                $"array →{Environment.NewLine}broadcast({Environment.NewLine}    accumulator: accumulator{Environment.NewLine}) → array"));
            Assert.That(result.StdOut, Does.Contain("Aliases: array-to-broadcast"));
            Assert.That(result.StdOut, Does.Contain("Parameters:"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_OptionalParameter_MarksParameterAsOptional()
    {
        var result = await InvokeAsync("help", "after-substring");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith(
                $"text →{Environment.NewLine}after-substring({Environment.NewLine}    substring: text,{Environment.NewLine}    count: integer = 0{Environment.NewLine}) → text"));
            Assert.That(result.StdOut, Does.Contain("count: integer = 0"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_VariadicParameter_DisplaysElementTypeAndMinimumCardinality()
    {
        var result = await InvokeAsync("help", "coalesce");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith(
                $"any →{Environment.NewLine}coalesce({Environment.NewLine}    ...expressions: expression{Environment.NewLine}) → any"));
            Assert.That(result.StdOut, Does.Contain("expressions  expression (variadic, two or more)"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_SpreadSupport_IsDistinctFromVariadicCardinality()
    {
        var spread = await InvokeAsync("help", "nested-field");
        var variadicOnly = await InvokeAsync("help", "coalesce");

        Assert.Multiple(() =>
        {
            Assert.That(spread.StdOut, Does.Contain("(accepts spread)"));
            Assert.That(variadicOnly.StdOut, Does.Not.Contain("(accepts spread)"));
        });
    }

    [Test]
    public async Task Help_DynamicFunction_DisplaysAnyContract()
    {
        var result = await InvokeAsync("help", "field");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith(
                $"any →{Environment.NewLine}field({Environment.NewLine}    name: text{Environment.NewLine}) → any"));
        });
    }

    [Test]
    public async Task Help_FunctionWithBehavior_DisplaysBehaviorBeforeExamples()
    {
        var result = await InvokeAsync("help", "adjacent");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("Behavior:"));
            Assert.That(result.StdOut, Does.Contain("`~f` invokes current | f(previous)"));
            Assert.That(result.StdOut.IndexOf("Behavior:", StringComparison.Ordinal),
                Is.LessThan(result.StdOut.IndexOf("Examples:", StringComparison.Ordinal)));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_FunctionWithExamples_DisplaysExamplesBeforeAliasesAndScope()
    {
        var result = await InvokeAsync("help", "add");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith(
                $"numeric →{Environment.NewLine}add({Environment.NewLine}    value: numeric,{Environment.NewLine}    times: integer = 1{Environment.NewLine}) → numeric"));
            Assert.That(result.StdOut, Does.Contain("Returns the sum of the input value and the parameter value."));
            Assert.That(result.StdOut, Does.Contain("times  integer (optional)"));
            Assert.That(result.StdOut, Does.Contain("  10 | add(5)      → 15"));
            Assert.That(result.StdOut, Does.Contain("  10 | add(5, 2)   → 20"));
            Assert.That(result.StdOut.IndexOf("Examples:", StringComparison.Ordinal),
                Is.LessThan(result.StdOut.IndexOf("Aliases:", StringComparison.Ordinal)));
            Assert.That(result.StdOut.IndexOf("Aliases:", StringComparison.Ordinal),
                Is.LessThan(result.StdOut.IndexOf("Scope:", StringComparison.Ordinal)));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_UnknownName_DisplaysCloseMatchAndInvalidInputExitCode()
    {
        var result = await InvokeAsync("help", "revers");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr, Does.Contain("Unknown function 'revers'."));
            Assert.That(result.StdErr, Does.Contain("Did you mean: reverse?"));
        });
    }

    [Test]
    public async Task Help_List_DisplaysFunctionsFromSeveralScopes()
    {
        var result = await InvokeAsync("help", "--list");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.Contain("array:"));
            Assert.That(result.StdOut, Does.Contain("numeric/arithmetic:"));
            Assert.That(result.StdOut, Does.Contain("record:"));
            Assert.That(result.StdOut, Does.Contain("temporal:"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_ScopeCaseInsensitive_DisplaysOnlyRequestedScope()
    {
        var result = await InvokeAsync("help", "--scope", "record");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.Success));
            Assert.That(result.StdOut, Does.StartWith("record:"));
            Assert.That(result.StdOut, Does.Contain("  field"));
            Assert.That(result.StdOut, Does.Not.Contain("Array:"));
            Assert.That(result.StdErr, Is.Empty);
        });
    }

    [Test]
    public async Task Help_ConflictingModes_ReturnsInvalidInputExitCode()
    {
        var result = await InvokeAsync("help", "reverse", "--list");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Specify exactly one function name, --list, or --scope."));
        });
    }

    [Test]
    public async Task Validate_MissingRequiredExpression_ReturnsInvalidInputExitCode()
    {
        var result = await InvokeAsync("validate");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The expression must be supplied through exactly one source: inline or --file."));
        });
    }

    [Test]
    public async Task Validate_BothInlineAndExpressionFile_ReturnsClearError()
    {
        var path = CreateTempFile("absolute | add(5)");

        var result = await InvokeAsync("validate", "absolute | add(5)", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("The expression cannot be provided both inline and through --file."));
        });
    }

    [Test]
    public async Task Validate_ExpressionFile_NotFound_ReturnsClearError()
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-validate-missing-{Guid.NewGuid():N}.expr");

        var result = await InvokeAsync("validate", "--file", path);

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo($"Expression file '{path}' was not found."));
        });
    }

    [Test]
    public async Task InvalidCommand_ReturnsInvalidInputExitCode()
    {
        var result = await InvokeAsync("invalid-command");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.InvalidExpressionOrInput));
            Assert.That(result.StdErr, Is.Not.Empty);
        });
    }

    [Test]
    public async Task Validate_UnexpectedException_ReturnsUnexpectedInternalErrorExitCode()
    {
        expressions.CompileOpenHandler = static (_, _) => throw new InvalidOperationException("boom");

        var result = await InvokeAsync("validate", "absolute");

        Assert.Multiple(() =>
        {
            Assert.That(result.ExitCode, Is.EqualTo(ExitCodes.UnexpectedInternalError));
            Assert.That(result.StdOut, Is.Empty);
            Assert.That(result.StdErr.Trim(), Is.EqualTo("Unexpected error: boom"));
        });
    }

    private Task<InvocationResult> InvokeAsync(params string[] args)
        => InvokeAsync(null, args);

    private Task<InvocationResult> InvokeWithInputAsync(string input, params string[] args)
        => InvokeAsync(input, args);

    private async Task<InvocationResult> InvokeAsync(string? input, string[] args)
    {
        var originalIn = Console.In;
        var originalOut = Console.Out;
        var originalError = Console.Error;

        using var stdin = new StringReader(input ?? string.Empty);
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        Console.SetIn(stdin);
        Console.SetOut(stdout);
        Console.SetError(stderr);

        try
        {
            var values = new CliInputValueParser();
            var textFiles = new StrictUtf8TextReader();
            var infrastructure = new SourceInfrastructure(expressions, values, textFiles);
            IFileSourceProvider[] providers = sourceResolver is null
                ? [new CsvFileSourceProvider(infrastructure), new JsonFileSourceProvider(infrastructure), new ExpressionFileSourceProvider(infrastructure)]
                : [new FakeFileSourceProvider(sourceResolver)];
            var sources = new SourcePipeline(providers, infrastructure);
            var composition = new CliComposition(
                new ParseHandler(new SyntaxService()),
                new BindHandler(new SyntaxService()),
                new PlanHandler(new SyntaxService()),
                new EvaluateHandler(expressions, values, sources),
                new RunHandler(expressions, values, textFiles, sources),
                new ValidateHandler(expressions),
                new HelpHandler(new FunctionCatalogService(FunctionCatalog.Default)),
                () => new ReplHost(new ReplSession(expressions), new EndOfInputReplTerminal()),
                textFiles);
            var exitCode = await CliInvoker.InvokeAsync(args, composition);
            return new InvocationResult(exitCode, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    private static string CreateLogicalPlanJson(string expression = "trim | upper")
        => LogicalPlanJson.Serialize(
            LogicalPlannerFactory.Create().Build(new SyntaxService().Parse(expression)));

    private static string CreateAnalyzedLogicalPlanJson(string expression)
    {
        var plan = LogicalPlannerFactory.Create().Build(new SyntaxService().Parse(expression));
        return AnalyzedLogicalPlanJson.Serialize(LogicalSchemaAnalyzer.AnalyzePlan(plan));
    }

    private string CreateTempFile(string content, string extension = ".expr")
    {
        var path = Path.Combine(Path.GetTempPath(), $"expressif-{Guid.NewGuid():N}{extension}");
        File.WriteAllText(path, content, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        tempFilesToDelete.Add(path);
        return path;
    }

    private sealed record InvocationResult(int ExitCode, string StdOut, string StdErr);

    private sealed class EndOfInputReplTerminal : IReplTerminal
    {
        public string? ReadLine(string prompt, CancellationToken cancellationToken) => null;
        public void WriteResult(string value) { }
        public void WriteError(string message) { }
    }

    private sealed class FakeFileSourceProvider(Func<string, object?> resolve) : IFileSourceProvider
    {
        public SourceFormat? Format => null;

        public bool CanOpen(string path) => true;

        public object? Open(string path, IReadOnlyList<string> options) => resolve(path);
    }

    private sealed class FakeExpressionService : IExpressionService
    {
        public Func<string, Context, IExpression> CompileOpenHandler { get; set; }
            = static (code, context) => new global::Expressif.ExpressionFactory(
                new Expressif.Bindings.ExpressionBinder(context)).Create(code);

        public Func<string, Context, IExpression> CompileClosedHandler { get; set; }
            = static (code, context) => new global::Expressif.ExpressionFactory(
                new Expressif.Bindings.ExpressionBinder(context)).CreateClosed(code);

        public Func<IExpression, object?, object?> EvaluateHandler { get; set; }
            = static (expression, input) => expression.Evaluate(input);

        public IExpression CompileOpen(string code, Context context) => CompileOpenHandler(code, context);
        public IExpression CompileClosed(string code, Context context) => CompileClosedHandler(code, context);
        public IExpression CompileOpen(LogicalPlan plan, Context context)
            => ((Expressif.Bindings.IExpressionBinder)new Expressif.Bindings.ExpressionBinder(context)).Bind(plan);
        public IExpression CompileClosed(LogicalPlan plan, Context context)
            => ((Expressif.Bindings.IExpressionBinder)new Expressif.Bindings.ExpressionBinder(context)).BindClosed(plan);
        public object? Evaluate(IExpression expression, object? input) => EvaluateHandler(expression, input);
    }
}
