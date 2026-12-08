using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using GhPlayer.Contracts;

namespace GhPlayer.Kernel.Services;

public sealed class PluginHost
{
    readonly HttpClient _http;
    readonly Dictionary<string, AssemblyLoadContext> _contexts = new();
    PluginCatalog? _catalog;

    public PluginHost(HttpClient http) => _http = http;

    public PluginCatalog? Catalog => _catalog;
    public IGeometryPlugin? Active { get; private set; }
    public PluginManifest? ActiveManifest { get; private set; }

    public async Task<PluginCatalog> LoadCatalogAsync()
    {
        var json = await _http.GetStringAsync("plugins/manifest.json");
        _catalog = JsonSerializer.Deserialize<PluginCatalog>(json, JsonOpts())
            ?? new PluginCatalog();
        return _catalog;
    }

    public async Task<IGeometryPlugin> ActivateAsync(string pluginId)
    {
        if (_catalog is null) await LoadCatalogAsync();
        var man = _catalog!.Plugins.FirstOrDefault(p => p.Id == pluginId)
            ?? throw new InvalidOperationException($"找不到外掛：{pluginId}");

        // P0：同進程內建 stub（避免 Pages 上動態載 DLL 的 AOT/trim 坑）
        // P2：改為 AssemblyLoadContext 載 man.AssemblyFile
        IGeometryPlugin plugin = pluginId switch
        {
            "flange-generator" => CreateBuiltInFlange(),
            _ => await LoadFromAssemblyAsync(man)
        };

        Active = plugin;
        ActiveManifest = man;
        return plugin;
    }

    IGeometryPlugin CreateBuiltInFlange()
    {
        // 反射找內嵌外掛型別（Kernel 不直接 project-ref FlangeGenerator，改由 publish 拷 DLL；
        // P0 為了能立刻跑，用同名邏輯的輕量內建）
        return new BuiltInFlangeStub();
    }

    async Task<IGeometryPlugin> LoadFromAssemblyAsync(PluginManifest man)
    {
        var bytes = await _http.GetByteArrayAsync($"plugins/{man.AssemblyFile}");
        var alc = new AssemblyLoadContext($"plugin-{man.Id}-{Guid.NewGuid():N}", isCollectible: true);
        using var ms = new MemoryStream(bytes);
        var asm = alc.LoadFromStream(ms);
        _contexts[man.Id] = alc;

        var type = asm.GetType(man.EntryType)
            ?? asm.GetTypes().FirstOrDefault(t => typeof(IGeometryPlugin).IsAssignableFrom(t) && !t.IsAbstract)
            ?? throw new InvalidOperationException($"DLL 內找不到 IGeometryPlugin：{man.AssemblyFile}");

        return (IGeometryPlugin)(Activator.CreateInstance(type)
            ?? throw new InvalidOperationException($"無法建立外掛：{type.FullName}"));
    }

    static JsonSerializerOptions JsonOpts() => new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>P0 內建 stub，行為對齊 FlangeGeneratorPlugin。</summary>
    sealed class BuiltInFlangeStub : IGeometryPlugin
    {
        public string Id => "flange-generator";
        public string Name => "硬模法蘭邊與定位榫生成器";

        public MeshBuffer Execute(MeshBuffer? input, IReadOnlyDictionary<string, object?> parameters)
        {
            var width = GetDouble(parameters, "flangeWidth", 2.0);
            var thickness = GetDouble(parameters, "flangeThickness", 1.0);
            var dovetail = GetBool(parameters, "enableDovetail", true);
            var scale = (float)Math.Max(0.2, width * 0.35 + thickness * 0.25);
            if (dovetail) scale *= 1.15f;
            var mesh = MeshBuffer.CreateBox(scale);
            mesh.Name = dovetail ? "flange+dovetail-stub" : "flange-stub";
            return mesh;
        }

        static double GetDouble(IReadOnlyDictionary<string, object?> p, string id, double fallback)
        {
            if (!p.TryGetValue(id, out var v) || v is null) return fallback;
            return v switch
            {
                double d => d,
                float f => f,
                int i => i,
                string s when double.TryParse(s, out var d) => d,
                _ => fallback
            };
        }

        static bool GetBool(IReadOnlyDictionary<string, object?> p, string id, bool fallback)
        {
            if (!p.TryGetValue(id, out var v) || v is null) return fallback;
            return v is bool b ? b : fallback;
        }
    }
}
