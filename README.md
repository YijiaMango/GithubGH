# GithubGH · GH Player

瀏覽器端微核心：Blazor WASM + Three.js + JSON 參數表單 + C# 幾何外掛。  
概念上是網頁版輕量 **Grasshopper Player**。

Pages（啟用後）：https://yijiamango.github.io/GithubGH/

## 本機位置（重要）

**只放** `Innerpage_SaaS/APP/GithubGH/`  
禁止放到 `WebPage/GithubGH` 外層。

獨立遠端：`https://github.com/YijiaMango/GithubGH`  
在本目錄內 `git push`。

## 結構

```
src/GhPlayer.Contracts   # IGeometryPlugin / MeshBuffer / JSON schema
src/GhPlayer.Kernel      # Blazor WASM 底座（渲染 + Form + Host）
src/Plugins/*            # 獨立 .dll 外掛（不含 UI）
```

## 本機跑

```bash
dotnet run --project src/GhPlayer.Kernel
```

## 外掛約定

每個模組：`*.dll` + 對應 JSON（或寫進 `wwwroot/plugins/manifest.json`）。

```json
{
  "id": "flange-generator",
  "name": "硬模法蘭邊與定位榫生成器",
  "assemblyFile": "FlangeGenerator.dll",
  "entryType": "FlangeGenerator.FlangeGeneratorPlugin",
  "parameters": [ { "id": "flangeWidth", "type": "Number", "min": 0.5, "max": 8, "default": 2 } ]
}
```

P0：`flange-generator` 走內建 stub（行為對齊外掛）。  
P2：`AssemblyLoadContext` 動態載 `plugins/*.dll`。

## 部署

push `main` → GitHub Actions → Pages。  
Repo Settings → Pages → Source = **GitHub Actions**。
