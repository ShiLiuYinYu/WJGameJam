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
    /// 一键生成骨架资源：SettingsPanel 预制体 + Cover / MainMenu / Game / Shop / Settlement 场景，并写入 Build Settings。
    /// 该工具是可重复执行的「项目脚手架」，修改 UI 结构后重新执行即可覆盖重建。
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

        /// <summary>物品栏格子尺寸与间距（左侧 1/4 区域，两列布局）。</summary>
        private const float InventorySlotSize = 130f;
        private const float InventorySlotSpacing = 16f;

        /// <summary>商店格子尺寸与间距（果摊 / 购物车，5 列 2 行）。</summary>
        private const float ShopSlotSize = 150f;
        private const float ShopSlotSpacing = 18f;

        /// <summary>出餐口 / 当日收入条各占右侧 3/4 区域高度比例（上 1/5、下 1/5）。</summary>
        private const float ServingHatchRatio = 0.2f;
        private const float RevenueStripRatio = 0.2f;

        /// <summary>左侧物品栏上方 HUD（营业状态 + 设置按钮）占左 1/4 区域高度比例。</summary>
        private const float InventoryHudRatio = 0.2f;

        /// <summary>商店底部信息栏占屏幕高度比例。</summary>
        private const float BottomBarRatio = 0.18f;

        /// <summary>存档读档面板每个槽位行的高度与行间距。</summary>
        private const float SaveSlotRowHeight = 150f;
        private const float SaveSlotRowSpacing = 24f;

        private static TMP_FontAsset fontAsset;

        [MenuItem(WjSetupMenus.MenuRoot + "/3. 生成场景与预制体")]
        public static void BuildScenesAndPrefabs()
        {
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(WjSetupMenus.FontAssetPath);
            if (fontAsset == null)
            {
                Debug.LogWarning("[WJ] 未找到中文字体资源，UI 将回退到 TMP 默认字体（中文可能显示为方块）。");
            }

            EnsureFolder("Assets/Prefabs/UI");
            EnsureFolder("Assets/Scenes");

            EditorSceneManager.SaveOpenScenes();

            // 1) 生成设置面板预制体
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panelRoot = BuildSettingsPanelObject();
            var panelPrefab = PrefabUtility.SaveAsPrefabAsset(panelRoot, SettingsPanelPrefabPath);
            Object.DestroyImmediate(panelRoot);

            if (panelPrefab == null)
            {
                Debug.LogError("[WJ] 设置面板预制体生成失败，已中止。");
                return;
            }

            // 2) 生成存档读档面板预制体
            var saveLoadRoot = BuildSaveLoadPanelObject();
            var saveLoadPrefab = PrefabUtility.SaveAsPrefabAsset(saveLoadRoot, SaveLoadPanelPrefabPath);
            Object.DestroyImmediate(saveLoadRoot);

            if (saveLoadPrefab == null)
            {
                Debug.LogError("[WJ] 存档读档面板预制体生成失败，已中止。");
                return;
            }

            // 3) 封面场景（游戏启动入口）
            var coverScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildCoverScene(panelPrefab, saveLoadPrefab);
            EditorSceneManager.SaveScene(coverScene, CoverScenePath);

            // 4) 主菜单场景
            var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMainMenuScene(panelPrefab, saveLoadPrefab);
            EditorSceneManager.SaveScene(mainMenuScene, MainMenuScenePath);

            // 5) 营业场景
            var gameScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildGameScene(panelPrefab);
            EditorSceneManager.SaveScene(gameScene, GameScenePath);

            // 6) 商店场景
            var shopScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildShopScene();
            EditorSceneManager.SaveScene(shopScene, ShopScenePath);

            // 7) 结算场景
            var settlementScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSettlementScene();
            EditorSceneManager.SaveScene(settlementScene, SettlementScenePath);

            // 8) Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CoverScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
                new EditorBuildSettingsScene(ShopScenePath, true),
                new EditorBuildSettingsScene(SettlementScenePath, true),
            };

            EditorSceneManager.OpenScene(CoverScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WJ] 场景与预制体生成完成。");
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
            Place(Rect(startButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, -120f), new Vector2(420f, 104f));

            var loadButton = CreateButton("LoadButton", canvas.transform, "读取存档", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(loadButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, -234f), new Vector2(420f, 104f));

            var settingsButton = CreateButton("SettingsButton", canvas.transform, "游戏设置", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(settingsButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, -348f), new Vector2(420f, 104f));

            var quitButton = CreateButton("QuitButton", canvas.transform, "退出游戏", NeutralColor, new Vector2(420f, 104f), 40f);
            Place(Rect(quitButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, -462f), new Vector2(420f, 104f));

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

            var title = CreateLabel("TitleLabel", canvas.transform, "水果拼盘", 110f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1200f, 140f));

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

            // 右：出餐台（占屏幕 3/4）= 上方出餐口 + 中间可拖动果盘 + 下方当日收入
            var serviceRoot = NewUiObject("ServiceAreaPanel", canvas.transform);
            var platterView = BuildServiceAreaPanel(serviceRoot, out var servingStation);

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

            // 全屏输入区（放在最底层）
            var inputCatcher = NewUiObject("InputCatcher", canvas.transform);
            inputCatcher.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            Stretch(Rect(inputCatcher));
            var controller = inputCatcher.AddComponent<ShopInteractionController>();

            // 左：果摊
            var stallRoot = NewUiObject("StallPanel", canvas.transform);
            Anchor(Rect(stallRoot), new Vector2(0f, BottomBarRatio), new Vector2(0.5f, 1f));
            var stallView = BuildShopPanel(stallRoot, "果摊子", InventoryColor);

            // 右：购物车
            var cartRoot = NewUiObject("CartPanel", canvas.transform);
            Anchor(Rect(cartRoot), new Vector2(0.5f, BottomBarRatio), new Vector2(1f, 1f));
            var cartView = BuildShopPanel(cartRoot, "购物车", PlatterColor);

            // 底部信息栏：目前金钱 / 所需金钱 / 确认结算 / 下一天
            var bottomBar = NewUiObject("BottomBar", canvas.transform);
            bottomBar.AddComponent<Image>().color = PanelColor;
            Anchor(Rect(bottomBar), Vector2.zero, new Vector2(1f, BottomBarRatio));

            var hintLabel = CreateLabel("HintLabel", bottomBar.transform, string.Empty, 26f, TextAlignmentOptions.Center);
            hintLabel.color = MutedTextColor;
            Place(Rect(hintLabel.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(1100f, 40f));

            var moneyTitle = CreateLabel("MoneyTitleLabel", bottomBar.transform, "目前金钱", 30f, TextAlignmentOptions.Left);
            moneyTitle.color = MutedTextColor;
            Place(Rect(moneyTitle.gameObject), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 104f), new Vector2(240f, 40f));

            var moneyLabel = CreateLabel("MoneyValueLabel", bottomBar.transform, "￥0", 46f, TextAlignmentOptions.Left);
            Place(Rect(moneyLabel.gameObject), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(320f, 60f));

            var costTitle = CreateLabel("CostTitleLabel", bottomBar.transform, "所需金钱", 30f, TextAlignmentOptions.Left);
            costTitle.color = MutedTextColor;
            Place(Rect(costTitle.gameObject), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(430f, 104f), new Vector2(240f, 40f));

            var costLabel = CreateLabel("CostValueLabel", bottomBar.transform, "￥0", 46f, TextAlignmentOptions.Left);
            Place(Rect(costLabel.gameObject), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(430f, 40f), new Vector2(320f, 60f));

            var backButton = CreateButton("BackButton", bottomBar.transform, "返回", NeutralColor, new Vector2(220f, 104f), 34f);
            Place(Rect(backButton.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-880f, 45f), new Vector2(220f, 104f));

            var checkoutButton = CreateButton("CheckoutButton", bottomBar.transform, "确认结算(运费20)", PrimaryColor, new Vector2(400f, 104f), 32f);
            Place(Rect(checkoutButton.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-460f, 45f), new Vector2(400f, 104f));

            var nextDayButton = CreateButton("NextDayButton", bottomBar.transform, "下一天", NeutralColor, new Vector2(360f, 104f), 36f);
            Place(Rect(nextDayButton.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 45f), new Vector2(360f, 104f));

            // 跟随鼠标的水果图标
            var dragLayer = NewUiObject("DragLayer", canvas.transform);
            Stretch(Rect(dragLayer));

            var dragIcon = NewUiObject("DragIcon", dragLayer.transform);
            var dragImage = dragIcon.AddComponent<Image>();
            dragImage.raycastTarget = false;
            Place(Rect(dragIcon), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ShopSlotSize * 0.8f, ShopSlotSize * 0.8f));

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
            backdrop.AddComponent<Image>().color = BackgroundColor;
            Stretch(Rect(backdrop));

            var title = CreateLabel("TitleLabel", canvas.transform, "第 1 天结算", 68f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1000f, 100f));

            var incomeTitle = CreateLabel("IncomeTitleLabel", canvas.transform, "当日收入", 36f, TextAlignmentOptions.Right);
            incomeTitle.color = MutedTextColor;
            Place(Rect(incomeTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 80f), new Vector2(320f, 60f));

            var incomeValue = CreateLabel("IncomeValueLabel", canvas.transform, "￥0", 56f, TextAlignmentOptions.Left);
            Place(Rect(incomeValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 80f), new Vector2(420f, 70f));

            var expenseTitle = CreateLabel("ExpenseTitleLabel", canvas.transform, "当日支出", 36f, TextAlignmentOptions.Right);
            expenseTitle.color = MutedTextColor;
            Place(Rect(expenseTitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, -20f), new Vector2(320f, 60f));

            var expenseValue = CreateLabel("ExpenseValueLabel", canvas.transform, "￥0", 56f, TextAlignmentOptions.Left);
            Place(Rect(expenseValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -20f), new Vector2(420f, 70f));

            var hint = CreateLabel("HintLabel", canvas.transform, "按任意键进入下一天", 32f, TextAlignmentOptions.Center);
            hint.color = MutedTextColor;
            Place(Rect(hint.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(1000f, 60f));

            var screen = canvas.gameObject.AddComponent<SettlementScreen>();
            SetReference(screen, "titleLabel", title);
            SetReference(screen, "incomeLabel", incomeValue);
            SetReference(screen, "expenseLabel", expenseValue);
            SetReference(screen, "hintLabel", hint);
        }

        // ------------------------------------------------------- 物品栏 / 出餐台

        /// <summary>
        /// 构建左侧 1/4 物品栏：上方 1/5 为营业状态 + 设置按钮，下方为物品栏标题与水果格子（两列网格）。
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

            // 上 1/5 之下：标题 + 格子（锚在上 1/5 的下边界，随分辨率自适应）
            var title = CreateLabel("TitleLabel", root.transform, "物品栏", 40f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f - InventoryHudRatio), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(400f, 56f));

            var slotContainer = NewUiObject("SlotContainer", root.transform);
            Place(Rect(slotContainer), new Vector2(0.5f, 1f - InventoryHudRatio), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(452f, 800f));

            var layout = slotContainer.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(InventorySlotSize, InventorySlotSize);
            layout.spacing = new Vector2(InventorySlotSpacing, InventorySlotSpacing);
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
        /// 构建右侧 3/4 出餐台：上方 1/5 出餐口、下方 1/5 当日收入、中间为可拖动的果盘。
        /// </summary>
        private static PlatterView BuildServiceAreaPanel(GameObject root, out ServingStationView servingStation)
        {
            var background = root.AddComponent<Image>();
            background.color = WithAlpha(PlatterColor, GameOverlayAlpha);
            background.raycastTarget = false;

            Anchor(Rect(root), new Vector2(0.25f, 0f), new Vector2(1f, 1f));

            // 上 1/5：出餐口（后续显示顾客头像与需求对话框）
            var hatch = NewUiObject("ServingHatch", root.transform);
            var hatchImage = hatch.AddComponent<Image>();
            hatchImage.color = WithAlpha(ServingHatchColor, GameHatchAlpha);
            hatchImage.raycastTarget = false;
            Anchor(Rect(hatch), new Vector2(0f, 1f - ServingHatchRatio), new Vector2(1f, 1f));

            var hatchTitle = CreateLabel("TitleLabel", hatch.transform, "出餐口", 44f, TextAlignmentOptions.Center);
            Place(Rect(hatchTitle.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(600f, 60f));

            var hatchHint = CreateLabel("HintLabel", hatch.transform, "把果盘拖到这里结算", 28f, TextAlignmentOptions.Center);
            hatchHint.color = MutedTextColor;
            Place(Rect(hatchHint.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(900f, 44f));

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

            var view = root.AddComponent<PlatterView>();
            SetReference(view, "plateRect", Rect(plate));
            SetReference(view, "fruitFont", fontAsset);

            servingStation = root.AddComponent<ServingStationView>();
            SetReference(servingStation, "hatchRect", Rect(hatch));
            SetReference(servingStation, "hatchImage", hatchImage);
            SetColor(servingStation, "normalColor", WithAlpha(ServingHatchColor, GameHatchAlpha));
            SetColor(servingStation, "readyColor", WithAlpha(ServingHatchReadyColor, 0.75f));
            SetReference(servingStation, "platterView", view);
            SetReference(servingStation, "revenueLabel", revenueLabel);

            return view;
        }

        // ------------------------------------------------------------ 商店区域

        /// <summary>
        /// 构建商店中的一个区域（果摊 / 购物车）：标题 + 5 列 × 2 行的水果格子。
        /// </summary>
        private static ShopPanelView BuildShopPanel(GameObject root, string title, Color background)
        {
            var image = root.AddComponent<Image>();
            image.color = background;
            image.raycastTarget = false;

            var titleLabel = CreateLabel("TitleLabel", root.transform, title, 42f, TextAlignmentOptions.Center);
            Place(Rect(titleLabel.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(520f, 64f));

            var slotContainer = NewUiObject("SlotContainer", root.transform);
            Place(Rect(slotContainer), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(840f, 330f));

            var layout = slotContainer.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(ShopSlotSize, ShopSlotSize);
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
            Rect(slot).sizeDelta = new Vector2(ShopSlotSize, ShopSlotSize);

            var icon = slot.AddComponent<Image>();
            icon.color = NeutralColor;
            icon.raycastTarget = false;

            var nameLabel = CreateLabel("NameLabel", slot.transform, string.Empty, 28f, TextAlignmentOptions.Center);
            Place(Rect(nameLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(ShopSlotSize - 10f, 40f));
            nameLabel.color = DragLabelColor;
            nameLabel.fontStyle = FontStyles.Bold;

            var valueLabel = CreateLabel("ValueLabel", slot.transform, string.Empty, 24f, TextAlignmentOptions.BottomRight);
            Place(Rect(valueLabel.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(110f, 32f));
            valueLabel.color = DragLabelColor;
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

            var window = NewUiObject("Window", root.transform);
            window.AddComponent<Image>().color = PanelColor;
            Place(Rect(window), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 720f));

            var title = CreateLabel("TitleLabel", window.transform, "游戏设置", 46f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60f, -40f), new Vector2(500f, 70f));

            var closeButton = CreateButton("CloseButton", window.transform, "关闭", NeutralColor, new Vector2(120f, 56f), 26f);
            Place(Rect(closeButton.gameObject), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(120f, 56f));

            var bgmLabel = CreateLabel("BgmLabel", window.transform, "BGM 音量", 34f, TextAlignmentOptions.Center);
            Place(Rect(bgmLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(500f, 56f));

            var bgmSlider = CreateSlider("BgmSlider", window.transform, new Vector2(520f, 40f));
            Place(Rect(bgmSlider.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(520f, 40f));

            var bgmValue = CreateLabel("BgmValueLabel", window.transform, "80%", 32f, TextAlignmentOptions.Center);
            Place(Rect(bgmValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(300f, 50f));

            var sfxLabel = CreateLabel("SfxLabel", window.transform, "音效音量", 34f, TextAlignmentOptions.Center);
            Place(Rect(sfxLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(500f, 56f));

            var sfxSlider = CreateSlider("SfxSlider", window.transform, new Vector2(520f, 40f));
            Place(Rect(sfxSlider.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(520f, 40f));

            var sfxValue = CreateLabel("SfxValueLabel", window.transform, "80%", 32f, TextAlignmentOptions.Center);
            Place(Rect(sfxValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -106f), new Vector2(300f, 50f));

            var actionButton = CreateButton("ActionButton", window.transform, "退出游戏", PrimaryColor, new Vector2(320f, 86f), 36f);
            Place(Rect(actionButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(320f, 86f));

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

            // 确认弹窗（叠在窗口之上）
            var confirmRoot = NewUiObject("ConfirmRoot", root.transform);
            Stretch(Rect(confirmRoot));

            var confirmDim = NewUiObject("Dim", confirmRoot.transform);
            confirmDim.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            Stretch(Rect(confirmDim));

            var confirmWindow = NewUiObject("Window", confirmRoot.transform);
            confirmWindow.AddComponent<Image>().color = PanelColor;
            Place(Rect(confirmWindow), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 360f));

            var confirmLabel = CreateLabel("MessageLabel", confirmWindow.transform, string.Empty, 34f, TextAlignmentOptions.Center);
            Place(Rect(confirmLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(740f, 140f));

            var yesButton = CreateButton("YesButton", confirmWindow.transform, "确认", PrimaryColor, new Vector2(220f, 80f), 34f);
            Place(Rect(yesButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130f, -90f), new Vector2(220f, 80f));

            var noButton = CreateButton("NoButton", confirmWindow.transform, "取消", NeutralColor, new Vector2(220f, 80f), 34f);
            Place(Rect(noButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, -90f), new Vector2(220f, 80f));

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

        private static Button CreateButton(string name, Transform parent, string text, Color color, Vector2 size, float fontSize)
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
            if (sprite != null)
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

        private static Slider CreateSlider(string name, Transform parent, Vector2 size)
        {
            var go = NewUiObject(name, parent);
            var slider = go.AddComponent<Slider>();
            Rect(go).sizeDelta = size;

            var background = NewUiObject("Background", go.transform);
            background.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.20f, 1f);
            var backgroundRect = Rect(background);
            backgroundRect.anchorMin = new Vector2(0f, 0.4f);
            backgroundRect.anchorMax = new Vector2(1f, 0.6f);
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            var fill = NewUiObject("Fill", go.transform);
            fill.AddComponent<Image>().color = PrimaryColor;
            var fillRect = Rect(fill);
            fillRect.anchorMin = new Vector2(0f, 0.4f);
            fillRect.anchorMax = new Vector2(1f, 0.6f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var handle = NewUiObject("Handle", go.transform);
            var handleImage = handle.AddComponent<Image>();
            handleImage.color = TextColor;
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
