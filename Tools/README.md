# 从工程包还原 v0.9.2

[返回首页](../README.md) · [工程入口](../Docs/ARCHITECTURE.md) · [测试记录](../Docs/Testing/) · [素材来源](../Docs/Art/SOURCES.md)

**先还原，再用 Unity 打开输出目录。** Git 保存可审阅的游戏代码、场景、设置和已确认来源的资源。完整工程还需要原包里的第一章资源、字体、部分环境录音和内嵌的编辑器插件。直接打开这个仓库会缺少资源。

## 准备

- 使用 Python 3.9 或更新版本，只用标准库。无需先安装 Unity。
- 准备《放学以后》第二章 v0.8.0 或 v0.9.0 的 Unity 6 工程 ZIP，或其解压目录。目录根部应有 `Assets`、`Packages`、`ProjectSettings`。Win64 试玩包不含完整源资源。
- 在仓库根目录执行命令。下面假设工程包在仓库上级目录。输出目录必须尚不存在，且位于仓库和输入工程之外。

```powershell
python Tools/restore_project.py "../放学以后_第二章_v0.8.0_Unity6工程.zip" "../AfterClass-092"
python Tools/restore_project.py --verify "../AfterClass-092"
```

使用 v0.9.0 输入包时将第一条命令里的版本号替换为 v0.9.0。脚本不联网，只读取清单列出的文件。它先在临时目录逐个核对 SHA-256，全部通过才生成目标目录。失败时请检查原工程包和当前检出的代码是否匹配，原包和开发中的工程不受影响。

## 运行

1. 在 Unity Hub 添加生成的 `AfterClass-092`，使用 **6000.7.1f1**。首次打开时 Unity 可能需要联网解析包依赖。
2. 打开 [Room307.unity](../Assets/Room307/Scenes/Room307.unity)，按 Play。标题画面按主键盘 `2` 可直接进考场。也可以走第一章天台入口验证道具继承。
3. 安装 Windows 构建模块后，可在编辑器运行 `After Class → Build Windows x64`。有关 Play 模式与独立版的自动检查，见[测试说明](../Docs/Testing/)。

## 核对范围

- 工程共 1,915 个文件。Git 提供原[跟踪清单](versioned-0.9.0.txt)的 289 项和本次新增的 10 项，已有工程包提供其余 1,616 项。
- 脚本先读 [v0.9.0 基础清单](project-0.9.0.sha256)，依次应用 [v0.9.1 的 12 项更新](patch-0.9.1.sha256)和 [v0.9.2 的 30 项变化](patch-0.9.2.sha256)。本次变化含 20 项修改和 10 项新增。
- 首次启动 Unity 前执行一次校验，避免导入后设置文件变化。校验只检查清单列出的工程文件。截图、工具、说明和编辑器缓存均在清单之外。
- 可在仓库根运行 `python Tools/Desk/verify.py` 检查[模型与桌面边界](Desk/)。游戏直接读取打包后的文具网格与图集，运行时无需 Blender 或 Inkscape。

## 复核旧版

在独立目录检出 [v0.9.1](https://github.com/yaya5202023-glitch/unity-/tree/7189ff000322d4ea887e64a4ee1bf5f30e3a2e73) 或 [v0.9.0](https://github.com/yaya5202023-glitch/unity-/tree/0e5c209953f7a4d50a04f4275c1a96970661860f)，使用对应版本的还原脚本。各版本输出到不同的新目录，便于对照。
