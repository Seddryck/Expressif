# Expressif.Serialization

Converts JSON and tabular input into Expressif values without depending on the CLI.
The library targets .NET 8, 9, and 10. Expressif evaluation has no dependency on it.

```csharp
using Expressif.Serialization;

var value = JsonValueReader.Read("""{"name":"Ada","scores":[1,2,null]}""");
var rows = JsonValueReader.ReadRows("""[{"name":"Ada"},{"name":"Grace"}]""");
```

## Serialize values

`ValueSerializers.Resolve` selects raw Expressif or JSON output. Existing compact
and pretty overloads remain available. Pass `ValueFormattingOptions` when selected
runtime types should remain inline in otherwise pretty output:

```csharp
var serializer = ValueSerializers.Resolve(ValueSerializationFormat.Json);
var output = serializer.Serialize(value, new ValueFormattingOptions
{
    Format = ValueFormat.Pretty,
    InlineValueTypes = new HashSet<Type> { typeof(TupleValue) },
    PreferredLineWidth = 100,
});
```

Eligibility is determined from the original value's exact runtime type before the
serializer maps it to raw or JSON syntax. An eligible value stays inline only when
its complete compact subtree fits on the current line, including indentation and
any preceding field text. Otherwise it uses normal pretty layout and eligible
descendants are evaluated independently. Inlined subtrees are atomic. The policy
does not affect compact output, and an empty `InlineValueTypes` set preserves the
existing pretty output.

`JsonValueReader.Read` accepts text, a `TextReader`, or a UTF-8 stream. Objects
become `RecordValue`, arrays become `object?[]`, and JSON null becomes null.
Numbers use `int`, then `decimal`, then `double`, in that order when representable.
Duplicate object keys keep the last value and the original field order.
`ReadRows` expands a root array into rows and wraps any other root in one row.
Malformed JSON throws `JsonException` (including its derived types).

For CSV, install `Expressif.Readers` and import its namespace. The CSV reader,
profile builder and source options moved there. This package no longer brings
in PocketCsvReader. Use `SourceRows.Read` to enumerate an existing data reader
as Expressif records. Enumeration disposes the reader on completion or early stop.
