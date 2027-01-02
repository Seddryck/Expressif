using System.CommandLine;
using System.Data;
using System.Text;
using Expressif.Cli.Abstractions;
using Expressif.Cli.Application;
using Expressif.Cli.Configuration;
using Expressif.Cli.Expressions;
using Expressif.Cli.Infrastructure;
using Expressif.Cli.Inputs;
using Expressif.Observability;
using Expressif.OpenLineage.Cli;
using Expressif.Readers;
using Expressif.Readers.Cli;

namespace Expressif.Cli.Tests;

[NonParallelizable]
public class CliExtensionTests
{
    private readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    [TearDown]
    public void CleanUp()
    {
        File.Delete(path);
        File.Delete(path + ".config");
    }

    [Test]
    public async Task EmptyHost_UsesBuiltInsWithoutExposingPackageOptionsOrSettings()
    {
        var root = Host();
        Assert.That(root.Parse(["evaluate", "cardinality", "--reader", "pocket-csv"]).Errors, Is.Not.Empty);
        var list = await Invoke(root, "config", "list");
        Assert.That(list.Output, Does.Not.Contain("openlineage."));
        Assert.That((await Invoke(root, "config", "get", "openlineage.url")).Code, Is.EqualTo(2));
        Assert.That((await Invoke(root, "evaluate", "upper", "-i", "alice")).Output, Is.EqualTo("ALICE"));
    }

    [Test]
    public void Registration_AddsHelpOnlyToSelectedCommands()
    {
        var root = Host(null, new Probe());
        var run = root.Subcommands.Single(command => command.Name == "run");
        Assert.That(run.Options.Single(option => option.Name == "--track").Description, Is.EqualTo("Track this run."));
        Assert.That(root.Subcommands.Where(command => command != run).SelectMany(command => command.Options)
            .Any(option => option.Name == "--track"), Is.False);
        Assert.That(Host().Subcommands.SelectMany(command => command.Options).Any(option => option.Name == "--reader"), Is.False);
    }

    [Test]
    public async Task NamedReader_UsesSourceOptionsAndPreservesOrdinaryInputOnNextInvocation()
    {
        File.WriteAllText(path, "name;id\nAda;1\n");
        var root = Host(null, new ReadersExtension());
        var result = await Invoke(root, "run", ".name", "--source", path, "--reader", "pocket-csv",
            "--source-option", "delimiter=\";\"");
        Assert.That(result.Code, Is.Zero, result.Error);
        Assert.That(result.Output, Is.EqualTo("Ada"));
        Assert.That((await Invoke(root, "run", "upper", "-i", "alice")).Output, Is.EqualTo("ALICE"));
    }

    [TestCase("run", "\n", "ADA, A|BOB")]
    [TestCase("evaluate", "\r\n", "2")]
    public async Task Readers_ConsumeForwardOnlyStdinAndReleaseIt(string command, string newline, string expected)
    {
        using var stream = new Pipe(string.Join(newline, "name", "\"Ada, A\"", "Bob", string.Empty));
        var root = Host(() => stream, new ReadersExtension());
        var result = await Invoke(root, command, command == "run" ? ".name | upper" : "cardinality", "--reader", "pocket-csv");
        Assert.That(result.Code, Is.Zero, result.Error);
        Assert.That(result.Output.ReplaceLineEndings("|"), Is.EqualTo(expected));
        Assert.That(stream.CanRead, Is.False);
    }

    [Test]
    public async Task Readers_DoNotTreatShortPipeReadsAsEndOfInput()
    {
        using var stream = new Pipe("name\n" + string.Concat(Enumerable.Repeat("Ada\n", 12000)), 17);
        var root = Host(() => stream, new ReadersExtension());
        var result = await Invoke(root, "evaluate", "cardinality", "--reader", "pocket-csv");
        Assert.That(result.Code, Is.Zero, result.Error);
        Assert.That(result.Output, Is.EqualTo("12000"));
    }

    [Test]
    public async Task Extensions_ShareOneLifecyclePerInvocationWithoutLeakingOptions()
    {
        var probe = new Probe();
        var readers = new ReaderRegistry();
        readers.Register("table", (stream, options) =>
        {
            probe.Events.Add("open");
            return Rows();
        });
        Assert.Throws<ArgumentException>(() => readers.Register("TABLE", (_, _) => Rows()));
        File.WriteAllText(path, "unused");
        var root = Host(null, new ReadersExtension(readers), probe);
        Assert.That(root.Parse(["evaluate", "upper", "--track"]).Errors, Is.Not.Empty);
        var run = await Invoke(root, "run", "upper", "--reader", "table", "--source", path, "--scalar", "--track");
        Assert.That(run.Code, Is.Zero, run.Error);
        Assert.That(run.Output.ReplaceLineEndings("|"), Is.EqualTo("ADA|BOB"));
        Assert.That(probe.Events, Is.EqualTo(new[] { "run:table:True", "open", "complete", "dispose" }));
        probe.Events.Clear();
        var missing = await Invoke(root, "run", "upper", "--source", path + ".missing", "--reader", "table");
        Assert.That(missing.Code, Is.EqualTo(2));
        Assert.That(probe.Events, Is.EqualTo(new[] { "run:table:False", "fail", "dispose" }));
    }

    [Test]
    public async Task Readers_RejectConflictingOrUnknownOptionsBeforeOpeningInput()
    {
        var root = Host(() => throw new AssertionException("unexpected input"), new ReadersExtension());
        foreach (var args in new string[][]
        {
            ["evaluate", "upper", "--reader", "missing"],
            ["evaluate", "upper", "--reader", "pocket-csv", "--input", "abc"],
            ["evaluate", "upper", "--reader", "pocket-csv", "--collect"],
            ["run", "upper", "--reader", "pocket-csv", "--format", "csv"],
            ["run", "upper", "--reader", "pocket-csv", "--batch", "{1}"],
        })
        {
            var result = await Invoke(root, args);
            Assert.That(result.Code, Is.EqualTo(2), result.Error);
            Assert.That(result.Error, Does.Contain("reader"));
        }
    }

    [Test]
    public void Input_IsDeferredAndDisposesBothReaderAndStreamOnEarlyStop()
    {
        using var stream = new Pipe("input");
        using var reader = Rows();
        var opened = 0;
        var pipeline = new SourcePipeline([], new SourceInfrastructure(new ExpressionService(), new StrictUtf8TextReader()), () => stream);
        var rows = pipeline.Read(null, [], scalar: true, providerOverride: new("test", _ =>
        {
            opened++;
            return reader;
        }));
        Assert.That(opened, Is.Zero);
        Assert.That(rows.First(), Is.EqualTo("Ada"));
        Assert.That(opened, Is.EqualTo(1));
        Assert.That(reader.IsClosed, Is.True);
        Assert.That(stream.CanRead, Is.False);
    }

    [Test]
    public void Input_CancellationBetweenRowsDisposesReaderAndStream()
    {
        using var cancellation = new CancellationTokenSource();
        using var stream = new Pipe("input");
        using var reader = Rows();
        var pipeline = new SourcePipeline([], new SourceInfrastructure(new ExpressionService(), new StrictUtf8TextReader()), () => stream);
        using var rows = pipeline.Read(null, [], scalar: true, providerOverride: new("test", _ => reader),
            cancellationToken: cancellation.Token).GetEnumerator();
        Assert.That(rows.MoveNext(), Is.True);
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => rows.MoveNext());
        Assert.That(reader.IsClosed, Is.True);
        Assert.That(stream.CanRead, Is.False);
    }

    [Test]
    public void Input_OpenFailureDisposesStream()
    {
        using var stream = new Pipe("input");
        var pipeline = new SourcePipeline([], new SourceInfrastructure(new ExpressionService(), new StrictUtf8TextReader()), () => stream);
        var rows = pipeline.Read(null, [], providerOverride: new("test", _ => throw new IOException("unavailable")));
        Assert.That(() => rows.First(), Throws.TypeOf<FormatException>().With.Message.Contains("unavailable"));
        Assert.That(stream.CanRead, Is.False);
    }

    [Test]
    public async Task ObserverFailures_LeaveResultsAndExitCodesIntact()
    {
        var root = Host(null, new Probe { Throw = true });
        var result = await Invoke(root, "evaluate", "upper", "-i", "alice");
        Assert.That(result.Output, Is.EqualTo("ALICE"));
        Assert.That(result.Code, Is.Zero);
        Assert.That(result.Error, Does.Contain("observer failed"));
        var failure = await Invoke(root, "run", "upper", "-s", path + ".json");
        Assert.That(failure.Code, Is.EqualTo(2));
        Assert.That(failure.Error, Does.Contain("not found").And.Contain("observer failed"));
    }

    [Test]
    public void Repl_ObservesEachEvaluation()
    {
        var probe = new Probe();
        var session = new ReplSession(new ExpressionService(), new CliConfiguration(path, new CliExtensions(probe)));
        session.Execute("\"Ada\"");
        session.Execute("| upper");
        Assert.That(probe.Events, Is.EqualTo(new[] { "repl::False", "complete", "dispose", "repl::False", "complete", "dispose" }));
    }

    [Test]
    public void Registration_RejectsConflictingSettingsOptionsAndAliases()
    {
        Assert.Throws<ArgumentException>(() => new CliExtensions(new Probe(), new Probe { Descriptor = new("other", "", true) }));
        Assert.Throws<ArgumentException>(() => Host(null, new ReadersExtension(), new Probe { Alias = "--reader" }));
        Assert.Throws<ArgumentException>(() => Host(null, new Probe { Alias = "-i" }));
    }

    [Test]
    public async Task ExtensionSettings_PersistExplicitFalseAndRestoreDefault()
    {
        var root = Host(null, new Probe());
        Assert.That((await Invoke(root, "config", "set", "probe.enabled", "false")).Code, Is.Zero);
        Assert.That((await Invoke(root, "config", "get", "probe.enabled")).Output, Is.EqualTo("false"));
        Assert.That((await Invoke(root, "config", "list")).Output, Does.Contain("probe.enabled=false"));
        Assert.That((await Invoke(root, "config", "unset", "probe.enabled")).Code, Is.Zero);
        Assert.That((await Invoke(root, "config", "get", "probe.enabled")).Output, Is.EqualTo("true"));
    }

    [Test]
    public async Task Activation_ManagementAndConfigCommandsSharePersistentState()
    {
        RootCommand Create() => Host(null, new ReadersExtension(), new OpenLineageExtension());
        var listed = await Invoke(Create(), "extension", "list");
        Assert.That(listed.Output, Does.Contain("readers\tenabled").And.Contain("openlineage\tenabled"));
        var shown = await Invoke(Create(), "extension", "show", "READERS");
        Assert.That(shown.Output, Does.Contain("Expressif.Readers.Cli.ReadersExtension").And.Contain("extension default"));
        Assert.That((await Invoke(Create(), "extension", "disable", "Readers")).Code, Is.Zero);
        var document = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path + ".config"))!;
        Assert.That(document["extensions"]!["readers"]!["enabled"]!.GetValue<bool>(), Is.False);
        Assert.That((await Invoke(Create(), "config", "get", "extensions.READERS.enabled")).Output, Is.EqualTo("false"));
        Assert.That((await Invoke(Create(), "config", "list")).Output, Does.Contain("extensions.readers.enabled=false"));
        Assert.That((await Invoke(Create(), "extension", "list")).Output, Does.Contain("readers\tdisabled"));
        Assert.That(Create().Subcommands.SelectMany(command => command.Options).Any(option => option.Name == "--reader"), Is.False);
        Assert.That(Create().Parse(["run", "upper", "--reader", "pocket-csv"]).Errors, Is.Not.Empty);
        var unavailable = await Invoke(Create(), "run", "upper", "--source", path + ".csv");
        Assert.That(unavailable.Error, Does.Contain("input format"));
        Assert.That((await Invoke(Create(), "extension", "enable", "readers")).Code, Is.Zero);
        Assert.That(Create().Subcommands.SelectMany(command => command.Options).Count(option => option.Name == "--reader"), Is.EqualTo(2));
        Assert.That((await Invoke(Create(), "config", "unset", "extensions.readers.enabled")).Code, Is.Zero);
        Assert.That((await Invoke(Create(), "extension", "show", "readers")).Output, Does.Contain("extension default"));
    }

    [Test]
    public async Task Activation_DisabledExtensionKeepsSettingsWithoutBindingOrObserving()
    {
        var probe = new Probe();
        RootCommand Create() => Host(null, probe);
        File.WriteAllText(path + ".config", """{"extensions":{"Probe":{"enabled":false,"custom":42}},"probe":{"enabled":true}}""");
        Assert.That((await Invoke(Create(), "config", "set", "probe.enabled", "false")).Code, Is.Zero);
        Assert.That((await Invoke(Create(), "run", "upper", "-i", "alice")).Output, Is.EqualTo("ALICE"));
        var config = new CliConfiguration(path + ".config", new CliExtensions(probe));
        new ReplSession(new ExpressionService(), config).Execute("\"Ada\"");
        Assert.That(probe.Events, Is.Empty);
        Assert.That(probe.BindCount, Is.Zero);
        Assert.That((await Invoke(Create(), "config", "set", "extensions.probe.enabled", "true")).Code, Is.Zero);
        Assert.That((await Invoke(Create(), "config", "get", "probe.enabled")).Output, Is.EqualTo("false"));
        Assert.That((await Invoke(Create(), "run", "upper", "-i", "alice", "--track")).Code, Is.Zero);
        Assert.That(probe.Events, Does.Contain("run::True"));
        Assert.That(probe.BindCount, Is.EqualTo(1));
        Assert.That(File.ReadAllText(path + ".config"), Does.Contain("42"));
    }

    [Test]
    public async Task Activation_UnsetRestoresOptInDefault()
    {
        var probe = new Probe { Descriptor = new("optional", "Optional extension", false) };
        RootCommand Create() => Host(null, probe);
        Assert.That((await Invoke(Create(), "extension", "show", "optional")).Output, Does.Contain("Status: disabled"));
        Assert.That((await Invoke(Create(), "extension", "enable", "optional")).Code, Is.Zero);
        Assert.That((await Invoke(Create(), "extension", "show", "optional")).Output, Does.Contain("Status: enabled"));
        Assert.That((await Invoke(Create(), "config", "unset", "extensions.optional.enabled")).Code, Is.Zero);
        Assert.That((await Invoke(Create(), "config", "get", "extensions.optional.enabled")).Output, Is.EqualTo("false"));
    }

    [Test]
    public async Task Activation_UnknownIdentifiersAndInvalidValuesDoNotWrite()
    {
        var root = Host(null, new ReadersExtension());
        var unknown = await Invoke(root, "extension", "disable", "unknown");
        Assert.That(unknown.Code, Is.EqualTo(2));
        Assert.That(unknown.Error, Does.Contain("Unknown extension 'unknown'"));
        Assert.That((await Invoke(root, "config", "set", "extensions.missing.enabled", "false")).Code, Is.EqualTo(2));
        Assert.That((await Invoke(root, "config", "set", "extensions.readers.enabled", "invalid")).Code, Is.EqualTo(2));
        Assert.That(File.Exists(path + ".config"), Is.False);
    }

    [Test]
    public async Task Activation_InvalidJsonBooleanBlocksExecutionButCanBeRepaired()
    {
        File.WriteAllText(path + ".config", """{"extensions":{"readers":{"enabled":"false"}}}""");
        var root = Host(null, new ReadersExtension());
        var result = await Invoke(root, "evaluate", "upper", "-i", "abc");
        Assert.That(result.Code, Is.EqualTo(2));
        Assert.That(result.Error, Does.Contain("extensions.readers.enabled"));
        Assert.That((await Invoke(root, "extension", "disable", "readers")).Code, Is.Zero);
        Assert.That((await Invoke(Host(null, new ReadersExtension()), "evaluate", "upper", "-i", "abc")).Output, Is.EqualTo("ABC"));
    }

    [Test]
    public void Registration_RejectsInvalidAndCaseInsensitiveDuplicateIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => new CliExtensions(new Probe { Descriptor = new("a.b", "", true) }));
        Assert.That(() => new CliExtensions(new Probe(), new Probe { Descriptor = new("PROBE", "", true) }),
            Throws.ArgumentException.With.Message.Contains("Duplicate extension identifier"));
    }

    private RootCommand Host(Func<Stream>? stdin = null, params ICliExtension[] extensions)
    {
        var config = new CliConfiguration(path + ".config", new CliExtensions(extensions));
        return CliRootCommandFactory.Create(CliComposition.CreateDefault(config, stdin));
    }

    private static DataTableReader Rows()
    {
        using var table = new DataTable();
        table.Columns.Add("name");
        table.Rows.Add("Ada");
        table.Rows.Add("Bob");
        return table.CreateDataReader();
    }

    private static async Task<(int Code, string Output, string Error)> Invoke(RootCommand root, params string[] args)
    {
        var stdout = Console.Out;
        var stderr = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            var code = await CliInvoker.InvokeAsync(root.Parse(args));
            return (code, output.ToString().Trim(), error.ToString());
        }
        finally
        {
            Console.SetOut(stdout);
            Console.SetError(stderr);
        }
    }

    private sealed class Pipe(string text, int limit = int.MaxValue) : MemoryStream(Encoding.UTF8.GetBytes(text))
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, limit));
        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, limit)]);
        public override bool CanSeek => false;
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
    }

    private sealed class Probe : ICliExtension
    {
        public CliExtensionDescriptor Descriptor { get; init; } = new("probe", "Observe a test run.", true);
        public List<string> Events { get; } = [];
        public int BindCount { get; private set; }

        public CliSource? Bind(ParseResult result, CliInput input)
        {
            BindCount++;
            return null;
        }

        public bool Throw { get; init; }
        public string Alias { get; init; } = "-t";
        public IEnumerable<CliSetting> Settings => [new("probe.enabled", "true", value => value, Boolean: true)];

        public IEnumerable<Option> Options(string command)
        {
            if (command == "run")
                yield return new Option<bool>("--track", Alias) { Description = "Track this run." };
        }

        public IExpressionObservation Observe(CliExecution execution)
        {
            var track = execution.Command == "run" && execution.Arguments!.GetValue<bool>("--track");
            Events.Add($"{execution.Command}:{execution.Reader}:{track}");
            return new Observation(this);
        }

        private sealed class Observation(Probe probe) : IExpressionObservation
        {
            public void Complete() => Record("complete");
            public void Fail(Exception exception) => Record("fail");
            public void Dispose() => Record("dispose");

            private void Record(string name)
            {
                probe.Events.Add(name);
                if (probe.Throw)
                    throw new InvalidOperationException(name);
            }
        }
    }
}
