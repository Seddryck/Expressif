using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using Expressif.Types;

namespace Expressif.Values.Formatting;

public static class ValueFormatter
{
    public static string Format(object? value)
        => Format(value, ValueFormat.Compact);

    public static string Format(object? value, ValueFormat format)
        => Format(value, format, "  ");

    public static string Format(object? value, ValueFormat format, string indentation)
    {
        if (!Enum.IsDefined(format))
            throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown value format.");
        ArgumentNullException.ThrowIfNull(indentation);
        if (indentation.Contains('\r') || indentation.Contains('\n'))
            throw new ArgumentException("Indentation cannot contain a line break.", nameof(indentation));

        return Format(value, new ValueFormattingOptions { Format = format, Indentation = indentation });
    }

    /// <summary>Formats a value using the requested presentation options.</summary>
    public static string Format(object? value, ValueFormattingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.Format))
            throw new ArgumentOutOfRangeException(nameof(options), options.Format, "Unknown value format.");
        ArgumentNullException.ThrowIfNull(options.Indentation);
        if (options.Indentation.Contains('\r') || options.Indentation.Contains('\n'))
            throw new ArgumentException("Indentation cannot contain a line break.", nameof(options));
        ArgumentNullException.ThrowIfNull(options.InlineValueTypes);
        if (options.InlineValueTypes.Any(type => type is null))
            throw new ArgumentException("Inline value types cannot contain null.", nameof(options));
        if (options.PreferredLineWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(options), options.PreferredLineWidth, "Preferred line width must be positive.");

        var writer = new Writer(options);
        writer.Write(value, structuredValue: false);
        return writer.ToString();
    }

    private sealed class Writer(ValueFormattingOptions options)
    {
        private readonly StringBuilder builder = new();
        private readonly bool pretty = options.Format == ValueFormat.Pretty;

        public void Write(object? value, bool structuredValue, int depth = 0)
        {
            if (InlineValueWriter.TryWrite(builder, value, options, () => FormatCompact(value, structuredValue)))
                return;

            if (IsNullLike(value))
            {
                builder.Append("null");
                return;
            }

            if (value is SortTableValue sortTable)
            {
                builder.Append("SortTable");
                WriteNamedCollection(sortTable.ToArray(), depth);
                return;
            }

            if (TryGetNamedCollection(value!, out var fields))
            {
                WriteNamedCollection(fields, depth);
                return;
            }

            switch (value)
            {
                case GroupingValue grouping:
                    WriteCollection("#{", "}", grouping, depth);
                    break;
                case DictionaryValue dictionary:
                    WriteCollection("!{", "}", dictionary, depth);
                    break;
                case GroupValue group:
                    WritePair(group.Key, group.Value, depth);
                    break;
                case PairValue pair:
                    WritePair(pair.Key, pair.Value, depth);
                    break;
                case VectorValue vector:
                    WriteCollection("V(", ")", vector, depth);
                    break;
                case SortTerm sortTerm:
                    WriteCollection("SortTerm(", ")", sortTerm, depth);
                    break;
                case SortKey sortKey:
                    WriteCollection("SortKey(", ")", sortKey, depth);
                    break;
                case TupleValue tuple:
                    WriteCollection("T(", ")", tuple, depth);
                    break;
                default:
                    WriteScalarOrEnumerable(value!, structuredValue, depth);
                    break;
            }
        }
        public override string ToString() => builder.ToString();

        private string FormatCompact(object? value, bool structuredValue)
        {
            var compactWriter = new Writer(new ValueFormattingOptions
            {
                Format = ValueFormat.Compact,
                Indentation = options.Indentation,
                IncludeBuiltInQuotedLiteralTypeSuffixes = options.IncludeBuiltInQuotedLiteralTypeSuffixes,
            });
            compactWriter.Write(value, structuredValue);
            return compactWriter.ToString();
        }

        private void WriteScalarOrEnumerable(object value, bool structuredValue, int depth)
        {
            switch (value)
            {
                case bool boolean:
                    builder.Append(boolean ? "#true" : "#false");
                    break;
                case OrderingValue ordering:
                    builder.Append(ordering);
                    break;
                case SortComparer comparer:
                    builder.Append(comparer);
                    break;
                case string text:
                    builder.Append(structuredValue ? QuoteString(text) : text);
                    break;
                case DateOnly or DateTime or DateTimeOffset or TimeOnly when options.IncludeBuiltInQuotedLiteralTypeSuffixes:
                    builder.Append(QuotedLiteralRegistry.Default.Serialize(value));
                    break;
                case DateOnly date:
                    builder.Append('#').Append(QuoteString(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
                    break;
                case DateTimeOffset:
                    builder.Append(QuotedLiteralRegistry.Default.Serialize(value, includeTypeSuffix: false));
                    break;
                case DateTime dateTime:
                    builder.Append('#').Append(QuoteString(dateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)));
                    break;
                case IEnumerable enumerable:
                    WriteCollection("{", "}", enumerable.Cast<object?>(), depth);
                    break;
                default:
                    builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture) ?? value.ToString() ?? "null");
                    break;
            }
        }

        private void WriteCollection<T>(string opening, string closing, IEnumerable<T> values, int depth)
        {
            var items = values.Cast<object?>().ToArray();
            builder.Append(opening);
            if (items.Length == 0)
            {
                builder.Append(closing);
                return;
            }

            if (!pretty)
            {
                for (var index = 0; index < items.Length; index++)
                {
                    if (index > 0)
                        builder.Append(", ");
                    Write(items[index], structuredValue: true, depth);
                }
                builder.Append(closing);
                return;
            }

            builder.Append('\n');
            for (var index = 0; index < items.Length; index++)
            {
                WriteIndent(depth + 1);
                Write(items[index], structuredValue: true, depth + 1);
                if (index < items.Length - 1)
                    builder.Append(',');
                builder.Append('\n');
            }
            WriteIndent(depth);
            builder.Append(closing);
        }

        private void WritePair(object? key, object? value, int depth)
        {
            builder.Append('(');
            if (!pretty)
            {
                Write(key, structuredValue: true, depth);
                builder.Append(" => ");
                Write(value, structuredValue: true, depth);
                builder.Append(')');
                return;
            }

            builder.Append('\n');
            WriteIndent(depth + 1);
            Write(key, structuredValue: true, depth + 1);
            builder.Append(" =>\n");
            WriteIndent(depth + 1);
            Write(value, structuredValue: true, depth + 1);
            builder.Append('\n');
            WriteIndent(depth);
            builder.Append(')');
        }

        private void WriteNamedCollection(IReadOnlyList<KeyValuePair<string, object?>> fields, int depth)
        {
            builder.Append('{');
            if (fields.Count == 0)
            {
                builder.Append('}');
                return;
            }

            if (pretty)
                builder.Append('\n');

            for (var index = 0; index < fields.Count; index++)
            {
                if (pretty)
                    WriteIndent(depth + 1);
                else if (index > 0)
                    builder.Append(", ");

                var field = fields[index];
                builder.Append(FormatFieldName(field.Key)).Append(" := ");
                Write(field.Value, structuredValue: true, pretty ? depth + 1 : depth);
                if (pretty)
                {
                    if (index < fields.Count - 1)
                        builder.Append(',');
                    builder.Append('\n');
                }
            }

            if (pretty)
                WriteIndent(depth);
            builder.Append('}');
        }

        private void WriteIndent(int depth)
        {
            for (var index = 0; index < depth; index++)
                builder.Append(options.Indentation);
        }
    }

    private static bool IsNullLike(object? value)
        => value is null || value == DBNull.Value;

    private static string QuoteString(string value)
        => $"\"{RecordSyntax.EscapeDoubleQuoted(value)}\"";

    private static bool TryGetNamedCollection(object value, out IReadOnlyList<KeyValuePair<string, object?>> fields)
    {
        fields = value switch
        {
            RecordValue record => record.ToArray(),
            IReadOnlyDictionary<string, object?> readOnly => readOnly.ToArray(),
            IDictionary<string, object?> dictionary => dictionary.ToArray(),
            IDictionary dictionary => dictionary.Cast<DictionaryEntry>()
                .Where(x => x.Key is not null)
                .Select(x => new KeyValuePair<string, object?>(x.Key!.ToString() ?? string.Empty, x.Value))
                .ToArray(),
            DataRow row => Enumerable.Range(0, row.Table.Columns.Count)
                .Select(i => new KeyValuePair<string, object?>(row.Table.Columns[i].ColumnName, row[i]))
                .ToArray(),
            IReadOnlyDataRow row => Enumerable.Range(0, row.ColumnCount)
                .Select(i => new KeyValuePair<string, object?>(row.ColumnNames[i], row[i]))
                .ToArray(),
            _ => [],
        };

        return value is RecordValue
            or IReadOnlyDictionary<string, object?>
            or IDictionary<string, object?>
            or IDictionary
            or DataRow
            or IReadOnlyDataRow;
    }

    private static string FormatFieldName(string name)
        => RecordSyntax.IsBareToken(name)
            ? name
            : $"\"{RecordSyntax.EscapeDoubleQuoted(name)}\"";
}
