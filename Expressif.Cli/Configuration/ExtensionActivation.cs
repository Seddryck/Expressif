using System.Text.Json.Nodes;
using Expressif.Cli.Abstractions;
using Expressif.Cli.Application;

namespace Expressif.Cli.Configuration;

internal sealed partial class CliConfiguration
{
    public ActiveExtensions Activate()
    {
        var document = Read();
        return new ActiveExtensions(Extensions.Registered.Where(extension => Activation(document, extension.Descriptor).Enabled));
    }

    private CliExtensionDescriptor? ActivationKey(string key)
        => key.Split('.') is ["extensions", var id, "enabled"] ? Extensions.Resolve(id).Descriptor : null;

    private static (bool Enabled, string Source) Activation(JsonObject document, CliExtensionDescriptor descriptor)
    {
        var section = ExtensionSection(document, descriptor.Id, create: false);
        if (section is null || !section.TryGetPropertyValue("enabled", out var value))
            return (descriptor.EnabledByDefault, "extension default");

        var key = $"extensions.{descriptor.Id}.enabled";
        if (value is JsonValue scalar && scalar.TryGetValue<bool>(out var enabled))
            return (enabled, key);
        throw new FormatException($"Configuration {key} must be a JSON boolean.");
    }

    private void SetActivation(CliExtensionDescriptor descriptor, bool? enabled)
    {
        var document = Read();
        var section = ExtensionSection(document, descriptor.Id, create: enabled.HasValue);
        if (enabled.HasValue)
            section!["enabled"] = enabled.Value;
        else if (section?.Remove("enabled") != true)
            return;
        Write(document);
    }

    private static JsonObject? ExtensionSection(JsonObject document, string id, bool create)
    {
        if (!document.ContainsKey("extensions"))
        {
            if (!create)
                return null;
            document["extensions"] = new JsonObject();
        }
        var entries = document["extensions"] as JsonObject
            ?? throw new FormatException("Configuration section 'extensions' must be an object.");
        var keys = entries.Select(pair => pair.Key).Where(key => key.Equals(id, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (keys.Length > 1)
            throw new FormatException($"Duplicate configuration for extension '{id}'.");
        if (keys.Length == 0)
        {
            if (!create)
                return null;
            entries[id] = new JsonObject();
        }
        return entries[keys.FirstOrDefault() ?? id] as JsonObject
            ?? throw new FormatException($"Configuration section 'extensions.{id}' must be an object.");
    }
}
