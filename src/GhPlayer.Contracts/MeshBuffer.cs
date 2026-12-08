namespace GhPlayer.Contracts;

/// <summary>跨 Kernel／Plugin 的統一網格緩衝（Three.js 友善）。</summary>
public sealed class MeshBuffer
{
    public float[] Positions { get; set; } = Array.Empty<float>();
    public int[] Indices { get; set; } = Array.Empty<int>();
    public float[]? Normals { get; set; }
    public string Name { get; set; } = "mesh";

    public int VertexCount => Positions.Length / 3;
    public int TriangleCount => Indices.Length / 3;

    public static MeshBuffer CreateBox(float size = 1f)
    {
        var h = size * 0.5f;
        var positions = new float[]
        {
            -h,-h,-h,  h,-h,-h,  h, h,-h, -h, h,-h,
            -h,-h, h,  h,-h, h,  h, h, h, -h, h, h
        };
        var indices = new int[]
        {
            0,1,2, 0,2,3,
            4,6,5, 4,7,6,
            0,4,5, 0,5,1,
            2,6,7, 2,7,3,
            0,3,7, 0,7,4,
            1,5,6, 1,6,2
        };
        return new MeshBuffer { Positions = positions, Indices = indices, Name = "box" };
    }
}
