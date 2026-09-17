using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WJ.Gameplay;
using WJ.UI;
using Object = UnityEngine.Object;

namespace WJ.EditorTools
{
    /// <summary>
    /// 一键生成骨架资源：SettingsPanel 预制体 + MainMenu / Game 场景，并写入 Build Settings。
    /// 该工具是可重复执行的「项目脚手架」，修改 UI 结构后重新执行即可覆盖重建。
    /// </summary>
    public static class WjSceneBuilder
    {
        private const string SettingsPanelPrefabPath = "Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/Game.unity";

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

        private const float SlotSize = 140f;
        private const float FruitSize = 120f;
        private const float PlateWidth = 1000f;
        private const float PlateHeight = 420f;

        /// <summary>出餐口 / 当日收入条各占右侧 3/4 区域高度比例（上 1/5、下 1/5）。</summary>
        private const float ServingHatchRatio = 0.2f;
        private const float RevenueStripRatio = 0.2f;

        /// <summary>左侧物品栏上方 HUD（营业状态 + 设置按钮）占左 1/4 区域高度比例。</summary>
        private const float InventoryHudRatio = 0.2f;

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

            // 2) 主菜单场景
            var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMainMenuScene(panelPrefab);
            EditorSceneManager.SaveScene(mainMenuScene, MainMenuScenePath);

            // 3) 营业场景
            var gameScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildGameScene(panelPrefab);
            EditorSceneManager.SaveScene(gameScene, GameScenePath);

            // 4) Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };

            EditorSceneManager.OpenScene(MainMenuScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WJ] 场景与预制体生成完成。");
        }

        // ---------------------------------------------------------------- 场景

        private static void BuildMainMenuScene(GameObject panelPrefab)
        {
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Canvas");

            var title = CreateLabel("TitleLabel", canvas.transform, "水果拼盘", 120f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 170f));

            var subtitle = CreateLabel("SubtitleLabel", canvas.transform, "模拟经营 · 骨架版", 36f, TextAlignmentOptions.Center);
            subtitle.color = MutedTextColor;
            Place(Rect(subtitle.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1000f, 60f));

            var startButton = CreateButton("StartButton", canvas.transform, "开始营业", PrimaryColor, new Vector2(460f, 110f), 44f);
            Place(Rect(startButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(460f, 110f));

            var settingsButton = CreateButton("SettingsButton", canvas.transform, "游戏设置", NeutralColor, new Vector2(460f, 110f), 44f);
            Place(Rect(settingsButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(460f, 110f));

            var panelInstance = InstantiatePanel(panelPrefab, canvas.transform);

            var screen = canvas.gameObject.AddComponent<MainMenuScreen>();
            SetReference(screen, "startButton", startButton);
            SetReference(screen, "settingsButton", settingsButton);
            SetReference(screen, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
        }

        private static void BuildGameScene(GameObject panelPrefab)
        {
            CreateCamera();
            CreateEventSystem();

            var sessionGo = new GameObject("BusinessSession");
            sessionGo.AddComponent<BusinessSession>();

            var canvas = CreateCanvas("Canvas");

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

        // ------------------------------------------------------- 物品栏 / 出餐台

        /// <summary>
        /// 构建左侧 1/4 物品栏：上方 1/5 为营业状态 + 设置按钮，下方为物品栏标题与水果格子。
        /// </summary>
        private static InventoryView BuildInventoryPanel(GameObject root, out Button settingsButton, out TextMeshProUGUI statusLabel)
        {
            var background = root.AddComponent<Image>();
            background.color = InventoryColor;
            background.raycastTarget = false;

            Anchor(Rect(root), new Vector2(0f, 0f), new Vector2(0.25f, 1f));

            // 上 1/5：营业状态 + 设置按钮
            var hud = NewUiObject("HudPanel", root.transform);
            var hudImage = hud.AddComponent<Image>();
            hudImage.color = PanelColor;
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
            Place(Rect(slotContainer), new Vector2(0.5f, 1f - InventoryHudRatio), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(360f, 600f));

            var layout = slotContainer.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var fruits = FruitCatalog.Fruits;
            for (int i = 0; i < fruits.Count; i++)
            {
                CreateInventorySlot(slotContainer.transform, fruits[i].Id);
            }

            var view = root.AddComponent<InventoryView>();
            SetReference(view, "slotContainer", Rect(slotContainer));
            return view;
        }

        private static void CreateInventorySlot(Transform parent, string fruitId)
        {
            var slot = NewUiObject("Slot_" + fruitId, parent);
            Rect(slot).sizeDelta = new Vector2(SlotSize, SlotSize);

            var icon = slot.AddComponent<Image>();
            icon.color = NeutralColor;
            icon.raycastTarget = false;

            var nameLabel = CreateLabel("NameLabel", slot.transform, string.Empty, 30f, TextAlignmentOptions.Center);
            Stretch(Rect(nameLabel.gameObject));
            nameLabel.color = DragLabelColor;
            nameLabel.fontStyle = FontStyles.Bold;

            var countLabel = CreateLabel("CountLabel", slot.transform, "0", 30f, TextAlignmentOptions.BottomRight);
            Place(Rect(countLabel.gameObject), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(64f, 36f));
            countLabel.color = DragLabelColor;
            countLabel.fontStyle = FontStyles.Bold;

            var slotView = slot.AddComponent<InventorySlotView>();
            SetReference(slotView, "icon", icon);
            SetReference(slotView, "nameLabel", nameLabel);
            SetReference(slotView, "countLabel", countLabel);
        }

        /// <summary>
        /// 构建右侧 3/4 出餐台：上方 1/5 出餐口、下方 1/5 当日收入、中间为可拖动的果盘。
        /// </summary>
        private static PlatterView BuildServiceAreaPanel(GameObject root, out ServingStationView servingStation)
        {
            var background = root.AddComponent<Image>();
            background.color = PlatterColor;
            background.raycastTarget = false;

            Anchor(Rect(root), new Vector2(0.25f, 0f), new Vector2(1f, 1f));

            // 上 1/5：出餐口（后续显示顾客头像与需求对话框）
            var hatch = NewUiObject("ServingHatch", root.transform);
            var hatchImage = hatch.AddComponent<Image>();
            hatchImage.color = ServingHatchColor;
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
            revenueImage.color = RevenueColor;
            revenueImage.raycastTarget = false;
            Anchor(Rect(revenue), Vector2.zero, new Vector2(1f, RevenueStripRatio));

            var revenueTitle = CreateLabel("TitleLabel", revenue.transform, "当日收入", 34f, TextAlignmentOptions.Center);
            revenueTitle.color = MutedTextColor;
            Place(Rect(revenueTitle.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 44f));

            var revenueLabel = CreateLabel("ValueLabel", revenue.transform, "¥ 0", 68f, TextAlignmentOptions.Center);
            revenueLabel.fontStyle = FontStyles.Bold;
            Place(Rect(revenueLabel.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(600f, 90f));

            // 中间：可拖动果盘（排最后，拖动时显示在出餐口/收入条之上）
            var plate = NewUiObject("Plate", root.transform);
            var plateImage = plate.AddComponent<Image>();
            plateImage.color = PlateColor;
            plateImage.raycastTarget = false;
            Place(Rect(plate), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PlateWidth, PlateHeight));

            var view = root.AddComponent<PlatterView>();
            SetReference(view, "plateRect", Rect(plate));
            SetReference(view, "fruitFont", fontAsset);

            servingStation = root.AddComponent<ServingStationView>();
            SetReference(servingStation, "hatchRect", Rect(hatch));
            SetReference(servingStation, "hatchImage", hatchImage);
            SetColor(servingStation, "normalColor", ServingHatchColor);
            SetColor(servingStation, "readyColor", ServingHatchReadyColor);
            SetReference(servingStation, "platterView", view);
            SetReference(servingStation, "revenueLabel", revenueLabel);

            return view;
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
            Place(Rect(window), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f));

            var title = CreateLabel("TitleLabel", window.transform, "游戏设置", 46f, TextAlignmentOptions.Center);
            Place(Rect(title.gameObject), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60f, -40f), new Vector2(500f, 70f));

            var closeButton = CreateButton("CloseButton", window.transform, "关闭", NeutralColor, new Vector2(120f, 56f), 26f);
            Place(Rect(closeButton.gameObject), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(120f, 56f));

            var bgmLabel = CreateLabel("BgmLabel", window.transform, "BGM 音量", 34f, TextAlignmentOptions.Center);
            Place(Rect(bgmLabel.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(500f, 56f));

            var bgmSlider = CreateSlider("BgmSlider", window.transform, new Vector2(520f, 40f));
            Place(Rect(bgmSlider.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(520f, 40f));

            var bgmValue = CreateLabel("BgmValueLabel", window.transform, "80%", 32f, TextAlignmentOptions.Center);
            Place(Rect(bgmValue.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(300f, 50f));

            var actionButton = CreateButton("ActionButton", window.transform, "退出游戏", PrimaryColor, new Vector2(320f, 86f), 36f);
            Place(Rect(actionButton.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(320f, 86f));

            var panel = root.AddComponent<SettingsPanel>();
            SetReference(panel, "bgmSlider", bgmSlider);
            SetReference(panel, "bgmValueLabel", bgmValue);
            SetReference(panel, "actionButton", actionButton);
            SetReference(panel, "actionLabel", actionButton.GetComponentInChildren<TextMeshProUGUI>());
            SetReference(panel, "closeButton", closeButton);

            return root;
        }

        private static GameObject InstantiatePanel(GameObject panelPrefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, parent);
            instance.name = "SettingsPanel";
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
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            Rect(go).sizeDelta = size;

            var label = CreateLabel("Label", go.transform, text, fontSize, TextAlignmentOptions.Center);
            Stretch(Rect(label.gameObject));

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
