using Expressif.Cli.Infrastructure;

namespace Expressif.Cli.Inputs;

internal enum SourceFormat
{
    Csv,
    Json,
}

internal interface IFileSourceProvider
{
    SourceFormat? Format { get; }

    bool CanOpen(string path);

    object? Open(string path, IReadOnlyList<string> options);
}

internal sealed class JsonFileSourceProvider(SourceInfrastructure infrastructure) : IFileSourceProvider
{
    public SourceFormat? Format => SourceFormat.Json;

    public bool CanOpen(string path)
        => Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase);

    public object? Open(string path, IReadOnlyList<string> options)
    {
        SourcePathValidator.Validate(path);
        return infrastructure.OpenJsonSource(path, options);
    }
}

internal sealed class ExpressionFileSourceProvider(SourceInfrastructure infrastructure) : IFileSourceProvider
{
    public SourceFormat? Format => null;

    public bool CanOpen(string path)
        => Path.GetExtension(path) is var extension
            && (extension.Equals(".expr", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".expressif", StringComparison.OrdinalIgnoreCase));

    public object? Open(string path, IReadOnlyList<string> options)
    {
        SourcePathValidator.Validate(path);
        return infrastructure.OpenExpressionSource(path, options);
    }
}

internal sealed class SourcePipeline(
    IReadOnlyList<IFileSourceProvider> providers,
    SourceInfrastructure infrastructure,
    Func<Stream>? standardInput = null)
{
    public IEnumerable<object?> Read(
        string? sourcePath,
        IReadOnlyList<string> options,
        bool scalar = false,
        SourceFormat? format = null,
        Abstractions.CliSource? providerOverride = null,
        CancellationToken cancellationToken = default)
    {
        if (providerOverride is not null)
        {
            foreach (var row in ReadStream(providerOverride, sourcePath, scalar, cancellationToken))
                yield return row;
            yield break;
        }

        var path = sourcePath ?? string.Empty;
        object? source;
        try
        {
            var provider = format is null
                ? providers.FirstOrDefault(candidate => candidate.CanOpen(path))
                : providers.FirstOrDefault(candidate => candidate.Format == format);
            if (provider is null)
            {
                throw new FormatException(
                    $"The input format for source '{path}' could not be determined. Specify --format csv or --format json.");
            }
            source = provider.Open(path, options);
        }
        catch (FormatException)
        {
            throw;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new FormatException($"The source '{path}' could not be resolved: {exception.Message}", exception);
        }

        foreach (var row in infrastructure.Normalize(source, path, scalar))
            yield return row;
    }

    private IEnumerable<object?> ReadStream(Abstractions.CliSource provider, string? path, bool scalar, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var name = path ?? "standard input";
        if (path is not null)
            SourcePathValidator.Validate(path);
        Stream? stream = null;
        try
        {
            System.Data.IDataReader reader;
            try
            {
                stream = path is null ? standardInput?.Invoke() ?? Console.OpenStandardInput() : File.OpenRead(path);
                reader = provider.Open(stream);
            }
            catch (Exception exception) when (exception is not (FormatException or OutOfMemoryException))
            {
                throw new FormatException($"The source '{name}' could not be resolved: {exception.Message}", exception);
            }

            foreach (var row in infrastructure.Normalize(reader, name, scalar))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return row;
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
        finally
        {
            stream?.Dispose();
        }
    }

    public object?[] CollectJsonDocuments(IReadOnlyList<string> sourcePatterns)
    {
        var documents = new List<object?>();
        foreach (var pattern in sourcePatterns)
        {
            foreach (var path in SourcePathExpander.Expand(pattern))
            {
                if (!Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
                    throw new FormatException($"The source '{path}' is not a JSON document. The --collect option only supports JSON sources.");
                SourcePathValidator.Validate(path);
                documents.Add(infrastructure.OpenJsonDocument(path));
            }
        }

        return [.. documents];
    }
}

internal static class SourcePathExpander
{
    private static readonly char[] Wildcards = ['*', '?'];

    public static IReadOnlyList<string> Expand(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new FormatException("Source path is required.");
        if (pattern.IndexOfAny(Wildcards) < 0)
            return [pattern];

        var fullPattern = Path.GetFullPath(pattern);
        var wildcardIndex = fullPattern.IndexOfAny(Wildcards);
        var separatorIndex = fullPattern.LastIndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], wildcardIndex);
        var root = Path.GetPathRoot(fullPattern) ?? string.Empty;
        var directory = separatorIndex < root.Length
            ? root
            : fullPattern[..separatorIndex];
        var searchPattern = fullPattern[(separatorIndex + 1)..];
        if (searchPattern.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) >= 0)
            throw new FormatException($"Source pattern '{pattern}' cannot contain wildcards in directory names.");

        string[] matches;
        try
        {
            matches = Directory.Exists(directory)
                ? Directory.GetFiles(directory, searchPattern, SearchOption.TopDirectoryOnly)
                : [];
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new FormatException($"Source pattern '{pattern}' could not be expanded: {exception.Message}", exception);
        }

        if (matches.Length == 0)
            throw new FormatException($"Source pattern '{pattern}' did not match any files.");
        Array.Sort(matches, StringComparer.Ordinal);
        return matches;
    }
}

internal static class SourcePathValidator
{
    public static void Validate(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new FormatException("Source path is required.");
        if (Directory.Exists(path))
            throw new FormatException($"Source '{path}' is a directory.");
        if (!File.Exists(path))
            throw new FormatException($"Source '{path}' was not found.");
    }
}
