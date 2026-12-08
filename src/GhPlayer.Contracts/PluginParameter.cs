using System.Text.Json.Serialization;

namespace GhPlayer.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ParameterKind
{
    Number,
    Boolean,
    Vector3,
    Text
}

public sealed class PluginParameter
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public ParameterKind Type { get; set; } = ParameterKind.Number;
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double? Step { get; set; }
    public double? Default { get; set; }
    public bool? DefaultBool { get; set; }
    public double[]? DefaultVector { get; set; }
    public string? DefaultText { get; set; }
}

public sealed class PluginManifest
{
    public string Name { get; set; } = "";
    public string Id { get; set; } = "";
    public string AssemblyFile { get; set; } = "";
    public string EntryType { get; set; } = "";
    public string Description { get; set; } = "";
    public List<PluginParameter> Parameters { get; set; } = new();
}

public sealed class PluginCatalog
{
    public string Title { get; set; } = "GH Player Plugins";
    public List<PluginManifest> Plugins { get; set; } = new();
}
