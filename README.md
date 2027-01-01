<p align="center">
  <img src="Docs/Art/Images/after-school.webp" alt="放学以后 · After School / 高校，雨夜走廊里，一架纸飞机落在课桌上" width="100%">
</p>

<p align="center">
  <a href="Docs/PROJECT_STATUS.md">进度</a>  ·  <a href="Docs/ARCHITECTURE.md">架构</a>  ·  <a href="#章节手记">章节手记</a>  ·  <a href="CHANGELOG.md">更新记录</a>
</p>

<p align="center">
  <a href="Docs/Art/" title="场景、人物与界面规范"><img src="Docs/Art/Images/rain.webp" alt="场景美术" width="32%"></a>
  <a href="Docs/Systems/" title="玩法系统与状态规则"><img src="Docs/Art/Images/bottle.webp" alt="系统设计" width="32%"></a>
  <a href="Docs/Testing/" title="测试方法与待测项"><img src="Docs/Art/Images/exam.webp" alt="测试清单" width="32%"></a>
</p>

**《放学以后》**（代号「高校」）是一款用 Unity 开发的第一人称校园悬疑游戏。

你在一间教室里醒来，想不起自己是谁，却知道该去阳台。走到门口，脑子里只剩下一句话。

> 似乎忘了什么。

## 章节手记

**01　遗忘的教室**  
三层楼，九间教室。一楼还晒着开学那天的太阳。二楼的书桌挤进走廊。再往上，桌椅和试卷浮在白雾里。

**02　不存在的校园 · 考场**  
天台门外又是一条走廊。闪电一亮，你还没伸手，课桌上的试卷先动了。

**03　理想的校园**  
你终于走进了想去的大学。这里的每一天都好得让人起疑。

<details>
<summary><b>第四章与二周目</b>（涉及结局）</summary>

**04　管理员空间**  
第二次回到校园，玩家开始旁观主角的经历。带着前三章的关键物品进入箱庭图书馆，才能见到管理员，弄清自己的介入改变了什么。

[剧情索引](Docs/Story/) · [双周目与真结局总纲](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/剧情总纲_双周目与真结局.md)

</details>

## 第二章开发

在这座箱庭里，弹药有限，交互和受伤都会消耗理智。你要面对伪装的敌人，也要帮困在这里的同学找回记忆。

当前的美术重点是暴雨走廊。雷光掠过玻璃时，玩家应该能短暂看清地上的水痕、对面的门和远处的课桌。光退去之后，走廊仍要保留能辨认方向的细节。

[美术验收](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/第二章美术验收清单_归档版.md) · [系统规则](https://github.com/yaya5202023-glitch/AI-/blob/main/01-Projects/高校/第二章系统设计与状态规则.md) · [待测项目](Docs/Testing/)

<details>
<summary><b>展开美术、交互与声音的迭代清单</b></summary>

- **场景**　教室、封闭门与落地窗左右错落分布。室内依靠局部照明，压暗环境并保留暗部材质。
- **动作**　调整手部模型、握持与常规动作。平时枪口自然向下，瞄准时才端起。
- **界面**　先打样银灰和雾米白母版。章节切换时团雾晕开，拾取物品时保持画面连续。去掉枪械辅助界面。
- **人物**　用有颜色的雾表现执念体。解放后保留白色形态，剧情与特殊角色按约定分色。
- **战斗**　增加敌人与伪装方式，补足枪声的低频和室内回响。
- **声音**　区分水泥和木板上的脚步，钟声带有玻璃破裂的质感。
- **试玩**　校准理智值变化、资源和敌人的出现频率，以及行走时的镜头震动。

</details>

## 仓库状态

**项目仍在开发。** 本仓库目前收录文档和展示素材，Unity 原始工程尚未同步。封面和图卡是概念美术，功能进度以[项目状态](Docs/PROJECT_STATUS.md)和[测试记录](Docs/Testing/)为准。

<details>
<summary><b>目录规划与提交约定</b></summary>

| 路径 | 用途 |
|---|---|
| `Assets/` | Unity 场景、脚本、预制体、材质、模型、音频、UI 等正式工程资源 |
| `Packages/` | Unity Package Manager 依赖清单 |
| `ProjectSettings/` | Unity 项目设置 |
| `Docs/` | 剧情、系统、美术、架构、测试与版本记录 |
| `Screenshots/` | 经筛选的工程截图与测试证据 |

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
