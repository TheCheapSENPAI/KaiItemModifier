using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace KaiItemModifier;

public sealed record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.thecheapsenpai.kaiitemmodifier";
    public string Name { get; init; } = "KaiItemModifier";
    public string Author { get; init; } = "TheCheapSENPAI";
    public List<string>? Contributors { get; init; } = ["KAI (ChatGPT)"];
    public SemanticVersioning.Version Version { get; init; } = new("0.1.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("5.0.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "CC0-1.0";
}

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.Preload + 1)]
public sealed class ItemModifier(TemplateTable table, ModHelper modHelper, ISptLogger<ItemModifier> logger) : IOnLoad
{
    private sealed record Change(
        string Id, string Name, TemplateItemProperties Target,
        PropertyInfo Property, object Before, object After);

    private static readonly HashSet<Type> NumericTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
        typeof(int), typeof(uint), typeof(long), typeof(ulong),
        typeof(float), typeof(double), typeof(decimal)
    ];

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        List<Change> changes;
        try
        {
            var config = System.IO.Path.Combine(modHelper.GetAbsolutePathToModFolder(typeof(ItemModifier).Assembly), "config.json");
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(config, cancellationToken));
            changes = Validate(doc.RootElement, cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            logger.Error("[KIM] Configuration rejected. No values changed. " + ex.Message, null);
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var applied = new List<Change>();
        try
        {
            foreach (var change in changes)
            {
                // Record first, in case a setter changes state before throwing.
                applied.Add(change);
                change.Property.SetValue(change.Target, change.After);
            }
        }
        catch (Exception ex)
        {
            var failures = new List<Exception>();
            for (int i = applied.Count - 1; i >= 0; i--)
            {
                var change = applied[i];
                try { change.Property.SetValue(change.Target, change.Before); }
                catch (Exception restoreError) { failures.Add(restoreError); }
            }
            if (failures.Count != 0)
                throw new AggregateException("[KIM] Rollback failed. Stop the server.", failures.Prepend(ex));
            logger.Error("[KIM] Apply failed. Changes rolled back. " + ex.Message, null);
            return;
        }

        foreach (var change in changes)
            logger.Info($"[KIM] {change.Id} {change.Name}: {change.Before} -> {change.After}", null);
        logger.Success($"[KIM] Applied {changes.Count} numeric property change(s).", null);
    }

    private List<Change> Validate(JsonElement root, CancellationToken token)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new FormatException("config.json must contain an object keyed by item ID.");

        var properties = typeof(TemplateItemProperties)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetMethod?.IsPublic == true && p.SetMethod?.IsPublic == true
                && p.GetIndexParameters().Length == 0
                && !p.SetMethod.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit))
                && p.GetCustomAttribute<JsonIgnoreAttribute>() is null
                && NumericTypes.Contains(Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType))
            .ToDictionary(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name,
                          StringComparer.Ordinal);

        var result = new List<Change>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in root.EnumerateObject())
        {
            token.ThrowIfCancellationRequested();
            var id = entry.Name;
            if (id.Length != 24 || id.Any(c => !Uri.IsHexDigit(c)) || !ids.Add(id.ToLowerInvariant()))
                throw new FormatException($"Invalid or duplicate item ID: {id}");
            if (!table.Items.TryGetValue(new MongoId(id), out var item) || item.Properties is null)
                throw new FormatException($"Item or properties not found: {id}");
            if (entry.Value.ValueKind != JsonValueKind.Object)
                throw new FormatException($"{id}: expected a properties object.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in entry.Value.EnumerateObject())
            {
                token.ThrowIfCancellationRequested();
                if (!names.Add(field.Name) || !properties.TryGetValue(field.Name, out var property))
                    throw new FormatException($"{id}: duplicate or unsupported numeric property {field.Name}");
                if (field.Value.ValueKind != JsonValueKind.Number)
                    throw new FormatException($"{id}.{field.Name}: expected a JSON number.");
                var before = property.GetValue(item.Properties)
                    ?? throw new FormatException($"{id}.{field.Name}: property is null on this item.");
                var after = field.Value.Deserialize(property.PropertyType)
                    ?? throw new FormatException($"{id}.{field.Name}: null value.");
                if (after is double d && !double.IsFinite(d) || after is float f && !float.IsFinite(f))
                    throw new FormatException($"{id}.{field.Name}: value must be finite.");
                result.Add(new Change(id, field.Name, item.Properties, property, before, after));
            }
        }
        return result;
    }
}
