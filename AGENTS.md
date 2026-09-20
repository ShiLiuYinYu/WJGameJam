# AGENTS.md — WJ

Unity 6 (URP 2D) 模拟经营游戏：卖水果拼盘，水果拼成的形状影响售价，含多关卡与存档读档。
当前为**骨架阶段**：封面场景（游戏最外层入口：开始游戏 / 读取存档 / 游戏设置 / 退出游戏）+ 主菜单（枢纽：开始营业 / 进货 / 店铺升级 / 存档读档）+ 营业场景（顾客点单 → 拼果盘出餐）+ 商店场景（拖货进货）+ 结算场景（按任意键下一天）+ 通关场景（进入第 10 天：展示本轮统计，背景同结算场景）+ 通用设置面板（BGM / 音效音量）。
音频系统已接入：每场景独立 BGM（封面 Cover / 主菜单 MainMenu / 营业·商店 Gameplay / 结算·通关 Settlement）+ 点击 / 放置水果 / 收钱 / 付钱音效（`WJ.Audio.AudioManager`，资源在 `Assets/Resources/Audio/`）。
10 种水果，各有**体积**（占果盘格数）与**解锁天**：第 1 天解锁苹果/草莓/樱桃/葡萄（初始各 2 个），其余逐日解锁、需商店进货。玩家金钱 / 天数 / 物品栏由 `WJ.Gameplay.PlayerProfile` 跨场景承载。
顾客系统已接入：每日按天数 / 升级生成顾客队列（外观 roll + 1~2 种偏好水果），顾客立绘为 25 帧雪碧图、按 25s 耐心逐帧播放，出餐按满足比例计酬（全满足 1.5×、满足一半 1.0×、全不满足 0.5×）；判定在 `WJ.Gameplay.CustomerOrder`，不在 View。
商店升级已接入（主菜单「店铺升级」，每天限一次、不可跳级）：L1 果盘 3×3→3×4（9→12 格）、L2 解锁全部顾客种类、L3 每日顾客数 +1。
存档读档已接入：3 个槽位（槽 0 自动存档），JSON 落盘 `<persistentDataPath>/saves/`（`WJ.Data.SaveSystem`），存档读档面板 `WJ.UI.SaveLoadPanel`。
通关已接入：`PlayerProfile.ClearDay = 10`，结算场景推进到第 10 天即进入通关场景（背景同结算）；展示本轮统计（持有最多的金钱 / 接待顾客数 / 卖出水果数，随存档持久化），进入时清除自动存档（槽 0 = UI「存档位 1」），「返回封面」重新开始。
UI 美术已接入：各场景全屏背景图（`Assets/Art/Sprites/background/`：cover / main_menu / game / shop / settlement）+ 水果贴图（`fruit/`）+ 顾客立绘（`customer/`：`small/middle/old/dark` × `boy/girl`）+ UI 图（`ui/`：按钮 / 篮子 / 格子 `slot_cell` / 设置面板纸板 `settings_paper` / 确认窗木板 `confirm_board` / 存档纸签 / 图标）。缺图时各构建函数会回退纯色块。

## 技术栈

Unity 6000.0.74f1 · URP 17.0.4（2D）· uGUI + TextMeshPro · Input System 1.19.0（`activeInputHandler = Both`）· C# 9
程序集：`WJ.Core` / `WJ.Data` / `WJ.Audio` / `WJ.Levels` / `WJ.Gameplay` / `WJ.UI` / `WJ.Editor`

## 必读文档

- `Assets/doc/rule/program/运行流程.md` — 启动顺序、场景流转时序、模块调用链、存档读档流程（**改代码前先看这个**）
- `Assets/doc/rule/program/架构规范.md` — 分层与依赖方向、单例/服务、UI 分层、编辑器工具链
- `Assets/doc/rule/program/目录结构组织.md` — 目录、命名、包划分
- `Assets/doc/rule/program/程序规范文档.md` — 提交规范、编码规范、MCP 配置、校验流程
- `Assets/doc/temp*.md` — 需求速记（随迭代新增/清理）

## 硬约束

- 依赖只能沿 `Core ← Data/Audio/Levels ← Gameplay ← UI` 自上而下，禁止反向引用与循环依赖
- 场景名只引用 `WJ.Core.SceneNames` 常量；场景切换只走 `WJ.Core.SceneFlow`，UI 不直接调 `SceneManager`
- `Assets/Scenes/*.unity` 与 `Assets/Prefabs/UI/*.prefab` 由 `WjSceneBuilder` **一次性脚手架**生成后即转为人工维护：`WJ/Setup/3. 生成场景与预制体` 只补齐缺失资产，已存在的一律跳过（可在 Unity 里直接调位置并提交 git）。只有 `WJ/Setup/4. 强制重建场景与预制体（覆盖手改）` 会覆盖重建、丢弃手改，别误点
- 新增脚本先定归属：目录 = `.asmdef` = 命名空间 `WJ.<模块>`
- 公开类型/公开成员必须有中文 XML 注释；注释统一中文
- 文件 UTF-8（无 BOM）、行尾 CRLF、4 空格缩进

## 验证方式（改完必做）

1. `refresh_unity(compile="request", scope="all", wait_for_ready=true)`，再 `read_console(types=["error","warning"], format="detailed")` —— 必须 0 error
2. 涉及场景/UI：`manage_editor(action="play")` → 截图 → `manage_editor(action="stop")`
   （**编辑态截图拍不到 Screen Space Overlay 的 UI**，必须进 Play 模式）
3. 涉及场景流转：完整走一遍 封面 → 开始游戏 → 主菜单 → 开始营业 → 结束营业 → 主菜单 → 进货(商店) → 确认结算 → 下一天 → 结算 → 主菜单（天数 +1、待收货水果到货）；以及主菜单「游戏设置 → 返回主菜单」回到封面；通关路径：把进度推进到第 9 天结算，按任意键后天数变 10 并进入通关场景（展示统计、自动槽 slot0.json 被删除）
4. 涉及存档读档：主菜单「存档读档」→ 空槽新建 / 已有槽读取 / 删除 / 覆盖（每次均弹确认窗）；推进到第二天后检查自动槽（槽 0）已写入 `<persistentDataPath>/saves/slot0.json`
5. 文档同步：本次改动是否改变了某个硬约束 / 某条流程步骤 / 某个已知坑？
   是 → 更新对应资产（`Assets/doc/rule/program/*.md` / `.opencode/skills/*/SKILL.md` / 本文件）；否 → 跳过

## 常见坑

- `SettingsPanel` 首次 `Open()`：必须**先**置 `opened = true` **再** `SetActive(true)`，否则会被随后触发的 `Awake` 立刻收起
- `UpgradePanel`（店铺升级确认窗）与设置面板同款约定：场景中初始非激活，`Open()` 先置 `opened` 再激活
- 顾客立绘数组顺序固定 `种类 × 2 + 性别` × 每张 25 帧（5×5 雪碧图）；`CustomerDefinition.PortraitIndex`、`WjSceneBuilder.CustomerPortraitKeys`、`CustomerView.FramesPerPortrait` 三处必须一致（立绘按耐心 25s/25 帧逐帧播放）
- 顾客耐心 25s 在 `BusinessSession.Update` 递减，打开设置面板时置 `Paused` 暂停
- 果盘按**体积之和**限容（默认 9 格，第 1 次升级后 12 格），**水果显示尺寸固定、不随体积缩放**；果盘旁常驻「果盘 已用/总容量 格」提示（只校验体积，不做格子形状拼合）
- `FindObjectsByType` 默认不含非激活对象，要取到设置面板需 `FindObjectsInactive.Include`
- MCP `execute_code` 默认 codedom 编译器（**仅 C# 6**），不能用 C# 7+ 语法
- MCP 配置仅在 opencode 启动时加载；Unity 侧需 `Window > MCP for Unity` 启动 HTTP 服务（端口 8080）
- 中文字体依赖 `Assets/TextMesh Pro/`（TMP 基础资源）+ `Assets/Art/Fonts/ZCOOLQingKeHuangYou SDF.asset`（站酷庆科黄油体，SIL OFL 1.1），缺失会显示方块
