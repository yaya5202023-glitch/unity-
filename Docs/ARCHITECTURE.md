# 工程入口与章节结构

[首页](../README.md) · [还原工程](../Tools/) · [操作与玩法](Systems/) · [回归记录](Testing/)

**Unity 6000.7.1f1，内置渲染管线。** [构建设置](../ProjectSettings/EditorBuildSettings.asset)只启用了 [Room307.unity](../Assets/Room307/Scenes/Room307.unity)。项目保留 URP 包和设置。第二章走廊在运行时生成。

## 启动与切换

1. [RoomMap.Awake](../Assets/Room307/Scripts/RoomMap.cs) 在启用章节时调用 [SchoolChapter.Launch](../Assets/Chapter/SchoolChapter.cs)。标题按 `2` 直达考场，独立版可用 `-exam`。
2. 从天台进入时，[CrossToExam](../Assets/Chapter/Exam/ExamDoor.cs) 先记录第一章背包。`EnterExam` 根据物品与阅读记录计算继承，暂时停用第一章对象，创建 `ExamHall` 并调用 `Open`。
3. [ExamHall](../Assets/Chapter/Exam/ExamHall.cs) 管理输入、移动、暂停、运行状态与保存。返回标题时恢复雾、环境光、天空盒和抗锯齿设置。
4. [Remnants](../Assets/Chapter/Exam/Remnants.cs) 处理三份失物和异常者相遇。流程到第三章开场为止。

## 第一章

| 需求 | 入口 | 关键约束 |
|---|---|---|
| 桌椅与物件 | [ChapterWorld](../Assets/Chapter/ChapterWorld.cs) · [ChapterDesk](../Assets/Chapter/ChapterDesk.cs) | 先装入文具网格，再按教室合并。位置以原布局槽位和桌面局部毫米数记录。每间教室使用一格接触阴影图，离地桌椅不写入。 |
| 标题和手记 | [ChapterTitle](../Assets/Chapter/ChapterTitle.cs) · [ChapterPages](../Assets/Chapter/ChapterPages.cs) | 两栏手记每页 16 条。点击条目时记录实际屏幕位置。 |
| 拿取与对照 | [Study](../Assets/Chapter/Study.cs) · [LeafView](../Assets/Chapter/LeafView.cs) · [相片](../Assets/Chapter/ChapterPhotographs.cs) | 主相机保持投影，单独渲染手中物件。主场景隐藏被拿起的可携带原件。 |
| 两章团雾 | [LocalMist](../Assets/Chapter/LocalMist.cs) · [WaveUI](../Assets/Chapter/Exam/WaveUI.cs) | 各章初始化一张带羽化边缘的遮罩。仅菜单与过门使用晕开效果。 |
| 光色 | [RoomGrade](../Assets/Room307/Scripts/RoomGrade.cs) · [Finish](../Assets/Room307/Shaders/Finish.shader) | 第一章相机启用独立色调曲线。复用降采样与分离模糊通道，手持物与文字随后合成。 |

## 第二章

第二章脚本以 [Exam 目录](../Assets/Chapter/Exam/) 为主。多个文件共同实现 `ExamHall` 和 `SchoolChapter` 两个分部类。

| 需求 | 入口 | 关键约束 |
|---|---|---|
| 走廊与教室 | [HallStream](../Assets/Chapter/Exam/HallStream.cs) · [DeskStories](../Assets/Chapter/Exam/DeskStories.cs) | 每段 12 米，13 个槽位循环复用。使用绝对房间编号关联状态。 |
| 灯光 | [NightHall](../Assets/Chapter/Exam/NightHall.cs) · [ExamRules](../Assets/Chapter/Exam/ExamRules.cs) | 换房时重建电路参数并清空灯光缓存。当前房间投影，近邻启用黑板灯和窗光，日光灯照至相距两段的房间。 |
| 暴雨与反射 | [StormHall](../Assets/Chapter/Exam/StormHall.cs) · [HallReflection](../Assets/Chapter/Exam/HallReflection.cs) | 看不到地面时跳过反射，画面重新出现、渲染目标丢失或切换稳定灯光时刷新。 |
| 手、袖口与持枪 | [GripPose](../Assets/Chapter/Exam/GripPose.cs) · [GloveRig](../Assets/Chapter/Exam/GloveRig.cs) · [XingExam](../Assets/Chapter/Exam/XingExam.cs) | `Gloves.bytes` 包含五种手型。袖口沿用角色资源。 |
| 射击与换弹 | [Firing](../Assets/Chapter/Exam/Firing.cs) · [RifleAsset](../Assets/Chapter/Exam/RifleAsset.cs) | [K28 网格和材质](../Assets/StreamingAssets/AfterClass071/) 依赖原目录名。 |
| 伪装、对话、归还 | [Invigilation](../Assets/Chapter/Exam/Invigilation.cs) · [Voices](../Assets/Chapter/Exam/Voices.cs) · [Remnants](../Assets/Chapter/Exam/Remnants.cs) | 区分剧情同学、可选交互与伪装。 |
| 手记与菜单 | [ExamCard](../Assets/Chapter/Exam/ExamCard.cs) · [ExamUI](../Assets/Chapter/Exam/ExamUI.cs) · [WaveUI](../Assets/Chapter/Exam/WaveUI.cs) | 交互、夹页重读和转场分别验证。 |
| 声音 | [HallAudio](../Assets/Chapter/Exam/HallAudio.cs) · [音效](../Assets/Chapter/Resources/AfterClass/ExamFoley/) | 雨声方向与枪身冷光共用窗户方位，电流声沿用当前教室实际亮度。 |
| 编辑器与测试 | [RoomTools](../Assets/Room307/Editor/RoomTools.cs) · [ExamChecks](../Assets/Chapter/Exam/ExamChecks.cs) | 从 `After Class` 菜单构建或检查。 |

## 存档与兼容性

`PlayerPrefs` 中第一章使用 `Weijing.AfterClass.C1.v3`，第二章写入 `Weijing.AfterClass.ExamHall.073`。后缀表示沿用的存档格式。读档兼容更早的 `.072`、`.071` 和 `.07` 键。

- `seed` 和绝对房间编号决定刷新。`keepsakes`、`clues`、`freed` 分别记录已持有、已读和已归还的物品。
- v0.9.1 新增的 `metAt` 用三个位置记录上一次实际交谈的考场，值为房间索引加一。零表示没有记录。读档会核对种子和同学身份。重试保留位置，重新开考清空。
- `returnedAt` 保存实际归还的房间，在手记中优先显示，回走时据此恢复白雾、物品和字迹。旧档若缺少房间编号，保留完成状态。
- `pinkClue`、`secondVisit` 和 `seatTag` 对应可选线索、再次进入和座签。完整双周目故事仍在设计中。

[依赖清单](../Packages/manifest.json) · [版本锁定](../Packages/packages-lock.json) · [编辑器版本](../ProjectSettings/ProjectVersion.txt)。锁文件中的内嵌插件由原工程包补齐。
