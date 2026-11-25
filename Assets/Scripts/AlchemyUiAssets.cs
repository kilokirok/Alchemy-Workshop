using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    public static class AlchemyUiAssets
    {
        static Material circleMaterial;

        public static Sprite LoadSprite(string path)
        {
            Sprite sprite=Resources.Load<Sprite>(path);
            if(sprite!=null)return sprite;
            Texture2D texture=Resources.Load<Texture2D>(path);
            return texture==null?null:Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100f);
        }

        public static Button CreateCircleButton(Transform parent,string name,string spritePath,Vector2 topRightInset,float size,UnityAction onClick,RectTransform bounds=null)
        {
            Sprite sprite=LoadSprite(spritePath);
            if(parent==null||sprite==null)return null;
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            go.transform.SetParent(parent,false);
            RectTransform rect=go.GetComponent<RectTransform>();
            rect.anchorMin=Vector2.one;rect.anchorMax=Vector2.one;rect.pivot=Vector2.one;
            rect.anchoredPosition=new Vector2(-topRightInset.x,-topRightInset.y);rect.sizeDelta=new Vector2(size,size);
            var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=true;
            if(circleMaterial==null)
            {
                Shader shader=Resources.Load<Shader>("Alchemy/UI/AlchemyCircleCrop");
                if(shader==null)shader=Shader.Find("UI/AlchemyCircleCrop");
                if(shader!=null)circleMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            if(circleMaterial!=null)image.material=circleMaterial;
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(onClick);
            var hover=go.AddComponent<AlchemyUiHover>();hover.hoverScale=1.08f;hover.hoverBounds=bounds!=null?bounds:parent as RectTransform;hover.CaptureBase();
            return button;
        }

        public static Button CreateBannerButton(Transform parent,string name,string spritePath,Rect rect,UnityAction onClick,RectTransform bounds=null)
        {
            Sprite sprite=LoadSprite(spritePath);
            if(parent==null||sprite==null)return null;
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            go.transform.SetParent(parent,false);
            RectTransform transform=go.GetComponent<RectTransform>();
            transform.anchorMin=new Vector2(0,1);transform.anchorMax=new Vector2(0,1);transform.pivot=new Vector2(0,1);
            transform.anchoredPosition=new Vector2(rect.x,-rect.y);transform.sizeDelta=new Vector2(rect.width,rect.height);
            var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=true;
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(onClick);
            var hover=go.AddComponent<AlchemyUiHover>();hover.hoverScale=1.035f;hover.hoverBounds=bounds!=null?bounds:parent as RectTransform;hover.CaptureBase();
            return button;
        }
    }

    public static class AlchemyUiActions
    {
        public static void Quit()
        {
            Time.timeScale=1f;
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
        }
    }
}
