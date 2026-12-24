using System.Text.Json;
using System.Text.Json.Serialization;

namespace BuildingBlocks.Contracts;

/// <summary>
/// Creates JSON serializer options used for shared event contracts.
/// </summary>
public static class JsonSerializerOptionsHelper
{
    private static readonly JsonSerializerOptions DefaultOptions = Create();

    /// <summary>
    /// Gets the shared serializer options for event contracts.
    /// </summary>
    public static JsonSerializerOptions Default => DefaultOptions;

    /// <summary>
    /// Creates serializer options with camelCase names and string enums.
    /// </summary>
    /// <returns>Configured <see cref="JsonSerializerOptions"/>.</returns>
    public static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };

        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
