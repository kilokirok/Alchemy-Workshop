using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    public sealed class AlchemyResultsController : MonoBehaviour
    {
        const float ReferenceWidth = 1920f;
        const float ReferenceHeight = 1080f;

        void Awake()
        {
            AlchemyAudioSettings.Apply();
            BuildResultsScreen();
        }

        void BuildResultsScreen()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasObject = new GameObject("Results Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            Camera resultsCamera=Camera.main!=null?Camera.main:FindFirstObjectByType<Camera>();
            canvas.renderMode = resultsCamera!=null?RenderMode.ScreenSpaceCamera:RenderMode.ScreenSpaceOverlay;
            if(resultsCamera!=null)
            {
                resultsCamera.orthographic=false;resultsCamera.fieldOfView=60f;
                canvas.worldCamera=resultsCamera;
                canvas.planeDistance=Mathf.Max(1f,Vector3.Dot(resultsCamera.transform.forward,canvas.transform.position-resultsCamera.transform.position));
            }
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = .5f;
            Stretch(canvasObject.GetComponent<RectTransform>());

            var background = Image(canvasObject.transform, "Alchemy Background", new Rect(0, 0, ReferenceWidth, ReferenceHeight), Color.white);
            background.sprite = Resources.Load<Sprite>("Alchemy/Menu/TitleBackground");
            background.preserveAspect = false;
            background.raycastTarget = false;
            Image(canvasObject.transform, "Results Shade", new Rect(0, 0, ReferenceWidth, ReferenceHeight), new Color(.015f, .01f, .008f, .72f));

            Panel(canvasObject.transform, "Results Frame", new Rect(430, 100, 1060, 850), new Color(.08f, .055f, .035f, .94f));
            Label(canvasObject.transform, "Results Heading", "THE WORKSHOP'S LEDGER", new Rect(500, 145, 920, 74), 46, Gold(), TextAnchor.MiddleCenter);
            Label(canvasObject.transform, "Results Summary", string.IsNullOrEmpty(AlchemySession.LastResultSummary) ? "A new game is ready." : AlchemySession.LastResultSummary,
                new Rect(520, 230, 880, 54), 27, Color.white, TextAnchor.MiddleCenter);
            Label(canvasObject.transform, "Best Score", "YOUR BEST SCORE  " + AlchemySession.HighScore + " VP",
                new Rect(520, 292, 880, 42), 22, Gold(), TextAnchor.MiddleCenter);

            Panel(canvasObject.transform, "Score Table", new Rect(560, 360, 800, 390), new Color(.025f, .03f, .035f, .88f));
            Color headerColor = new Color(.82f, .75f, .61f);
            Label(canvasObject.transform, "Rank Header", "RANK", new Rect(610, 380, 80, 38), 18, headerColor, TextAnchor.MiddleLeft);
            Label(canvasObject.transform, "Player Header", "PLAYER", new Rect(710, 380, 320, 38), 18, headerColor, TextAnchor.MiddleLeft);
            Label(canvasObject.transform, "Score Header", "SCORE", new Rect(1070, 380, 120, 38), 18, headerColor, TextAnchor.MiddleCenter);
            Label(canvasObject.transform, "Cards Header", "CARDS", new Rect(1220, 380, 100, 38), 18, headerColor, TextAnchor.MiddleCenter);

            var results = AlchemySession.LastResults;
            if (results.Count == 0)
            {
                Label(canvasObject.transform, "Empty Results", "No completed game results are available.",
                    new Rect(610, 450, 700, 56), 23, Color.white, TextAnchor.MiddleCenter);
            }
            else
            {
                float y = 430;
                for (int i = 0; i < results.Count; i++)
                {
                    AlchemyResultEntry result = results[i];
                    Color rowColor = result.isHuman ? Gold() : new Color(.92f, .88f, .8f);
                    string playerLabel = result.playerName + (result.isHuman ? "  (YOU)" : "");
                    Label(canvasObject.transform, "Result Rank " + i, result.rank.ToString(), new Rect(610, y, 80, 52), 22, rowColor, TextAnchor.MiddleLeft);
                    Label(canvasObject.transform, "Result Player " + i, playerLabel, new Rect(710, y, 320, 52), 22, rowColor, TextAnchor.MiddleLeft);
                    Label(canvasObject.transform, "Result Score " + i, result.victoryPoints + " VP", new Rect(1070, y, 120, 52), 22, rowColor, TextAnchor.MiddleCenter);
                    Label(canvasObject.transform, "Result Cards " + i, result.cardCount.ToString(), new Rect(1220, y, 100, 52), 22, rowColor, TextAnchor.MiddleCenter);
                    y += 64;
                }
            }

            CreateButton(canvasObject.transform, "New Game", "PLAY AGAIN", new Rect(590, 805, 330, 76), StartNewGame);
            CreateButton(canvasObject.transform, "Main Menu", "MAIN MENU", new Rect(1000, 805, 330, 76), ReturnToMenu);
            AlchemyUiAssets.CreateCircleButton(canvasObject.transform,"Exit Button","Alchemy/Menu/Pause/Button_ExitCircle",
                new Vector2(54,54),92,AlchemyUiActions.Quit,canvasObject.GetComponent<RectTransform>());
        }

        static void CreateButton(Transform parent, string name, string caption, Rect rect, UnityEngine.Events.UnityAction action)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Place(buttonObject.GetComponent<RectTransform>(), rect);
            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(.33f, .21f, .09f, .98f);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(action);
            Label(buttonObject.transform, "Label", caption, new Rect(0, 0, rect.width, rect.height), 23, Gold(), TextAnchor.MiddleCenter);
        }

        static Image Panel(Transform parent, string name, Rect rect, Color color)
        {
            Image image = Image(parent, name, rect, color);
            image.raycastTarget = false;
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.63f, .42f, .19f, .9f);
            outline.effectDistance = new Vector2(3, -3);
            return image;
        }

        static Image Image(Transform parent, string name, Rect rect, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), rect);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static Text Label(Transform parent, string name, string value, Rect rect, int size, Color color, TextAnchor alignment)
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
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        void StartNewGame() { SceneManager.LoadScene("Workshop"); }
        void ReturnToMenu() { SceneManager.LoadScene("MainMenu"); }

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
