# 影之刃零单机修改器

Windows x64 中文桌面修改器。仓库保留 **0.1.19.12 原版 EXE**、运行脚本和 C# / WPF 源码。面向游戏构建 **`CL-302256_JKS-17280`**，由程序连接时核验游戏版本。

**下载** · [v0.1.19.12 发布页](https://github.com/111Xinghen-Star111/PhantomBladeZeroTrainer/releases/tag/v0.1.19.12) · [直接下载 ZIP](https://codeload.github.com/111Xinghen-Star111/PhantomBladeZeroTrainer/zip/refs/tags/v0.1.19.12)

## 功能概览

| 类别 | 主要入口 |
| --- | --- |
| 战斗练习 | 完美格挡和闪避窗口、处决生命阈值、伤害倍率、原生伤害飘字，以及 0.1.19.12 新增的「禁用瞬身」。 |
| 物品与装备 | 中文名或内部 ID 搜索、按类别浏览物品、饰品多选、残尘数量调节。 |
| 探索和移动 | 场景物品与对象显示、角色移动和行走动画速度调节、保存入口。 |
| 状态与诊断 | 界面显示连接、开启状态和异常，保留日志供检查。 |

## 下载后运行

1. 从发布页下载 **Source code (zip)**，将整个压缩包解压到 Windows 本机目录。
2. 打开 `runtime/`，运行 `PhantomBladeZeroTrainer.exe`。保留同目录的 DLL 和 `resources/`。运行包已带 Lua 与 FASM。
3. 启动对应版本的游戏，进入单机存档，等修改器显示已连接。首次连接和部分功能开启可能需要等待。
4. 可在界面点选功能或使用它显示的快捷键。退出前先停用已开启的功能。卸载时关闭程序，再移除解压目录。

常用快捷键包括 **Alt+小键盘 4** 打开或关闭伤害飘字、**Alt+小键盘 5** 切换饰品入口、**Alt+小键盘 8** 切换禁用瞬身。**Ctrl+小键盘 1** 打开物品浏览，**Ctrl+小键盘 3** 打开场景物品与对象显示。

## 兼容性和验证

游戏更新后如果程序拒绝连接，请先核对游戏构建。自动闪避曾有实机未触发反馈，当前仍待修复。「禁用瞬身」的实际动作效果和游戏内恢复也仍待单独验收。发布时已从匿名下载确认 56 个运行文件的 SHA-256，EXE 与正式版一致。源码已编译通过，本轮未重新进行 EXE 预览或实机回归。

物品目录保留条目、中文短名和搜索信息。较长的游戏内描述已从公开包移除。[SHA-256 校验清单](SHA256SUMS.txt)

## 源码与第三方许可

`src/` 为 C# / WPF 实现。在 Windows PowerShell 下运行 `.\build.ps1` 会调用系统 .NET Framework 4.8 的 x64 编译器，把新构建写入输出目录。直接运行请使用已发布的 `runtime/` 副本。

部分脚本来自 Send 的 Launch Day CT，由 SintrixMods 上传。维护者确认了再分发许可，发行文件保留署名。[原发布页](https://www.nexusmods.com/phantombladezero/mods/41?tab=description)

运行包附带 [Lua 许可](runtime/Lua-README.html) 和 [FASM 许可](runtime/FASM-LICENSE.txt)。
