# Campus Rush v3.3 · 厦大马来西亚分校版（XMUM Campus Edition）

一款以厦门大学马来西亚分校（XMUM）为舞台的 2D 实时校园外卖调度游戏，将多站点路线规划策略与冲刺、咖啡、黄金狂热及天赋选卡等街机机制融为一体。

[English](README.md) | **简体中文**

| 项目属性 | 详情 |
| --- | --- |
| **版本** | `v3.3.0` |
| **引擎** | `Unity 2022.3.62f3` |
| **发布平台** | `macOS` / `Windows x64`（另支持 `WebGL` 构建目标） |
| **支持语言** | `English` / `简体中文` |
| **课程背景** | `SWE305 · 厦门大学马来西亚分校（XMUM）` |

---

## 游戏简介与 v3.3 更新亮点

在 **Campus Rush（校园急送）** 中，你扮演的是校园调度员而非单一骑手：需要实时读取各大食堂的新增订单，结合骑手载量与速度特长规划单单直达或批量顺路路线，避开下课人潮与湖桥拥堵，在截止时间前完成派送。

**v3.3 · XMUM Campus Edition 核心特性：**
- **模块化 XMUM 校园**。团队将初版校园插画 `full-campus.png` 离线拆为独立透明精灵，并在五个场景中分五层拼装为 Unity Prefab 实例。
- **日间与黄昏双时段光照：** 日间班次采用明亮日光；**晚餐高峰**与**无尽急送**切换至黄昏场景，呈现入口暖光与湖桥灯笼。
- **双语 UGUI / TMP 界面：** 运行时支持英文与简体中文无缝切换，采用系统本地字体与动态 TextMesh Pro 字体图集。
- **弹射拖拽批量规划：** 支持点选订单后确认派送、拖拽扫单批量规划以及完整键盘快捷键操作，并实时预览预计到达时间（ETA）与截止余量。
- **街机调度机制层：** 引入**冲刺（Dash）**、**咖啡（Coffee）**、**黄金狂热（Golden Fever）**与**天赋选卡（Perk Draft）**，路线预览与实时移动共享分段精确速度积分。
- **程序化 CC0 音频库：** 4 首配乐与 20 个音效由 Python 脚本确定性合成，每次构建自动校验 SHA-256。
- **自动化校验与截图 QA 管线：** 内置编辑器回归校验与图形化截图测试播放器，自动检测 16:10 与 16:9 下的文字溢出、卡片边界、手势派单、交通碰撞及双语结算界面。

---

## 立即游玩

### 本地桌面构建（`v3.3.0`）

- **macOS** 在 `Builds/Mac/` 中打开 `CampusRush_v3.app`。
- **Windows x64** 解压整个 Windows 文件夹后运行 `CampusRush.exe`，保留同级数据目录、Mono 运行库和 DLL 文件。

### 在 Unity 编辑器中运行

1. 使用 **Unity `2022.3.62f3`** 打开本项目。
2. 加载场景 [`Assets/Scenes/MainMenu.unity`](Assets/Scenes/MainMenu.unity) 并进入 **Play Mode（运行模式）**。
3. 选择 **开始生涯（Start campaign）**，打开 **宿舍速递（Dormitory Run）** 并开始班次。
4. 引导班次的时钟会在首次派单前暂停等待。建议先派 **奶娃（Naiwa）** 送往 **D5**，再拖拽 **噜噜（Lulu）** 串联两个 **D1** 订单气泡。

---

## 探索 XMUM 校园地图

全部 5 个场景共享同一套 XMUM 校园布局。**宿舍速递（Dormitory Run）** 从 **D6** 圆形餐厅启程，**午餐高峰（Lunch Rush）** 沿着南侧教学楼弧线从 **ACC**（学术会议中心）延伸至 **A3**；**晚餐高峰（Dinner Peak）** 与 **无尽急送（Endless Rush）** 则在黄昏中开启，建筑入口亮起暖光、湖桥点亮灯笼。

- **南大道与教学楼弧线：** **南侧入口** 隔着南大道正对 **A3**，两侧沿弧线排布 **A1、A2、A4、A5**，西端衔接 **ACC（学术会议中心）**。
- **芙蓉湖**。湖畔咖啡馆的圆露台伸入 LY3 南侧的湖湾。沿步道向西可以找到林间的红亭。
- **红桥与东区校园：** **红色湖桥**横跨芙蓉湖窄口。桥东是环绕 **D6** 圆形餐厅的 **D1–D5** 宿舍区；**B1** 位于林荫道旁**球场与跑道**北侧。
- **地图与界面标识：**
  - **金色班次停靠垫**标示当前班次可用的活跃站点。
  - 按 **`M`** 键可在当前分区视图与**全校总览地图**之间切换。
  - 全校总览下，**订单卡片**沿各自取件区域最近的屏幕边缘排列，**暖色食堂角标**显示当前等待取件的订单数量。
  - 鼠标悬停在订单卡片上时，其**取件点以薄荷绿高亮**，**送达目的地以金色高亮**。

---

## 操作方式与调度机制

### 鼠标与键盘操作

| 操作 | 鼠标或键盘 |
| --- | --- |
| **手动拼单** | 点击气泡选中或取消订单。选择骑手，按载量添加第二单，点击**派送**或按 `Space` 确认。 |
| **批量路线规划** | 从骑手、底部骑手卡或餐点气泡开始拖拽，依次扫过订单并按送达顺序经过目标建筑，松手派单；**右键**取消。 |
| **键盘调度** | `1–9` 选定/取消第 1–9 号订单，`0` 选定第 10 号订单，`Q` 切换下一个取件点，`Tab` 切换骑手，`R` 交换送达顺序，`Space`（空格）派送。 |
| **冲刺加速** | 点击行进中的骑手、点击 **Dash（冲刺）** 按钮或按 `Left Shift`（优先触发当前选中骑手）。 |
| **专注、地图与菜单** | `F` 切换 **专注模式**（35% 流速），`M` 切换全校总览地图，`?` 打开玩法指南，`Esc` 暂停。 |
| **天赋选卡** | 点击补给卡或按 `Z`、`X`、`C` 选择；选卡期间时间放慢至 **8%**。 |

### 路线预览与策略要点

- **实时路线预览：** 确认派单前，界面会显示送达顺序、剩余行驶时间、最紧迫订单的截止余量以及预计基础运费。
- **结算与超时规则：** 准时送达获得全额基础运费，**超时订单仅计半价**，未送达计 RM0。从连续第 2 单准时送达起每单额外奖励 +RM1 连击小费，超时或漏单会中断连击。
- **自动返程与路口改派：** 空载骑手会自动返回最近食堂，并可在到达下一个路口时无缝改派新单而不丢失行进进度。
- **专注模式（Focus）：** 按 `F` 将班次流速降至 **35%**（上限 12 秒，关闭时缓慢恢复，每次准时送达额外补充 +2 秒）。
- **晚餐高峰策略：** 提前将空闲骑手预调度至 **B1** 或 **LY3** 待命；派送单件 **LY3 → ACC** 订单时，需结合第 56–78 秒湖桥降速至 35% 的拥堵窗口，比较**湖桥**与**南路**绕行的预计耗时。

---

## 班次、骑手与街机系统

### 班次列表与参考满额

| 模式 | 班次 | 时限 | 订单数 | 1 / 2 / 3 星基础收入 | 参考满额 | 核心决策 |
| --- | --- | --- | --- | --- | --- | --- |
| 生涯 | **1 · 宿舍速递（Dormitory Run）** | 92 s | 8 | RM30 / 42 / 50 | RM50 | 用噜噜合并同宿舍双单批送。 |
| 生涯 | **2 · 午餐高峰（Lunch Rush）** | 96 s | 7 | RM46 / 62 / 74 | RM76 | 围绕 28–48 s 下课人潮安排 A1/A2 送达顺序。 |
| 生涯 | **3 · 晚餐高峰（Dinner Peak）** | 150 s | 10 | RM48 / 64 / 76 | RM80 | 围绕 56–78 s 湖桥拥堵协调三名骑手。 |
| 特别调度 | **S1 · 宿舍迎新（Hostel move-in）** | 86 s | 6 | RM26 / 35 / 44 | RM44 | 合并 D1 双单，将奶娃留给更远的 D5 路线。 |
| 特别调度 | **S2 · 考试午餐（Exam lunch）** | 88 s | 6 | RM26 / 35 / 44 | RM44 | 两波间最急教学楼会切换，派单前对比停靠顺序。 |
| 无尽模式 | **无尽急送（Endless Rush）** | 随波次动态调整 | 动态生成 | 种子挑战（累计 3 次失误结束） | — | 应对不断升级的种子波次，第 3 次超时或漏单时结束。 |

- **特别调度（Special Dispatches）** 拥有独立成绩记录，与主线生涯分开统计。
- **无尽急送（Endless Rush）** 根据种子确定性生成波次；总收入覆盖整局，而送达计数与结算时间轴展示最后一波详情。

### 骑手一览

| 骑手 | 定位 | 载量 | 基础速度 | 专属特性 |
| --- | --- | --- | --- | --- |
| **奶娃（Naiwa）** | 快骑 | 1 件 | `1.8×` | 午餐高峰下课人潮减速更小（`0.78×` 对比常规 `0.55×`）。 |
| **噜噜（Lulu）** | 批送 | 2 件 | `1.0×` | 同站双单均准时送达可获 **+RM2** 批送奖励。 |
| **肥嘟嘟（Feidudu）** | 晚班支援 *（晚餐高峰与无尽模式加入）* | 2 件 | `1.25×` | 空载返程速度 **+25%**，湖桥拥堵期速度更稳（`0.45×` 对比常规 `0.35×`）。 |

### 街机系统详解

- **冲刺（Dash）：** 持续 **1.8 秒**，提供 **2.1× 速度**与**无视交通拥堵**效果，冷却 **7 秒**；冲刺期间穿行清障每次奖励 **RM1**。
- **咖啡（Coffee）：** 立即重置骑手冲刺冷却，并为狂热条充能 **25%**。
- **狂热与黄金狂热（Golden Fever）：** 每次准时送达充能 **20%**；若距截止不足 3 秒极限送达（Clutch），则充能 **30% 并奖励 RM3**。超时或漏单会清零充能并中断连击。充能满 100% 触发 **10 秒黄金狂热**（**1.55× 速度**、**冲刺冷却减半**、**小费翻倍**）。仅基础运费计入星级评定。
- **天赋与可重复补给卡（Perks）：** 班次获得前两颗星以及每次通过无尽波次时，将弹出三选一天赋卡（`Motor`、`Thermal`、`Airhorn`、`Espresso`、`Vip`、`Shortcut`）。集齐全部 6 项永久升级后，可重复补给卡会提供即时消耗收益，避免速度无限叠加。
- **设置、无障碍与复盘：** 支持 **English / 简体中文** 切换、**音乐**与**音效**独立音量滑块、**减少动态效果**、**演示模式**全班次解锁（不会覆盖个人生涯存档）、**二次确认重置生涯**，以及**可点击的结算时间轴**（逐单核对等待、取件与配送分段耗时及个人最佳对比）。

---

## 架构与项目目录

```text
CampusRush_v2/
├── Assets/
│   ├── Animations/          # RiderUnit 与 Pedestrian 动画控制器（Idle/Move/Dash）
│   ├── Data/                # ShiftsConfig.json、OrderSchedule.csv、Localization_EN_ZH.json
│   ├── Prefabs/             # Campus/、RiderUnit、RouteLine、DeliveryBurstFX
│   ├── Resources/           # 运行时音频（24 个 WAV）、界面与骑手精灵、着色器、本地化镜像
│   ├── Scenes/              # MainMenu、Level1_DormitoryRun、Level2_LunchRush、Level3_DinnerPeak、EndlessRush
│   ├── Scripts/
│   │   ├── Audio/           # 程序化配乐与音效混音
│   │   ├── Core/            # DispatchSimulation、ArcadeDirector、ShiftData、Slingshot
│   │   ├── Editor/          # BuildGame、CreateScenes、CampusPrefabs 及美术/校验工具
│   │   ├── Levels/          # EndlessController 无尽波次生成
│   │   ├── UI/              # CanvasKit、DispatchGesture、DispatchKeys、DispatchCredits、DispatchCapture、UiFontProvider
│   │   └── World2D/         # CampusTerrain、CampusGridMapper、RoadContact
│   ├── Sprites/             # Kenney Tiny City tilemap_packed.png 与 License.txt
│   ├── Art/Campus/          # 建筑、地标、树丛、地面与 Placement.json
│   └── ASSET_CREDITS.md     # 完整资产与许可清单
├── ProjectSettings/         # Unity 2022.3.62f3 项目与播放器配置
├── Tools/                   # generate_shift_audio.py 与 shift_audio.sha256
├── README.md
└── README.zh-CN.md
```

### 模块实现导览

| 模块 | 实现说明 |
| --- | --- |
| **核心仿真** | [`DispatchSimulation.cs`](Assets/Scripts/Core/DispatchSimulation.cs) 负责路网最短路、到达时间、截止判定、运费与回执核算（默认关闭街机模式以供参考校验）。[`ArcadeDirector.cs`](Assets/Scripts/Core/ArcadeDirector.cs) 以分段常数速度积分同步驱动预览与实时移动。 |
| **关卡与进度** | [`ShiftData.cs`](Assets/Scripts/Core/ShiftData.cs) 解析 [`ShiftsConfig.json`](Assets/Data/ShiftsConfig.json) 与 [`OrderSchedule.csv`](Assets/Data/OrderSchedule.csv)。[`EndlessController.cs`](Assets/Scripts/Levels/EndlessController.cs) 生成可复现的种子无尽波次。 |
| **二维校园** | [CampusTerrain](Assets/Scripts/World2D/CampusTerrain.cs) 保存场景对象引用。[CampusBuilding](Assets/Scripts/World2D/CampusBuilding.cs) 通过渲染边界定位名牌和手势区域，送达时建筑以地基为轴缩放。减少动态效果会冻结两帧湖面高光。[RoadContact](Assets/Scripts/World2D/RoadContact.cs) 负责交通触发。 |
| **输入与界面** | [`DispatchGesture.cs`](Assets/Scripts/UI/DispatchGesture.cs) 采样指针拖拽轨迹，[`Slingshot.cs`](Assets/Scripts/Core/Slingshot.cs) 计算送达排序，[`DispatchKeys.cs`](Assets/Scripts/UI/DispatchKeys.cs) 处理键盘快捷键。[`CanvasKit.cs`](Assets/Scripts/UI/CanvasKit.cs) 构建 UGUI 页面并绑定实时字段；[`UiFontProvider.cs`](Assets/Scripts/UI/UiFontProvider.cs) 调用本地系统字体与动态 TMP 图集（显示中文需系统装有简体中文字体）。 |
| **音频、构建与 QA** | [`DispatchAudio.cs`](Assets/Scripts/Audio/DispatchAudio.cs) 负责音乐与音效混音。[`CreateScenes.cs`](Assets/Scripts/Editor/CreateScenes.cs) 负责重建场景与回归校验。[`BuildGame.cs`](Assets/Scripts/Editor/BuildGame.cs) 打包发布版与截图版，[`DispatchCapture.cs`](Assets/Scripts/UI/DispatchCapture.cs) 仅在截图构建中执行自动化界面与玩法检查。 |

---

## 确定性美术、音频与复现方式

- **程序化音频（`24 个 WAV`）：** 4 首循环配乐与 20 个交互音效完全由代码合成，不含任何外部录音。在已安装 NumPy 的环境下执行：
  ```sh
  python3 Tools/generate_shift_audio.py
  ```
  即可重新生成全部 24 个 WAV 并刷新 [`Tools/shift_audio.sha256`](Tools/shift_audio.sha256)，每次构建均会核验这些校验和。
- **在编辑模式检查校园**。打开任意场景，在 `Campus` 下展开 `0_GroundAndLake`、`1_RoadsAndBridge`、`2_Buildings`、`3_DecorAndTrees` 和 `4_LightingAndAtmosphere`。单独隐藏 `Building_A3` 可以看到补全的草坪与广场，隐藏红桥可以查看桥下水面。[64 张 PNG](Assets/Art/Campus) 包含由早期团队素材调整的接单金圈。[65 个预制体](Assets/Prefabs/Campus) 还包括复用 UI 暖光的路灯。
- **坐标换算**。[Placement.json](Assets/Art/Campus/Placement.json) 记录 1448 × 1086 原图上以左上角为原点、右下边界不计入的裁切框。底部中心锚点映射到 `((ax - 720) / 18, (546 - ay) / 21)`，每单位 18 像素，Y 缩放为 `18/21`。金圈采用独立的 64 × 64 原素材，中心对准当前生效的站点。[CampusGridMapper](Assets/Scripts/World2D/CampusGridMapper.cs) 在计算完路网耗时后绑定显示路径。
- **编辑与重建**。已提交的场景可以直接运行。选择 **Campus Rush > Create playable scenes** 时，[CampusPrefabs](Assets/Scripts/Editor/CampusPrefabs.cs) 导入静态 PNG、创建预制体并保存关联实例。该操作会重写校园预制体库和五个场景，请先保存手动修改，并将需要保留的布局调整同步到坐标清单。编辑 [Data 中的本地化文件](Assets/Data/Localization_EN_ZH.json) 后，Unity 导入时会自动同步至 Resources。

---

## 校验、截图 QA 与发行构建

在 macOS 上运行批处理命令前请先关闭 Unity 编辑器，然后在项目根目录执行：

```sh
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity

# 1. 用静态精灵和预制体坐标重新拼装五个场景
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Run -logFile -

# 2. 运行编辑器全量回归校验
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod CreateScenes.Verify -logFile -

# 3. 构建 macOS 截图 QA 播放器
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -campusCaptureBuild -logFile -

# 4. 在 1280x800（16:10）下运行图形化截图 QA
CAMPUS_SHOTS="$PWD/Builds/ReportScreenshots" \
  Builds/Capture/Mac/CampusRush_v3.app/Contents/MacOS/* -campusCapture \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$PWD/Builds/report-player.log"

# 5. 可选：在 1280x720（16:9）下重复截图 QA
CAMPUS_SHOTS="$PWD/Builds/ReportScreenshots-16x9" \
  Builds/Capture/Mac/CampusRush_v3.app/Contents/MacOS/* -campusCapture \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$PWD/Builds/report-player-16x9.log"

# 6. 构建发行版（支持 mac、windows、webgl）
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget mac -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget windows -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BuildGame.Build -campusTarget webgl -logFile -
```

### QA 不变量与构建产物路径

- **编辑器校验（`CreateScenes.Verify`）：** 检查全部 5 个启用场景、预制体零缺失脚本、132 张 Tiny City 切片精灵、骑手/行人 `Idle/Move/Dash` 动画状态机、字体字形、中英文键值一致性、演示与生涯重置隔离、全部 24 个音频的 SHA-256 校验和、RGBA 导入设置、预制体关联、碰撞体、金圈数量、精灵坐标、湖面与桥面透明度、路权耗时、湖桥中线与干燥步行路径、种子无尽波次、街机时序，以及 5 个参考班次的满额收入（生涯 **RM50 / RM76 / RM80**，特别调度 S1/S2 各 **RM44**）。
- **截图播放器（`-campusCapture`）：** 需在图形化桌面会话中运行并使用独立存档前缀，自动检测文字溢出、卡片边界、食堂计数与角标间距，演练拖拽派单与交通碰撞，最终点击 **Quit** 退出并输出 `CAMPUS_CAPTURE_COMPLETE`。输出截图涵盖双分区总览、悬停高亮、双语无尽结算、`campus-plan.png`（1:1 像素无叠层日间总图）与 `endless-layout-test.png`（12 单种子波次布局测试）。
- **输出目录（已由 Git 忽略）：** 发行版输出至 `Builds/Mac/CampusRush_v3.app`、`Builds/Windows/CampusRush.exe` 与 `Builds/WebGL`（成功后自动清理 Unity 调试与备份目录）；截图构建输出至 `Builds/Capture`。

---

## 制作团队、许可与课程信息

本项目为 **SWE305 Game Design and Development · 厦门大学马来西亚分校（2026）** 课程作品。

### 小组分工

| 成员编号 | 姓名 | 学号 | GitHub | 负责范围 |
| --- | --- | --- | --- | --- |
| **1** | **Zou Zhongyuan** | SWE2409076 | [@Zou-Zhongyuan](https://github.com/Zou-Zhongyuan) | 组长 · 架构与核心调度仿真 |
| **2** | **Liu Bowen** | SWE2409034 | [@swe2409034](https://github.com/swe2409034) | 关卡系统与动态事件 |
| **3** | **Li Hao** | SWE2409023 | [@Polpo-SmartLi](https://github.com/Polpo-SmartLi) | 二维世界、美术与动效 |
| **4** | **Liu Tao** | SWE2409036 | [@NewAmorend](https://github.com/NewAmorend) | 界面、交互与本地化 |
| **5** | **Li Haoxuan** | SWE2409024 | [@JADEBOI](https://github.com/JADEBOI) | 音频工程与质量测试 |

### 资产与许可说明

- 完整资产署名清单：[`Assets/ASSET_CREDITS.md`](Assets/ASSET_CREDITS.md)
- 第三方像素素材包：Kenney *Tiny City 1.0*（`CC0 1.0`）—— 详见 [`Assets/Sprites/KenneyTinyCity/License.txt`](Assets/Sprites/KenneyTinyCity/License.txt)
- 程序化配乐与音效（`Tools/generate_shift_audio.py`）：依据 [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/) 献入公有领域
- 校园地理与建筑命名参考 [XMUM 住宿服务指南](https://www.xmu.edu.my/campus-life/accommodation-services)
