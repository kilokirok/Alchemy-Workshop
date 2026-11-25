using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    public sealed class AlchemyUiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject actions;
        public float hoverScale = 1.15f;
        public bool raiseCanvas;
        public RectTransform hoverBounds;
        public Transform keepAbove;

        Vector3 originalScale;
        Quaternion originalRotation;
        Vector2 originalPosition;
        int originalSiblingIndex;
        int keepAboveSiblingIndex;
        Canvas hoverCanvas;
        int originalSortingOrder;
        bool originalOverrideSorting;
        RectTransform rectTransform;
        Coroutine hoverAnimation;
        Shadow hoverShadow;
        bool addedHoverShadow;

        void Awake() { CaptureBase(); }

        public void CaptureBase()
        {
            rectTransform=transform as RectTransform;
            originalScale=transform.localScale;
            originalRotation=transform.localRotation;
            originalPosition=rectTransform!=null?rectTransform.anchoredPosition:Vector2.zero;
            originalSiblingIndex=transform.GetSiblingIndex();
            if(keepAbove!=null)keepAboveSiblingIndex=keepAbove.GetSiblingIndex();
            hoverShadow=GetComponent<Shadow>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if(gameObject.name=="MarketCard"||gameObject.name=="ReservedCardSlot")AlchemySfx.Play("card_hover");
            SetCanvasRaised(true);
            if(actions!=null)actions.SetActive(true);
            AddHoverShadow();
            if(rectTransform==null)rectTransform=transform as RectTransform;
            if(rectTransform==null)return;

            if(hoverAnimation!=null)StopCoroutine(hoverAnimation);
            Vector3 startScale=transform.localScale;
            Quaternion startRotation=transform.localRotation;
            Vector2 startPosition=rectTransform.anchoredPosition;
            Vector2 targetPosition=originalPosition+new Vector2(-rectTransform.sizeDelta.x*(hoverScale-1f)*.5f,
                rectTransform.sizeDelta.y*(hoverScale-1f)*.5f+7f);
            Vector3 targetScale=originalScale*hoverScale;
            Quaternion targetRotation=originalRotation;
            if(eventData!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,eventData.position,eventData.enterEventCamera,out Vector2 pointerLocal))
            {
                float width=Mathf.Max(1f,rectTransform.rect.width),height=Mathf.Max(1f,rectTransform.rect.height);
                float tiltX=pointerLocal.y/height*-8f;
                float tiltY=pointerLocal.x/width*8f;
                targetRotation=originalRotation*Quaternion.Euler(tiltX,tiltY,0f);
            }

            transform.localScale=targetScale;rectTransform.anchoredPosition=targetPosition;ClampInsideBounds();targetPosition=rectTransform.anchoredPosition;
            transform.localScale=startScale;transform.localRotation=startRotation;rectTransform.anchoredPosition=startPosition;
            hoverAnimation=StartCoroutine(Animate(startScale,targetScale,startRotation,targetRotation,startPosition,targetPosition,false));
            if(!raiseCanvas)transform.SetAsLastSibling();
            if(!raiseCanvas&&keepAbove!=null)keepAbove.SetAsLastSibling();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if(actions!=null)actions.SetActive(false);
            if(hoverAnimation!=null)StopCoroutine(hoverAnimation);
            if(rectTransform!=null)
                hoverAnimation=StartCoroutine(Animate(transform.localScale,originalScale,transform.localRotation,originalRotation,
                    rectTransform.anchoredPosition,originalPosition,true));
            else transform.localScale=originalScale;
            SetCanvasRaised(false);
        }

        IEnumerator Animate(Vector3 fromScale,Vector3 toScale,Quaternion fromRotation,Quaternion toRotation,
            Vector2 fromPosition,Vector2 toPosition,bool restoreSibling)
        {
            const float duration=.12f;
            float elapsed=0f;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/duration));
                transform.localScale=Vector3.LerpUnclamped(fromScale,toScale,t);
                transform.localRotation=Quaternion.SlerpUnclamped(fromRotation,toRotation,t);
                if(rectTransform!=null)rectTransform.anchoredPosition=Vector2.LerpUnclamped(fromPosition,toPosition,t);
                yield return null;
            }
            transform.localScale=toScale;transform.localRotation=toRotation;
            if(rectTransform!=null)rectTransform.anchoredPosition=toPosition;
            if(restoreSibling)
            {
                if(!raiseCanvas&&transform.parent!=null)transform.SetSiblingIndex(Mathf.Clamp(originalSiblingIndex,0,transform.parent.childCount-1));
                if(!raiseCanvas&&keepAbove!=null&&keepAbove.parent!=null)keepAbove.SetSiblingIndex(Mathf.Clamp(keepAboveSiblingIndex,0,keepAbove.parent.childCount-1));
                if(addedHoverShadow&&hoverShadow!=null)hoverShadow.enabled=false;
            }
            hoverAnimation=null;
        }

        void AddHoverShadow()
        {
            if(hoverShadow==null)
            {
                hoverShadow=gameObject.AddComponent<Shadow>();
                addedHoverShadow=true;
            }
            hoverShadow.effectColor=new Color(.02f,.01f,0f,.72f);
            hoverShadow.effectDistance=new Vector2(4f,-5f);
            hoverShadow.enabled=true;
        }

        void ClampInsideBounds()
        {
            if(hoverBounds==null||rectTransform==null||rectTransform.parent==null)return;

            Vector3[] corners=new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            float minX=float.PositiveInfinity,minY=float.PositiveInfinity;
            float maxX=float.NegativeInfinity,maxY=float.NegativeInfinity;
            foreach(Vector3 corner in corners)
            {
                Vector3 local=hoverBounds.InverseTransformPoint(corner);
                minX=Mathf.Min(minX,local.x);minY=Mathf.Min(minY,local.y);
                maxX=Mathf.Max(maxX,local.x);maxY=Mathf.Max(maxY,local.y);
            }

            Rect bounds=hoverBounds.rect;
            float offsetX=minX<bounds.xMin?bounds.xMin-minX:0f;
            if(maxX+offsetX>bounds.xMax)offsetX+=bounds.xMax-(maxX+offsetX);
            float offsetY=minY<bounds.yMin?bounds.yMin-minY:0f;
            if(maxY+offsetY>bounds.yMax)offsetY+=bounds.yMax-(maxY+offsetY);

            Transform parent=rectTransform.parent;
            Vector3 parentOffset=parent.InverseTransformVector(hoverBounds.TransformVector(new Vector3(offsetX,offsetY,0f)));
            rectTransform.anchoredPosition+=new Vector2(parentOffset.x,parentOffset.y);
        }

        void SetCanvasRaised(bool raised)
        {
            if(!raiseCanvas)return;
            if(hoverCanvas==null)
            {
                hoverCanvas=GetComponent<Canvas>();
                if(hoverCanvas==null)hoverCanvas=gameObject.AddComponent<Canvas>();
                originalSortingOrder=hoverCanvas.sortingOrder;
                originalOverrideSorting=hoverCanvas.overrideSorting;
                if(GetComponent<GraphicRaycaster>()==null)gameObject.AddComponent<GraphicRaycaster>();
            }
            hoverCanvas.overrideSorting=raised||originalOverrideSorting;
            hoverCanvas.sortingOrder=raised?100:originalSortingOrder;
        }
    }
}
