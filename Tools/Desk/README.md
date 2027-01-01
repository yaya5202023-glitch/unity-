# 第一章文具

[模型试渲](../../Screenshots/v0.9.2/first-period.jpg) · [摆放与加载](../../Assets/Chapter/ChapterDesk.cs) · [材质](../../Assets/Chapter/Resources/AfterClass/Stationery.shader) · [工程还原](../)

游戏读取已提交的 [DeskKit.bytes](../../Assets/Chapter/Resources/AfterClass/DeskKit.bytes) 和 [September.png](../../Assets/Chapter/Resources/AfterClass/September.png)。在仓库根目录运行 `python Tools/Desk/verify.py` 即可检查这两份资源和九间教室的 53 个位置。

| 模型 | 顶点 | 三角面 | 用途 |
|---|---:|---:|---|
| 九月手记 | 2,960 | 4,690 | 线圈、纸层、索引签、印刷封面 |
| 布笔袋 | 3,644 | 3,848 | 布面、滚边、拉链齿、拉环和缝标 |
| 错题卡 | 720 | 792 | 摘记、回形针、木铅笔、带纸套的橡皮 |
| 蓝笔 | 4,400 | 6,996 | P24 和 P42 共用。笔夹有弧度，笔帽有两排凹痕 |

## 调整与再生成

修改源文件前保留干净的检出目录。以下命令会重新写入对应的生成文件。只改摆放位置时，修改 `ChapterDesk.cs` 中的条目即可。各条目依次给出布局槽位、模型编号、桌面局部横向和纵向偏移（毫米）、偏航角（度）。

```sh
python Tools/Desk/build.py
inkscape Tools/Desk/September.svg --export-filename=Assets/Chapter/Resources/AfterClass/September.png
python Tools/Desk/verify.py
blender -b --factory-startup --python-exit-code 2 -P Tools/Desk/render.py
```

生成网格和执行检查只需要 Python 3.9 以上的标准库。重排印刷图集使用 Inkscape 和 Noto Serif CJK SC。模型试渲使用 Blender 4.3 的 Cycles，重新读取打包数据，采用单独的桌面、灯光与相机。若文件内容发生变化，需要同步更新对应版本的 SHA-256 清单，旧版本的基准清单保持原样。

## 网格格式

小端序。文件头为 `DSK1` 和一个 32 位模型数。每组先写两个 32 位数，分别表示顶点数和索引数。每个顶点占 24 字节，包含米制位置、三个有符号字节的法线、材质编号、两个 16 位 UV、三个 sRGB 色值及一个填充字节。随后按三角形顺序写入 16 位索引。导出时交换 Y、Z 分量并翻转面序，渲染检查时做逆变换。
