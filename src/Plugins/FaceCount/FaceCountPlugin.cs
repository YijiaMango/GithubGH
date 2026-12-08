using GhPlayer.Contracts;

namespace FaceCount;

/// <summary>上傳模型增減面數：細分升面、聚合減面。</summary>
public sealed class FaceCountPlugin : IGeometryPlugin
{
    public string Id => "face-count";
    public string Name => "面數增減";

    public MeshBuffer Execute(MeshBuffer? input, IReadOnlyDictionary<string, object?> parameters)
    {
        var src = input ?? MeshOps.CreateSubdividedBox(1f, 2);
        var subdiv = (int)Math.Round(GetDouble(parameters, "subdivLevel", 0));
        var keep = GetDouble(parameters, "keepRatio", 1.0);

        var m = MeshOps.Clone(src);
        if (subdiv > 0)
            m = MeshOps.SubdivideMidpoint(m, Math.Clamp(subdiv, 0, 3));
        if (keep < 0.999)
            m = MeshOps.SimplifyByRatio(m, keep);

        m.Name = $"{src.Name}|sub{subdiv}|keep{keep:0.##}";
        return m;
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
}
