# 维护与构建

1. 启用 The Stars Above 及其依赖。把仓库根目录放到 tModLoader 的 `ModSources` 下，目录名保持 `StarsAboveCNUltra`。确保 `build.txt` 位于该目录的第一层。
2. 在「开发模组」里构建，备份同名旧包后启用。只安装成品的玩家可以直接使用 [Releases](https://github.com/AnakinHuang/StarsAboveCNUltra/releases) 中的 `.tmod`。
3. 原作更新时先检查语言表差异。对照新版本逐个确认 [LiteralOverlay.cs](../LiteralOverlay.cs) 中的方法、字串和姓名栏读取位置，复查新增与改写的台词。补丁按方法和原文逐项匹配，仅在简体中文下替换。姓名栏需要唯一的显示位置，立绘和剧情判断继续使用原标识。
4. 更新后重跑简中、英文与至少一种其他语言的加载测试。将简中有效文本和英文对照，复核分支与菜单，避免改动立绘、角色标识、物品 ID 和存档内容。

## 上游版本兼容

校对基准只用于生成差异报告。不要用模组版本、程序集标识、方法编号或整段字节摘要决定是否加载翻译。保留仍能识别的原文和显示位置，单独跳过无法匹配的目标。游戏中的效果和状态说明仍需随上游内容复核。

### 部分匹配回归测试

[测试样例](tests/PartialOverlay.cs.txt) 模拟只保留两处固定文字的上游模组。仅在独立的临时模组目录使用，测试结束后不要将样例装入游戏或发布。

1. 在临时 ModSources 下创建名为 StarsAbove 的测试模组，复制样例为 Partial.cs，版本填 9.9.9。临时目录不加载真正的原作。
2. 分别在 en-US 和 zh-Hans 语言表里为 `Mods.StarsAbove.Subworlds.Observatory.DisplayName` 设置 Observatory in a revised world 和 原作内置旧译，为 `Mods.StarsAbove.CompatibilityProbeNew` 设置 New upstream text 和 原作新增文字。
3. 使用补丁的测试副本，临时把 side 设为 Both。在隔离的 tModLoader 进程中运行 `-server -nosteam -lang 7`，再以语言编号 1 复测。正常发行包仍然只加载在客户端。
4. 预期显示 `2/38, speaker label False`，简中、英文分别输出 `[PARTIAL] PASS 7`。逐项覆盖仍匹配的文字、已改写的句子、同句出现在其他方法、另一处已知文字、角色标识、旧语言键和新增语言键。缺失姓名栏定位时不应影响其他翻译。

## v1.1.0 状态说明

物品长短说明使用相同首行。只给经过核对的键加提示，清单见 [本版校对表](Review_1_1.tsv)。[核对脚本](../tools/audit.py) 先验证指定前缀和次数，再核对原作颜色、括号与占位符。首版的 Review.tsv、RichText.tsv 和 Scenes.tsv 保留原始复验数据。

原作更新时，先复查这些状态。语言表会随补丁加载，状态不会随原作版本号自动消失。已实装的效果需要同时撤下长短说明中的提示，重新校对效果和数值，再更新核对脚本里的清单。原作英文为空时，不要据此把同名技能一起标为未实装。

工坊使用根目录的 [简中介绍](../description_workshop.txt) 和单独维护的 [英文页介绍](Workshop_EN.txt)。英文页先以英文说明补丁用途，正文保留中文示例，结尾用英文署名。工坊文案不会覆盖英文游戏文本。

## 核对工具

- [逐键富文本核对](RichText.tsv)列出了 465 个含颜色标记的键及一条行内物品图标。按键和十六进制色值匹配 1,683 段原作标色，允许中文调整语序。空间光盘的三段简中署名单独核对。
- 构建设置包含 `translationMod = true` 和 `modReferences = StarsAbove`。开发环境中 tModLoader 可能会自动同步原作语言键。建议用源码副本构建，审阅同步产生的差异，避免把自动生成的整张表合入增量补丁。参见 [tModLoader 构建属性](https://github.com/tModLoader/tModLoader/wiki/build.txt)。

- 本地化文件为 [zh-Hans.hjson](../Localization/zh-Hans.hjson)，用严格 JSON 子集书写。所有差异均在 `Mods.StarsAbove` 下。没有英文回退文件。运行时补译的原文清单和方法范围见同目录的 C# 源码。
- [术语与文风](Glossary.md) · [验收记录](QA.md) · [更新日志](../changelog.txt) · [工坊介绍](../description_workshop.txt)
- 本地核对需 Python 3.10 或更高版本。进入源代码目录，依次执行以下命令。第二条命令的参数是自己安装的原作文件路径。

```powershell
python -m pip install -r tools/requirements.txt
python -X utf8 tools/audit.py "path\to\StarsAbove.tmod"
```

工具只读原作语言表、补丁文本、构建属性和界面补译词表，按键比较两种语言的文本指纹。输出中 `+` 是新增，`-` 是移除，`~` 是内容变化，`[overridden]` 标记补丁已经覆盖的键。退出码 0 表示与基准一致且检查通过，1 表示文件或文本有错误，2 表示原版有变化需要复核。新版模组可能调整语言文件结构，遇到这种情况先检查读取逻辑。工具不会替你覆盖现有译文或更新基准。

## 发布前核对

- 在仓库的 `changelog.txt` 顶部增加本版中英更新说明，保留旧记录。构建副本的同名文件只保留本版两节，保留末尾换行。`buildIgnore` 中不要排除这份日志。
- 同步 `description_workshop.txt` 和 [英文工坊文案](Workshop_EN.txt) 中的版本及适配说明。发布时，tModLoader 会从构建记录指向的源码目录读取介绍与更新说明。保留该目录至提交完成。中文和英文页面分别核对。
- 用下面的命令对照源码检查成品版本与内嵌日志。路径指向原模组和刚构建的补丁。

```text
python -X utf8 tools/audit.py "path\to\StarsAbove.tmod" --package "path\to\StarsAboveCNUltra.tmod"
```

## 图标与工坊

| 文件 | 尺寸 | 用途 |
| --- | --- | --- |
| [icon.png](../icon.png) | 80 × 80 | 模组图标 |
| [icon_small.png](../icon_small.png) | 30 × 30 | 小图标 |
| [icon_workshop.png](../icon_workshop.png) | 512 × 512 | 创意工坊封面 |

标志由 tModLoader 的翻译模组声明生成。右下角的“中”字属于图像本身。工作目录的 `description_workshop.txt` 用于工坊，`description.txt` 用于游戏内。发布更新时请核对条目和内部名。

| 项目 | 内部名 | Steam 创意工坊 |
| --- | --- | --- |
| 汉化补丁 | `StarsAboveCNUltra` | [3863511478](https://steamcommunity.com/sharedfiles/filedetails/?id=3863511478) |
| 原模组 | `StarsAbove` | [2563862309](https://steamcommunity.com/sharedfiles/filedetails/?id=2563862309) |
