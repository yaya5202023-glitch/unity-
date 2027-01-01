# 美术规范索引

[放学以后](../../README.md)　/　[系统](../Systems/) · [测试](../Testing/) · [剧情（剧透）](../Story/)

<img src="Images/banner-anime.svg" alt="第一章氛围参考 · 夕阳、纸鹤与浮起的试卷" width="100%">

## v0.9.2 第一章模型试渲

[![九月手记、笔袋、蓝笔和错题卡](../../Screenshots/v0.9.2/first-period.jpg)](../../Screenshots/v0.9.2/first-period.jpg)

Blender 4.3 从 [DeskKit.bytes](../../Assets/Chapter/Resources/AfterClass/DeskKit.bytes) 读取 Unity 同款网格和印刷贴图，单独布置桌面、相机、光源和材质。课堂内分散摆放，蓝笔是可交互物。实际游戏画面待 Unity 复测。

一楼留出桌面空隙，二楼错题卡和资料变多，三楼只在仍落地的桌上保留少量文具。纸鹤图案重复出现在封面和布标上，印刷品保持低反光，笔夹和金属环保留较窄的高光。

## v0.9.0 实机对照

上方是第一章氛围参考。下面四张图来自第二章运行画面，点击可查看原尺寸。

| [窗边低持](../../Screenshots/v0.9.0/rain.png) | [持枪检视](../../Screenshots/v0.9.0/inspect.png) |
|---|---|
| ![雨窗与湿地](../../Screenshots/v0.9.0/rain.png) | ![手套与袖口](../../Screenshots/v0.9.0/inspect.png) |
| [手记与失物](../../Screenshots/v0.9.0/casebook.png) | [归还现场](../../Screenshots/v0.9.0/return.png) |
| ![随身手记](../../Screenshots/v0.9.0/casebook.png) | ![桌上的纸鹤](../../Screenshots/v0.9.0/return.png) |

[素材来源与范围](SOURCES.md) · [测试记录](../Testing/) · [脚本与着色器](../ARCHITECTURE.md)

## 环境
- 现实校园与后室异常空间结合。
- 第二章走廊取消双侧对称教室；教室、封闭门和落地窗不规律分布。
- 整体压暗，以局部光源为主；窗外暴雨和雷光提供短暂照明。
- 保持高清晰度与材质可读性，避免用重滤镜掩盖材质问题。

## 角色与动作
- 优化手部模型、握持与常规动作。
- 正常持枪枪口斜向下，瞄准时才端枪。
- 执念体采用有体积的模糊色雾；解放后保留为白色 NPC。

## UI
- 银灰或雾米白低饱和基底，简洁、轻量、融入游戏。
- 标题、手记和设置统一字色与细线。物品直接拿到眼前，保留可隐藏的剧情短句。
- 团雾跟随门口或菜单位置。外接矩形最大宽度为画面的 34%，高度为 35%，四周透明，单次混合不透明度上限 16%。拾取、读信和交谈均不触发团雾。

完整验收清单：
[第二章美术验收清单](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/第二章美术验收清单_归档版.md)。
