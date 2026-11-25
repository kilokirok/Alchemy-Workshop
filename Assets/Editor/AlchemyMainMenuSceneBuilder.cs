using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AlchemyWorkshop.EditorTools
{
    static class AlchemyMainMenuSceneBuilder
    {
        const string SceneFolder = "Assets/Scenes";
        const string MenuScenePath = SceneFolder + "/MainMenu.unity";
        const string WorkshopScenePath = SceneFolder + "/Workshop.unity";
        const string PauseMenuScenePath = SceneFolder + "/PauseMenu.unity";
        const string ResultsScenePath = SceneFolder + "/Results.unity";
        const string SpriteFolder = "Assets/Sprites/Resources/Alchemy/Menu/";

        [MenuItem("Alchemy Workshop/Build Main Menu Scene")]
        static void Build()
        {
            EnsureSceneFolder();
            MoveSampleSceneToWorkshop();
            EnsureWorkshopApp();
            ImportMenuSprites();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);

            Sprite backgroundSprite = LoadSprite("TitleBackground.png");
            Sprite startSprite = LoadSprite("Button_Start.png");
            Sprite rulesSprite = LoadSprite("Button_Rules.png");
            Sprite audioSprite = LoadSprite("Button_Audio.png");
            Sprite creditsSprite = LoadSprite("Button_Credits.png");
            if (backgroundSprite == null || startSprite == null || rulesSprite == null || audioSprite == null || creditsSprite == null)
                throw new System.Exception("One or more Main Menu sprites could not be imported.");

            Image background = CreateImage(canvasRect, "Workshop Title Background", new Rect(0, 0, 1920, 1080));
            background.sprite = backgroundSprite;
            background.preserveAspect = false;
            background.raycastTarget = false;

            var controllerObject = new GameObject("Main Menu Controller");
            controllerObject.transform.SetParent(canvasRect, false);
            var controller = controllerObject.AddComponent<AlchemyMainMenuController>();

            Button startButton = CreateImageButton(canvasRect, "Start Button", startSprite, new Rect(630, 520, 660, 360), canvasRect);
            Button rulesButton = CreateImageButton(canvasRect, "Rules Button", rulesSprite, new Rect(340, 825, 450, 246), canvasRect);
            Button audioButton = CreateImageButton(canvasRect, "Audio Button", audioSprite, new Rect(735, 825, 450, 246), canvasRect);
            Button creditsButton = CreateImageButton(canvasRect, "Credits Button", creditsSprite, new Rect(1130, 825, 450, 246), canvasRect);
            Text audioState = CreateText(audioButton.transform, "Audio State", "ON", 22, Gold(), TextAnchor.MiddleRight,
                new Rect(342, 159, 48, 28));

            GameObject rulesPanel = CreatePanel(canvasRect, "Rules Panel", "RULES",
                "Take 3 different resource tokens, or take 2 matching tokens when that supply has at least 4.\n\n" +
                "Buy a market or reserved card by paying its cost. Your card discounts reduce that cost, and Wild tokens cover any remaining shortage.\n\n" +
                "Each purchased card gives a permanent discount and may award victory points. Reserving a card gives you a Wild token when one is available.\n\n" +
                "Meet a Patron's discount requirements to earn its points. Reaching the target score starts the final round.",
                out Button rulesBackButton);
            GameObject creditsPanel = CreatePanel(canvasRect, "Credits Panel", "CREDITS",
                "ALCHEMY WORKSHOP\n\n" +
                "A strategy game about gathering resources, building a collection of alchemical cards, and earning the favor of Patrons.\n\n" +
                "Thank you for playing.",
                out Button creditsBackButton);

            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("startButton").objectReferenceValue = startButton;
            serializedController.FindProperty("rulesButton").objectReferenceValue = rulesButton;
            serializedController.FindProperty("audioButton").objectReferenceValue = audioButton;
            serializedController.FindProperty("creditsButton").objectReferenceValue = creditsButton;
            serializedController.FindProperty("rulesBackButton").objectReferenceValue = rulesBackButton;
            serializedController.FindProperty("creditsBackButton").objectReferenceValue = creditsBackButton;
            serializedController.FindProperty("rulesPanel").objectReferenceValue = rulesPanel;
            serializedController.FindProperty("creditsPanel").objectReferenceValue = creditsPanel;
            serializedController.FindProperty("audioStateLabel").objectReferenceValue = audioState;
            serializedController.FindProperty("workshopSceneName").stringValue = "Workshop";
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            CreateMenuCamera();
            CreateEventSystem();
            EditorSceneManager.SaveScene(scene, MenuScenePath);
            BuildResultsSceneAsset();
            BuildPauseMenuSceneAsset();
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(WorkshopScenePath, true),
                new EditorBuildSettingsScene(PauseMenuScenePath, true),
                new EditorBuildSettingsScene(ResultsScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built MainMenu, PauseMenu, and Results scenes. Build order is MainMenu, Workshop, PauseMenu, Results.");
        }

        static void BuildResultsSceneAsset()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMenuCamera();
            CreateEventSystem();
            new GameObject("Alchemy Results Controller").AddComponent<AlchemyResultsController>();
            EditorSceneManager.SaveScene(scene, ResultsScenePath);
        }

        static void BuildPauseMenuSceneAsset()
        {
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Alchemy Pause Menu Controller").AddComponent<AlchemyPauseMenuController>();
            EditorSceneManager.SaveScene(scene,PauseMenuScenePath);
        }

        static void EnsureSceneFolder()
        {
            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);
        }

        static void MoveSampleSceneToWorkshop()
        {
            const string samplePath = SceneFolder + "/SampleScene.unity";
            if (File.Exists(WorkshopScenePath) || !File.Exists(samplePath)) return;
            string error = AssetDatabase.MoveAsset(samplePath, WorkshopScenePath);
            if (!string.IsNullOrEmpty(error)) throw new System.Exception("Could not rename SampleScene to Workshop: " + error);
        }

        static void EnsureWorkshopApp()
        {
            if (!File.Exists(WorkshopScenePath)) throw new System.Exception("Workshop scene is missing.");
            Scene menuScene = SceneManager.GetActiveScene();
            Scene workshopScene = EditorSceneManager.OpenScene(WorkshopScenePath, OpenSceneMode.Additive);
            bool hasApp = workshopScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<AlchemyWorkshopApp>(true)).Any();
            if (!hasApp)
            {
                var appObject = new GameObject("Alchemy Workshop Game");
                SceneManager.MoveGameObjectToScene(appObject, workshopScene);
                appObject.AddComponent<AlchemyWorkshopApp>();
                EditorSceneManager.MarkSceneDirty(workshopScene);
                EditorSceneManager.SaveScene(workshopScene);
            }
            EditorSceneManager.SetActiveScene(menuScene);
            EditorSceneManager.CloseScene(workshopScene, true);
        }

        static void ImportMenuSprites()
        {
            foreach (string file in new[]
            {
                "TitleBackground.png", "Button_Start.png", "Button_Rules.png", "Button_Audio.png", "Button_Credits.png",
                "Pause/Button_SettingsCircle.png", "Pause/Button_ExitCircle.png", "Pause/Button_Continue.png",
                "Pause/Button_MainMenu.png", "Pause/Button_Restart.png"
            })
                AssetDatabase.ImportAsset(SpriteFolder + file, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset("Assets/Sprites/Resources/Alchemy/UI/AlchemyCircleCrop.shader",ImportAssetOptions.ForceSynchronousImport);
        }

        static Sprite LoadSprite(string file)
        {
            string path = SpriteFolder + file;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        static void CreateMenuCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f, .02f, .035f, 1f);
            camera.depth = -1;
        }

        static Button CreateImageButton(Transform parent, string name, Sprite sprite, Rect rect, RectTransform bounds)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), rect);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .91f, .67f, 1f);
            colors.pressedColor = new Color(.76f, .62f, .37f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var hover = go.AddComponent<AlchemyUiHover>();
            hover.hoverScale = 1.045f;
            hover.hoverBounds = bounds;
            hover.CaptureBase();
            return button;
        }

        static GameObject CreatePanel(Transform parent, string name, string heading, string body, out Button backButton)
        {
            var overlay = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.transform.SetParent(parent, false);
            Stretch(overlay.GetComponent<RectTransform>());
            var shade = overlay.GetComponent<Image>();
            shade.color = new Color(.012f, .009f, .006f, .9f);
            shade.raycastTarget = true;

            var frame = new GameObject(name + " Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            frame.transform.SetParent(overlay.transform, false);
            Place(frame.GetComponent<RectTransform>(), new Rect(300, 128, 1320, 824));
            var frameImage = frame.GetComponent<Image>();
            frameImage.color = new Color(.105f, .067f, .034f, .99f);
            frameImage.raycastTarget = false;
            var outline = frame.GetComponent<Outline>();
            outline.effectColor = new Color(.72f, .48f, .2f, .9f);
            outline.effectDistance = new Vector2(4, 4);

            CreateText(frame.transform, name + " Heading", heading, 50, Gold(), TextAnchor.MiddleCenter,
                new Rect(70, 44, 1180, 82));
            var bodyText = CreateText(frame.transform, name + " Body", body, 29, new Color(.94f, .86f, .7f), TextAnchor.UpperLeft,
                new Rect(120, 160, 1080, 500));
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            backButton = CreateTextButton(frame.transform, "Back Button", "BACK", new Rect(510, 700, 300, 76));
            overlay.SetActive(false);
            return overlay;
        }

        static Button CreateTextButton(Transform parent, string name, string text, Rect rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), rect);
            var image = go.GetComponent<Image>();
            image.color = new Color(.31f, .19f, .085f, 1f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            CreateText(go.transform, "Label", text, 27, Color.white, TextAnchor.MiddleCenter, new Rect(0, 0, rect.width, rect.height));
            return button;
        }

        static Text CreateText(Transform parent, string name, string value, int size, Color color, TextAnchor alignment, Rect rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), rect);
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        static Image CreateImage(Transform parent, string name, Rect rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), rect);
            return go.GetComponent<Image>();
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rect, Rect area)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = new Vector2(area.width, area.height);
        }

        static Color Gold() { return new Color(.96f, .82f, .51f); }
    }
}
