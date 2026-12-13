using System.Text.Json.Serialization;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Infrastructure.Settings;

/// <summary>Source-generated (AOT-safe) JSON metadata for the settings file and the preset files.</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(PresetFile))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext
{
}
