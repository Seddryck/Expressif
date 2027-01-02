# Expressif.Readers

This package provides named input readers and the CLI's CSV integration. To migrate from `Expressif.Serialization`, reference `Expressif.Readers`, import `Expressif.Readers` and recompile callers of `CsvValueReader`, `CsvSourceOption` or `CsvSourceProfileBuilder`. Keep `Expressif.Serialization` for JSON, serialization and `SourceRows`.

## Read a stream

```csharp
using Expressif.Readers;
using Expressif.Serialization;

var readers = new ReaderRegistry();
readers.Register("semicolon", (input, _) =>
    CsvValueReader.OpenDataReader(input, [new("delimiter", ";")]));

using var stream = File.OpenRead("people.csv");
var open = readers.Resolve("semicolon");
foreach (var row in SourceRows.Read(open(stream), "people.csv"))
    Console.WriteLine(row);
```

Register readers before use. Names are case-insensitive and duplicates are rejected. A factory receives a borrowed stream and an ordered list of source options. The caller owns the stream. `SourceRows.Read` disposes the reader when enumeration ends. Dispose the reader yourself if you never enumerate it.

## CLI integration

The `readers` extension is enabled by default. Check its state with
`expressif extension show readers`. Run `expressif extension disable readers`
to disable CSV and named readers, or `expressif extension enable readers` to
restore them on the next invocation.

Register `new Expressif.Readers.Cli.ReadersExtension(readers)` in the CLI composition root to expose the same readers through `--reader`. The shipped registry includes `pocket-csv`. Explicit selection uses double quotes and detects LF or CRLF from the first newline in a 4 KiB prefix, falling back to the platform line ending. Supply `line-terminator` to override detection. Pipes use UTF-8 by default.

```sh
expressif run '.name | upper' --source people.data --reader pocket-csv
printf 'name\nAda\nBob\n' | expressif evaluate cardinality --reader pocket-csv
```

The second command returns 2. `run` evaluates each row. `evaluate` collects the rows for one evaluation. Omitting `--reader` preserves existing file format selection and CSV defaults. Native JSON still accepts nested values and scalar roots.

## CSV options

`CsvValueReader.Read` lazily enumerates rows from the stream's current position.
It disposes its CSV reader when enumeration finishes, fails, or stops early, but
leaves the input stream open. Enumerations consume the stream and are not replayable
without repositioning it. `OpenDataReader` exposes the same conversion source to
hosts needing `IDataReader`; `leaveOpen: false` transfers stream ownership on success.
The caller must dispose the stream if opening fails. `SourceRows.Read` converts
data readers or enumerable sources into rows and disposes consumed readers.

Default file handling uses the platform line terminator, a comma delimiter,
and a required first header row. Headers must be nonempty and unique ignoring case.
Rows must have consistent widths. Use `new("line-terminator", "\n")` for LF input.
`new("header", false)` produces `column1`, `column2`, etc. Configured `header-rows`
or `header-repeat` lets the CSV parser consume headers and also uses generated
column names, preserving existing CLI behavior. Scalar mode requires one column.
CSV cells retain the existing profile's conversion rules, including null sequences;
CSV syntax, profile, header, and row-shape failures produce `FormatException`.

`CsvSourceOption` takes a name and an already parsed value. Hosts own argument
parsing. Text and character settings accept strings; booleans accept `bool`;
`header-rows` and `comment-rows` accept nonempty `object?[]` containing positive
one-based integers. `OriginalText` optionally preserves supplied text in diagnostics.
Options are applied in order, so the last occurrence wins.

Supported options: `delimiter`, `line-terminator`, `quote-char`, `double-quote`,
`escape-char`, `header`, `header-rows`, `header-join`, `header-repeat`, `comment-char`,
`comment-rows`, `null-sequence`, `missing-cell`, `skip-initial-space`,
`array-delimiter`, `array-prefix`, and `array-suffix`.
