---
name: unity-scene-workflow
description: 修改或新增 WJ 项目的 Unity 场景与 UI（按钮、面板、预制体），以及用 unity-mcp 验证改动是否生效。当需要改 Cover/MainMenu/Game/Shop/Settlement 场景、调 UI 布局、加界面元素、重建场景预制体、检查编译错误、或进 Play 模式截图验证时使用。
---

# Unity 场景 / UI 改动与验证

WJ 项目的场景与 UI 预制体是**代码生成**的，不是手工搭的。核心流程：**改构建代码 → 重新生成 → 用 MCP 验证**。

---

## 铁律

- 生成物（**手改必丢**）：
  - `Assets/Scenes/Cover.unity`、`Assets/Scenes/MainMenu.unity`、`Assets/Scenes/Game.unity`、`Assets/Scenes/Shop.unity`、`Assets/Scenes/Settlement.unity`
  - `Assets/Prefabs/UI/SettingsPanel.prefab`、`Assets/Prefabs/UI/SaveLoadPanel.prefab`
- 唯一事实来源：`Assets/Scripts/Editor/WjSceneBuilder.cs`（UI 结构 + 场景装配）
- 运行时交互逻辑在 `Assets/Scripts/UI/*.cs`，与构建代码分开改

---

## 改 UI 的标准流程

1. 改 `Assets/Scripts/Editor/WjSceneBuilder.cs`（结构/布局）和/或 `Assets/Scripts/UI/*.cs`（行为）
2. `refresh_unity(compile="request", scope="all", wait_for_ready=true)`
3. `read_console(types=["error","warning"], format="detailed")` → **必须 0 error**，有错先修再继续
4. `execute_menu_item(menu_path="WJ/Setup/3. 生成场景与预制体")`
5. `read_console` 确认出现 `[WJ] 场景与预制体生成完成。`
6. 走下面的「验证」步骤

> 改了运行时脚本（`Scripts/*/`）但没动 UI 结构时，**不需要**重跑第 4 步。

---

## 脚手架菜单

| 菜单 | 作用 | 幂等性 |
|------|------|--------|
| `WJ/Setup/1. 导入 TMP 基础资源` | 导入 TMP Settings / 默认字体 / 着色器 | 已存在则跳过 |
| `WJ/Setup/2. 生成中文字体资源` | 由 `Art/Fonts/Deng.ttf` 生成动态 TMP 字体资源 | 已存在则跳过 |
| `WJ/Setup/3. 生成场景与预制体` | 重建 SettingsPanel / SaveLoadPanel 预制体 + Cover/MainMenu/Game/Shop/Settlement 五个场景 + 写 Build Settings（Cover 为 index 0） | **覆盖重建** |

> 首次进入项目或字体/中文显示异常时，按 1 → 2 → 3 顺序执行一次。

---

## 验证（必做）

```
manage_editor(action="play")
（等 3~5 秒，让 Play 模式稳定）
```

**进入其它场景**（需要时）：`execute_code` 调 `WJ.Core.SceneFlow.GoToCover()` / `GoToMainMenu()` / `GoToGame()` / `GoToShop()` / `GoToSettlement()`
（`LoadScene` 在本帧末才完成，切完场景等 1~2 秒再截图/查询）

**打开设置面板**（面板初始为非激活，直接找会找不到）：

```csharp
var panels = UnityEngine.Object.FindObjectsByType<WJ.UI.SettingsPanel>(
    UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
foreach (var p in panels) { p.Open("结束营业", null); }
return "opened " + panels.Length;
```

**端到端点击**（验证按钮真实链路，例如「结束营业」）：

```csharp
var btn = UnityEngine.GameObject.Find("Canvas/SettingsPanel/Window/ActionButton");
btn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
```

**截图**：

```
manage_camera(action="screenshot", include_image=true, max_resolution=960)
```

```
manage_editor(action="stop")
```

> **编辑态截图拍不到 Screen Space Overlay 的 UI**（只会得到一张纯底色图），必须进 Play 模式截图。

---

## 关键坑

- **Panel 首次 `Open()`**：必须**先**置 `opened = true` **再** `SetActive(true)`。
  否则 `SetActive` 触发的 `Awake` 会把面板又收起来（`Awake` 的职责是收起「非由 Open 触发」的初始激活态）。
- **首次激活才跑 `Awake`**：面板的初始化逻辑放在 `EnsureInitialized()`，由 `Awake` 与 `Open` 共同触发，保证只执行一次。
- **`FindObjectsByType` 默认不含非激活对象**，取面板必须加 `FindObjectsInactive.Include`。
- **`execute_code` 默认 codedom 编译器 = C# 6**：不要用 `out var`、元组、模式匹配、`=>` 表达式体成员等 C# 7+ 语法。
- **中文显示为方块**：TMP 基础资源（`Assets/TextMesh Pro/`）或 `Assets/Art/Fonts/Deng SDF.asset` 缺失。
  用 `WjSceneBuilder` 新建的文本会自动挂字体；手写 `AddComponent<TextMeshProUGUI>()` 需自己指定 `font`。
- **进 Play 模式会跑 `AudioManager`**：缺 `Resources/Audio/BGM/Cover` 时只有一条 Warning，属预期，不是错误。
- **Play 循环要真的在跑**：若 Unity 编辑器失焦（或卡在 `playmode_transition`），游戏循环可能不推进，
  表现为 `Time.frameCount` 不增长、`Start` 不执行、`onClick` 的运行时监听器缺失。
  测试前先把 Unity 窗口切到前台，并用 `execute_code` 确认 `Time.frameCount` 持续增长，再断言行为。
- **改完 UI 若布局没变**：确认第 4 步真的执行成功（看控制台是否打印完成日志），以及当前没有处于 Play 模式。

---

## 文件速查

| 用途 | 路径 |
|------|------|
| 场景/预制体构建代码 | `Assets/Scripts/Editor/WjSceneBuilder.cs` |
| TMP 资源与字体生成 | `Assets/Scripts/Editor/WjSetupMenus.cs` |
| UI 运行时逻辑 | `Assets/Scripts/UI/` |
| 场景名常量 / 场景流转 | `Assets/Scripts/Core/SceneNames.cs`、`SceneFlow.cs` |
| 场景流转时序与调用链 | `Assets/doc/rule/program/运行流程.md` |
| 分层与依赖规则 | `Assets/doc/rule/program/架构规范.md` |
