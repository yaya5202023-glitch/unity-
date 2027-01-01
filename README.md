<p align="center">
  <img src="Docs/Art/Images/after-school.webp" alt="放学以后 · After School / 高校，雨夜走廊里，一架纸飞机落在课桌上" width="100%">
</p>

<p align="center">
  <a href="#雨夜的失物">实机</a>  ·  <a href="Tools/">还原工程</a>  ·  <a href="Docs/PROJECT_STATUS.md">进度</a>  ·  <a href="Docs/ARCHITECTURE.md">架构</a>  ·  <a href="#章节手记">章节手记</a>  ·  <a href="CHANGELOG.md">更新记录</a>
</p>

<p align="center">
  <a href="Docs/Art/" title="场景、人物与界面规范"><img src="Docs/Art/Images/rain.webp" alt="场景美术" width="32%"></a>
  <a href="Docs/Systems/" title="玩法系统与状态规则"><img src="Docs/Art/Images/bottle.webp" alt="系统设计" width="32%"></a>
  <a href="Docs/Testing/" title="测试方法与待测项"><img src="Docs/Art/Images/exam.webp" alt="测试清单" width="32%"></a>
</p>

**《放学以后》**（代号「高校」）是一款用 Unity 开发的第一人称校园悬疑游戏。

你在一间教室里醒来，想不起自己是谁，却知道该去阳台。走到门口，脑子里只剩下一句话。

> 似乎忘了什么。

## 九月的课桌

[![九月手记、蓝笔与错题摘记，Blender 模型试渲](Screenshots/v0.9.2/first-period.jpg)](Screenshots/v0.9.2/first-period.jpg)

**v0.9.2 · 第一章美术与交互**　笔帽有两排很浅的牙印。第二次捡起那支笔时，可以把它转过来看看。

九间教室添了 53 处文具。拿起物品时，镜头留在原位，视线跟着纸面从桌上移到手中。手记和暂停页采用雾白细线，过门时只在门边晕开一小团雾。

上图由 Blender 直接读取游戏网格和印刷图集渲染，使用独立灯光与桌面材质。Unity 中的光影、滤镜、操作和性能待复测。

[第一章操作](Docs/Systems/) · [文具源文件与检查](Tools/Desk/) · [还原工程](Tools/) · [版本记录](CHANGELOG.md)

## 雨夜的失物

你把纸鹤还给她。走了很远，又绕回这间考场。她还在。纸鹤也还在。

[![窗边低持 · 暴雨中的考场走廊](Screenshots/v0.9.0/rain.png)](Screenshots/v0.9.0/rain.png)

<p align="center">
  <a href="Screenshots/v0.9.0/inspect.png"><img src="Screenshots/v0.9.0/inspect.png" alt="检视枪身与纸鹤挂件" width="32%"></a>
  <a href="Screenshots/v0.9.0/casebook.png"><img src="Screenshots/v0.9.0/casebook.png" alt="手记里的准考证和失物" width="32%"></a>
  <a href="Screenshots/v0.9.0/return.png"><img src="Screenshots/v0.9.0/return.png" alt="归还后留在桌上的纸鹤" width="32%"></a>
</p>

<p align="center">
  <sub>v0.9.0 实机　·　窗边低持与检视来自 Win64，随身失物与归还现场来自 Unity Play 模式</sub>
</p>

**v0.9.1 · 第二章更新**　听她说起丢了什么，手记里就会多出一个门牌。走廊两侧的窗户换边时，雨声和枪身上的冷光也会跟着移过去。这部分仍待 Unity 实机复测。

标题画面按 `2` 直达考场，或从第一章天台带着物品进入。按住 `Tab` 翻看手记，`E` 交互，`V` 检视。设置中的「稳定灯光」可以关闭雷光和故障灯闪烁。

[全部操作](Docs/Systems/) · [查看第二章源码](Assets/Chapter/Exam/) · [工程还原](Tools/) · [版本验证](Docs/Testing/)

## 章节手记

**01　遗忘的教室**  
三层楼，九间教室。一楼还晒着开学那天的太阳。二楼的书桌挤进走廊。再往上，桌椅和试卷浮在白雾里。

**02　不存在的校园 · 考场**  
天台门外又是一条走廊。闪电一亮，你还没伸手，课桌上的试卷先动了。

**03　理想的校园**（当前仅开放开场）  
你终于走进了想去的大学。这里的每一天都好得让人起疑。

<details>
<summary><b>第四章与二周目</b>（涉及结局）</summary>

**04　管理员空间**  
第二次回到校园，玩家开始旁观主角的经历。带着前三章的关键物品进入箱庭图书馆，才能见到管理员，弄清自己的介入改变了什么。

[剧情索引](Docs/Story/) · [双周目与真结局总纲](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/剧情总纲_双周目与真结局.md)

</details>

## 第二章开发

在这座箱庭里，弹药有限，交互和受伤都会消耗理智。你要面对伪装的敌人，也要帮困在这里的同学找回记忆。

雷光掠过落地窗时，地上的水痕和对面的门会亮起来。光退去，沿着黑板灯和门牌继续走。下一轮试玩会重点看暗处能否辨路、奔跑时的镜头晃动，以及长期探索时的补给节奏。

[美术验收](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/第二章美术验收清单_归档版.md) · [系统规则](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/第二章系统设计与状态规则.md) · [测试与待测项目](Docs/Testing/)

<details>
<summary><b>展开美术、交互与声音的迭代清单</b></summary>

- **场景**　教室、封闭门与落地窗左右错落分布。室内依靠局部照明，压暗环境并保留暗部材质。
- **动作**　调整手部模型、握持与常规动作。平时枪口自然向下，瞄准时才端起。
- **界面**　以银灰和雾米白为基调。章节切换时团雾在门边局部晕开，拾取物品时保持画面连续。弹药和模式记在手记里。
- **人物**　用有颜色的雾表现执念体。解放后保留白色形态，剧情与特殊角色按约定分色。
- **战斗**　增加敌人与伪装方式，补足枪声的低频和室内回响。
- **声音**　区分水泥和木板上的脚步，钟声带有玻璃破裂的质感。
- **试玩**　校准理智值变化、资源和敌人的出现频率，以及行走时的镜头震动。

</details>

## 仓库状态

**Unity 6000.7.1f1 · Windows x64**　已收录游戏源码、入口场景、项目设置和部分资源。**单独克隆缺少资源**，请用已有的 v0.8.0 或 v0.9.0 Unity 工程包按[还原说明](Tools/)生成 v0.9.2 工程。Win64 构建不随源码分发。

封面和三张导航图卡是概念美术。实机画面和测试记录按版本保留，详见[项目状态](Docs/PROJECT_STATUS.md)、[素材来源](Docs/Art/SOURCES.md)和[测试记录](Docs/Testing/)。

<details>
<summary><b>工程目录与提交约定</b></summary>

| 路径 | 用途 |
|---|---|
| `Assets/` | Unity 场景、脚本、预制体、材质、模型、音频、UI 等正式工程资源 |
| `Packages/` | Unity Package Manager 依赖清单 |
| `ProjectSettings/` | Unity 项目设置 |
| `Docs/` | 剧情、系统、美术、架构、测试与版本记录 |
| `Screenshots/` | 经筛选的工程截图与测试证据 |
| `Tools/` | 离线还原脚本、Git 文件清单与 SHA-256 校验表 |

![Status](https://img.shields.io/badge/status-Active-b39ddb?style=flat-square)
![Engine](https://img.shields.io/badge/engine-Unity-9575cd?style=flat-square&logo=unity&logoColor=white)
![Genre](https://img.shields.io/badge/genre-箱庭探索%20%2F%20心理悬疑-f48fb1?style=flat-square)

### 开发原则

- 跳过 Unity 自动生成的目录，包括 `Library/`、`Temp/`、`Obj/`、`Logs/`、构建输出等。
- 保留 `Assets/`、`Packages/manifest.json`、`Packages/packages-lock.json` 与 `ProjectSettings/`。
- 大型二进制资源先确认来源、许可证和必要性；适合版本管理的模型、音频、贴图可评估 Git LFS。
- 场景、预制体和资源尽量使用稳定命名；避免多人或工具同时覆盖同一场景文件。
- 每次工程修改记录涉及路径、修改目的、验证方式和回滚点。
- 不提交密钥、访问令牌、账号凭据、个人隐私或本机绝对路径。

</details>

<p align="center">
  <a href="https://github.com/yaya5202023-glitch/AI-" title="回到创作档案"><img src="Docs/Art/Images/flight.svg" alt="纸飞机从校园飞向神庭 · 回到创作档案" width="100%"></a>
</p>

<p align="center">
  <a href="https://github.com/yaya5202023-glitch">Xing Luo</a>  ·  <a href="https://github.com/yaya5202023-glitch/AI-">创作档案 ↗</a>  ·  <a href="https://github.com/yaya5202023-glitch/AI-/tree/main/01-Projects/高校">项目设定 ↗</a>
</p>
