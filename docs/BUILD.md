# 编译源码

本次 Beta 使用 Godot .NET SDK 4.5.0、.NET 9、当前 Beta 游戏 API 和匹配的 BaseLib。自行从合法安装中取得依赖；仓库不分发游戏或第三方 DLL。

```powershell
dotnet build src/beta/Snowfallen.csproj -c Release -p:GameDataDir="D:/你的游戏目录/data_sts2_windows_x86_64" -p:BaseLibDir="D:/你的BaseLib目录"
```

`GameDataDir` 应包含 sts2.dll、GodotSharp.dll 和 0Harmony.dll；`BaseLibDir` 应包含 BaseLib.dll。NuGet 分析器通过构建还原。

`src/stable` 仅为 2026-10-25 历史正式版，须使用对应旧正式版依赖，不代表当前游戏正式版已验证。

Beta 源码与本地化按当前工程保留；发布 PCK 沿用安装版，保留已安装的用户文本、卡面及索引配置，因此项目本地化与 PCK 用户细调文字可能不同，未相互覆盖。源码配置为模板，不能覆盖用户配置。源码仓库不含完整素材，无法独立导出可玩 PCK。
