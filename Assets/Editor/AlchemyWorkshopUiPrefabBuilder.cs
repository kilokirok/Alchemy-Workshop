using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    /// <summary>Creates the reusable UGUI tile prefabs once when the editor loads.</summary>
    [InitializeOnLoad]
    static class AlchemyWorkshopUiPrefabBuilder
    {
        const string PrefabFolder = "Assets/Sprites/Resources/Alchemy/UI";

        static AlchemyWorkshopUiPrefabBuilder()
        {
            EditorApplication.delayCall += EnsurePrefabs;
        }

        static void EnsurePrefabs()
        {
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            CreateCanvasIfMissing();
            EnsureWidget("MarketCardTile", true, Color.clear);
            EnsureWidget("ResourceSlot", false, Color.clear);
            EnsureWidget("PatronTile", false, new Color(.025f, .035f, .045f, .84f));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void CreateCanvasIfMissing()
        {
            string path=PrefabFolder+"/AlchemyWorkshopCanvas.prefab";
            if(File.Exists(path))return;
            var root=new GameObject("AlchemyWorkshopCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            Stretch(root.GetComponent<RectTransform>());
            CreateStretchChild(root.transform,"Background",typeof(Image));
            CreateStretchChild(root.transform,"UI",null);
            PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
        }

        static GameObject CreateStretchChild(Transform parent,string name,System.Type graphic)
        {
            var components=graphic==null?new[]{typeof(RectTransform)}:new[]{typeof(RectTransform),typeof(CanvasRenderer),graphic};
            var go=new GameObject(name,components);go.transform.SetParent(parent,false);Stretch(go.GetComponent<RectTransform>());
            if(graphic==typeof(Image))go.GetComponent<Image>().raycastTarget=false;
            return go;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
        }

        static void EnsureWidget(string name, bool hover, Color tint)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            bool existed=File.Exists(path);
            var root=existed?PrefabUtility.LoadPrefabContents(path):new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(CanvasGroup));
            root.name=name;
            var image=root.GetComponent<Image>();if(image==null)image=root.AddComponent<Image>();
            image.color=tint;image.raycastTarget=hover;
            if(hover&&root.GetComponent<AlchemyUiHover>()==null)root.AddComponent<AlchemyUiHover>();
            PrefabUtility.SaveAsPrefabAsset(root,path);
            if(existed)PrefabUtility.UnloadPrefabContents(root);else Object.DestroyImmediate(root);
        }
    }
}
