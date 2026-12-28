using System.Collections;
using System.Globalization;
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
    public SemanticVersioning.Version Version { get; init; } = new("0.2.1");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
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
        string Id, string Name, object Target,
        PropertyInfo Property, object Before, object After);

    private static readonly HashSet<Type> NumericTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
        typeof(int), typeof(uint), typeof(long), typeof(ulong),
        typeof(float), typeof(double), typeof(decimal)
    ];

    private const string DefaultConfig = """
{
  "5a0c59791526d8dba737bba7": {
    "Ergonomics": 50,
    "Recoil": -50
  }
}
""";

    private async Task<string> ReadConfigAsync(string path, CancellationToken token)
    {
        try { return await File.ReadAllTextAsync(path, token); }
        catch (FileNotFoundException)
        {
            // Publish a complete file without replacing any existing destination.
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temp, DefaultConfig + Environment.NewLine, token);
                token.ThrowIfCancellationRequested();
                File.Move(temp, path, overwrite: false);
                logger.Info("[KIM] Created config.json with the GP-25 example.", null);
            }
            finally { File.Delete(temp); }
            return await File.ReadAllTextAsync(path, token);
        }
    }

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        List<Change> changes;
        try
        {
            var config = System.IO.Path.Combine(modHelper.GetAbsolutePathToModFolder(typeof(ItemModifier).Assembly), "config.json");
            using var doc = JsonDocument.Parse(await ReadConfigAsync(config, cancellationToken));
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
                if (!Equals(change.Property.GetValue(change.Target), change.After))
                    throw new InvalidOperationException($"{change.Id}.{change.Name}: setter did not retain the requested value.");
            }
        }
        catch (Exception ex)
        {
            var failures = new List<Exception>();
            for (int i = applied.Count - 1; i >= 0; i--)
            {
                var change = applied[i];
                try
                {
                    change.Property.SetValue(change.Target, change.Before);
                    if (!Equals(change.Property.GetValue(change.Target), change.Before))
                        throw new InvalidOperationException($"{change.Id}.{change.Name}: rollback value mismatch.");
                }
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
                if (!names.Add(field.Name))
                    throw new FormatException($"{id}: duplicate property path {field.Name}");
                var (target, property) = ResolveNumericProperty(item.Properties, field.Name);
                if (result.Any(c => ReferenceEquals(c.Target, target) && c.Property.Equals(property)))
                    throw new FormatException($"{id}.{field.Name}: duplicate target property.");
                if (field.Value.ValueKind != JsonValueKind.Number)
                    throw new FormatException($"{id}.{field.Name}: expected a JSON number.");
                var before = property.GetValue(target)
                    ?? throw new FormatException($"{id}.{field.Name}: property is null on this item.");
                var after = field.Value.Deserialize(property.PropertyType)
                    ?? throw new FormatException($"{id}.{field.Name}: null value.");
                if (after is double d && !double.IsFinite(d) || after is float f && !float.IsFinite(f))
                    throw new FormatException($"{id}.{field.Name}: value must be finite.");
                result.Add(new Change(id, field.Name, target, property, before, after));
            }
        }
        return result;
    }

    // Paths are relative to the item's _props. Numeric segments index an
    // existing array/list; they never create, resize or replace a collection.
    private static (object Target, PropertyInfo Property) ResolveNumericProperty(
        TemplateItemProperties root, string path)
    {
        var parts = path.Split('.');
        if (parts.Length == 0 || parts.Any(string.IsNullOrWhiteSpace))
            throw new FormatException($"{path}: invalid property path.");

        object current = root;
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            bool last = i == parts.Length - 1;
            if (current is IList list)
            {
                if (last)
                    throw new FormatException($"{path}: direct array/list element replacement is not supported.");
                if (current is Array array && (array.Rank != 1 || array.GetLowerBound(0) != 0))
                    throw new FormatException($"{path}: unsupported array shape.");
                if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var index)
                    || part != index.ToString(CultureInfo.InvariantCulture)
                    || index < 0 || index >= list.Count)
                    throw new FormatException($"{path}: invalid or out-of-range array/list index {part}.");
                current = list[index]
                    ?? throw new FormatException($"{path}: array/list element is null.");
                EnsureTraversable(current, path);
                continue;
            }

            EnsureTraversable(current, path);
            // Only model properties are traversed; never walk framework
            // collection internals, dictionaries or arbitrary runtime objects.
            var matches = current.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetMethod?.IsPublic == true
                    && p.GetIndexParameters().Length == 0
                    && p.GetCustomAttribute<JsonIgnoreAttribute>() is null
                    && string.Equals(p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name,
                        part, StringComparison.Ordinal))
                .ToArray();
            if (matches.Length != 1)
                throw new FormatException($"{path}: unknown or ambiguous property {part}.");
            var property = matches[0];

            if (last)
            {
                if (property.SetMethod?.IsPublic != true
                    || property.SetMethod.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit))
                    || !NumericTypes.Contains(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType))
                    throw new FormatException($"{path}: unsupported or read-only numeric property.");
                return (current, property);
            }

            current = property.GetValue(current)
                ?? throw new FormatException($"{path}: intermediate property {part} is null.");
            EnsureTraversable(current, path);
        }
        throw new FormatException($"{path}: expected a numeric property.");
    }

    private static void EnsureTraversable(object value, string path)
    {
        if (value is IList && value is not string)
            return;
        var type = value.GetType();
        // Boxed structs would be modified only as copies.
        if (!type.IsClass || value is string || value is IEnumerable
            || type.Assembly != typeof(TemplateItemProperties).Assembly)
            throw new FormatException($"{path}: unsupported intermediate object {type.Name}.");
    }
}
