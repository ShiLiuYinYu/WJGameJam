using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WJ.Data;
using WJ.Gameplay;
using WJ.UI;
using Object = UnityEngine.Object;

namespace WJ.EditorTools
{
    /// <summary>
    /// 一次性脚手架：生成 SettingsPanel / SaveLoadPanel 预制体 + Cover / MainMenu / Game / Shop / Settlement / Clear 场景，并写入 Build Settings。
    /// <para>「3. 生成场景与预制体」只补齐缺失的资产，已存在的一律跳过，此后这些资产由人工在 Unity 中维护；</para>
    /// <para>需要推倒重来时执行「4. 强制重建场景与预制体（覆盖手改）」，它会丢弃手工修改。</para>
    /// </summary>
    public static class WjSceneBuilder
    {
        private const string SettingsPanelPrefabPath = "Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string SaveLoadPanelPrefabPath = "Assets/Prefabs/UI/SaveLoadPanel.prefab";
        private const string CoverScenePath = "Assets/Scenes/Cover.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";
        private const string ShopScenePath = "Assets/Scenes/Shop.unity";
        private const string SettlementScenePath = "Assets/Scenes/Settlement.unity";
        private const string ClearScenePath = "Assets/Scenes/Clear.unity";

        private static readonly Color BackgroundColor = new Color(0.12f, 0.16f, 0.19f, 1f);
        private static readonly Color PanelColor = new Color(0.19f, 0.24f, 0.28f, 0.98f);
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.62f);
        private static readonly Color PrimaryColor = new Color(0.29f, 0.62f, 0.42f, 1f);
        private static readonly Color NeutralColor = new Color(0.33f, 0.39f, 0.45f, 1f);
        private static readonly Color TextColor = new Color(0.96f, 0.96f, 0.96f, 1f);
        private static readonly Color MutedTextColor = new Color(0.72f, 0.78f, 0.83f, 1f);
        private static readonly Color InventoryColor = new Color(0.16f, 0.20f, 0.24f, 1f);
        private static readonly Color PlatterColor = new Color(0.13f, 0.17f, 0.20f, 1f);
        private static readonly Color PlateColor = new Color(0.24f, 0.29f, 0.34f, 1f);
        private static readonly Color ServingHatchColor = new Color(0.22f, 0.30f, 0.26f, 1f);
        private static readonly Color ServingHatchReadyColor = new Color(0.29f, 0.62f, 0.42f, 1f);
        private static readonly Color RevenueColor = new Color(0.16f, 0.20f, 0.24f, 1f);
        private static readonly Color DragLabelColor = new Color(0.12f, 0.14f, 0.16f, 0.92f);
        private static readonly Color ButtonTextColor = new Color(0.34f, 0.18f, 0.19f, 1f);
        private static readonly Color PaperTextColor = new Color(0.40f, 0.26f, 0.18f, 1f);
        private static readonly Color PaperMutedColor = new Color(0.55f, 0.40f, 0.28f, 1f);

        /// <summary>设置面板（纸质背景板）：文字纯黑，滑条粉色（轨道浅粉 / 填充粉 / 滑块深粉）。</summary>
        private static readonly Color SettingsTextColor = new Color(0f, 0f, 0f, 1f);
        private static readonly Color SliderTrackColor = new Color(0.98f, 0.84f, 0.89f, 1f);
        private static readonly Color SliderFillColor = new Color(0.96f, 0.47f, 0.64f, 1f);
        private static readonly Color SliderHandleColor = new Color(0.84f, 0.26f, 0.47f, 1f);

        /// <summary>按钮底图 9 宫格边框的缩放系数（把 100px 圆角缩到约 18px）。</summary>
        private const float ButtonCornerScale = 5.5f;

        /// <summary>Game 场景各面板的叠加透明度（露出背景图，同时保证文字可读）。</summary>
        private const float GameOverlayAlpha = 0.25f;
        private const float GameHudAlpha = 0.45f;
        private const float GameHatchAlpha = 0.45f;
        private const float GamePlateAlpha = 0.30f;

        private const float FruitSize = 120f;
        private const float PlateWidth = 660f;
        private const float PlateHeight = 545f;

        /// <summary>物品栏格子尺寸与行列间距（3 列 × 4 行，对齐背景左侧 4 层木架）。</summary>
        private const float InventorySlotSize = 140f;
        private const float InventorySlotSpacing = 24f;
        private const float InventoryRowSpacing = 77f;

        /// <summary>物品栏网格锚点：横向居中于背景左侧木架，顶部对齐最上层木架面。</summary>
        private const float InventoryGridAnchorX = 0.726f;
        private const float InventoryGridAnchorY = 0.812f;

        /// <summary>商店格子尺寸与间距（果摊 / 购物车，5 列 2 行）。</summary>
        private const float ShopSlotWidth = 165f;
        private const float ShopSlotHeight = 180f;
        private const float ShopSlotSpacing = 8f;

        /// <summary>出餐口 / 当日收入条各占右侧 3/4 区域高度比例（上 1/5、下 1/5）。</summary>
        private const float ServingHatchRatio = 0.2f;
        private const float RevenueStripRatio = 0.2f;

        /// <summary>左侧物品栏上方 HUD（营业状态 + 设置按钮）占左 1/4 区域高度比例。</summary>
        private const float InventoryHudRatio = 0.2f;

        /// <summary>存档读档面板每个槽位行的高度与行间距。</summary>
        private const float SaveSlotRowHeight = 150f;
        private const float SaveSlotRowSpacing = 24f;

        private static TMP_FontAsset fontAsset;

        /// <summary>
        /// 一次性脚手架：只生成**尚不存在**的预制体与场景，已存在的一律跳过。
        /// 跳过即代表这些资产开始由人工在 Unity 里维护，重新执行本菜单不会覆盖。
        /// 需要推倒重来时执行「4. 强制重建场景与预制体（覆盖手改）」。
        /// </summary>
        [MenuItem(WjSetupMenus.MenuRoot + "/3. 生成场景与预制体")]
        public static void BuildScenesAndPrefabs()
        {
            BuildMissing(force: false);
        }

        /// <summary>
        /// 强制覆盖重建全部预制体与场景：会丢弃在 Unity 里的手工修改，执行前弹确认窗。
        /// </summary>
        [MenuItem(WjSetupMenus.MenuRoot + "/4. 强制重建场景与预制体（覆盖手改）")]
        public static void ForceRebuildScenesAndPrefabs()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "强制重建场景与预制体",
                "将覆盖重建 2 个 UI 预制体与 6 个场景，\n在这些资产上做过的手工修改会全部丢失。\n\n确定继续吗？",
                "覆盖重建",
                "取消");

            if (!confirmed)
            {
                return;
            }

            BuildMissing(force: true);
        }

        /// <summary>按需生成骨架资源；<paramref name="force"/> 为真时无条件覆盖重建。</summary>
        private static void BuildMissing(bool force)
        {
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(WjSetupMenus.FontAssetPath);
            if (fontAsset == null)
            {
                Debug.LogWarning("[WJ] 未找到中文字体资源，UI 将回退到 TMP 默认字体（中文可能显示为方块）。");
            }

            EnsureFolder("Assets/Prefabs/UI");
            EnsureFolder("Assets/Scenes");

            EditorSceneManager.SaveOpenScenes();

            // 1) 设置面板预制体
            var panelPrefab = ResolvePrefab(SettingsPanelPrefabPath, force, BuildSettingsPanelObject);
            if (panelPrefab == null)
            {
                Debug.LogError("[WJ] 设置面板预制体生成失败，已中止。");
                return;
            }

            // 2) 存档读档面板预制体
            var saveLoadPrefab = ResolvePrefab(SaveLoadPanelPrefabPath, force, BuildSaveLoadPanelObject);
            if (saveLoadPrefab == null)
            {
                Debug.LogError("[WJ] 存档读档面板预制体生成失败，已中止。");
                return;
            }

            // 3) 五个场景：已存在则跳过（改为人工维护）
            int built = 0;
            if (ForceScene(CoverScenePath, force))
            {
                var coverScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildCoverScene(panelPrefab, saveLoadPrefab);
                EditorSceneManager.SaveScene(coverScene, CoverScenePath);
                built++;
            }

            if (ForceScene(MainMenuScenePath, force))
            {
                var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildMainMenuScene(panelPrefab, saveLoadPrefab);
                EditorSceneManager.SaveScene(mainMenuScene, MainMenuScenePath);
                built++;
            }

            if (ForceScene(GameScenePath, force))
            {
                var gameScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildGameScene(panelPrefab);
                EditorSceneManager.SaveScene(gameScene, GameScenePath);
                built++;
            }

            if (ForceScene(ShopScenePath, force))
            {
                var shopScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildShopScene();
                EditorSceneManager.SaveScene(shopScene, ShopScenePath);
                built++;
            }

            if (ForceScene(SettlementScenePath, force))
            {
                var settlementScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildSettlementScene();
                EditorSceneManager.SaveScene(settlementScene, SettlementScenePath);
                built++;
            }

            if (ForceScene(ClearScenePath, force))
            {
                var clearScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildClearScene();
                EditorSceneManager.SaveScene(clearScene, ClearScenePath);
                built++;
            }

            // 4) Build Settings 始终按固定顺序重写（幂等，不涉及布局）
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CoverScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
                new EditorBuildSettingsScene(ShopScenePath, true),
                new EditorBuildSettingsScene(SettlementScenePath, true),
                new EditorBuildSettingsScene(ClearScenePath, true),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (built == 0 && !force)
            {
                Debug.Log("[WJ] 场景与预制体均已存在，跳过生成（如需覆盖重建请执行「WJ/Setup/4. 强制重建场景与预制体（覆盖手改）」）。");
                return;
            }

            EditorSceneManager.OpenScene(CoverScenePath);
            Debug.Log("[WJ] 场景与预制体生成完成（本次重建场景数：" + built + "）。");
        }

        /// <summary>获取预制体：已存在且非强制重建时直接复用，否则重新生成。</summary>
        private static GameObject ResolvePrefab(string path, bool force, System.Func<GameObject> factory)
        {
            if (!force)
            {
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (existing != null)
                {
                    Debug.Log("[WJ] 预制体已存在，跳过生成：" + path);
                    return existing;
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = factory();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>判断某场景是否需要（重新）生成：强制重建、或该场景资产尚不存在时返回真。</summary>
        private static bool ForceScene(string path, bool force)
        {
            if (force)
            {
                return true;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                Debug.Log("[WJ] 场景已存在，跳过生成：" + path);
                return false;
            }

            return true;
        }

        // ---------------------------------------------------------------- 场景

        /// <summary>
        /// 构建封面场景：居中纵向排列「游戏标题 + 开始游戏 / 读取存档 / 游戏设置 / 退出游戏」。
        /// 美术资源未就绪，统一使用纯色块占位。
        /// </summary>
        private static void BuildCoverScene(GameObject panelPrefab, GameObject saveLoadPrefab)
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            CreateBackground(canvas.transform, "cover", BackgroundColor);

            // 按钮统一放在右侧「小镇果商」logo 下方
            var startButton = CreateButton("StartButton", canvas.transform, "开始游戏", PrimaryColor, new Vector2(420f, 104f), 40f);
            Place(Rect(startButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, -120f), new Vector2(420f, 104f));

            var loadButton = CreateButton("LoadButton", canvas.transform, "读取存档", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(loadButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, -234f), new Vector2(420f, 104f));

            var settingsButton = CreateButton("SettingsButton", canvas.transform, "游戏设置", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(settingsButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, -348f), new Vector2(420f, 104f));

            var quitButton = CreateButton("QuitButton", canvas.transform, "退出游戏", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(quitButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, -462f), new Vector2(420f, 104f));

            var panelInstance = InstantiatePanel(panelPrefab, canvas.transform);
            var saveLoadInstance = InstantiatePanel(saveLoadPrefab, canvas.transform);

            var screen = canvas.gameObject.AddComponent<CoverScreen>();
            SetReference(screen, "startButton", startButton);
            SetReference(screen, "loadButton", loadButton);
            SetReference(screen, "settingsButton", settingsButton);
            SetReference(screen, "quitButton", quitButton);
            SetReference(screen, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
            SetReference(screen, "saveLoadPanel", saveLoadInstance.GetComponent<SaveLoadPanel>());
        }

        private static void BuildMainMenuScene(GameObject panelPrefab, GameObject saveLoadPrefab)
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            CreateBackground(canvas.transform, "main_menu", BackgroundColor);

            // 标题、人物立绘均已包含在主菜单背景图中，不再单独放置占位。

            // 额度显示（玩家持有金钱，落在背景「额度显示」木牌上）
            var money = CreateLabel("MoneyLabel", canvas.transform, "￥0", 44f, TextAlignmentOptions.Left);
            money.color = ButtonTextColor;
            Place(Rect(money.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(272f, -295f), new Vector2(150f, 60f));

            // 开始营业（同一天只能一次）
            var startButton = CreateButton("StartButton", canvas.transform, "开始营业", PrimaryColor, new Vector2(400f, 120f), 46f);
            Place(Rect(startButton.gameObject), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -210f), new Vector2(400f, 120f));

            // 人物立绘已包含在主菜单背景图中，不再单独放置占位。

            var settingsButton = CreateButton("SettingsButton", canvas.transform, "游戏设置", NeutralColor, new Vector2(340f, 100f), 36f);
            Place(Rect(settingsButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-620f, 200f), new Vector2(340f, 100f));

            var upgradeButton = CreateButton("UpgradeButton", canvas.transform, "店铺升级", NeutralColor, new Vector2(340f, 100f), 36f);
            Place(Rect(upgradeButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(620f, 200f), new Vector2(340f, 100f));

            var shopButton = CreateButton("ShopButton", canvas.transform, "进货(商店)", NeutralColor, new Vector2(380f, 96f), 34f);
            Place(Rect(shopButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-600f, 80f), new Vector2(380f, 96f));

            var dayLabel = CreateLabel("DayLabel", canvas.transform, "第 1 天", 34f, TextAlignmentOptions.Left);
            dayLabel.color = ButtonTextColor;
            Place(Rect(dayLabel.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -612f), new Vector2(160f, 60f));

            var saveLoadButton = CreateButton("SaveLoadButton", canvas.transform, "存档读档", NeutralColor, new Vector2(380f, 96f), 34f);
            Place(Rect(saveLoadButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(600f, 80f), new Vector2(380f, 96f));

            var panelInstance = InstantiatePanel(panelPrefab, canvas.transform);
            var saveLoadInstance = InstantiatePanel(saveLoadPrefab, canvas.transform);
            var upgradePanel = BuildUpgradePanelObject(canvas.transform);

            var screen = canvas.gameObject.AddComponent<MainMenuScreen>();
            SetReference(screen, "moneyLabel", money);
            SetReference(screen, "dayLabel", dayLabel);
            SetReference(screen, "startButton", startButton);
            SetReference(screen, "shopButton", shopButton);
            SetReference(screen, "upgradeButton", upgradeButton);
            SetReference(screen, "saveLoadButton", saveLoadButton);
            SetReference(screen, "settingsButton", settingsButton);
            SetReference(screen, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
            SetReference(screen, "saveLoadPanel", saveLoadInstance.GetComponent<SaveLoadPanel>());
            SetReference(screen, "upgradePanel", upgradePanel);
        }

        private static void BuildGameScene(GameObject panelPrefab)
        {
            CreateCamera();
            CreateEventSystem();

            var sessionGo = new GameObject("BusinessSession");
            sessionGo.AddComponent<BusinessSession>();

            var canvas = CreateCanvas("Canvas");

            CreateBackground(canvas.transform, "game", BackgroundColor);

            // 全屏输入区：统一接收点击，再按指针所在区域分发（放在最底层）
            var inputCatcher = NewUiObject("InputCatcher", canvas.transform);
            inputCatcher.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Stretch(Rect(inputCatcher));
            var controller = inputCatcher.AddComponent<FruitInteractionController>();

            // 左：物品栏（占屏幕 1/4），其上方 1/5 为营业状态 + 设置按钮
            var inventoryRoot = NewUiObject("InventoryPanel", canvas.transform);
            Button settingsButton;
            TextMeshProUGUI statusLabel;
            var inventoryView = BuildInventoryPanel(inventoryRoot, out settingsButton, out statusLabel);

            // 右：出餐台（占屏幕 3/4）= 上方出餐口（顾客立绘 + 点单 + 耐心）+ 中间可拖动果盘 + 下方当日收入
            var serviceRoot = NewUiObject("ServiceAreaPanel", canvas.transform);
            var platterView = BuildServiceAreaPanel(serviceRoot, out var servingStation, out var fruitHintLabel);

            // 跟随鼠标的水果图标（位于物品栏/拼果盘之上）
            var dragLayer = NewUiObject("DragLayer", canvas.transform);
            Stretch(Rect(dragLayer));

            var dragIcon = NewUiObject("DragIcon", dragLayer.transform);
            var dragImage = dragIcon.AddComponent<Image>();
            dragImage.raycastTarget = false;
            Place(Rect(dragIcon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(FruitSize, FruitSize));

            var dragLabel = CreateLabel("NameLabel", dragIcon.transform, string.Empty, 38f, TextAlignmentOptions.Center);
            Stretch(Rect(dragLabel.gameObject));
            dragLabel.color = DragLabelColor;
            dragIcon.SetActive(false);

            var panelInstance = InstantiatePanel(panelPrefab, canvas.transform);

            SetReference(controller, "inventoryView", inventoryView);
            SetReference(controller, "platterView", platterView);
            SetReference(controller, "servingStation", servingStation);
            SetReference(controller, "dragIcon", Rect(dragIcon));
            SetReference(controller, "dragIconImage", dragImage);
            SetReference(controller, "dragIconLabel", dragLabel);
            SetReference(controller, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
            SetReference(controller, "hintLabel", fruitHintLabel);

            var screen = canvas.gameObject.AddComponent<GameScreen>();
            SetReference(screen, "settingsButton", settingsButton);
            SetReference(screen, "statusLabel", statusLabel);
            SetReference(screen, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
            SetReference(screen, "fruitController", controller);
        }

        private static void BuildShopScene()
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            CreateBackground(canvas.transform, "shop", BackgroundColor);

            // 全屏输入区（放在最底层）
            var inputCatcher = NewUiObject("InputCatcher", canvas.transform);
            inputCatcher.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Stretch(Rect(inputCatcher));
            var controller = inputCatcher.AddComponent<ShopInteractionController>();

            // 左：果摊（对齐背景左侧深色大面板）
            var stallRoot = NewUiObject("StallPanel", canvas.transform);
            Anchor(Rect(stallRoot), new Vector2(0.015f, 0.038f), new Vector2(0.475f, 0.860f));
            var stallView = BuildShopPanel(stallRoot, "果摊子", 69f);

            // 右：购物车（对齐背景右上木质货架）
            var cartRoot = NewUiObject("CartPanel", canvas.transform);
            Anchor(Rect(cartRoot), new Vector2(0.492f, 0.412f), new Vector2(0.994f, 0.860f));
            var cartView = BuildShopPanel(cartRoot, "购物车", -33f);

            // 右下纸片：列竖式（金钱 - 所需金钱 = 余额；减号与横线由背景图提供）
            // 三个数字右对齐并共用同一条右边线（x = 0.9402）
            var moneyLabel = CreateLabel("MoneyValueLabel", canvas.transform, "￥0", 44f, TextAlignmentOptions.Right);
            moneyLabel.color = PaperTextColor;
            moneyLabel.fontStyle = FontStyles.Bold;
            Place(Rect(moneyLabel.gameObject), new Vector2(0.9402f, 0.2935f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(560f, 64f));

            var costLabel = CreateLabel("CostValueLabel", canvas.transform, "￥0", 44f, TextAlignmentOptions.Right);
            costLabel.color = PaperTextColor;
            costLabel.fontStyle = FontStyles.Bold;
            Place(Rect(costLabel.gameObject), new Vector2(0.9402f, 0.2484f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(560f, 64f));

            var balanceLabel = CreateLabel("BalanceValueLabel", canvas.transform, "￥0", 44f, TextAlignmentOptions.Right);
            balanceLabel.color = PaperTextColor;
            balanceLabel.fontStyle = FontStyles.Bold;
            Place(Rect(balanceLabel.gameObject), new Vector2(0.9402f, 0.1590f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(560f, 64f));

            // 左侧深色面板底部：返回 / 确认结算 / 下一天
            var hintLabel = CreateLabel("HintLabel", stallRoot.transform, string.Empty, 24f, TextAlignmentOptions.Center);
            hintLabel.color = MutedTextColor;
            Place(Rect(hintLabel.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 178f), new Vector2(840f, 44f));

            var backButton = CreateButton("BackButton", stallRoot.transform, "返回", NeutralColor, new Vector2(210f, 88f), 30f);
            Place(Rect(backButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-302f, 58f), new Vector2(210f, 88f));

            var checkoutButton = CreateButton("CheckoutButton", stallRoot.transform, "确认结算(运费20)", PrimaryColor, new Vector2(330f, 88f), 28f);
            Place(Rect(checkoutButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-10f, 58f), new Vector2(330f, 88f));

            var nextDayButton = CreateButton("NextDayButton", stallRoot.transform, "下一天", NeutralColor, new Vector2(230f, 88f), 30f);
            Place(Rect(nextDayButton.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(292f, 58f), new Vector2(230f, 88f));

            // 跟随鼠标的水果图标
            var dragLayer = NewUiObject("DragLayer", canvas.transform);
            Stretch(Rect(dragLayer));

            var dragIcon = NewUiObject("DragIcon", dragLayer.transform);
            var dragImage = dragIcon.AddComponent<Image>();
            dragImage.raycastTarget = false;
            Place(Rect(dragIcon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShopSlotWidth * 0.8f, ShopSlotWidth * 0.8f));

            var dragLabel = CreateLabel("NameLabel", dragIcon.transform, string.Empty, 34f, TextAlignmentOptions.Center);
            Stretch(Rect(dragLabel.gameObject));
            dragLabel.color = DragLabelColor;
            dragIcon.SetActive(false);

            SetReference(controller, "stallView", stallView);
            SetReference(controller, "cartView", cartView);
            SetReference(controller, "dragIcon", Rect(dragIcon));
            SetReference(controller, "dragIconImage", dragImage);
            SetReference(controller, "dragIconLabel", dragLabel);

            var screen = canvas.gameObject.AddComponent<ShopScreen>();
            SetReference(screen, "stallView", stallView);
            SetReference(screen, "cartView", cartView);
            SetReference(screen, "moneyLabel", moneyLabel);
            SetReference(screen, "costLabel", costLabel);
            SetReference(screen, "balanceLabel", balanceLabel);
            SetReference(screen, "hintLabel", hintLabel);
            SetReference(screen, "backButton", backButton);
            SetReference(screen, "checkoutButton", checkoutButton);
            SetReference(screen, "nextDayButton", nextDayButton);

            SetReference(controller, "shopScreen", screen);
        }

        private static void BuildSettlementScene()
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            var backdrop = NewUiObject("Backdrop", canvas.transform);
            var backdropImage = backdrop.AddComponent<Image>();
            backdropImage.sprite = LoadBackgroundSprite("settlement");
            backdropImage.preserveAspect = false;
            backdropImage.color = backdropImage.sprite != null ? Color.white : BackgroundColor;
            backdropImage.raycastTarget = false;
            Stretch(Rect(backdrop));

            // 结算背景为浅色木板，文字统一用深棕，保证可读（区别于其它场景的深底浅字）
            var title = CreateLabel("TitleLabel", canvas.transform, "第 1 天结算", 68f, TextAlignmentOptions.Center);
            title.color = PaperTextColor;
            Place(Rect(title.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1000f, 100f));

            var incomeTitle = CreateLabel("IncomeTitleLabel", canvas.transform, "当日收入", 36f, TextAlignmentOptions.Right);
            incomeTitle.color = PaperMutedColor;
            Place(Rect(incomeTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 80f), new Vector2(320f, 60f));

            var incomeValue = CreateLabel("IncomeValueLabel", canvas.transform, "￥0", 56f, TextAlignmentOptions.Left);
            incomeValue.color = PaperTextColor;
            Place(Rect(incomeValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 80f), new Vector2(420f, 70f));

            var expenseTitle = CreateLabel("ExpenseTitleLabel", canvas.transform, "当日支出", 36f, TextAlignmentOptions.Right);
            expenseTitle.color = PaperMutedColor;
            Place(Rect(expenseTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, -20f), new Vector2(320f, 60f));

            var expenseValue = CreateLabel("ExpenseValueLabel", canvas.transform, "￥0", 56f, TextAlignmentOptions.Left);
            expenseValue.color = PaperTextColor;
            Place(Rect(expenseValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -20f), new Vector2(420f, 70f));

            var hint = CreateLabel("HintLabel", canvas.transform, "按任意键进入下一天", 32f, TextAlignmentOptions.Center);
            hint.color = PaperMutedColor;
            Place(Rect(hint.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(1000f, 60f));

            var screen = canvas.gameObject.AddComponent<SettlementScreen>();
            SetReference(screen, "titleLabel", title);
            SetReference(screen, "incomeLabel", incomeValue);
            SetReference(screen, "expenseLabel", expenseValue);
            SetReference(screen, "hintLabel", hint);
        }

        /// <summary>
        /// 构建通关场景：背景与结算场景一致（浅色木板），展示本轮游玩的三项统计
        /// （持有最多的金钱 / 接待顾客数 / 卖出水果数），并提供返回封面按钮。
        /// </summary>
        private static void BuildClearScene()
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            var backdrop = NewUiObject("Backdrop", canvas.transform);
            var backdropImage = backdrop.AddComponent<Image>();
            backdropImage.sprite = LoadBackgroundSprite("settlement");
            backdropImage.preserveAspect = false;
            backdropImage.color = backdropImage.sprite != null ? Color.white : BackgroundColor;
            backdropImage.raycastTarget = false;
            Stretch(Rect(backdrop));

            // 通关背景沿用结算场景的浅色木板，文字统一用深棕。
            var title = CreateLabel("TitleLabel", canvas.transform, "恭喜通关", 76f, TextAlignmentOptions.Center);
            title.color = PaperTextColor;
            Place(Rect(title.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1000f, 110f));

            var subtitle = CreateLabel("SubtitleLabel", canvas.transform, "第 10 天达成，本次经营统计如下", 32f, TextAlignmentOptions.Center);
            subtitle.color = PaperMutedColor;
            Place(Rect(subtitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 208f), new Vector2(1000f, 56f));

            var maxMoneyTitle = CreateLabel("MaxMoneyTitleLabel", canvas.transform, "持有最多的金钱", 36f, TextAlignmentOptions.Right);
            maxMoneyTitle.color = PaperMutedColor;
            Place(Rect(maxMoneyTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 110f), new Vector2(400f, 60f));

            var maxMoneyValue = CreateLabel("MaxMoneyValueLabel", canvas.transform, "￥0", 56f, TextAlignmentOptions.Left);
            maxMoneyValue.color = PaperTextColor;
            Place(Rect(maxMoneyValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 110f), new Vector2(460f, 70f));

            var servedTitle = CreateLabel("ServedTitleLabel", canvas.transform, "接待顾客", 36f, TextAlignmentOptions.Right);
            servedTitle.color = PaperMutedColor;
            Place(Rect(servedTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 10f), new Vector2(400f, 60f));

            var servedValue = CreateLabel("ServedValueLabel", canvas.transform, "0 位", 56f, TextAlignmentOptions.Left);
            servedValue.color = PaperTextColor;
            Place(Rect(servedValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 10f), new Vector2(460f, 70f));

            var soldTitle = CreateLabel("SoldTitleLabel", canvas.transform, "卖出水果", 36f, TextAlignmentOptions.Right);
            soldTitle.color = PaperMutedColor;
            Place(Rect(soldTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, -90f), new Vector2(400f, 60f));

            var soldValue = CreateLabel("SoldValueLabel", canvas.transform, "0 个", 56f, TextAlignmentOptions.Left);
            soldValue.color = PaperTextColor;
            Place(Rect(soldValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -90f), new Vector2(460f, 70f));

            var hint = CreateLabel("HintLabel", canvas.transform, "自动存档位（存档位 1）已清除", 28f, TextAlignmentOptions.Center);
            hint.color = PaperMutedColor;
            Place(Rect(hint.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1000f, 50f));

            var backButton = CreateButton("BackButton", canvas.transform, "返回封面", PrimaryColor, new Vector2(360f, 92f), 38f);
            Place(Rect(backButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), new Vector2(360f, 92f));

            var screen = canvas.gameObject.AddComponent<ClearScreen>();
            SetReference(screen, "titleLabel", title);
            SetReference(screen, "maxMoneyLabel", maxMoneyValue);
            SetReference(screen, "servedCustomersLabel", servedValue);
            SetReference(screen, "soldFruitsLabel", soldValue);
            SetReference(screen, "backButton", backButton);
        }

        // ------------------------------------------------------- 物品栏 / 出餐台

        /// <summary>
        /// 构建左侧物品栏：上方 1/5 为营业状态 + 设置按钮，下方为物品栏标题与水果格子。
        /// 格子按 3 列 × 4 行排布，整体对齐背景左侧的 4 层木架（每层 3 个水果）。
        /// </summary>
        private static InventoryView BuildInventoryPanel(GameObject root, out Button settingsButton, out TextMeshProUGUI statusLabel)
        {
            var background = root.AddComponent<Image>();
            background.color = WithAlpha(InventoryColor, GameOverlayAlpha);
            background.raycastTarget = false;

            Anchor(Rect(root), new Vector2(0f, 0f), new Vector2(0.25f, 1f));

            // 上 1/5：营业状态 + 设置按钮
            var hud = NewUiObject("HudPanel", root.transform);
            var hudImage = hud.AddComponent<Image>();
            hudImage.color = WithAlpha(PanelColor, GameHudAlpha);
            hudImage.raycastTarget = false;
            Anchor(Rect(hud), new Vector2(0f, 1f - InventoryHudRatio), new Vector2(1f, 1f));

            statusLabel = CreateLabel("StatusLabel", hud.transform, "营业中", 32f, TextAlignmentOptions.Center);
            Place(Rect(statusLabel.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(420f, 48f));

            settingsButton = CreateButton("SettingsButton", hud.transform, "设置", NeutralColor, new Vector2(300f, 66f), 30f);
            Place(Rect(settingsButton.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(300f, 66f));

            // 网格顶部的标题（避开第一层木架上的水果）
            var title = CreateLabel("TitleLabel", root.transform, "物品栏", 28f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(InventoryGridAnchorX, InventoryGridAnchorY), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(400f, 40f));

            // 3 列 × 4 行：列距 24、行距 77（行距与背景木架间距一致，让每行水果落在木架面上）
            var slotContainer = NewUiObject("SlotContainer", root.transform);
            Place(Rect(slotContainer), new Vector2(InventoryGridAnchorX, InventoryGridAnchorY), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(468f, 791f));

            var layout = slotContainer.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(InventorySlotSize, InventorySlotSize);
            layout.spacing = new Vector2(InventorySlotSpacing, InventoryRowSpacing);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.UpperCenter;

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                CreateInventorySlot(slotContainer.transform, fruits[i].Id, InventorySlotSize);
            }

            var view = root.AddComponent<InventoryView>();
            SetReference(view, "slotContainer", Rect(slotContainer));
            return view;
        }

        private static void CreateInventorySlot(Transform parent, string fruitId, float size)
        {
            var slot = NewUiObject("Slot_" + fruitId, parent);
            Rect(slot).sizeDelta = new Vector2(size, size);

            var icon = slot.AddComponent<Image>();
            var sprite = LoadFruitSprite(fruitId);
            icon.sprite = sprite;
            icon.preserveAspect = sprite != null;
            icon.color = sprite != null ? Color.white : NeutralColor;
            icon.raycastTarget = false;

            var nameLabel = CreateLabel("NameLabel", slot.transform, string.Empty, 28f, TextAlignmentOptions.Center);
            Place(Rect(nameLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(size - 10f, 40f));
            nameLabel.color = DragLabelColor;
            nameLabel.fontStyle = FontStyles.Bold;

            var countLabel = CreateLabel("CountLabel", slot.transform, "0", 28f, TextAlignmentOptions.BottomRight);
            Place(Rect(countLabel.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(64f, 36f));
            countLabel.color = TextColor;
            countLabel.fontStyle = FontStyles.Bold;

            var slotView = slot.AddComponent<InventorySlotView>();
            SetReference(slotView, "icon", icon);
            SetReference(slotView, "nameLabel", nameLabel);
            SetReference(slotView, "countLabel", countLabel);
        }

        /// <summary>按水果标识加载精灵图；资源缺失时返回 null（界面回退为色块）。</summary>
        private static Sprite LoadFruitSprite(string fruitId)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/fruit/" + fruitId + ".png");
        }

        /// <summary>
        /// 顾客立绘顺序（下标 = 种类 × 2 + 性别）：小孩 / 青年 / 老人 / 深肤色，各男、女。
        /// 与 <see cref="CustomerDefinition.PortraitIndex"/> 对应。
        /// </summary>
        private static readonly string[] CustomerPortraitKeys =
        {
            "small_boy", "small_girl",
            "middle_boy", "middle_girl",
            "old_boy", "old_girl",
            "dark_boy", "dark_girl",
        };

        /// <summary>
        /// 加载全部顾客立绘帧：8 张立绘 × 每张 <see cref="CustomerView.FramesPerPortrait"/> 帧，
        /// 排列为「立绘下标 × 每张帧数 + 帧序号」的扁平数组；缺帧的位置为 null（界面回退占位色）。
        /// </summary>
        private static Sprite[] LoadCustomerFrames()
        {
            int per = CustomerView.FramesPerPortrait;
            var frames = new Sprite[CustomerPortraitKeys.Length * per];
            for (int i = 0; i < CustomerPortraitKeys.Length; i++)
            {
                string path = "Assets/Art/Sprites/customer/" + CustomerPortraitKeys[i] + ".png";
                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (int f = 0; f < per; f++)
                {
                    frames[i * per + f] = FindSprite(assets, CustomerPortraitKeys[i] + "_" + f);
                }
            }

            return frames;
        }

        /// <summary>在资源集合中按名查找精灵；找不到返回 null。</summary>
        private static Sprite FindSprite(Object[] assets, string name)
        {
            for (int i = 0; i < assets.Length; i++)
            {
                var sprite = assets[i] as Sprite;
                if (sprite != null && sprite.name == name)
                {
                    return sprite;
                }
            }

            return null;
        }

        /// <summary>
        /// 构建右侧 3/4 出餐台：上方 1/5 出餐口（顾客立绘 + 点单 + 耐心倒计时）、
        /// 下方 1/5 当日收入、中间为可拖动的果盘。
        /// </summary>
        private static PlatterView BuildServiceAreaPanel(GameObject root, out ServingStationView servingStation, out TextMeshProUGUI fruitHintLabel)
        {
            var background = root.AddComponent<Image>();
            background.color = WithAlpha(PlatterColor, GameOverlayAlpha);
            background.raycastTarget = false;

            Anchor(Rect(root), new Vector2(0.25f, 0f), new Vector2(1f, 1f));

            // 上 1/5：出餐口（顾客立绘 + 点单对话 + 耐心倒计时）
            var hatch = NewUiObject("ServingHatch", root.transform);
            var hatchImage = hatch.AddComponent<Image>();
            hatchImage.color = WithAlpha(ServingHatchColor, GameHatchAlpha);
            hatchImage.raycastTarget = false;
            Anchor(Rect(hatch), new Vector2(0f, 1f - ServingHatchRatio), new Vector2(1f, 1f));

            var customerView = hatch.AddComponent<CustomerView>();

            var portrait = NewUiObject("Portrait", hatch.transform);
            var portraitImage = portrait.AddComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.color = NeutralColor;
            portraitImage.raycastTarget = false;
            Place(Rect(portrait), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(240f, 138f));

            var customerName = CreateLabel("NameLabel", hatch.transform, string.Empty, 28f, TextAlignmentOptions.Left);
            customerName.color = MutedTextColor;
            Place(Rect(customerName.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300f, -12f), new Vector2(600f, 36f));

            var dialogue = CreateLabel("DialogueLabel", hatch.transform, string.Empty, 38f, TextAlignmentOptions.Left);
            Place(Rect(dialogue.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300f, -52f), new Vector2(1000f, 48f));

            var patienceBar = NewUiObject("PatienceBar", hatch.transform);
            var patienceBarImage = patienceBar.AddComponent<Image>();
            patienceBarImage.color = new Color(0f, 0f, 0f, 0.35f);
            patienceBarImage.raycastTarget = false;
            Place(Rect(patienceBar), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300f, -112f), new Vector2(420f, 22f));

            var patienceFill = NewUiObject("Fill", patienceBar.transform);
            var patienceFillImage = patienceFill.AddComponent<Image>();
            patienceFillImage.color = new Color(0.29f, 0.62f, 0.42f, 1f);
            patienceFillImage.raycastTarget = false;
            patienceFillImage.type = Image.Type.Filled;
            patienceFillImage.fillMethod = Image.FillMethod.Horizontal;
            patienceFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            patienceFillImage.fillAmount = 1f;
            Stretch(Rect(patienceFill));

            var patienceLabel = CreateLabel("PatienceLabel", hatch.transform, string.Empty, 28f, TextAlignmentOptions.Left);
            patienceLabel.color = MutedTextColor;
            Place(Rect(patienceLabel.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(736f, -108f), new Vector2(140f, 32f));

            // 反馈行（满足 / 未满足 / 超时 / 今日接待完）
            var feedbackLabel = CreateLabel("HintLabel", hatch.transform, string.Empty, 30f, TextAlignmentOptions.Center);
            feedbackLabel.color = MutedTextColor;
            Place(Rect(feedbackLabel.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1300f, 40f));

            SetReference(customerView, "portrait", portraitImage);
            SetReference(customerView, "nameLabel", customerName);
            SetReference(customerView, "dialogueLabel", dialogue);
            SetReference(customerView, "patienceFill", patienceFillImage);
            SetReference(customerView, "patienceLabel", patienceLabel);
            SetReference(customerView, "hintLabel", feedbackLabel);
            SetObjectArray(customerView, "frames", LoadCustomerFrames());

            // 下 1/5：当日收入
            var revenue = NewUiObject("RevenuePanel", root.transform);
            var revenueImage = revenue.AddComponent<Image>();
            revenueImage.color = WithAlpha(RevenueColor, GameHatchAlpha);
            revenueImage.raycastTarget = false;
            Anchor(Rect(revenue), Vector2.zero, new Vector2(1f, RevenueStripRatio));

            var revenueTitle = CreateLabel("TitleLabel", revenue.transform, "当日收入", 34f, TextAlignmentOptions.Center);
            revenueTitle.color = MutedTextColor;
            Place(Rect(revenueTitle.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 44f));

            var revenueLabel = CreateLabel("ValueLabel", revenue.transform, "￥0", 68f, TextAlignmentOptions.Center);
            revenueLabel.fontStyle = FontStyles.Bold;
            Place(Rect(revenueLabel.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(600f, 90f));

            // 中间：可拖动果盘（排最后，拖动时显示在出餐口/收入条之上）
            var plate = NewUiObject("Plate", root.transform);
            var plateImage = plate.AddComponent<Image>();
            var plateSprite = LoadUiSprite("basket");
            plateImage.sprite = plateSprite;
            plateImage.preserveAspect = plateSprite != null;
            plateImage.color = plateSprite != null ? Color.white : WithAlpha(PlateColor, GamePlateAlpha);
            plateImage.raycastTarget = false;
            Place(Rect(plate), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PlateWidth, PlateHeight));

            // 果盘右侧：常驻容量提示 + 放不下时的短暂提示
            var capacityLabel = CreateLabel("CapacityLabel", root.transform, "果盘 0/9 格", 30f, TextAlignmentOptions.Right);
            capacityLabel.color = TextColor;
            Place(Rect(capacityLabel.gameObject), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 56f), new Vector2(320f, 44f));

            fruitHintLabel = CreateLabel("FruitHintLabel", root.transform, string.Empty, 28f, TextAlignmentOptions.Right);
            fruitHintLabel.color = new Color(0.92f, 0.72f, 0.36f, 1f);
            Place(Rect(fruitHintLabel.gameObject), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 6f), new Vector2(320f, 44f));

            var view = root.AddComponent<PlatterView>();
            SetReference(view, "plateRect", Rect(plate));
            SetReference(view, "fruitFont", fontAsset);
            SetReference(view, "capacityLabel", capacityLabel);

            servingStation = root.AddComponent<ServingStationView>();
            SetReference(servingStation, "hatchRect", Rect(hatch));
            SetReference(servingStation, "hatchImage", hatchImage);
            SetColor(servingStation, "normalColor", WithAlpha(ServingHatchColor, GameHatchAlpha));
            SetColor(servingStation, "readyColor", WithAlpha(ServingHatchReadyColor, 0.75f));
            SetReference(servingStation, "platterView", view);
            SetReference(servingStation, "customerView", customerView);
            SetReference(servingStation, "revenueLabel", revenueLabel);

            return view;
        }

        // ------------------------------------------------------------ 商店区域

        /// <summary>
        /// 构建商店中的一个区域（果摊 / 购物车）：标题 + 5 列 × 2 行的水果格子。
        /// 区域底板由背景图提供，格子使用 物品栏格子 底图（果摊 / 购物车共用）。
        /// </summary>
        private static ShopPanelView BuildShopPanel(GameObject root, string title, float gridOffsetY)
        {
            var titleLabel = CreateLabel("TitleLabel", root.transform, title, 42f, TextAlignmentOptions.Center);
            Place(Rect(titleLabel.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(520f, 66f));

            var slotContainer = NewUiObject("SlotContainer", root.transform);
            Place(Rect(slotContainer), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, gridOffsetY), new Vector2(857f, 368f));

            var layout = slotContainer.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(ShopSlotWidth, ShopSlotHeight);
            layout.spacing = new Vector2(ShopSlotSpacing, ShopSlotSpacing);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.MiddleCenter;

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                CreateShopSlot(slotContainer.transform, fruits[i].Id);
            }

            var view = root.AddComponent<ShopPanelView>();
            SetReference(view, "slotContainer", Rect(slotContainer));
            return view;
        }

        private static void CreateShopSlot(Transform parent, string fruitId)
        {
            var slot = NewUiObject("Slot_" + fruitId, parent);
            Rect(slot).sizeDelta = new Vector2(ShopSlotWidth, ShopSlotHeight);

            // 格子底图（物品栏格子）；缺图时回退纯色块
            var frame = slot.AddComponent<Image>();
            var frameSprite = LoadUiSprite("slot_cell");
            frame.sprite = frameSprite;
            frame.preserveAspect = true;
            frame.color = frameSprite != null ? Color.white : NeutralColor;
            frame.raycastTarget = false;

            // 水果图标：营业场景已经用过的水果贴图，摆进格子中央
            var iconGo = NewUiObject("Icon", slot.transform);
            var icon = iconGo.AddComponent<Image>();
            var fruitSprite = LoadFruitSprite(fruitId);
            icon.sprite = fruitSprite;
            icon.preserveAspect = true;
            icon.color = fruitSprite != null ? Color.white : NeutralColor;
            icon.raycastTarget = false;
            Place(Rect(iconGo), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, ShopSlotHeight * 0.06f), new Vector2(ShopSlotWidth * 0.72f, ShopSlotHeight * 0.68f));

            var nameLabel = CreateLabel("NameLabel", slot.transform, string.Empty, 24f, TextAlignmentOptions.Center);
            Place(Rect(nameLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(ShopSlotWidth - 12f, 34f));
            nameLabel.color = DragLabelColor;
            nameLabel.fontStyle = FontStyles.Bold;

            var valueLabel = CreateLabel("ValueLabel", slot.transform, string.Empty, 24f, TextAlignmentOptions.Center);
            Place(Rect(valueLabel.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, ShopSlotHeight * 0.03f), new Vector2(ShopSlotWidth - 12f, 32f));
            valueLabel.color = TextColor;
            valueLabel.fontStyle = FontStyles.Bold;

            var slotView = slot.AddComponent<ShopSlotView>();
            SetReference(slotView, "icon", icon);
            SetReference(slotView, "nameLabel", nameLabel);
            SetReference(slotView, "valueLabel", valueLabel);
        }

        // ------------------------------------------------------------ 设置面板

        private static GameObject BuildSettingsPanelObject()
        {
            var root = NewUiObject("SettingsPanel", null);
            Stretch(Rect(root));

            var dim = NewUiObject("Dim", root.transform);
            dim.AddComponent<Image>().color = DimColor;
            Stretch(Rect(dim));

            // 竖版纸质背景板（1411 × 1585，按同比例摆放窗口）
            var window = NewUiObject("Window", root.transform);
            var windowImage = window.AddComponent<Image>();
            var windowSprite = LoadUiSprite("settings_paper");
            windowImage.sprite = windowSprite;
            windowImage.preserveAspect = false;
            windowImage.color = windowSprite != null ? Color.white : PanelColor;
            Place(Rect(window), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 720f));

            var title = CreateLabel("TitleLabel", window.transform, "游戏设置", 46f, TextAlignmentOptions.Center);
            title.color = SettingsTextColor;
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60f, -60f), new Vector2(500f, 70f));

            var closeButton = CreateButton("CloseButton", window.transform, "关闭", NeutralColor, new Vector2(120f, 56f), 26f, SettingsTextColor);
            Place(Rect(closeButton.gameObject), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-52f, -62f), new Vector2(120f, 56f));

            var bgmLabel = CreateLabel("BgmLabel", window.transform, "BGM 音量", 34f, TextAlignmentOptions.Center);
            bgmLabel.color = SettingsTextColor;
            Place(Rect(bgmLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(500f, 56f));

            var bgmSlider = CreateSlider("BgmSlider", window.transform, new Vector2(480f, 40f));
            Place(Rect(bgmSlider.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(480f, 40f));

            var bgmValue = CreateLabel("BgmValueLabel", window.transform, "80%", 32f, TextAlignmentOptions.Center);
            bgmValue.color = SettingsTextColor;
            Place(Rect(bgmValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 54f), new Vector2(300f, 50f));

            var sfxLabel = CreateLabel("SfxLabel", window.transform, "音效音量", 34f, TextAlignmentOptions.Center);
            sfxLabel.color = SettingsTextColor;
            Place(Rect(sfxLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(500f, 56f));

            var sfxSlider = CreateSlider("SfxSlider", window.transform, new Vector2(480f, 40f));
            Place(Rect(sfxSlider.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(480f, 40f));

            var sfxValue = CreateLabel("SfxValueLabel", window.transform, "80%", 32f, TextAlignmentOptions.Center);
            sfxValue.color = SettingsTextColor;
            Place(Rect(sfxValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -126f), new Vector2(300f, 50f));

            var actionButton = CreateButton("ActionButton", window.transform, "退出游戏", PrimaryColor, new Vector2(320f, 86f), 36f, SettingsTextColor);
            Place(Rect(actionButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(320f, 86f));

            var panel = root.AddComponent<SettingsPanel>();
            SetReference(panel, "bgmSlider", bgmSlider);
            SetReference(panel, "bgmValueLabel", bgmValue);
            SetReference(panel, "sfxSlider", sfxSlider);
            SetReference(panel, "sfxValueLabel", sfxValue);
            SetReference(panel, "actionButton", actionButton);
            SetReference(panel, "actionLabel", actionButton.GetComponentInChildren<TextMeshProUGUI>());
            SetReference(panel, "closeButton", closeButton);

            return root;
        }

        private static GameObject BuildSaveLoadPanelObject()
        {
            var root = NewUiObject("SaveLoadPanel", null);
            Stretch(Rect(root));

            var dim = NewUiObject("Dim", root.transform);
            dim.AddComponent<Image>().color = DimColor;
            Stretch(Rect(dim));

            // 存档界面不铺底板，直接以纸签 + 图标呈现（Dim 仍保留以承接点击）。
            var window = NewUiObject("Window", root.transform);
            Place(Rect(window), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280f, 800f));

            var title = CreateLabel("TitleLabel", window.transform, "存档读档", 48f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(600f, 72f));

            var backButton = CreateIconButton("BackButton", window.transform, "icon_back", "返回", new Vector2(96f, 96f));
            Place(Rect(backButton.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -30f), new Vector2(96f, 96f));

            var hint = CreateLabel("HintLabel", window.transform, string.Empty, 28f, TextAlignmentOptions.Center);
            hint.color = MutedTextColor;
            Place(Rect(hint.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1160f, 50f));

            var slots = new SaveSlotView[SaveSystem.SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                float rowY = -140f - i * (SaveSlotRowHeight + SaveSlotRowSpacing);
                slots[i] = CreateSaveSlotRow(window.transform, i, rowY);
            }

            // 确认弹窗（叠在窗口之上）：底板为木纹板，文案用黑字
            var confirmRoot = NewUiObject("ConfirmRoot", root.transform);
            Stretch(Rect(confirmRoot));

            var confirmDim = NewUiObject("Dim", confirmRoot.transform);
            confirmDim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            Stretch(Rect(confirmDim));

            var confirmWindow = NewUiObject("Window", confirmRoot.transform);
            var confirmImage = confirmWindow.AddComponent<Image>();
            var boardSprite = LoadUiSprite("confirm_board");
            confirmImage.sprite = boardSprite;
            confirmImage.preserveAspect = false;
            confirmImage.color = boardSprite != null ? Color.white : PanelColor;
            // 木纹板 1413 × 844（约 1.674:1），窗口按同比例摆放
            Place(Rect(confirmWindow), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 478f));

            var confirmLabel = CreateLabel("MessageLabel", confirmWindow.transform, string.Empty, 34f, TextAlignmentOptions.Center);
            confirmLabel.color = SettingsTextColor;
            Place(Rect(confirmLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 66f), new Vector2(720f, 150f));

            var yesButton = CreateButton("YesButton", confirmWindow.transform, "确认", PrimaryColor, new Vector2(220f, 80f), 34f);
            Place(Rect(yesButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130f, -112f), new Vector2(220f, 80f));

            var noButton = CreateButton("NoButton", confirmWindow.transform, "取消", NeutralColor, new Vector2(220f, 80f), 34f);
            Place(Rect(noButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, -112f), new Vector2(220f, 80f));

            confirmRoot.SetActive(false);

            var panel = root.AddComponent<SaveLoadPanel>();
            SetObjectArray(panel, "slots", slots);
            SetReference(panel, "backButton", backButton);
            SetReference(panel, "hintLabel", hint);
            SetReference(panel, "confirmRoot", confirmRoot);
            SetReference(panel, "confirmLabel", confirmLabel);
            SetReference(panel, "confirmYesButton", yesButton);
            SetReference(panel, "confirmNoButton", noButton);

            return root;
        }

        /// <summary>构建主菜单的「店铺升级」确认弹窗（木纹板 + 文案 + 确认 / 取消），初始隐藏。</summary>
        private static UpgradePanel BuildUpgradePanelObject(Transform parent)
        {
            var root = NewUiObject("UpgradePanel", parent);
            Stretch(Rect(root));

            var dim = NewUiObject("Dim", root.transform);
            dim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            Stretch(Rect(dim));

            var window = NewUiObject("Window", root.transform);
            var windowImage = window.AddComponent<Image>();
            var boardSprite = LoadUiSprite("confirm_board");
            windowImage.sprite = boardSprite;
            windowImage.preserveAspect = false;
            windowImage.color = boardSprite != null ? Color.white : PanelColor;
            Place(Rect(window), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 478f));

            var message = CreateLabel("MessageLabel", window.transform, string.Empty, 32f, TextAlignmentOptions.Center);
            message.color = SettingsTextColor;
            Place(Rect(message.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 66f), new Vector2(720f, 170f));

            var confirmButton = CreateButton("ConfirmButton", window.transform, "确认升级", PrimaryColor, new Vector2(240f, 80f), 32f);
            Place(Rect(confirmButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130f, -112f), new Vector2(240f, 80f));

            var cancelButton = CreateButton("CancelButton", window.transform, "取消", NeutralColor, new Vector2(200f, 80f), 32f);
            Place(Rect(cancelButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140f, -112f), new Vector2(200f, 80f));

            var panel = root.AddComponent<UpgradePanel>();
            SetReference(panel, "messageLabel", message);
            SetReference(panel, "confirmButton", confirmButton);
            SetReference(panel, "cancelButton", cancelButton);

            root.SetActive(false);
            return panel;
        }

        private static SaveSlotView CreateSaveSlotRow(Transform parent, int index, float topY)
        {
            var row = NewUiObject("Slot_" + index, parent);
            var background = row.AddComponent<Image>();
            var paper = LoadUiSprite("save_paper");
            background.sprite = paper;
            background.preserveAspect = false;
            background.color = paper != null ? Color.white : PlateColor;

            var button = row.AddComponent<Button>();
            button.targetGraphic = background;
            row.AddComponent<ButtonClickSfx>();

            Place(Rect(row), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topY), new Vector2(1160f, SaveSlotRowHeight));

            var title = CreateLabel("TitleLabel", row.transform, "空存档位", 34f, TextAlignmentOptions.Left);
            title.color = PaperTextColor;
            Place(Rect(title.gameObject), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 26f), new Vector2(700f, 48f));

            var subtitle = CreateLabel("SubtitleLabel", row.transform, string.Empty, 28f, TextAlignmentOptions.Left);
            subtitle.color = PaperMutedColor;
            Place(Rect(subtitle.gameObject), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, -26f), new Vector2(700f, 40f));

            var deleteButton = CreateIconButton("DeleteButton", row.transform, "icon_delete", "删除", new Vector2(76f, 76f));
            Place(Rect(deleteButton.gameObject), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-112f, 0f), new Vector2(76f, 76f));

            var overwriteButton = CreateIconButton("OverwriteButton", row.transform, "icon_overwrite", "覆盖", new Vector2(76f, 76f));
            Place(Rect(overwriteButton.gameObject), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(76f, 76f));

            var view = row.AddComponent<SaveSlotView>();
            SetReference(view, "mainButton", button);
            SetReference(view, "titleLabel", title);
            SetReference(view, "subtitleLabel", subtitle);
            SetReference(view, "deleteButton", deleteButton);
            SetReference(view, "overwriteButton", overwriteButton);
            return view;
        }

        private static GameObject InstantiatePanel(GameObject panelPrefab, Transform parent, string name = null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, parent);
            if (!string.IsNullOrEmpty(name))
            {
                instance.name = name;
            }

            instance.SetActive(false);
            return instance;
        }

        // ------------------------------------------------------------ 场景基础

        private static void CreateCamera()
        {
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
        }

        /// <summary>在 Canvas 最底层铺一张全屏背景图；缺图时回退纯色底。</summary>
        private static void CreateBackground(Transform canvas, string spriteName, Color fallbackColor)
        {
            var go = NewUiObject("Background", canvas);
            var image = go.AddComponent<Image>();
            image.sprite = LoadBackgroundSprite(spriteName);
            image.preserveAspect = false;
            image.color = image.sprite != null ? Color.white : fallbackColor;
            image.raycastTarget = false;
            Stretch(Rect(go));
            Rect(go).SetAsFirstSibling();
        }

        /// <summary>按名称加载背景图精灵；资源缺失返回 null。</summary>
        private static Sprite LoadBackgroundSprite(string spriteName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/background/" + spriteName + ".png");
        }

        /// <summary>加载通用按钮底图精灵；资源缺失返回 null（回退纯色块）。</summary>
        private static Sprite LoadButtonSprite()
        {
            return LoadUiSprite("button");
        }

        /// <summary>按名称加载 UI 精灵（Assets/Art/Sprites/ui）；资源缺失返回 null。</summary>
        private static Sprite LoadUiSprite(string spriteName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/ui/" + spriteName + ".png");
        }

        /// <summary>返回同色但指定透明度的颜色。</summary>
        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static Canvas CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        // ------------------------------------------------------------ UI 工具

        private static GameObject NewUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            return go;
        }

        private static RectTransform Rect(GameObject go)
        {
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        private static TextMeshProUGUI CreateLabel(string name, Transform parent, string text, float fontSize, TextAlignmentOptions alignment)
        {
            var go = NewUiObject(name, parent);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = TextColor;
            label.raycastTarget = false;

            if (fontAsset != null)
            {
                label.font = fontAsset;
            }

            return label;
        }

        /// <summary>创建按钮；<paramref name="labelColor"/> 传入时覆盖文字颜色（默认沿用按钮底图配套的深棕色）。</summary>
        private static Button CreateButton(string name, Transform parent, string text, Color color, Vector2 size, float fontSize, Color? labelColor = null)
        {
            var go = NewUiObject(name, parent);
            var image = go.AddComponent<Image>();
            var sprite = LoadButtonSprite();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                // 底图圆角约 100px，直接用会因按钮高度小于圆角直径而被压成椭圆；
                // 用 pixelsPerUnitMultiplier 把 9 宫格边框缩到约 18px，保持圆角矩形观感。
                image.pixelsPerUnitMultiplier = ButtonCornerScale;
                image.color = Color.white;
            }
            else
            {
                image.color = color;
            }

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            go.AddComponent<ButtonClickSfx>();

            Rect(go).sizeDelta = size;

            var label = CreateLabel("Label", go.transform, text, fontSize, TextAlignmentOptions.Center);
            Stretch(Rect(label.gameObject));
            if (labelColor.HasValue)
            {
                label.color = labelColor.Value;
            }
            else if (sprite != null)
            {
                label.color = ButtonTextColor;
            }

            return button;
        }

        /// <summary>用 UI 精灵做图标按钮（不显示文字）；缺图时回退纯色块 + fallbackText。</summary>
        private static Button CreateIconButton(string name, Transform parent, string spriteName, string fallbackText, Vector2 size)
        {
            var go = NewUiObject(name, parent);
            var image = go.AddComponent<Image>();
            var sprite = LoadUiSprite(spriteName);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = sprite != null ? Color.white : NeutralColor;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            go.AddComponent<ButtonClickSfx>();

            Rect(go).sizeDelta = size;

            if (sprite == null)
            {
                var label = CreateLabel("Label", go.transform, fallbackText, 26f, TextAlignmentOptions.Center);
                Stretch(Rect(label.gameObject));
            }

            return button;
        }

        /// <summary>创建滑条（粉色系：浅粉轨道 / 粉色填充 / 深粉滑块）。</summary>
        private static Slider CreateSlider(string name, Transform parent, Vector2 size)
        {
            var go = NewUiObject(name, parent);
            var slider = go.AddComponent<Slider>();
            Rect(go).sizeDelta = size;

            var background = NewUiObject("Background", go.transform);
            background.AddComponent<Image>().color = SliderTrackColor;
            var backgroundRect = Rect(background);
            backgroundRect.anchorMin = new Vector2(0f, 0.4f);
            backgroundRect.anchorMax = new Vector2(1f, 0.6f);
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            var fill = NewUiObject("Fill", go.transform);
            fill.AddComponent<Image>().color = SliderFillColor;
            var fillRect = Rect(fill);
            fillRect.anchorMin = new Vector2(0f, 0.4f);
            fillRect.anchorMax = new Vector2(1f, 0.6f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var handle = NewUiObject("Handle", go.transform);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = SliderHandleColor;
            var handleRect = Rect(handle);
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(26f, 0f);

            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        // ------------------------------------------------------------ 其他工具

        private static void SetReference(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[WJ] 字段不存在：{target.GetType().Name}.{fieldName}");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(Object target, string fieldName, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[WJ] 数组字段不存在：{target.GetType().Name}.{fieldName}");
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string fieldName, Color value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[WJ] 字段不存在：{target.GetType().Name}.{fieldName}");
                return;
            }

            property.colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
            {
                return;
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
