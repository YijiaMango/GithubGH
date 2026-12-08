using GhPlayer.Contracts;
using Microsoft.JSInterop;

namespace GhPlayer.Kernel.Services;

public sealed class ThreeViewport(IJSRuntime js) : IAsyncDisposable
{
    IJSObjectReference? _mod;
    bool _ready;

    public async Task EnsureInitAsync(string canvasId)
    {
        if (_ready) return;
        _mod = await js.InvokeAsync<IJSObjectReference>("import", "./js/threeScene.js?v=a2c9baa");
        await _mod.InvokeVoidAsync("init", canvasId);
        _ready = true;
    }

    public async Task SetMeshAsync(MeshBuffer mesh, bool keepCamera = false)
    {
        if (_mod is null) return;
        await _mod.InvokeVoidAsync("setMesh", mesh.Positions, mesh.Indices, mesh.Normals, keepCamera);
    }

    public async Task SetDisplayModeAsync(string mode)
    {
        if (_mod is null) return;
        await _mod.InvokeVoidAsync("setDisplayMode", mode);
    }

    public async Task ResizeAsync()
    {
        if (_mod is null) return;
        await _mod.InvokeVoidAsync("resize");
    }

    public async ValueTask DisposeAsync()
    {
        if (_mod is not null)
        {
            try { await _mod.InvokeVoidAsync("dispose"); } catch { /* ignore */ }
            await _mod.DisposeAsync();
        }
    }
}
