using System.Collections;
using System.Data;
using Expressif.Values;
using Expressif.Values.Casters;

namespace Expressif.Library.Array;

internal static class AggregationEnumerable
{
    private static readonly ArrayCaster ArrayCaster = new();

    public static bool TryGetEnumerable(object? value, out IEnumerable? enumerable)
    {
        if (value is string text)
        {
            return ArrayCaster.TryParse(text, out var array)
                ? (enumerable = array) == array
                : (enumerable = null) != null;
        }

        enumerable = value is IDataReader reader ? ReadRecords(reader) : value as IEnumerable;
        return enumerable is not null;
    }

    private static IEnumerable<RecordValue> ReadRecords(IDataReader reader)
    {
        var names = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        while (reader.Read())
        {
            var record = new RecordValue();
            for (var index = 0; index < names.Length; index++)
            {
                var value = reader.GetValue(index);
                record.Set(names[index], value is DBNull ? null : value);
            }
            yield return record;
        }
    }
}
