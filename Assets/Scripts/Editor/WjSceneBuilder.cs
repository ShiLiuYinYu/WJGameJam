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

            var settingsButton = CreateButton("SettingsButton", canvas.transform, "设置", NeutralColor, new Vector2(180f, 60f), 30f);
            Place(Rect(settingsButton.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(180f, 60f));

            var statusLabel = CreateLabel("StatusLabel", canvas.transform, "营业中", 34f, TextAlignmentOptions.Left);
            Place(Rect(statusLabel.gameObject), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -100f), new Vector2(700f, 56f));

            var centerHint = CreateLabel("CenterHint", canvas.transform, "营业场景（玩法待实现）", 40f, TextAlignmentOptions.Center);
            centerHint.color = MutedTextColor;
            Place(Rect(centerHint.gameObject), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 80f));

            var panelInstance = InstantiatePanel(panelPrefab, canvas.transform);

            var screen = canvas.gameObject.AddComponent<GameScreen>();
            SetReference(screen, "settingsButton", settingsButton);
            SetReference(screen, "statusLabel", statusLabel);
            SetReference(screen, "settingsPanel", panelInstance.GetComponent<SettingsPanel>());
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
