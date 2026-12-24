using System.Diagnostics.CodeAnalysis;
using Expressif.Types;

namespace Expressif.Values.Casters;

public sealed class DateTimeOffsetCaster : ICaster<DateTimeOffset>, IParser<DateTimeOffset>
{
    public bool TryCast(object obj, [NotNullWhen(true)] out DateTimeOffset value)
    {
        if (obj is DateTimeOffset offset)
        {
            value = offset;
            return true;
        }
        if (obj is string text)
            return TryParse(text, out value);
        value = default;
        return false;
    }

    public DateTimeOffset Cast(object obj)
        => TryCast(obj, out var value) ? value : throw new InvalidCastException("An offset-bearing datetime requires an explicit UTC offset.");

    public bool TryParse(string text, [NotNullWhen(true)] out DateTimeOffset value)
    {
        try
        {
            value = (DateTimeOffset)QuotedLiteralRegistry.Default.Parse(text, "datetimeoffset").Value!;
            return true;
        }
        catch (InvalidQuotedLiteralException)
        {
            value = default;
            return false;
        }
    }

    public DateTimeOffset Parse(string text)
        => TryParse(text, out var value) ? value : throw new FormatException();
}
