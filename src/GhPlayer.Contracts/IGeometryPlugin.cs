namespace GhPlayer.Contracts;

/// <summary>所有幾何外掛必須實作的統一介面。</summary>
public interface IGeometryPlugin
{
    string Id { get; }
    string Name { get; }

    /// <param name="input">可為 null（純生成型外掛）</param>
    /// <param name="parameters">參數 id → 值（number/bool/vector/text）</param>
    MeshBuffer Execute(MeshBuffer? input, IReadOnlyDictionary<string, object?> parameters);
}
