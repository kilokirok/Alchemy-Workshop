using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    public sealed class AlchemyMainMenuController : MonoBehaviour
    {
        [SerializeField] string workshopSceneName = "Workshop";
        [SerializeField] Button startButton;
        [SerializeField] Button rulesButton;
        [SerializeField] Button audioButton;
        [SerializeField] Button creditsButton;
        [SerializeField] Button rulesBackButton;
        [SerializeField] Button creditsBackButton;
        [SerializeField] GameObject rulesPanel;
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Text audioStateLabel;
        Image audioButtonImage;
        bool audioEnabled;
        int selectedPlayerCount = 2;
        AiDifficulty selectedDifficulty = AiDifficulty.Easy;
        readonly Button[] playerCountButtons = new Button[3];
        readonly Text[] playerCountLabels = new Text[3];
        readonly Button[] difficultyButtons = new Button[2];
        readonly Text[] difficultyLabels = new Text[2];

        void Awake()
        {
            Canvas menuCanvas=GetComponentInParent<Canvas>();
            Camera menuCamera=Camera.main;
            if(menuCanvas!=null&&menuCamera!=null)
            {
                menuCamera.orthographic=false;menuCamera.fieldOfView=60f;
                menuCanvas.renderMode=RenderMode.ScreenSpaceCamera;
                menuCanvas.worldCamera=menuCamera;
                menuCanvas.planeDistance=Mathf.Max(1f,Vector3.Dot(menuCamera.transform.forward,menuCanvas.transform.position-menuCamera.transform.position));
            }
            AlchemySession.LoadSettings();
            selectedPlayerCount = AlchemySession.SelectedPlayerCount;
            selectedDifficulty = AlchemySession.SelectedDifficulty;
            audioEnabled = AlchemyAudioSettings.IsEnabled;
            AlchemyAudioSettings.Apply();
            AlchemyBgm.EnsurePlaying();
            audioButtonImage = audioButton != null ? audioButton.GetComponent<Image>() : null;

            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (rulesButton != null) rulesButton.onClick.AddListener(ShowRules);
            if (audioButton != null) audioButton.onClick.AddListener(ToggleAudio);
            if (creditsButton != null) creditsButton.onClick.AddListener(ShowCredits);
            if (rulesBackButton != null) rulesBackButton.onClick.AddListener(ClosePanels);
            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(ClosePanels);

            BuildPlayerCountSelector();
            BuildDifficultySelector();
            if(menuCanvas!=null)AlchemyUiAssets.CreateCircleButton(menuCanvas.transform,"Exit Button","Alchemy/Menu/Pause/Button_ExitCircle",new Vector2(54,54),92,AlchemyUiActions.Quit,menuCanvas.transform as RectTransform);
            ClosePanels();
            UpdateAudioState();
        }

        public void StartGame()
        {
            AlchemySession.SelectPlayerCount(selectedPlayerCount);
            AlchemySession.SelectDifficulty(selectedDifficulty);
            SceneManager.LoadScene(workshopSceneName);
        }

        public void ShowRules()
        {
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (rulesPanel != null) rulesPanel.SetActive(true);
        }

        public void ShowCredits()
        {
            if (rulesPanel != null) rulesPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(true);
        }

        public void ClosePanels()
        {
            if (rulesPanel != null) rulesPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        public void ToggleAudio()
        {
            audioEnabled = !audioEnabled;
            AlchemyAudioSettings.SetEnabled(audioEnabled);
            UpdateAudioState();
        }

        void UpdateAudioState()
        {
            if (audioStateLabel != null) audioStateLabel.text = audioEnabled ? "ON" : "OFF";
            if (audioButtonImage != null) audioButtonImage.color = audioEnabled ? Color.white : new Color(.58f, .58f, .58f, 1f);
        }

        void BuildPlayerCountSelector()
        {
            if (startButton == null || startButton.transform.parent == null) return;
            Transform parent = startButton.transform.parent;
            var panelObject = new GameObject("Player Count Selector", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            Place(panelObject.GetComponent<RectTransform>(), new Rect(670, 380, 580, 62));
            var panelImage = panelObject.GetComponent<Image>();
            panelImage.color = new Color(.025f, .02f, .016f, .86f);
            panelImage.raycastTarget = false;

            var highScore = CreateLabel(parent, "Persistent High Score", "BEST SCORE  " + AlchemySession.HighScore + " VP",
                new Rect(790, 350, 340, 26), 16, Gold());
            highScore.alignment = TextAnchor.MiddleCenter;
            var heading = CreateLabel(panelObject.transform, "Players Label", "PLAYERS", new Rect(16, 9, 145, 42), 19, Gold());
            heading.alignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < 3; i++)
            {
                int count = i + 2;
                var buttonObject = new GameObject(count + " Player Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(panelObject.transform, false);
                Place(buttonObject.GetComponent<RectTransform>(), new Rect(174 + i * 128, 7, 112, 48));
                var image = buttonObject.GetComponent<Image>();
                var button = buttonObject.GetComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.ColorTint;
                button.onClick.AddListener(() => SelectPlayerCount(count));
                playerCountButtons[i] = button;
                playerCountLabels[i] = CreateLabel(buttonObject.transform, "Label", count + "P", new Rect(0, 0, 112, 48), 20, Gold());
                playerCountLabels[i].alignment = TextAnchor.MiddleCenter;
            }
            panelObject.transform.SetSiblingIndex(startButton.transform.GetSiblingIndex());
            UpdatePlayerCountSelector();
        }

        void SelectPlayerCount(int count)
        {
            selectedPlayerCount = Mathf.Clamp(count, 2, 4);
            AlchemySession.SelectPlayerCount(selectedPlayerCount);
            UpdatePlayerCountSelector();
        }

        void UpdatePlayerCountSelector()
        {
            for (int i = 0; i < playerCountButtons.Length; i++)
            {
                if (playerCountButtons[i] == null) continue;
                bool selected = i + 2 == selectedPlayerCount;
                playerCountButtons[i].GetComponent<Image>().color = selected
                    ? new Color(.51f, .34f, .13f, 1f)
                    : new Color(.18f, .13f, .08f, .94f);
                playerCountLabels[i].color = selected ? Color.white : Gold();
            }
        }

        void BuildDifficultySelector()
        {
            if(startButton==null||startButton.transform.parent==null)return;
            Transform parent=startButton.transform.parent;
            var panelObject=new GameObject("Difficulty Selector",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            panelObject.transform.SetParent(parent,false);
            Place(panelObject.GetComponent<RectTransform>(),new Rect(670,450,580,62));
            var panelImage=panelObject.GetComponent<Image>();panelImage.color=new Color(.025f,.02f,.016f,.9f);panelImage.raycastTarget=false;
            var heading=CreateLabel(panelObject.transform,"Difficulty Label","DIFFICULTY",new Rect(16,9,145,42),17,Gold());
            heading.alignment=TextAnchor.MiddleCenter;
            string[] labels={"EASY","HARD"};
            for(int i=0;i<2;i++)
            {
                int index=i;
                var buttonObject=new GameObject(labels[i]+" Difficulty Button",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
                buttonObject.transform.SetParent(panelObject.transform,false);
                Place(buttonObject.GetComponent<RectTransform>(),new Rect(205+i*170,7,150,48));
                var image=buttonObject.GetComponent<Image>();
                var button=buttonObject.GetComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.ColorTint;
                button.onClick.AddListener(()=>SelectDifficulty(index==0?AiDifficulty.Easy:AiDifficulty.Hard));
                difficultyButtons[i]=button;
                difficultyLabels[i]=CreateLabel(buttonObject.transform,"Label",labels[i],new Rect(0,0,150,48),19,Gold());
                difficultyLabels[i].alignment=TextAnchor.MiddleCenter;
            }
            panelObject.transform.SetSiblingIndex(startButton.transform.GetSiblingIndex());
            UpdateDifficultySelector();
        }

        void SelectDifficulty(AiDifficulty difficulty)
        {
            selectedDifficulty=difficulty;
            AlchemySession.SelectDifficulty(difficulty);
            UpdateDifficultySelector();
        }

        void UpdateDifficultySelector()
        {
            for(int i=0;i<difficultyButtons.Length;i++)
            {
                if(difficultyButtons[i]==null)continue;
                bool selected=(int)selectedDifficulty==i;
                difficultyButtons[i].GetComponent<Image>().color=selected
                    ?new Color(.51f,.34f,.13f,1f):new Color(.18f,.13f,.08f,.94f);
                difficultyLabels[i].color=selected?Color.white:Gold();
            }
        }

        static Text CreateLabel(Transform parent, string name, string value, Rect rect, int fontSize, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Place(textObject.GetComponent<RectTransform>(), rect);
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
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
