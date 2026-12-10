using System.Text.Json;

namespace Nop.Plugin.Apollo.POS.Menu;

/// <summary>
/// Describes an admin menu branch selected for display in the POS menu.
/// </summary>
public sealed class POSMenuImportDefinition
{
    public string MenuSystemName { get; set; } = string.Empty;

    public bool IncludeChildren { get; set; } = true;

    public int DisplayOrder { get; set; }

    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Serializes POS menu import selections stored in nopCommerce settings.
/// </summary>
public static class POSMenuImportSerializer
{
    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public static IReadOnlyList<POSMenuImportDefinition> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return (JsonSerializer.Deserialize<List<POSMenuImportDefinition>>(json, _serializerOptions) ?? [])
                .Where(item => item.Enabled && !string.IsNullOrWhiteSpace(item.MenuSystemName))
                .GroupBy(item => item.MenuSystemName.Trim(), StringComparer.Ordinal)
                .Select(group => group.OrderBy(item => item.DisplayOrder).First())
                .OrderBy(item => item.DisplayOrder)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string Serialize(IEnumerable<string> menuSystemNames)
    {
        var definitions = (menuSystemNames ?? [])
            .Where(systemName => !string.IsNullOrWhiteSpace(systemName))
            .Select(systemName => systemName.Trim())
            .Distinct(StringComparer.Ordinal)
            .Select((systemName, index) => new POSMenuImportDefinition
            {
                MenuSystemName = systemName,
                IncludeChildren = true,
                DisplayOrder = index,
                Enabled = true
            })
            .ToList();

        return JsonSerializer.Serialize(definitions, _serializerOptions);
    }
}
