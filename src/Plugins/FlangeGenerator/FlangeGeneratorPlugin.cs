using GhPlayer.Contracts;

namespace FlangeGenerator;

/// <summary>
/// P0 stub：依參數縮放／擠出示意盒體。
/// 後續以 g3Sharp 換成真實法蘭邊／定位榫邏輯。
/// </summary>
public sealed class FlangeGeneratorPlugin : IGeometryPlugin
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

        // 示意：把輸入 mesh 的重心附近疊一點偏移，證明有吃到 input
        if (input is { VertexCount: > 0 })
        {
            var cx = 0f; var cy = 0f; var cz = 0f;
            for (var i = 0; i < input.Positions.Length; i += 3)
            {
                cx += input.Positions[i];
                cy += input.Positions[i + 1];
                cz += input.Positions[i + 2];
            }
            var n = input.VertexCount;
            cx /= n; cy /= n; cz /= n;
            for (var i = 0; i < mesh.Positions.Length; i += 3)
            {
                mesh.Positions[i] += cx;
                mesh.Positions[i + 1] += cy + scale;
                mesh.Positions[i + 2] += cz;
            }
        }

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
            long l => l,
            string s when double.TryParse(s, out var d) => d,
            _ => fallback
        };
    }

    static bool GetBool(IReadOnlyDictionary<string, object?> p, string id, bool fallback)
    {
        if (!p.TryGetValue(id, out var v) || v is null) return fallback;
        return v switch
        {
            bool b => b,
            string s when bool.TryParse(s, out var b) => b,
            _ => fallback
        };
    }
}
