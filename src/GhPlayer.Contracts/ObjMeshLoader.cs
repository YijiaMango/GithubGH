using System.Globalization;
using System.Text;

namespace GhPlayer.Contracts;

public static class ObjMeshLoader
{
    public static MeshBuffer Parse(string objText)
    {
        var verts = new List<(float x, float y, float z)>();
        var indices = new List<int>();

        using var reader = new StringReader(objText);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            line = line.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            if (parts[0] == "v" && parts.Length >= 4)
            {
                verts.Add((
                    float.Parse(parts[1], CultureInfo.InvariantCulture),
                    float.Parse(parts[2], CultureInfo.InvariantCulture),
                    float.Parse(parts[3], CultureInfo.InvariantCulture)));
            }
            else if (parts[0] == "f" && parts.Length >= 4)
            {
                var face = new int[parts.Length - 1];
                for (var i = 1; i < parts.Length; i++)
                {
                    var token = parts[i].Split('/')[0];
                    var vi = int.Parse(token, CultureInfo.InvariantCulture);
                    if (vi < 0) vi = verts.Count + vi; else vi -= 1;
                    face[i - 1] = vi;
                }
                for (var i = 1; i + 1 < face.Length; i++)
                {
                    indices.Add(face[0]);
                    indices.Add(face[i]);
                    indices.Add(face[i + 1]);
                }
            }
        }

        if (verts.Count == 0 || indices.Count == 0)
            throw new InvalidOperationException("OBJ 沒有有效頂點／三角面");

        var pos = new float[verts.Count * 3];
        for (var i = 0; i < verts.Count; i++)
        {
            pos[i * 3] = verts[i].x;
            pos[i * 3 + 1] = verts[i].y;
            pos[i * 3 + 2] = verts[i].z;
        }

        return new MeshBuffer
        {
            Positions = pos,
            Indices = indices.ToArray(),
            Name = "uploaded-obj"
        };
    }

    public static MeshBuffer Parse(byte[] bytes) =>
        Parse(Encoding.UTF8.GetString(bytes));
}
