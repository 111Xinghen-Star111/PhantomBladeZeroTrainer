# 影之刃零单机修改器

Windows x64 单机修改器原桌面版 **0.1.19.12**。对应游戏构建 CL-302256_JKS-17280，包含原版中文界面和运行资源。

## 下载和使用

1. 从 [v0.1.19.12 发布页](https://github.com/111Xinghen-Star111/PhantomBladeZeroTrainer/releases/tag/v0.1.19.12) 下载 Source code (zip)，解压整个目录。
2. 打开 runtime 文件夹并运行 PhantomBladeZeroTrainer.exe。同目录的 DLL 和 resources 文件夹都要保留。运行包已带 Lua 与 FASM。
3. 启动对应版本的《影之刃零》，进入单机存档，等修改器界面显示已连接，再按需开启功能。
4. 退出前先关闭已启用的功能。卸载时请关闭程序后删除解压目录。

主要功能包括战斗参数调节、伤害飘字、饰品多选、物品中文名或 ID 搜索、物品与对象显示和角色移动调节。0.1.19.12 新增「禁用瞬身」，位于战斗分类，快捷键是 Alt+小键盘 8。自动闪避曾有实机未触发反馈，仍属待修复项。

## 源码、来源和验证

- src 为 C# / WPF 源码，runtime 为运行目录。在 Windows PowerShell 下运行 build.ps1 可使用系统 .NET Framework 4.8 的 x64 编译器重新构建。
- 发行版 EXE 与本地正式 0.1.19.12 的 SHA-256 一致。物品目录保留条目、中文短名和搜索信息，省去游戏内长篇描述。[运行文件 SHA-256](SHA256SUMS.txt)
- 部分脚本源自 Send 的 Launch Day CT，由 SintrixMods 上传。维护者确认已获得再分发许可，保留原作者标注。[上游发布页](https://www.nexusmods.com/phantombladezero/mods/41?tab=description)
- 第三方许可证见 [Lua](runtime/Lua-README.html) 和 [FASM](runtime/FASM-LICENSE.txt)。
- 本次发行核对运行文件和安装清单。实机动作效果和恢复行为仍需在支持的游戏构建中验证。
