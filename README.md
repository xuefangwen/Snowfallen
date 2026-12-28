# Snowfallen

《杀戮尖塔 2》角色模组，包含雪放、东铭、叶茴翎与橙子。本次更新仅提供 Beta 安装包。

> **本项目代码由 AI 编写，美术由 AI 生成，由作者组织开发、修改与验证。**
>
> **叶茴翎与橙子目前为半成品，尚无各自的角色动画、专属图标等完整素材，部分内容仍使用临时素材，后续会继续修改。**

## 下载与安装

请从 [Releases](https://github.com/xuefangwen/Snowfallen/releases/tag/v0.2.5-20261226) 下载 `Snowfallen-0.2.5-beta-20261226.zip`，并安装与游戏匹配的 BaseLib。自动生成的 Source code ZIP 不能直接安装游玩。详见 [安装说明](docs/INSTALL.md) 与 [更新说明](docs/RELEASE_NOTES.md)。

本次候选包尚未完成实际游戏、联机及旧存档验证，按预发布版本提供，建议备份存档并新开局使用。

## 源码

`src/beta` 是本次 Beta 的源码、本地化和配置模板；`src/stable` 保留 2026-10-25 的历史正式版源码，未随本次更新。两者不能混用游戏依赖。源码仓库不含美术资源和第三方 DLL，无法直接导出完整 PCK。编译方式见 [BUILD.md](docs/BUILD.md)。安装包保留用户配置；源码目录中的空白索引模板不能覆盖用户配置。

原创代码、源码工程配置和随附文档采用 [MIT](LICENSE)。美术、动画、音频和第三方内容不自动纳入 MIT，见 [AI 与权利说明](docs/AI_AND_RIGHTS.md)。
