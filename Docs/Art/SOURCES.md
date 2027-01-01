# 素材来源与范围

[美术索引](README.md) · [工程还原](../../Tools/)

## 第一章 · v0.9.2

[文具网格](../../Tools/Desk/build.py)与[印刷图集](../../Tools/Desk/September.svg)在本次迭代中制作。源图使用 Noto Serif CJK SC 字体排版，仓库保留矢量图和游戏用栅格图，不包含该字体文件。Unity 布面另采样原工程的 Twill 纹理。模型试渲由 [Blender 脚本](../../Tools/Desk/render.py)生成。

## 第二章

以下来源依据原工程 v0.7.1 与 v0.7.2 随附的《新增素材来源》整理，仅适用于列出的资源。

| 资源 | 出处和处理 |
|---|---|
| [K28 网格与木纹](../../Assets/StreamingAssets/AfterClass071/) | VerzatileDev 的 [Assault Rifle Mark1](https://verzatiledev.itch.io/assault-rifle)。在工程里变换握持坐标，分离金属、护木与弹匣，追加瞄具、挂环、枪机与纸鹤。K28「留白」是游戏内名称。 |
| 地面、墙面、金属贴图 | Poly Haven 的 [Terrazzo Tiles](https://polyhaven.com/a/terrazzo_tiles)、[Painted Plaster Wall](https://polyhaven.com/a/painted_plaster_wall)、[Rusty Iron](https://polyhaven.com/a/rusty_iron)。引擎中调整色调、粗糙度和法线强度。 |
| [15 段战斗与脚步音效](../../Assets/Chapter/Resources/AfterClass/ExamFoley/) | 原工程记录为用 Sound 生成单发、玻璃破裂、硬地和木地板脚步等素材，切分后调整频谱、响度和空间尾音。48 kHz 单声道 PCM16。 |
| [手套网格](../../Assets/Chapter/Exam/Resources/Exam/Gloves.bytes) | v0.9.0 用[离线脚本](../../Assets/Chapter/Exam/Tools~/SculptGloves.py)生成五种手型。游戏直接读取烘焙网格，无需运行脚本。 |
| [界面图形](../../Assets/Chapter/Exam/Resources/Exam/Wave/)与[实机截图](../../Screenshots/v0.9.0/) | 项目内的界面母版切片及当前版本实机画面。目录保留早期切片，游戏实际调用见 [WaveUI](../../Assets/Chapter/Exam/WaveUI.cs)。 |

随包记录把前两行所列外部素材标注为 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)，另见 [Poly Haven 许可说明](https://polyhaven.com/license)。该标记不覆盖游戏代码、角色、声音、字体、其他美术或插件。

本仓库未随源码提供第一章原始网格、角色包、全套纸页和贴图、字体、部分录音及编辑器插件。需要这些资源时，请用已有的完整工程包[离线还原](../../Tools/)。
