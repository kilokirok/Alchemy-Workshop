using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    public sealed class AlchemyPauseMenuController : MonoBehaviour
    {
        const float Width=1920f;
        const float Height=1080f;
        Text volumeLabel;
        Text muteLabel;

        void Awake()
        {
            Time.timeScale=0f;
            AlchemyAudioSettings.Apply();
            if(FindFirstObjectByType<EventSystem>()==null)
                new GameObject("Pause Menu EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            BuildMenu();
        }

        void OnDestroy(){Time.timeScale=1f;}

        void BuildMenu()
        {
            var canvasObject=new GameObject("Pause Menu Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(Width,Height);scaler.matchWidthOrHeight=.5f;
            Stretch(canvasObject.GetComponent<RectTransform>());
            Image shade=CreateImage(canvasObject.transform,"Pause Shade",new Rect(0,0,Width,Height),new Color(.012f,.009f,.006f,.78f));shade.raycastTarget=true;
            Image frame=CreateImage(canvasObject.transform,"Pause Frame",new Rect(250,145,1420,790),new Color(.055f,.04f,.027f,.97f));
            frame.raycastTarget=false;
            var outline=frame.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.72f,.48f,.2f,.96f);outline.effectDistance=new Vector2(4,-4);
            CreateLabel(canvasObject.transform,"Pause Heading","PAUSED",new Rect(600,195,720,86),48,Gold(),TextAnchor.MiddleCenter);
            CreateLabel(canvasObject.transform,"Pause Hint","The workshop is waiting for you.",new Rect(600,278,720,42),22,new Color(.92f,.86f,.75f),TextAnchor.MiddleCenter);

            RectTransform bounds=canvasObject.GetComponent<RectTransform>();
            AlchemyUiAssets.CreateBannerButton(canvasObject.transform,"Continue Button","Alchemy/Menu/Pause/Button_Continue",
                new Rect(245,365,470,257),Resume,bounds);
            AlchemyUiAssets.CreateBannerButton(canvasObject.transform,"Restart Button","Alchemy/Menu/Pause/Button_Restart",
                new Rect(725,365,470,257),Restart,bounds);
            AlchemyUiAssets.CreateBannerButton(canvasObject.transform,"Main Menu Button","Alchemy/Menu/Pause/Button_MainMenu",
                new Rect(1205,365,470,257),ReturnToMainMenu,bounds);

            CreateLabel(canvasObject.transform,"Volume Heading","MASTER VOLUME",new Rect(490,685,230,46),20,Gold(),TextAnchor.MiddleLeft);
            CreateVolumeSlider(canvasObject.transform,new Rect(715,690,500,34));
            CreateLabel(canvasObject.transform,"Volume Value","100%",new Rect(1224,685,86,42),18,Color.white,TextAnchor.MiddleCenter);
            volumeLabel=canvasObject.transform.Find("Volume Value").GetComponent<Text>();
            volumeLabel.text=Mathf.RoundToInt(AlchemyAudioSettings.Volume*100f)+"%";
            Button muteButton=CreateTextButton(canvasObject.transform,"Mute Button",AlchemyAudioSettings.IsEnabled?"MUTE":"UNMUTE",
                new Rect(1320,675,175,56),ToggleMute);
            muteLabel=muteButton.transform.Find("Label").GetComponent<Text>();
            AlchemyUiAssets.CreateCircleButton(canvasObject.transform,"Exit Button","Alchemy/Menu/Pause/Button_ExitCircle",
                new Vector2(58,58),94,AlchemyUiActions.Quit,bounds);
        }

        void CreateVolumeSlider(Transform parent,Rect area)
        {
            var root=new GameObject("Volume Slider",typeof(RectTransform),typeof(Slider));root.transform.SetParent(parent,false);Place(root.GetComponent<RectTransform>(),area);
            var slider=root.GetComponent<Slider>();slider.minValue=0f;slider.maxValue=1f;slider.wholeNumbers=false;
            Image track=CreateImage(root.transform,"Track",new Rect(0,10,area.width,14),new Color(.18f,.13f,.08f,1f));track.raycastTarget=true;

            var fillAreaObject=new GameObject("Fill Area",typeof(RectTransform));fillAreaObject.transform.SetParent(root.transform,false);
            RectTransform fillArea=fillAreaObject.GetComponent<RectTransform>();fillArea.anchorMin=Vector2.zero;fillArea.anchorMax=Vector2.one;
            fillArea.offsetMin=Vector2.zero;fillArea.offsetMax=Vector2.zero;
            var fillObject=new GameObject("Fill",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));fillObject.transform.SetParent(fillArea,false);
            RectTransform fillRect=fillObject.GetComponent<RectTransform>();fillRect.anchorMin=new Vector2(0,.5f);fillRect.anchorMax=new Vector2(1,.5f);
            fillRect.pivot=new Vector2(0,.5f);fillRect.anchoredPosition=Vector2.zero;fillRect.sizeDelta=new Vector2(0,14);
            Image fill=fillObject.GetComponent<Image>();fill.color=Gold();fill.raycastTarget=false;

            var handleAreaObject=new GameObject("Handle Area",typeof(RectTransform));handleAreaObject.transform.SetParent(root.transform,false);
            RectTransform handleArea=handleAreaObject.GetComponent<RectTransform>();handleArea.anchorMin=Vector2.zero;handleArea.anchorMax=Vector2.one;
            handleArea.offsetMin=Vector2.zero;handleArea.offsetMax=Vector2.zero;
            var handleObject=new GameObject("Handle",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));handleObject.transform.SetParent(handleArea,false);
            RectTransform handleRect=handleObject.GetComponent<RectTransform>();handleRect.anchorMin=new Vector2(0,.5f);handleRect.anchorMax=new Vector2(0,.5f);
            handleRect.pivot=new Vector2(.5f,.5f);handleRect.anchoredPosition=Vector2.zero;handleRect.sizeDelta=new Vector2(28,32);
            Image handle=handleObject.GetComponent<Image>();handle.color=new Color(.96f,.83f,.59f,1f);

            slider.fillRect=fillRect;slider.handleRect=handleRect;slider.targetGraphic=handle;
            slider.direction=Slider.Direction.LeftToRight;slider.value=AlchemyAudioSettings.Volume;
            slider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void OnVolumeChanged(float value)
        {
            AlchemyAudioSettings.SetVolume(value);
            if(volumeLabel!=null)volumeLabel.text=Mathf.RoundToInt(value*100f)+"%";
        }

        void ToggleMute()
        {
            AlchemyAudioSettings.SetEnabled(!AlchemyAudioSettings.IsEnabled);
            if(muteLabel!=null)muteLabel.text=AlchemyAudioSettings.IsEnabled?"MUTE":"UNMUTE";
        }

        void Resume()
        {
            Time.timeScale=1f;
            SceneManager.UnloadSceneAsync("PauseMenu");
        }

        void Restart()
        {
            Time.timeScale=1f;
            AlchemyWorkshopApp app=FindFirstObjectByType<AlchemyWorkshopApp>();
            if(app!=null)app.RestartCurrentGame();
            SceneManager.UnloadSceneAsync("PauseMenu");
        }

        void ReturnToMainMenu()
        {
            Time.timeScale=1f;
            SceneManager.LoadScene("MainMenu",LoadSceneMode.Single);
        }

        static Image CreateImage(Transform parent,string name,Rect rect,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);
            Place(go.GetComponent<RectTransform>(),rect);var image=go.GetComponent<Image>();image.color=color;return image;
        }

        static Text CreateLabel(Transform parent,string name,string value,Rect rect,int size,Color color,TextAnchor alignment)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(parent,false);
            Place(go.GetComponent<RectTransform>(),rect);var text=go.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text=value;text.fontSize=size;text.fontStyle=FontStyle.Bold;text.color=color;text.alignment=alignment;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Truncate;text.raycastTarget=false;return text;
        }

        static Button CreateTextButton(Transform parent,string name,string caption,Rect rect,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            Place(go.GetComponent<RectTransform>(),rect);Image image=go.GetComponent<Image>();image.color=new Color(.29f,.19f,.09f,.98f);
            Button button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            CreateLabel(go.transform,"Label",caption,new Rect(0,0,rect.width,rect.height),17,Gold(),TextAnchor.MiddleCenter);return button;
        }

        static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;}
        static void Place(RectTransform rect,Rect area){rect.anchorMin=new Vector2(0,1);rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(area.x,-area.y);rect.sizeDelta=new Vector2(area.width,area.height);}
        static Color Gold(){return new Color(.96f,.82f,.51f);}
    }
}
