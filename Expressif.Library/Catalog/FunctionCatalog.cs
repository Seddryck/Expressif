using System.Reflection;
using System.Text.Json;

namespace Expressif.Library.Catalog;

public sealed class FunctionCatalog
{
    internal const string ResourceName = "Expressif.FunctionCatalog.json";
    internal const string PredicateResourceName = "Expressif.PredicateCatalog.json";
    private static readonly Lazy<FunctionCatalog> LazyDefault = new(() => Load(typeof(FunctionCatalog).Assembly));
    private readonly FunctionDocumentation[] functions;

    private FunctionCatalog(FunctionDocumentation[] functions)
        => this.functions = functions;

    public static FunctionCatalog Default => LazyDefault.Value;

    public IReadOnlyList<FunctionDocumentation> Functions => functions;

    public FunctionDocumentation? Find(string name)
        => Find(name, functions, null);

    public FunctionDocumentation? Find(string name, int argumentCount)
        => Find(name, functions, argumentCount);

    public FunctionDocumentation? Find(string name, string kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);

        return Find(name, functions.Where(
            function => function.Kind.Equals(kind, StringComparison.OrdinalIgnoreCase)), null);
    }

    public FunctionDocumentation? Find(string name, string kind, int argumentCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentOutOfRangeException.ThrowIfNegative(argumentCount);

        return Find(name, functions.Where(
            function => function.Kind.Equals(kind, StringComparison.OrdinalIgnoreCase)), argumentCount);
    }

    private static FunctionDocumentation? Find(
        string name,
        IEnumerable<FunctionDocumentation> candidates,
        int? argumentCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var separator = name.IndexOf("::", StringComparison.Ordinal);
        if (separator >= 0)
        {
            var @namespace = name[..separator];
            name = name[(separator + 2)..];
            candidates = candidates.Where(function => function.Namespace.Equals(
                @namespace,
                StringComparison.OrdinalIgnoreCase));
        }

        var exact = candidates.Where(x => IsExactMatch(x, name)).ToArray();
        if (exact.Length > 0)
            return SelectCanonicalMatch(name, exact, argumentCount, StringComparison.Ordinal);

        var insensitive = candidates.Where(x => IsInsensitiveMatch(x, name)).ToArray();
        return SelectCanonicalMatch(name, insensitive, argumentCount, StringComparison.OrdinalIgnoreCase);
    }

    public IEnumerable<FunctionDocumentation> ForScope(string scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        return functions.Where(x => string.Equals(x.Scope, scope, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<FunctionDocumentation> Suggest(string name, int count = 3)
        => Suggest(name, functions, count);

    public IEnumerable<FunctionDocumentation> Suggest(string name, string kind, int count = 3)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        return Suggest(
            name,
            functions.Where(function => function.Kind.Equals(kind, StringComparison.OrdinalIgnoreCase)),
            count);
    }

    private static IEnumerable<FunctionDocumentation> Suggest(
        string name,
        IEnumerable<FunctionDocumentation> candidates,
        int count)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var maximumDistance = Math.Max(2, name.Length / 3);
        var suggestions = candidates
            .Select(x => new
            {
                Function = x,
                Distance = Names(x).Min(candidate => EditDistance(name, candidate)),
            })
            .Where(x => x.Distance <= maximumDistance)
            .OrderBy(x => x.Distance)
            .ThenBy(x => x.Function.Name, StringComparer.Ordinal)
            .ThenBy(x => x.Function.Kind, StringComparer.Ordinal)
            .ToArray();
        if (suggestions.Length == 0)
            return [];

        var closestDistance = suggestions[0].Distance;
        return suggestions
            .Where(x => x.Distance == closestDistance)
            .Take(count)
            .Select(x => x.Function);
    }

    public static FunctionCatalog Load(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var entries = Merge(
            LoadEntries(assembly, ResourceName, "function"),
            LoadEntries(assembly, PredicateResourceName, "predicate"));

        return Create(entries);
    }

    public static FunctionCatalog Load(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var entries = assemblies.SelectMany(assembly => Load(assembly).Functions).ToArray();
        return Create(entries);
    }

    private static FunctionCatalog Create(FunctionDocumentation[] entries)
    {
        ValidateNames(entries.Where(entry => entry.Kind == "function"));
        ValidateNames(entries.Where(entry => entry.Kind == "predicate"));
        ValidateOmissions(entries);
        ValidateArrayEvaluation(entries);
        ValidateSemantics(entries);
        ValidateSchemas(entries);

        return new FunctionCatalog(entries);
    }

    internal static FunctionDocumentation[] Merge(
        IEnumerable<FunctionDocumentation> functions,
        IEnumerable<FunctionDocumentation> predicates)
        => [
            .. functions.Where(entry => entry.IsPublic),
            .. predicates.Where(entry => entry.IsPublic).Select(entry => entry with
            {
                Kind = "predicate",
            }),
        ];

    internal static void ValidateNames(IEnumerable<FunctionDocumentation> entries)
    {
        var collisions = entries
            .SelectMany(entry => Names(entry)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => (Name: $"{entry.Namespace}::{name}", Entry: entry)))
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .SelectMany(group => group
                .GroupBy(item => item.Entry.Kind, StringComparer.OrdinalIgnoreCase)
                .Select(kind => new
                {
                    group.Key,
                    Entries = kind.Select(item => item.Entry)
                        .Distinct()
                        .ToArray(),
                }))
            .Where(collision => collision.Entries.Length > 1 && HasOverlappingArities(collision.Entries))
            .OrderBy(collision => collision.Key, StringComparer.Ordinal)
            .ToArray();
        if (collisions.Length == 0)
            return;

        var collision = collisions[0];
        var members = string.Join(", ", collision.Entries
            .OrderBy(entry => entry.Name, StringComparer.Ordinal)
            .Select(entry => $"{entry.Kind} '{entry.Name}'"));
        throw new InvalidOperationException($"Catalog name '{collision.Key}' is ambiguous between {members}.");
    }

    internal static void ValidateOmissions(IEnumerable<FunctionDocumentation> entries)
    {
        foreach (var function in entries)
        {
            foreach (var parameter in function.Parameters)
            {
                var member = $"Function '{function.Name}' parameter '{parameter.Name}'";
                if (parameter.AllowsSpread && !parameter.Variadic)
                    throw new InvalidOperationException($"{member} allows spread but is not variadic.");
                if (parameter.Optional && parameter.Omission is null)
                    throw new InvalidOperationException($"{member} is optional and must declare omission behavior.");
                if (!parameter.Optional && parameter.Omission is not null)
                    throw new InvalidOperationException($"{member} is required and cannot declare omission behavior.");
                if (parameter.Omission is null)
                    continue;

                ValidateOmissionValue(parameter, member);
            }
        }
    }

    private static void ValidateOmissionValue(FunctionParameterDocumentation parameter, string member)
    {
        var hasValue = parameter.Omission!.Value.ValueKind != JsonValueKind.Undefined;
        var hasSource = !string.IsNullOrWhiteSpace(parameter.Omission.Source);
        switch (parameter.Omission.Mode)
        {
            case ParameterOmissionMode.Constant when !hasValue || hasSource:
                throw new InvalidOperationException($"{member} must declare exactly one constant omission value.");
            case ParameterOmissionMode.EmptyVariadic when !parameter.Variadic || hasValue || hasSource:
                throw new InvalidOperationException($"{member} can use empty-variadic omission only for a variadic parameter.");
            case ParameterOmissionMode.Absent when hasValue || hasSource:
                throw new InvalidOperationException($"{member} cannot attach a value or source to absent omission.");
            case ParameterOmissionMode.EnvironmentDerived when hasValue || !hasSource:
                throw new InvalidOperationException($"{member} must name the source of environment-derived omission.");
        }
    }

    internal static void ValidateArrayEvaluation(IEnumerable<FunctionDocumentation> entries)
    {
        foreach (var function in entries)
        {
            if (function.ArrayEvaluationBehavior is { } behavior)
            {
                if (!Enum.IsDefined(behavior))
                    throw new InvalidOperationException($"Function '{function.Name}' has an invalid array evaluation behavior.");
            }
            else if (function.Kind == "function" && (function.Scope == "array"
                || function.Input.Split('|', StringSplitOptions.TrimEntries).Any(type => type is "array" or "sort-table")))
            {
                throw new InvalidOperationException($"Function '{function.Name}' must declare its array evaluation behavior.");
            }
        }
    }

    internal static void ValidateSemantics(IEnumerable<FunctionDocumentation> entries)
    {
        string[] cardinalities = ["preserved", "non-increasing", "collapsed", "expanded", "partitioned", "unknown"];
        string[] dependencies = ["per-element", "prefix", "whole-input", "partition", "unknown"];
        string[] orderings = ["preserved", "reordered", "unordered", "not-applicable", "unknown"];

        foreach (var function in entries.Where(entry => entry.Semantics is not null))
        {
            var semantics = function.Semantics!;
            ValidateSemanticsChoice(function.Name, "cardinality", semantics.Cardinality, cardinalities);
            ValidateSemanticsChoice(function.Name, "dependency", semantics.Dependency, dependencies);
            ValidateSemanticsChoice(function.Name, "ordering", semantics.Ordering, orderings);
        }
    }

    internal static void ValidateSchemas(IEnumerable<FunctionDocumentation> entries)
    {
        foreach (var function in entries)
        {
            var schema = function.Schema
                ?? throw new InvalidOperationException(
                    $"Function '{function.Name}' must declare a schema classification.");
            var member = $"Function '{function.Name}' schema";
            if (schema.Classification is not ("fixed" or "contract" or "intrinsic" or "dynamic"))
            {
                throw new InvalidOperationException(
                    $"{member} has unsupported classification '{schema.Classification}'.");
            }
            if (schema.Classification == "fixed")
            {
                ValidateFixedSchema(function, schema, member);
                continue;
            }
            if (schema.Classification == "dynamic")
            {
                EnsureNoSchemaDetails(schema, member);
                if (string.IsNullOrWhiteSpace(schema.DynamicReason))
                    throw new InvalidOperationException($"{member} must explain why its result is dynamic.");
                continue;
            }
            if (schema.DynamicReason is not null)
                throw new InvalidOperationException($"{member} can declare a dynamic reason only when classified as dynamic.");
            if (schema.Classification == "intrinsic")
            {
                ValidateIntrinsicSchema(schema, member);
                continue;
            }
            ValidateContractSchema(schema, member);
            ValidateSchemaReferences(function, schema, member);
            ValidateSchemaCombinations(schema, member);
        }
    }

    private static void ValidateFixedSchema(FunctionDocumentation function, FunctionSchemaDocumentation schema, string member)
    {
        EnsureNoSchemaDetails(schema, member);
        if (schema.DynamicReason is not null)
            throw new InvalidOperationException($"{member} can declare a dynamic reason only when classified as dynamic.");
        if (string.IsNullOrWhiteSpace(function.Input) || string.IsNullOrWhiteSpace(function.Output))
            throw new InvalidOperationException($"{member} must declare canonical input and output types on the function.");
    }

    private static void ValidateIntrinsicSchema(FunctionSchemaDocumentation schema, string member)
    {
        if (string.IsNullOrWhiteSpace(schema.Intrinsic))
            throw new InvalidOperationException($"{member} must name its intrinsic.");
        if (schema.Input is not null || schema.Output is not null
            || schema.Parameters is not null || schema.Nullability is not null
            || schema.NullableWhen is not null)
        {
            throw new InvalidOperationException(
                $"{member} cannot combine an intrinsic with a declarative contract.");
        }
    }

    private static void ValidateContractSchema(FunctionSchemaDocumentation schema, string member)
    {
        if (string.IsNullOrWhiteSpace(schema.Input) || string.IsNullOrWhiteSpace(schema.Output))
            throw new InvalidOperationException($"{member} must declare both input and output expressions.");
        if (schema.Intrinsic is not null)
            throw new InvalidOperationException($"{member} cannot combine an intrinsic with a declarative contract.");
        if (schema.Nullability is not null && schema.Nullability != "propagate-input")
            throw new InvalidOperationException($"{member} has unsupported nullability policy '{schema.Nullability}'.");
        if (schema.Nullability is not null && schema.NullableWhen is not null)
            throw new InvalidOperationException($"{member} cannot combine legacy and conditional nullability policies.");
    }

    private static void ValidateSchemaReferences(FunctionDocumentation function, FunctionSchemaDocumentation schema, string member)
    {
        var parameterNames = function.Parameters.Select(parameter => parameter.Name).ToHashSet(StringComparer.Ordinal);
        var invalidNullableSource = schema.NullableWhen?.FirstOrDefault(
            source => source != "input" && !parameterNames.Contains(source));
        if (invalidNullableSource is not null)
            throw new InvalidOperationException($"{member} references unknown nullable source '{invalidNullableSource}'.");
        var unknown = schema.Parameters?.Keys.FirstOrDefault(parameter => !parameterNames.Contains(parameter));
        if (unknown is not null)
        {
            throw new InvalidOperationException($"{member} references unknown parameter '{unknown}'.");
        }
    }

    private static void ValidateSchemaCombinations(FunctionSchemaDocumentation schema, string member)
    {
        var invalidCombination = schema.Parameters?.FirstOrDefault(parameter =>
            parameter.Value.Combine is not null
            && (parameter.Value.Output is null || parameter.Value.Combine is not ("union" or "tuple")));
        if (invalidCombination is { Value.Combine: not null })
        {
            throw new InvalidOperationException(
                $"{member} parameter '{invalidCombination.Value.Key}' has unsupported combination "
                + $"'{invalidCombination.Value.Value.Combine}'.");
        }
    }

    private static void EnsureNoSchemaDetails(FunctionSchemaDocumentation schema, string member)
    {
        if (schema.Input is not null || schema.Output is not null || schema.Parameters is not null
            || schema.Intrinsic is not null || schema.Nullability is not null || schema.NullableWhen is not null)
        {
            throw new InvalidOperationException(
                $"{member} classification '{schema.Classification}' cannot declare schema transfer details.");
        }
    }

    private static void ValidateSemanticsChoice(
        string function,
        string dimension,
        string value,
        IEnumerable<string> choices)
    {
        if (choices.Contains(value, StringComparer.Ordinal))
            return;

        throw new InvalidOperationException(
            $"Function '{function}' has unsupported semantics {dimension} '{value}'.");
    }

    private static bool IsExactMatch(FunctionDocumentation function, string name)
        => Names(function).Contains(name, StringComparer.Ordinal);

    private static bool IsInsensitiveMatch(FunctionDocumentation function, string name)
        => Names(function).Contains(name, StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> Names(FunctionDocumentation function)
        => function.Aliases
            .Prepend(function.Name)
            .Concat(function.DeprecatedAliases?.Select(alias => alias.Name) ?? []);

    private static bool HasOverlappingArities(IReadOnlyList<FunctionDocumentation> entries)
    {
        for (var left = 0; left < entries.Count; left++)
        {
            for (var right = left + 1; right < entries.Count; right++)
            {
                var leftRange = ArgumentCountRange(entries[left]);
                var rightRange = ArgumentCountRange(entries[right]);
                if (leftRange.Minimum <= rightRange.Maximum && rightRange.Minimum <= leftRange.Maximum)
                    return true;
            }
        }

        return false;
    }

    private static bool AcceptsArgumentCount(FunctionDocumentation function, int argumentCount)
    {
        var range = ArgumentCountRange(function);
        return argumentCount >= range.Minimum && argumentCount <= range.Maximum;
    }

    private static (int Minimum, int Maximum) ArgumentCountRange(FunctionDocumentation function)
    {
        var minimum = function.Parameters.Sum(parameter => parameter.Variadic
            ? parameter.MinimumCardinality
            : parameter.Optional ? 0 : 1);
        var maximum = function.Parameters.Any(parameter => parameter.Variadic)
            ? int.MaxValue
            : function.Parameters.Length;
        return (minimum, maximum);
    }

    private static FunctionDocumentation[] LoadEntries(Assembly assembly, string resourceName, string kind)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded {kind} catalog '{resourceName}' was not found in assembly '{assembly.GetName().Name}'.");

        return JsonSerializer.Deserialize<FunctionDocumentation[]>(stream)
            ?? throw new InvalidOperationException($"The embedded {kind} catalog could not be deserialized.");
    }

    private static FunctionDocumentation? SelectCanonicalMatch(
        string name,
        FunctionDocumentation[] matches,
        int? argumentCount,
        StringComparison comparison)
    {
        var canonical = matches
            .DistinctBy(x => $"{x.Kind}\0{x.Name}", StringComparer.Ordinal)
            .ToArray();
        if (canonical.Length <= 1)
            return canonical.SingleOrDefault();

        if (argumentCount is not null)
        {
            var eligible = canonical
                .Where(candidate => AcceptsArgumentCount(candidate, argumentCount.Value))
                .ToArray();
            if (eligible.Length == 1)
                return eligible[0];
            if (eligible.Length > 1)
                return null;
        }

        var exactCanonical = canonical
            .Where(candidate => candidate.Name.Equals(name, comparison))
            .ToArray();
        return exactCanonical.Length == 1 ? exactCanonical[0] : null;
    }

    private static int EditDistance(string left, string right)
    {
        left = left.ToLowerInvariant();
        right = right.ToLowerInvariant();

        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        for (var i = 1; i <= left.Length; i++)
        {
            var current = new int[right.Length + 1];
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                var substitution = previous[j - 1] + (left[i - 1] == right[j - 1] ? 0 : 1);
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), substitution);
            }

            previous = current;
        }

        return previous[right.Length];
    }
}
