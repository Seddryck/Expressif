using System.Data;
using Expressif.Bindings;
using Expressif.Syntax;
using Expressif.Values;

namespace Expressif.Readers;

internal static class CsvReaderFactory
{
    internal static Func<Stream, IDataReader> Bind(IReadOnlyList<string> settings, bool detect = true)
    {
        var options = ParseOptions(settings);
        if (!detect)
            return stream => CsvValueReader.OpenDataReader(stream, options);

        return stream =>
        {
            var input = new BorrowedStream(stream);
            List<CsvSourceOption> dialect = [new("quote-char", "\""), .. options];
            if (!options.Any(option => option.Name == "line-terminator"))
                dialect.Add(new("line-terminator", input.DetectLineTerminator()));
            return CsvValueReader.OpenDataReader(input, dialect, leaveOpen: false);
        };
    }

    internal static CsvSourceOption[] ParseOptions(IReadOnlyList<string> options)
    {
        var converter = new ParameterValueConverter();
        return options.Select(text => Parse(text, converter)).ToArray();
    }

    private static CsvSourceOption Parse(string text, ParameterValueConverter converter)
    {
        var separator = text.IndexOf('=');
        if (separator <= 0)
            throw new FormatException($"Invalid source option '{text}'. Expected <name>=<value>.");

        var name = text[..separator].Trim();
        var suppliedValue = text[(separator + 1)..];
        try
        {
            return new CsvSourceOption(name, converter.Parse(suppliedValue), suppliedValue);
        }
        catch (Exception exception) when (exception is ExpressifSyntaxException or BindingException or FormatException)
        {
            throw InvalidSourceOption(name, suppliedValue, exception.Message);
        }
    }

    private static FormatException InvalidSourceOption(string name, string value, string reason)
        => new($"Invalid CSV source option '{name}' with value '{value}': {reason}");
}
