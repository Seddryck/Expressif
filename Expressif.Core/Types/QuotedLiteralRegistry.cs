using System.Globalization;
using Expressif.Values;
using Expressif.Types;

namespace Expressif.Types;

public interface IQuotedLiteralParser
{
    string TypeName { get; }

    Type RuntimeType { get; }

    bool TryParse(string representation, out object? value);

    string Format(object value);
}

public sealed class QuotedLiteralRegistry
{
    private readonly IReadOnlyDictionary<string, IQuotedLiteralParser> parsers;

    public IReadOnlyList<IQuotedLiteralParser> Parsers { get; }

    public QuotedLiteralRegistry(IEnumerable<IQuotedLiteralParser> parsers)
    {
        ArgumentNullException.ThrowIfNull(parsers);
        Parsers = parsers.ToArray();
        this.parsers = Parsers.ToDictionary(parser => parser.TypeName, StringComparer.OrdinalIgnoreCase);
    }

    public static QuotedLiteralRegistry Default { get; } = new(
        [new DateLiteralParser(), new DateTimeLiteralParser(), new DateTimeOffsetLiteralParser(), new TimeLiteralParser()]);

    public QuotedLiteralRegistry Add(IEnumerable<IQuotedLiteralParser> additionalParsers)
    {
        ArgumentNullException.ThrowIfNull(additionalParsers);
        return new QuotedLiteralRegistry(Parsers.Concat(additionalParsers));
    }

    public (object? Value, string TypeName) Parse(string representation, string? typeName = null)
        => ParseCore(representation, typeName, null);

    internal (object? Value, string TypeName) Parse(
        string representation,
        string? typeName,
        ITypeRegistry typeRegistry)
        => ParseCore(representation, typeName, typeRegistry);

    private (object? Value, string TypeName) ParseCore(
        string representation,
        string? typeName,
        ITypeRegistry? typeRegistry)
    {
        ArgumentNullException.ThrowIfNull(representation);
        if (!string.IsNullOrEmpty(typeName))
            return ParseExplicit(representation, typeName, typeRegistry);

        var matches = parsers.Values
            .Select(parser => (Parser: parser, Accepted: parser.TryParse(representation, out var value), Value: value))
            .Where(match => match.Accepted)
            .OrderBy(match => match.Parser.TypeName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return matches switch
        {
            [] => throw new InvalidQuotedLiteralException(representation),
            [var match] => (match.Value, match.Parser.TypeName),
            _ => throw new AmbiguousQuotedLiteralException(representation, matches.Select(match => match.Parser.TypeName)),
        };
    }

    public string Serialize(object value, string? typeName = null, bool includeTypeSuffix = true)
    {
        ArgumentNullException.ThrowIfNull(value);
        var parser = string.IsNullOrEmpty(typeName)
            ? parsers.Values.SingleOrDefault(candidate => candidate.RuntimeType == value.GetType())
            : ResolveParser(typeName);
        if (parser is null)
            throw new NotSupportedException($"Literal value type '{value.GetType().Name}' cannot be serialized.");
        if (!parser.RuntimeType.IsInstanceOfType(value))
            throw new ArgumentException($"Value is not compatible with quoted literal type ':{parser.TypeName}'.", nameof(value));

        var suffix = includeTypeSuffix ? $":{parser.TypeName}" : string.Empty;
        return $"#\"{RecordSyntax.EscapeDoubleQuoted(parser.Format(value))}\"{suffix}";
    }

    public bool CanSerialize(object value)
        => parsers.Values.Any(parser => parser.RuntimeType == value.GetType());

    internal bool CanInferWithoutTypeSuffix(object value, string? typeName = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        var selected = string.IsNullOrEmpty(typeName)
            ? parsers.Values.SingleOrDefault(candidate => candidate.RuntimeType == value.GetType())
            : ResolveParser(typeName);
        if (selected is null)
            return false;

        var representation = selected.Format(value);
        var matches = parsers.Values
            .Where(parser => parser.TryParse(representation, out _))
            .Take(2)
            .ToArray();
        return matches.Length == 1
            && string.Equals(matches[0].TypeName, selected.TypeName, StringComparison.OrdinalIgnoreCase);
    }

    private (object? Value, string TypeName) ParseExplicit(
        string representation,
        string typeName,
        ITypeRegistry? typeRegistry)
    {
        var parser = ResolveParser(typeName, typeRegistry);
        return parser.TryParse(representation, out var value)
            ? (value, parser.TypeName)
            : throw new InvalidQuotedLiteralException(representation, parser.TypeName);
    }

    private IQuotedLiteralParser ResolveParser(string typeName, ITypeRegistry? typeRegistry = null)
    {
        if (parsers.TryGetValue(typeName, out var parser))
            return parser;

        if (typeRegistry is not null && typeRegistry.TryResolve(typeName, out var descriptor))
        {
            return parsers.TryGetValue(descriptor.Name, out parser)
                ? parser
                : throw new UnsupportedQuotedLiteralTypeException(typeName);
        }

        throw new UnknownExpressifTypeException(typeName);
    }

    private sealed class DateLiteralParser : IQuotedLiteralParser
    {
        public string TypeName => "date";
        public Type RuntimeType => typeof(DateOnly);
        public bool TryParse(string representation, out object? value)
        {
            var accepted = DateOnly.TryParseExact(representation, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed);
            value = accepted ? parsed : null;
            return accepted;
        }
        public string Format(object value) => ((DateOnly)value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private sealed class DateTimeLiteralParser : IQuotedLiteralParser
    {
        private static readonly string[] Formats = ["yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm:ss"];
        public string TypeName => "datetime";
        public Type RuntimeType => typeof(DateTime);
        public bool TryParse(string representation, out object? value)
        {
            var accepted = DateTime.TryParseExact(representation, Formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed);
            value = accepted ? parsed : null;
            return accepted;
        }
        public string Format(object value) => ((DateTime)value).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private sealed class DateTimeOffsetLiteralParser : IQuotedLiteralParser
    {
        private static readonly string[] Formats =
        [
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz", "yyyy-MM-dd HH:mm:ss.FFFFFFFzzz",
            "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd HH:mm:sszzz",
        ];

        public string TypeName => "datetimeoffset";
        public Type RuntimeType => typeof(DateTimeOffset);
        public bool TryParse(string representation, out object? value)
        {
            var normalized = representation.EndsWith('Z') ? representation[..^1] + "+00:00" : representation;
            var accepted = DateTimeOffset.TryParseExact(normalized, Formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed);
            value = accepted ? parsed : null;
            return accepted;
        }

        public string Format(object value) => ((DateTimeOffset)value).ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz", CultureInfo.InvariantCulture);
    }

    private sealed class TimeLiteralParser : IQuotedLiteralParser
    {
        public string TypeName => "time";
        public Type RuntimeType => typeof(TimeOnly);
        public bool TryParse(string representation, out object? value)
        {
            var accepted = TimeOnly.TryParseExact(representation, "HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed);
            value = accepted ? parsed : null;
            return accepted;
        }
        public string Format(object value) => ((TimeOnly)value).ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }
}

public sealed class InvalidQuotedLiteralException : ExpressifException
{
    public InvalidQuotedLiteralException(string representation, string? typeName = null)
        : base(typeName is null
            ? $"Quoted typed literal '#\"{representation}\"' is invalid because no registered literal parser accepts it."
            : $"Quoted typed literal '#\"{representation}\":{typeName}' is not a valid :{typeName} representation.") { }
}

public sealed class AmbiguousQuotedLiteralException : ExpressifException
{
    public AmbiguousQuotedLiteralException(string representation, IEnumerable<string> typeNames)
        : base($"Quoted typed literal '#\"{representation}\"' is ambiguous between {string.Join(", ", typeNames.Select(name => $":{name}"))}; add an explicit type suffix.") { }
}

public sealed class UnsupportedQuotedLiteralTypeException : ExpressifException
{
    public UnsupportedQuotedLiteralTypeException(string typeName)
        : base($"Expressif type ':{typeName}' does not support quoted literals.") { }
}
