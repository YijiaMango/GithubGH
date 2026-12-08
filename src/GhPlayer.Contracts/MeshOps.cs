namespace GhPlayer.Contracts;

/// <summary>純 managed 增減面數（細分／簡化），不依賴 Rhino／g3。</summary>
public static class MeshOps
{
    public static MeshBuffer CreateSubdividedBox(float size = 1f, int levels = 2)
    {
        var mesh = MeshBuffer.CreateBox(size);
        mesh.Name = $"box-subdiv-{levels}";
        for (var i = 0; i < levels; i++)
            mesh = SubdivideMidpoint(mesh);
        mesh.Name = $"box-subdiv-{levels}";
        return mesh;
    }

    public static MeshBuffer SubdivideMidpoint(MeshBuffer src, int levels = 1)
    {
        var m = src;
        for (var i = 0; i < levels; i++)
            m = SubdivideMidpointOnce(m);
        return m;
    }

    static MeshBuffer SubdivideMidpointOnce(MeshBuffer src)
    {
        var pos = src.Positions;
        var idx = src.Indices;
        var verts = new List<(float x, float y, float z)>(src.VertexCount * 4);
        var map = new Dictionary<(int, int), int>();

        for (var i = 0; i < pos.Length; i += 3)
            verts.Add((pos[i], pos[i + 1], pos[i + 2]));

        int Mid(int a, int b)
        {
            var key = a < b ? (a, b) : (b, a);
            if (map.TryGetValue(key, out var mi)) return mi;
            var va = verts[a];
            var vb = verts[b];
            var id = verts.Count;
            verts.Add(((va.x + vb.x) * 0.5f, (va.y + vb.y) * 0.5f, (va.z + vb.z) * 0.5f));
            map[key] = id;
            return id;
        }

        var newIdx = new List<int>(idx.Length * 4);
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            var a = idx[t];
            var b = idx[t + 1];
            var c = idx[t + 2];
            var ab = Mid(a, b);
            var bc = Mid(b, c);
            var ca = Mid(c, a);
            newIdx.Add(a); newIdx.Add(ab); newIdx.Add(ca);
            newIdx.Add(ab); newIdx.Add(b); newIdx.Add(bc);
            newIdx.Add(ca); newIdx.Add(bc); newIdx.Add(c);
            newIdx.Add(ab); newIdx.Add(bc); newIdx.Add(ca);
        }

        var outPos = new float[verts.Count * 3];
        for (var i = 0; i < verts.Count; i++)
        {
            outPos[i * 3] = verts[i].x;
            outPos[i * 3 + 1] = verts[i].y;
            outPos[i * 3 + 2] = verts[i].z;
        }

        return new MeshBuffer
        {
            Positions = outPos,
            Indices = newIdx.ToArray(),
            Name = src.Name + "+sub"
        };
    }

    /// <summary>依比例保留面數（體素聚合，二分搜 cell）。ratio=1 不變，0.1 大幅減面。</summary>
    public static MeshBuffer SimplifyByRatio(MeshBuffer src, double ratio)
    {
        ratio = Math.Clamp(ratio, 0.05, 1.0);
        if (ratio >= 0.999 || src.TriangleCount < 4)
            return Clone(src);

        var target = Math.Max(4, (int)Math.Round(src.TriangleCount * ratio));
        if (target >= src.TriangleCount)
            return Clone(src);

        float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
        var pos = src.Positions;
        for (var i = 0; i < pos.Length; i += 3)
        {
            minX = Math.Min(minX, pos[i]); maxX = Math.Max(maxX, pos[i]);
            minY = Math.Min(minY, pos[i + 1]); maxY = Math.Max(maxY, pos[i + 1]);
            minZ = Math.Min(minZ, pos[i + 2]); maxZ = Math.Max(maxZ, pos[i + 2]);
        }

        var diag = Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ));
        if (diag < 1e-8f) return Clone(src);

        // cell 越大 → 面越少。掃一輪 + 二分，優先選 ≤ target 且最接近者。
        MeshBuffer best = Clone(src);

        bool Better(MeshBuffer a, MeshBuffer b)
        {
            var aOk = a.TriangleCount <= target;
            var bOk = b.TriangleCount <= target;
            if (aOk != bOk) return aOk;
            if (aOk) return a.TriangleCount >= b.TriangleCount;
            return a.TriangleCount <= b.TriangleCount;
        }

        for (var div = 2; div <= 64; div++)
        {
            var cand = VoxelCluster(src, minX, minY, minZ, diag / div);
            if (Better(cand, best)) best = cand;
        }

        float lo = diag / 512f;
        float hi = diag * 1.05f;
        for (var iter = 0; iter < 16; iter++)
        {
            var cell = (lo + hi) * 0.5f;
            var cand = VoxelCluster(src, minX, minY, minZ, cell);
            if (Better(cand, best)) best = cand;
            if (cand.TriangleCount > target) lo = cell;
            else hi = cell;
        }

        best.Name = src.Name + "+simp";
        return best;
    }

    static MeshBuffer VoxelCluster(MeshBuffer src, float minX, float minY, float minZ, float cell)
    {
        cell = Math.Max(cell, 1e-8f);
        var pos = src.Positions;
        var remap = new int[src.VertexCount];
        var clusters = new Dictionary<(int, int, int), int>();
        var newVerts = new List<(float x, float y, float z, int n)>();

        for (var i = 0; i < src.VertexCount; i++)
        {
            var x = pos[i * 3];
            var y = pos[i * 3 + 1];
            var z = pos[i * 3 + 2];
            var key = (
                (int)Math.Floor((x - minX) / cell),
                (int)Math.Floor((y - minY) / cell),
                (int)Math.Floor((z - minZ) / cell)
            );
            if (!clusters.TryGetValue(key, out var nid))
            {
                nid = newVerts.Count;
                clusters[key] = nid;
                newVerts.Add((x, y, z, 1));
            }
            else
            {
                var v = newVerts[nid];
                newVerts[nid] = (v.x + x, v.y + y, v.z + z, v.n + 1);
            }
            remap[i] = nid;
        }

        var outPos = new float[newVerts.Count * 3];
        for (var i = 0; i < newVerts.Count; i++)
        {
            var v = newVerts[i];
            outPos[i * 3] = v.x / v.n;
            outPos[i * 3 + 1] = v.y / v.n;
            outPos[i * 3 + 2] = v.z / v.n;
        }

        var seen = new HashSet<(int, int, int)>();
        var outIdx = new List<int>();
        var idx = src.Indices;
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            var a = remap[idx[t]];
            var b = remap[idx[t + 1]];
            var c = remap[idx[t + 2]];
            if (a == b || b == c || c == a) continue;
            var s = Sort3(a, b, c);
            if (!seen.Add(s)) continue;
            outIdx.Add(a); outIdx.Add(b); outIdx.Add(c);
        }

        return new MeshBuffer
        {
            Positions = outPos,
            Indices = outIdx.ToArray(),
            Name = src.Name
        };
    }

    static (int, int, int) Sort3(int a, int b, int c)
    {
        if (a > b) (a, b) = (b, a);
        if (b > c) (b, c) = (c, b);
        if (a > b) (a, b) = (b, a);
        return (a, b, c);
    }

    public static MeshBuffer Clone(MeshBuffer src) => new()
    {
        Positions = (float[])src.Positions.Clone(),
        Indices = (int[])src.Indices.Clone(),
        Normals = src.Normals is null ? null : (float[])src.Normals.Clone(),
        Name = src.Name
    };
}
