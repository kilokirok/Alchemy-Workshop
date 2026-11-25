using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AlchemyWorkshop
{
    /// <summary>UGUI presentation layer. Game rules and turn state remain owned by AlchemyGame.</summary>
    public sealed class AlchemyWorkshopCanvasView : MonoBehaviour
    {
        Canvas canvas;
        RectTransform dynamicRoot, animationRoot;
        AlchemyGame game;
        GameConfigSO config;
        Sprite[] icons, frames, backs, displayBacks;
        Sprite patronFrame, background;
        Sprite artWellSprite;
        Texture2D artWellTexture;
        Sprite buyableGlowSprite;
        Texture2D buyableGlowTexture;
        Image backgroundImage;
        readonly Dictionary<Sprite,Sprite> portraitCrops=new Dictionary<Sprite,Sprite>();
        readonly Dictionary<Sprite,Sprite> cardArtCrops=new Dictionary<Sprite,Sprite>();
        readonly Dictionary<int,AlchemyCardSO> lastMarketCards=new Dictionary<int,AlchemyCardSO>();
        readonly HashSet<int> marketSlotsToFlip=new HashSet<int>();
        GameObject canvasPrefab, cardTilePrefab, resourceSlotPrefab, patronTilePrefab;
        Sprite countBubble,countPill;
        Texture2D countBubbleTexture,countPillTexture;
        Material blackKeyMaterial,frameKeyMaterial,backKeyMaterial;
        readonly List<ResourceType> selected = new List<ResourceType>();
        bool showOwned;
        string supplyNotice;
        string lastToastMessage;
        GameObject actionToast;
        Coroutine toastRoutine;
        Font font;
        static readonly ResourceType[] resourceOrder = { ResourceType.GreenHerb, ResourceType.BluePotion, ResourceType.VioletCrystal, ResourceType.RedMineral, ResourceType.AmberSulfur };
        static readonly Color[] resourceColors = { new Color(.29f,.62f,.36f),new Color(.28f,.52f,.83f),new Color(.58f,.38f,.77f),new Color(.78f,.23f,.2f),new Color(.84f,.58f,.2f),new Color(.78f,.72f,.43f) };

        System.Action onRestart;
        System.Action onPause;
        public void Initialize(AlchemyGame model, GameConfigSO settings, Sprite[] resourceIcons, Sprite[] cardFrames, Sprite[] cardBacks, Sprite patronTileFrame, Sprite boardBackground, System.Action restartGame, System.Action openPauseMenu)
        {
            game=model; config=settings; icons=resourceIcons; frames=cardFrames; backs=cardBacks; patronFrame=patronTileFrame; background=boardBackground; onRestart=restartGame; onPause=openPauseMenu;
            BuildCanvas(); Refresh();
            ShowActionToast(game.State.message);
        }
        public void SetGame(AlchemyGame model){game=model;selected.Clear();showOwned=false;lastToastMessage=null;lastMarketCards.Clear();Refresh();ShowActionToast(game.State.message);}

        public void ShowActionToast(string message)
        {
            if(string.IsNullOrEmpty(message)||animationRoot==null||message==lastToastMessage)return;
            lastToastMessage=message;
            if(toastRoutine!=null)StopCoroutine(toastRoutine);
            if(actionToast!=null)Destroy(actionToast);
            actionToast=Node(animationRoot,"ActionToast",new Rect(610,122,700,52));
            var group=actionToast.AddComponent<CanvasGroup>();group.alpha=0f;
            Panel(actionToast.transform,"ToastFrame",new Rect(0,0,700,52),new Color(.035f,.025f,.016f,.94f));
            Label(actionToast.transform,ToEnglish(message),new Rect(18,3,664,46),16,Gold(),TextAnchor.MiddleCenter,true);
            toastRoutine=StartCoroutine(FadeToast(actionToast,group));
        }

        public void ShowStageUnlockBanner(int stage)
        {
            if(animationRoot==null)return;
            StartCoroutine(StageUnlockCelebration(stage));
        }

        IEnumerator FadeToast(GameObject toast,CanvasGroup group)
        {
            float elapsed=0f;
            while(elapsed<.18f){elapsed+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(elapsed/.18f);yield return null;}
            yield return new WaitForSecondsRealtime(1.65f);
            elapsed=0f;
            while(elapsed<.25f){elapsed+=Time.unscaledDeltaTime;group.alpha=1f-Mathf.Clamp01(elapsed/.25f);yield return null;}
            if(toast!=null)Destroy(toast);
            if(actionToast==toast)actionToast=null;
            toastRoutine=null;
        }

        IEnumerator StageUnlockCelebration(int stage)
        {
            var root=Node(animationRoot,"StageUnlockCelebration",new Rect(0,0,1920,1080));
            var group=root.AddComponent<CanvasGroup>();group.alpha=0f;
            Color tint=stage>=3?new Color(.68f,.42f,1f,.13f):new Color(1f,.69f,.24f,.13f);
            var wash=ImageNode(root.transform,"StageWash",new Rect(0,0,1920,1080),tint);wash.raycastTarget=false;
            var plate=Panel(root.transform,"StageBanner",new Rect(490,410,940,170),new Color(.035f,.025f,.016f,.96f));
            plate.raycastTarget=false;
            Label(root.transform,"WORKSHOP STAGE "+(stage==2?"II":"III")+" UNLOCKED",new Rect(520,426,880,64),34,Gold(),TextAnchor.MiddleCenter,true);
            Label(root.transform,"New alchemical cards are now available.",new Rect(530,492,860,48),18,Color.white,TextAnchor.MiddleCenter,false);

            const int particleCount=14;
            var particles=new RectTransform[particleCount];
            var origins=new Vector2[particleCount];
            var offsets=new Vector2[particleCount];
            for(int i=0;i<particleCount;i++)
            {
                float angle=(Mathf.PI*2f*i)/particleCount;
                origins[i]=new Vector2(960f,495f);
                offsets[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(150f+(i%4)*44f);
                var spark=ImageNode(root.transform,"StageSpark",new Rect(origins[i].x-5,origins[i].y-5,10,10),i%2==0?Gold():new Color(.65f,.9f,1f,.95f));
                spark.raycastTarget=false;particles[i]=spark.rectTransform;
            }

            float elapsed=0f,duration=1.15f;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.Clamp01(elapsed/duration);
                group.alpha=t<.18f?t/.18f:t>.78f?(1f-t)/.22f:1f;
                wash.color=new Color(tint.r,tint.g,tint.b,tint.a*Mathf.Sin(Mathf.PI*t));
                for(int i=0;i<particles.Length;i++)
                {
                    Vector2 pos=origins[i]+offsets[i]*t;
                    Place(particles[i],new Rect(pos.x-5,pos.y-5,10,10));
                    particles[i].localRotation=Quaternion.Euler(0f,0f,t*210f);
                }
                yield return null;
            }
            if(root!=null)Destroy(root);
        }

        void OnDestroy()
        {
            if(countBubble!=null)Destroy(countBubble);
            if(countBubbleTexture!=null)Destroy(countBubbleTexture);
            if(countPill!=null)Destroy(countPill);
            if(countPillTexture!=null)Destroy(countPillTexture);
            if(artWellSprite!=null)Destroy(artWellSprite);
            if(artWellTexture!=null)Destroy(artWellTexture);
            if(buyableGlowSprite!=null)Destroy(buyableGlowSprite);
            if(buyableGlowTexture!=null)Destroy(buyableGlowTexture);
            foreach(var crop in portraitCrops.Values)if(crop!=null)Destroy(crop);
            foreach(var crop in cardArtCrops.Values)if(crop!=null)Destroy(crop);
            if(blackKeyMaterial!=null)Destroy(blackKeyMaterial);
            if(frameKeyMaterial!=null)Destroy(frameKeyMaterial);
            if(backKeyMaterial!=null)Destroy(backKeyMaterial);
            if(displayBacks!=null)foreach(var sprite in displayBacks)if(sprite!=null)Destroy(sprite);
        }

        void BuildCanvas()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvasPrefab=Resources.Load<GameObject>("Alchemy/UI/AlchemyWorkshopCanvas");
            cardTilePrefab=Resources.Load<GameObject>("Alchemy/UI/MarketCardTile");
            resourceSlotPrefab=Resources.Load<GameObject>("Alchemy/UI/ResourceSlot");
            patronTilePrefab=Resources.Load<GameObject>("Alchemy/UI/PatronTile");
            countBubble=CreateCountBubble();
            countPill=CreateCountPill();
            artWellSprite=CreateArtWellSprite();
            buyableGlowSprite=CreateBuyableGlowSprite();
            Shader blackKeyShader=Resources.Load<Shader>("Alchemy/UI/AlchemyBlackKey");
            if(blackKeyShader==null)blackKeyShader=Shader.Find("UI/AlchemyBlackKey");
            if(blackKeyShader!=null)blackKeyMaterial=new Material(blackKeyShader){hideFlags=HideFlags.HideAndDontSave};
            if(blackKeyShader!=null)
            {
                frameKeyMaterial=new Material(blackKeyShader){hideFlags=HideFlags.HideAndDontSave};
                frameKeyMaterial.SetFloat("_OuterCutout",1f);
                frameKeyMaterial.SetFloat("_EdgeX",.08f);
                frameKeyMaterial.SetFloat("_EdgeY",.035f);
                backKeyMaterial=new Material(blackKeyShader){hideFlags=HideFlags.HideAndDontSave};
                backKeyMaterial.SetFloat("_OuterCutout",1f);
                backKeyMaterial.SetFloat("_EdgeX",.03f);
                backKeyMaterial.SetFloat("_EdgeY",.025f);
                backKeyMaterial.SetVector("_UVRect",new Vector4(.178f,.033f,.645f,.933f));
            }
            displayBacks=new Sprite[backs.Length];
            for(int i=0;i<backs.Length;i++)if(backs[i]!=null)displayBacks[i]=CreateDeckBackSprite(backs[i]);
            var canvasObject=canvasPrefab!=null?Instantiate(canvasPrefab,transform,false):new GameObject("Alchemy Workshop Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObject.name="Alchemy Workshop Canvas";
            canvasObject.transform.SetParent(transform,false);
            canvas=canvasObject.GetComponent<Canvas>();
            Camera uiCamera=Camera.main!=null?Camera.main:FindFirstObjectByType<Camera>();
            canvas.renderMode=uiCamera!=null?RenderMode.ScreenSpaceCamera:RenderMode.ScreenSpaceOverlay;
            if(uiCamera!=null)
            {
                uiCamera.orthographic=false;uiCamera.fieldOfView=60f;
                canvas.worldCamera=uiCamera;
                canvas.planeDistance=Mathf.Max(1f,Vector3.Dot(uiCamera.transform.forward,canvas.transform.position-uiCamera.transform.position));
            }
            var canvasRect=canvasObject.GetComponent<RectTransform>();canvasRect.anchorMin=Vector2.zero;canvasRect.anchorMax=Vector2.one;canvasRect.offsetMin=Vector2.zero;canvasRect.offsetMax=Vector2.zero;
            var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var fillObject=new GameObject("CanvasFill",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));fillObject.transform.SetParent(canvasObject.transform,false);fillObject.transform.SetAsFirstSibling();
            var fillRect=fillObject.GetComponent<RectTransform>();fillRect.anchorMin=Vector2.zero;fillRect.anchorMax=Vector2.one;fillRect.offsetMin=Vector2.zero;fillRect.offsetMax=Vector2.zero;
            var fillImage=fillObject.GetComponent<Image>();fillImage.color=new Color(.025f,.025f,.03f,1f);fillImage.raycastTarget=false;
            if(FindFirstObjectByType<EventSystem>()==null)
            {
                new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            }
            Transform bgTransform=canvasObject.transform.Find("Background");
            if(bgTransform==null)
            {
                var backgroundObject=new GameObject("Background",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                backgroundObject.transform.SetParent(canvasObject.transform,false);
                var backgroundRect=backgroundObject.GetComponent<RectTransform>();backgroundRect.anchorMin=Vector2.zero;backgroundRect.anchorMax=Vector2.one;backgroundRect.offsetMin=Vector2.zero;backgroundRect.offsetMax=Vector2.zero;
                bgTransform=backgroundObject.transform;
            }
            Image bg=bgTransform.GetComponent<Image>();
            if(bg==null)bg=bgTransform.gameObject.AddComponent<Image>();
            backgroundImage=bg;
            bg.raycastTarget=false;
            if(background!=null){bg.sprite=background;bg.type=Image.Type.Simple;bg.preserveAspect=true;}
            FitBoardRect(bg.rectTransform);
            Transform ui=canvasObject.transform.Find("UI");
            if(ui==null)
            {
                var uiObject=new GameObject("UI",typeof(RectTransform));uiObject.transform.SetParent(canvasObject.transform,false);ui=uiObject.transform;
            }
            var uiRect=ui.GetComponent<RectTransform>();
            uiRect.anchorMin=Vector2.zero;uiRect.anchorMax=Vector2.one;uiRect.offsetMin=Vector2.zero;uiRect.offsetMax=Vector2.zero;
            FitBoardRect(uiRect);
            var contentObject=new GameObject("UIContent",typeof(RectTransform));contentObject.transform.SetParent(ui,false);
            dynamicRoot=contentObject.GetComponent<RectTransform>();dynamicRoot.anchorMin=new Vector2(0,1);dynamicRoot.anchorMax=new Vector2(0,1);dynamicRoot.pivot=new Vector2(0,1);dynamicRoot.anchoredPosition=Vector2.zero;dynamicRoot.sizeDelta=new Vector2(1920,1080);
            var animationObject=new GameObject("UIAnimations",typeof(RectTransform));animationObject.transform.SetParent(ui,false);
            animationRoot=animationObject.GetComponent<RectTransform>();animationRoot.anchorMin=new Vector2(0,1);animationRoot.anchorMax=new Vector2(0,1);animationRoot.pivot=new Vector2(0,1);animationRoot.anchoredPosition=Vector2.zero;animationRoot.sizeDelta=new Vector2(1920,1080);
            AlchemyUiAssets.CreateCircleButton(canvasObject.transform,"Pause Menu Button","Alchemy/Menu/Pause/Button_SettingsCircle",
                new Vector2(58,58),92,()=>{if(onPause!=null)onPause();},canvasRect);
        }

        static void FitBoardRect(RectTransform rect)
        {
            var fitter=rect.GetComponent<AspectRatioFitter>();if(fitter==null)fitter=rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fitter.aspectRatio=16f/9f;
        }

        public void SetBackground(Sprite sprite)
        {
            if(sprite==null)return;
            background=sprite;
            if(backgroundImage==null)return;
            backgroundImage.sprite=sprite;
            backgroundImage.type=Image.Type.Simple;
            backgroundImage.preserveAspect=true;
        }

        static Sprite CreateDeckBackSprite(Sprite source)
        {
            Texture2D texture=source.texture;
            Rect contentRect=new Rect(texture.width*.178f,texture.height*.033f,texture.width*.645f,texture.height*.933f);
            var sprite=Sprite.Create(texture,contentRect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name=source.name+"_CardAspectCrop";sprite.hideFlags=HideFlags.HideAndDontSave;return sprite;
        }

        void LateUpdate()
        {
            if(dynamicRoot==null)return;
            var boardRect=dynamicRoot.parent as RectTransform;if(boardRect==null)return;
            float scale=boardRect.rect.width/1920f;
            dynamicRoot.localScale=new Vector3(scale,scale,1f);
            if(animationRoot!=null)animationRoot.localScale=new Vector3(scale,scale,1f);
        }

        public void Refresh()
        {
            if(dynamicRoot==null||game==null)return;
            marketSlotsToFlip.Clear();
            for(int tier=1;tier<=3;tier++)
                for(int slot=0;slot<config.marketSlotsPerTier;slot++)
                {
                    int key=tier*100+slot;
                    AlchemyCardSO current=game.State.marketSlots[tier][slot];
                    if(lastMarketCards.TryGetValue(key,out AlchemyCardSO previous)&&previous!=current&&current!=null)marketSlotsToFlip.Add(key);
                    lastMarketCards[key]=current;
                }
            for(int i=dynamicRoot.childCount-1;i>=0;i--)Destroy(dynamicRoot.GetChild(i).gameObject);
            Header(); Patrons(); Board(); Inventory(); Reserved();
            if(showOwned)OwnedCards();
            if(game.State.currentPhase==GamePhase.PlayerChoosingPatron)PatronModal();
            if(game.State.currentPhase==GamePhase.GameOver)GameOver();
        }

        void Header()
        {
            var state=game.State;
            if(state.players.Count<2)return;
            PlayerState active=state.CurrentPlayer;
            string turnLabel=active.isAI?active.playerName+" is thinking":"Your turn";
            Label(dynamicRoot,(state.isFinalRound?"FINAL ROUND":"ROUND")+"  "+state.turnCount,new Rect(34,12,330,28),19,Gold(),TextAnchor.MiddleLeft,true);
            Label(dynamicRoot,turnLabel,new Rect(34,42,330,24),15,Color.white,TextAnchor.MiddleLeft,true);
            for(int playerIndex=1;playerIndex<state.players.Count;playerIndex++)
            {
                PlayerState opponent=state.players[playerIndex];
                float x=420+(playerIndex-1)*375;
                Panel(dynamicRoot,"OpponentSummary",new Rect(x,10,350,98),new Color(.025f,.03f,.035f,.79f));
                Label(dynamicRoot,opponent.playerName+"  ·  "+opponent.victoryPoints+" VP",new Rect(x+10,11,330,20),14,Gold(),TextAnchor.MiddleLeft,true);
                Label(dynamicRoot,"Tokens "+opponent.TotalTokens+"/"+config.maxPlayerTokens+"  ·  Reserved "+opponent.reservedCards.Count+"/"+config.maxReservedCards,
                    new Rect(x+10,31,330,15),9,new Color(.84f,.79f,.68f),TextAnchor.MiddleLeft,true);
                if(state.players.Count==2)
                {
                    const float labelWidth=100f;
                    for(int i=0;i<resourceOrder.Length;i++)
                    {
                        ResourceType resource=resourceOrder[i];
                        float labelX=x+92+i*110f;
                        int owned=opponent.ownedCards.Count(card=>card.discountBonus==resource);
                        Label(dynamicRoot,"C "+owned+"  /  T "+GameRules.Get(opponent.tokens,resource),
                            new Rect(labelX,137,labelWidth,18),9,Color.white,TextAnchor.MiddleCenter,true);
                    }
                    float wildLabelX=x+92+resourceOrder.Length*110f;
                    Label(dynamicRoot,"Wild "+GameRules.Get(opponent.tokens,ResourceType.WildShard),
                        new Rect(wildLabelX,137,labelWidth,18),9,Color.white,TextAnchor.MiddleCenter,true);
                }
                else
                {
                    string[] abbreviations={"H","W","C","F","S"};
                    string resourceSummary="";
                    for(int i=0;i<resourceOrder.Length;i++)
                    {
                        ResourceType resource=resourceOrder[i];
                        if(i>0)resourceSummary+="   ";
                        resourceSummary+=abbreviations[i]+" "+GameRules.Get(opponent.discounts,resource)+"/"+GameRules.Get(opponent.tokens,resource);
                    }
                    resourceSummary+="   Wild "+GameRules.Get(opponent.tokens,ResourceType.WildShard);
                    Label(dynamicRoot,resourceSummary,new Rect(x+10,51,330,20),9,Color.white,TextAnchor.MiddleLeft,true);
                }
            }
            if(!string.IsNullOrEmpty(supplyNotice))Label(dynamicRoot,supplyNotice,new Rect(620,125,500,20),11,new Color(.94f,.86f,.68f),TextAnchor.MiddleCenter,false);
        }

        void SelectSupply(ResourceType resource)
        {
            if(game.State.currentPhase==GamePhase.PlayerDiscardExcess)
            {
                game.Discard(resource,1);
                AlchemySfx.Play("token_lay_1");
                return;
            }
            if(resource==ResourceType.WildShard){supplyNotice="Wild tokens come from reserving a deck card.";Refresh();return;}
            supplyNotice=null;
            if(GameRules.Get(game.State.supply,resource)<=0)return;
            if(game.State.currentPhase==GamePhase.PlayerTurnIdle&&!game.BeginTokenSelection())return;
            if(game.State.currentPhase!=GamePhase.PlayerSelectingTokens)return;
            bool changed=false;
            if(selected.Contains(resource)){selected.Remove(resource);changed=true;}
            else if(selected.Count<config.distinctTokensPerTurn){selected.Add(resource);changed=true;}
            if(selected.Count==0)game.CancelTokenSelection();
            if(changed)PlayTokenSelectSound();
            Refresh();
        }

        static void PlayTokenSelectSound(){AlchemySfx.PlayRandom("token_select_1","token_select_2","token_select_3");}

        GameObject CountBubble(Transform parent,int value,Rect rect)
        {
            GameObject bubble=Node(parent,"SupplyCountBubble",rect);
            var image=ImageNode(bubble.transform,"BubbleBackground",new Rect(0,0,rect.width,rect.height),Color.white);image.sprite=countBubble;image.preserveAspect=true;image.raycastTarget=false;
            Label(bubble.transform,value.ToString(),new Rect(0,0,rect.width,rect.height),16,Color.white,TextAnchor.MiddleCenter,true);
            return bubble;
        }

        void CountPill(Transform parent,int value,Rect rect)
        {
            var image=ImageNode(parent,"DeckCountPill",rect,Color.white);image.sprite=countPill;image.type=Image.Type.Sliced;image.raycastTarget=false;
            Label(parent,value.ToString(),rect,11,Color.white,TextAnchor.MiddleCenter,true);
        }

        Sprite CreateCountBubble()
        {
            const int size=48;countBubbleTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);countBubbleTexture.hideFlags=HideFlags.HideAndDontSave;
            Vector2 center=new Vector2((size-1)*.5f,(size-1)*.5f);float radius=size*.47f;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float distance=Vector2.Distance(new Vector2(x,y),center);Color pixel=new Color(.035f,.028f,.02f,.94f);pixel.a*=Mathf.Clamp01(radius-distance+1f);countBubbleTexture.SetPixel(x,y,pixel);
            }
            countBubbleTexture.Apply();var sprite=Sprite.Create(countBubbleTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);sprite.hideFlags=HideFlags.HideAndDontSave;return sprite;
        }

        Sprite CreateCountPill()
        {
            const int width=96,height=40;const float radius=19f;
            countPillTexture=new Texture2D(width,height,TextureFormat.RGBA32,false);countPillTexture.hideFlags=HideFlags.HideAndDontSave;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float nearestX=Mathf.Clamp(x,radius,width-1-radius);
                float distance=Vector2.Distance(new Vector2(x,y),new Vector2(nearestX,(height-1)*.5f));
                float alpha=Mathf.Clamp01(radius-distance+1f);
                countPillTexture.SetPixel(x,y,new Color(.025f,.02f,.015f,.88f*alpha));
            }
            countPillTexture.Apply();
            countPill=Sprite.Create(countPillTexture,new Rect(0,0,width,height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
            countPill.hideFlags=HideFlags.HideAndDontSave;return countPill;
        }

        Sprite CreateArtWellSprite()
        {
            const int size=64;
            artWellTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);artWellTexture.hideFlags=HideFlags.HideAndDontSave;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float nx=(x-(size-1)*.5f)/((size-1)*.5f),ny=(y-(size-1)*.5f)/((size-1)*.5f);
                float radius=Mathf.Sqrt(nx*nx+ny*ny);
                float value=Mathf.Clamp(.84f-.32f*radius+.06f*ny,.36f,.9f);
                artWellTexture.SetPixel(x,y,new Color(value,value,value,1f));
            }
            artWellTexture.Apply();
            var sprite=Sprite.Create(artWellTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
            sprite.name="AlchemyArtWellGradient";sprite.hideFlags=HideFlags.HideAndDontSave;return sprite;
        }

        Sprite CreateBuyableGlowSprite()
        {
            const int size=64;buyableGlowTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);buyableGlowTexture.hideFlags=HideFlags.HideAndDontSave;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(size-1f),v=y/(size-1f);
                float edge=Mathf.Min(Mathf.Min(u,1f-u),Mathf.Min(v,1f-v));
                float ring=Mathf.Exp(-Mathf.Pow((edge-.105f)/.09f,2f));
                float alpha=ring*.82f;
                buyableGlowTexture.SetPixel(x,y,new Color(1f,1f,1f,alpha));
            }
            buyableGlowTexture.Apply();
            var sprite=Sprite.Create(buyableGlowTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
            sprite.name="AlchemyBuyableCardSoftGlow";sprite.hideFlags=HideFlags.HideAndDontSave;return sprite;
        }

        Sprite GetCroppedSprite(Sprite source,Dictionary<Sprite,Sprite> cache,string suffix)
        {
            if(source==null)return null;
            Sprite cached;if(cache.TryGetValue(source,out cached))return cached;
            Rect sourceRect=source.rect;
            Rect cropRect=new Rect(sourceRect.x+sourceRect.width*.118f,sourceRect.y+sourceRect.height*.118f,sourceRect.width*.764f,sourceRect.height*.783f);
            var crop=Sprite.Create(source.texture,cropRect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            crop.name=source.name+suffix;crop.hideFlags=HideFlags.HideAndDontSave;cache[source]=crop;return crop;
        }

        Sprite PatronPortrait(Sprite source){return GetCroppedSprite(source,portraitCrops,"_PortraitCrop");}
        Sprite CardArtwork(Sprite source){return GetCroppedSprite(source,cardArtCrops,"_ArtCrop");}

        void Patrons()
        {
            Label(dynamicRoot,"Nobles",new Rect(34,140,255,26),18,Gold(),TextAnchor.MiddleCenter,true);
            for(int i=0;i<Mathf.Min(3,game.State.availablePatrons.Count);i++)
            {
                var p=game.State.availablePatrons[i];float y=175+i*190;
                Panel(dynamicRoot,"NobleCardBorder",new Rect(30,y+8,272,164),new Color(.48f,.34f,.18f,.98f));
                Panel(dynamicRoot,"NobleCardBase",new Rect(33,y+11,266,158),new Color(.035f,.028f,.022f,.96f));
                if(patronFrame!=null)DrawSprite(dynamicRoot,patronFrame,new Rect(36,y+15,120,136),true,true);
                if(p.portrait!=null)DrawSprite(dynamicRoot,PatronPortrait(p.portrait),new Rect(49,y+48,94,70),true,false,false,true);
                var vpBadge=ImageNode(dynamicRoot,"NobleVpBadge",new Rect(134,y+12,28,28),Color.white);vpBadge.sprite=countBubble;vpBadge.preserveAspect=true;vpBadge.raycastTarget=false;
                Label(dynamicRoot,p.victoryPoints.ToString(),new Rect(134,y+12,28,28),14,Gold(),TextAnchor.MiddleCenter,true);
                int nameSize=Mathf.RoundToInt(Mathf.Clamp(12-Mathf.Max(0,p.patronName.Length-11)*.6f,8,12));
                Label(dynamicRoot,p.patronName,new Rect(42,y+134,108,17),nameSize,Gold(),TextAnchor.MiddleCenter,true);
                float requirementX=168f;
                foreach(var req in p.requiredDiscounts)
                {
                    IconCount(dynamicRoot,icons[(int)req.resource],req.amount,new Rect(requirementX,y+68,34,34),14,9);
                    requirementX+=Mathf.Min(42f,126f/Mathf.Max(1,p.requiredDiscounts.Count));
                }
            }
        }

        void Board()
        {
            float[] cardX={625,790,955,1120};
            for(int row=0;row<3;row++)
            {
                int tier=3-row;float y=185+row*185;
                bool unlocked=tier<=game.State.CurrentPlayer.workshopStage;
                for(int slot=0;slot<config.marketSlotsPerTier;slot++)
                {
                    AlchemyCardSO card=game.State.marketSlots[tier][slot];Rect r=new Rect(cardX[slot%cardX.Length],y,132,176);
                    if(card!=null)CardTile(tier,slot,card,r,unlocked);
                }
                Rect deck=new Rect(405,y+20,105,141);
                if(displayBacks[tier-1]!=null)DrawSprite(dynamicRoot,displayBacks[tier-1],deck,true,false,true);
                Panel(dynamicRoot,"DeckTierBadge",new Rect(deck.x+8,deck.y+9,39,19),new Color(.025f,.02f,.015f,.9f));
                Label(dynamicRoot,"T"+tier,new Rect(deck.x+8,deck.y+9,39,19),10,Gold(),TextAnchor.MiddleCenter,true);
                int deckCount=game.State.decks[tier].Count;bool canReserve=CanPlayerAct()&&game.State.CurrentPlayer.reservedCards.Count<config.maxReservedCards&&deckCount>0&&(unlocked||config.allowReserveLockedTier);
                int reserveTier=tier;
                Button(dynamicRoot,"",deck,()=>{if(canReserve){selected.Clear();if(game.ReserveBlind(reserveTier))AlchemySfx.PlayRandom("card_reserve_1","card_reserve_2");}},canReserve);
                if(!canReserve)Panel(dynamicRoot,"DeckDisabled",deck,new Color(0,0,0,.24f));
                CountPill(dynamicRoot,deckCount,new Rect(deck.x+68,deck.y+6,34,24));
                if(!unlocked)
                {
                    int requiredTier=tier-1;
                    int progress=GameRules.Get(game.State.CurrentPlayer.tierCounts,requiredTier);
                    int target=tier==2?config.tier2UnlockCardCount:config.tier3UnlockCardCount;
                    Panel(dynamicRoot,"LockedTierProgress",new Rect(deck.x+4,deck.y+112,97,22),new Color(.015f,.012f,.008f,.9f));
                    Label(dynamicRoot,"LOCKED  "+progress+"/"+target,
                        new Rect(deck.x+5,deck.y+112,95,22),10,Gold(),TextAnchor.MiddleCenter,true);
                }
            }
            ResourceType[] resources={ResourceType.GreenHerb,ResourceType.BluePotion,ResourceType.VioletCrystal,ResourceType.RedMineral,ResourceType.AmberSulfur,ResourceType.WildShard};
            for(int i=0;i<resources.Length;i++)
            {
                ResourceType resource=resources[i];int col=i%2,row=i/2;float x=1300+col*108,y=220+row*160;
                GameObject tokenHit=Node(dynamicRoot,"SupplyTokenHit",new Rect(x+1,y-4,102,102));
                Image hitImage=tokenHit.AddComponent<Image>();hitImage.color=new Color(1,1,1,0);hitImage.raycastTarget=true;
                Button supplyButton=tokenHit.AddComponent<Button>();supplyButton.targetGraphic=hitImage;
                supplyButton.transition=Selectable.Transition.None;
                bool supplyAvailable=resource==ResourceType.WildShard||GameRules.Get(game.State.supply,resource)>0;
                supplyButton.interactable=supplyAvailable;supplyButton.onClick.AddListener(()=>SelectSupply(resource));
                if(icons[(int)resource]!=null)
                {
                    Image tokenImage=ImageNode(tokenHit.transform,"SupplyTokenSprite",new Rect(0,0,102,102),Color.white);
                    tokenImage.sprite=icons[(int)resource];tokenImage.preserveAspect=true;tokenImage.raycastTarget=false;
                    if(blackKeyMaterial!=null)tokenImage.material=blackKeyMaterial;
                }
                GameObject tokenCount=CountBubble(dynamicRoot,GameRules.Get(game.State.supply,resource),new Rect(x+70,y+59,25,25));
                var tokenHover=tokenHit.AddComponent<AlchemyUiHover>();tokenHover.hoverScale=1.18f;tokenHover.hoverBounds=dynamicRoot;tokenHover.keepAbove=tokenCount.transform;tokenHover.CaptureBase();
            }
        }

        void CardTile(int tier,int slot,AlchemyCardSO card,Rect r,bool unlocked)
        {
            PlayerState player=game.State.CurrentPlayer;bool canBuy=CanPlayerAct()&&unlocked&&GameRules.CanBuy(player,card);
            bool canReserve=CanPlayerAct()&&player.reservedCards.Count<config.maxReservedCards&&(unlocked||config.allowReserveLockedTier);
            Sprite frame=frames[Mathf.Clamp(tier-1,0,frames.Length-1)];
            float contentScale=Mathf.Min(r.width/150f,r.height*1.08f/201f);
            float frameWidth=150f*contentScale;
            float frameOffsetX=(r.width-frameWidth)*.5f;
            if(canBuy)
            {
                Image glow=ImageNode(dynamicRoot,"BuyableCardSoftGlow",new Rect(r.x+frameOffsetX-10,r.y-10,frameWidth+20,r.height+20),new Color(1f,.68f,.22f,.76f));
                glow.sprite=buyableGlowSprite;glow.preserveAspect=false;glow.raycastTarget=false;
            }
            var root=Widget(dynamicRoot,"MarketCard",r,Color.white,cardTilePrefab);
            root.sprite=frame;root.type=Image.Type.Simple;root.preserveAspect=true;root.color=frame==null?Color.clear:canBuy?new Color(1f,.94f,.76f,1f):Color.white;root.raycastTarget=true;
            if(frameKeyMaterial!=null)root.material=frameKeyMaterial;
            var content=Node(root.transform,"CardContent",new Rect(frameOffsetX,0,150,201));
            RectTransform contentRect=content.GetComponent<RectTransform>();
            contentRect.anchoredPosition=new Vector2(frameOffsetX,-7f);
            content.transform.localScale=new Vector3(contentScale,contentScale/1.08f,1f);
            Transform face=content.transform;
            if(card.discountBonus!=ResourceType.WildShard)DrawSprite(face,icons[(int)card.discountBonus],new Rect(108,5,34,34));
            if(card.victoryPoints>0)Label(face,card.victoryPoints.ToString(),new Rect(61,1,28,29),19,Gold(),TextAnchor.MiddleCenter,true);
            int cardNameSize=Mathf.RoundToInt(Mathf.Clamp(11-Mathf.Max(0,card.cardName.Length-10)*.25f,7,11));
            Label(face,card.cardName,new Rect(10,24,130,19),cardNameSize,new Color(.2f,.12f,.045f),TextAnchor.MiddleCenter,true);

            Rect artWellRect=new Rect(32,57,86,74);
            Rect artRect=new Rect(24,47,102,88);
            Color attribute=resourceColors[(int)card.discountBonus];
            Color wellTint=new Color(attribute.r*.58f+.05f,attribute.g*.58f+.05f,attribute.b*.58f+.05f,1f);
            Image artWell=Panel(face,"AttributeArtWell",artWellRect,wellTint);artWell.sprite=artWellSprite;
            var artShadow=artWell.gameObject.AddComponent<Shadow>();artShadow.effectColor=new Color(0,0,0,.78f);artShadow.effectDistance=new Vector2(1f,-1f);
            var artOutline=artWell.gameObject.AddComponent<Outline>();artOutline.effectColor=new Color(attribute.r*.62f+.2f,attribute.g*.62f+.2f,attribute.b*.62f+.2f,.85f);artOutline.effectDistance=new Vector2(1f,1f);
            if(card.artwork!=null)DrawSprite(face,CardArtwork(card.artwork),artRect);

            var costs=card.costs.Where(c=>c.amount>0).Take(5).ToList();
            float cell=116f/Mathf.Max(1,costs.Count);
            for(int i=0;i<costs.Count;i++)
            {
                float iconSize=Mathf.Min(25f,cell-5f);float cx=17+i*cell+(cell-iconSize)*.5f;
                DrawSprite(face,icons[(int)costs[i].resource],new Rect(cx,143,iconSize,iconSize));
                Rect number=new Rect(cx+iconSize-8f,151,14,14);
                var badge=ImageNode(face,"CostBadge",number,Color.white);badge.sprite=countBubble;badge.preserveAspect=true;badge.raycastTarget=false;
                Label(face,costs[i].amount.ToString(),number,9,Color.white,TextAnchor.MiddleCenter,true);
            }

            int cardTier=tier,cardSlot=slot;
            var actions=Node(face,"HoverActions",new Rect(5,111,140,25));
            Button(actions.transform,"Buy",new Rect(2,0,60,24),()=>{StartPurchaseTween(card,r);selected.Clear();if(game.BuyMarket(cardTier,cardSlot))AlchemySfx.PlayRandom("card_slide_1","card_slide_2");},canBuy,11);
            Button(actions.transform,"Reserve",new Rect(66,0,72,24),()=>{selected.Clear();if(game.ReserveMarket(cardTier,cardSlot))AlchemySfx.PlayRandom("card_reserve_1","card_reserve_2");},canReserve,10);
            var hover=root.GetComponent<AlchemyUiHover>();if(hover==null)hover=root.gameObject.AddComponent<AlchemyUiHover>();hover.hoverScale=1.15f;hover.hoverBounds=dynamicRoot;hover.CaptureBase();hover.actions=actions.gameObject;
            actions.gameObject.SetActive(false);
            int marketKey=tier*100+slot;
            if(marketSlotsToFlip.Remove(marketKey))StartCoroutine(FlipMarketCard(root.rectTransform));
        }

        IEnumerator FlipMarketCard(RectTransform card)
        {
            if(card==null)yield break;
            const float duration=.28f;
            float elapsed=0f;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/duration));
                card.localRotation=Quaternion.Euler(0f,Mathf.Lerp(90f,0f,t),0f);
                yield return null;
            }
            if(card!=null)card.localRotation=Quaternion.identity;
        }

        void Inventory()
        {
            PlayerState p=game.State.players[0];
            Panel(dynamicRoot,"PlayerSummaryBorder",new Rect(205,790,200,205),new Color(.38f,.27f,.15f,.98f));
            Panel(dynamicRoot,"PlayerSummary",new Rect(208,793,194,199),new Color(.025f,.035f,.045f,.76f));
            Label(dynamicRoot,"Score",new Rect(218,801,82,20),15,new Color(.83f,.79f,.68f),TextAnchor.MiddleLeft,true);
            Label(dynamicRoot,p.victoryPoints+" VP",new Rect(218,822,86,40),26,Gold(),TextAnchor.MiddleLeft,true);
            RectTransform patronSlots=LayoutGuide(dynamicRoot,"MyPatronsGuide",new Rect(305,808,96,32),false,3f);
            for(int i=0;i<3;i++)
            {
                PatronTileSO patron=i<p.claimedPatrons.Count?p.claimedPatrons[i]:null;
                GameObject slot=Node(patronSlots,"MyPatronSlot",new Rect(0,0,30,30/1.08f));SetLayoutSize(slot,30,30);
                Panel(slot.transform,"SlotFrame",new Rect(0,0,30,30/1.08f),new Color(.4f,.29f,.17f,.98f));
                Panel(slot.transform,"SlotInset",new Rect(2,2,26,26/1.08f),new Color(.025f,.035f,.045f,.96f));
                    if(patron!=null&&patron.portrait!=null)DrawSprite(slot.transform,PatronPortrait(patron.portrait),new Rect(3,3,24,24/1.08f),true,false,false,true);
                if(patron!=null)
                {
                    Image hit=ImageNode(slot.transform,"PatronHoverHit",new Rect(0,0,30,30/1.08f),new Color(1,1,1,0));hit.raycastTarget=true;
                    GameObject preview=Node(hit.transform,"PatronPreview",new Rect(-148,-78,180,70));
                    Panel(preview.transform,"PreviewFrame",new Rect(0,0,180,70),new Color(.34f,.23f,.13f,.98f));
                    Panel(preview.transform,"PreviewInset",new Rect(2,2,176,66),new Color(.025f,.035f,.045f,.98f));
                    if(patron.portrait!=null)DrawSprite(preview.transform,PatronPortrait(patron.portrait),new Rect(6,6,52,58),true,false,false,true);
                    Label(preview.transform,patron.patronName,new Rect(64,5,108,20),12,Color.white,TextAnchor.MiddleLeft,true);
                    Label(preview.transform,"+"+patron.victoryPoints+" VP",new Rect(64,25,108,16),12,Gold(),TextAnchor.MiddleLeft,true);
                    float previewX=64;foreach(var req in patron.requiredDiscounts){IconCount(preview.transform,icons[(int)req.resource],req.amount,new Rect(previewX,44,20,20));previewX+=28;}
                    preview.SetActive(false);
                    var hover=hit.gameObject.AddComponent<AlchemyUiHover>();hover.hoverScale=1.12f;hover.CaptureBase();hover.actions=preview;
                }
            }
            Label(dynamicRoot,"Tokens",new Rect(218,871,92,22),15,Color.white,TextAnchor.MiddleLeft,true);
            Label(dynamicRoot,p.TotalTokens+"/"+config.maxPlayerTokens,new Rect(313,868,70,26),19,Gold(),TextAnchor.MiddleRight,true);
            Label(dynamicRoot,"Power  "+(p.TotalTokens+resourceOrder.Sum(r=>GameRules.Get(p.discounts,r))),new Rect(218,909,171,21),15,Gold(),TextAnchor.MiddleLeft,true);
            bool selectingTokens=game.State.currentPhase==GamePhase.PlayerSelectingTokens;
            bool canTake=selectingTokens&&selected.Count>0&&selected.Count<=config.distinctTokensPerTurn&&(GameRules.NormalResources.Count(r=>GameRules.Get(game.State.supply,r)>0)<3||selected.Count==3);
            if(selected.Count>0)
            {
                Panel(dynamicRoot,"SelectionActionsPlate",new Rect(1290,666,238,78),new Color(.025f,.035f,.045f,.88f));
                Label(dynamicRoot,"Selected  "+selected.Count+"/"+config.distinctTokensPerTurn,new Rect(1300,670,218,24),14,Color.white,TextAnchor.MiddleCenter,true);
                Button(dynamicRoot,"Take",new Rect(1300,704,104,28),()=>{if(canTake){var take=selected.ToList();selected.Clear();if(game.TakeDistinct(take))AlchemySfx.Play("token_take");}},canTake);
                Button(dynamicRoot,"Cancel",new Rect(1412,704,104,28),()=>{selected.Clear();game.CancelTokenSelection();Refresh();},true);
            }
            if(game.State.currentPhase==GamePhase.PlayerDiscardExcess)Label(dynamicRoot,"Click tokens to discard",new Rect(218,944,171,22),11,Color.white,TextAnchor.MiddleCenter,true);
            Label(dynamicRoot,"Inventory",new Rect(405,755,640,23),17,Gold(),TextAnchor.MiddleLeft,true);
            string[] resourceNames={"Herbs","Water","Crystals","Fire","Sulfur"};
            RectTransform trayGuide=LayoutGuide(dynamicRoot,"InventoryTrayGuide",new Rect(421,780,726,186),false,19);
            for(int i=0;i<resourceOrder.Length;i++)
            {
                ResourceType resource=resourceOrder[i];
                Image slotImage=Widget(trayGuide,"ResourceSlot",new Rect(0,0,130,186),Color.clear,resourceSlotPrefab);SetLayoutSize(slotImage.gameObject,130,201);
                Transform slot=slotImage.transform;
                int ownedCards=p.ownedCards.Count(card=>card.discountBonus==resource);
                Label(slot,resourceNames[i],new Rect(4,69,122,18),11,Color.white,TextAnchor.MiddleCenter,true);
                Label(slot,"Cards  "+ownedCards,new Rect(4,89,122,16),11,new Color(.84f,.79f,.68f),TextAnchor.MiddleCenter,false);
                Label(slot,"Tokens  "+GameRules.Get(p.tokens,resource)+(selected.Contains(resource)?" ✓":""),new Rect(4,116,122,20),13,Color.white,TextAnchor.MiddleCenter,true);
                int discount=GameRules.Get(p.discounts,resource),supply=GameRules.Get(game.State.supply,resource);bool playerTurn=CanPlayerAct();bool pair=playerTurn&&supply>=4;
                Label(slot,"Discount  +"+discount,new Rect(4,139,122,16),11,Gold(),TextAnchor.MiddleCenter,true);
                Button(slot,"+2",new Rect(5,156,54,25),()=>{if(pair){selected.Clear();if(game.TakePair(resource))AlchemySfx.PlayRandom("token_stack_1","token_stack_2");}},pair,10);
                Button(slot,"Cards",new Rect(65,156,60,25),()=>{showOwned=true;Refresh();},ownedCards>0&&playerTurn,10);
                var selectButton=Button(slot,"",new Rect(0,92,130,27),()=>
                {
                    if(game.State.currentPhase==GamePhase.PlayerDiscardExcess){game.Discard(resource,1);AlchemySfx.Play("token_lay_1");return;}
                    if(supply<=0)return;
                    if(game.State.currentPhase==GamePhase.PlayerTurnIdle&&!game.BeginTokenSelection())return;
                    if(game.State.currentPhase!=GamePhase.PlayerSelectingTokens)return;
                    bool changed=false;
                    if(selected.Contains(resource)){selected.Remove(resource);changed=true;}else if(selected.Count<config.distinctTokensPerTurn){selected.Add(resource);changed=true;}
                    if(selected.Count==0)game.CancelTokenSelection();
                    if(changed)PlayTokenSelectSound();
                    Refresh();
                },playerTurn||game.State.currentPhase==GamePhase.PlayerSelectingTokens||game.State.currentPhase==GamePhase.PlayerDiscardExcess);
                selectButton.transform.SetAsFirstSibling();
            }
            bool canPass=game.CanPassTurn();
            if(canPass)Button(dynamicRoot,"Pass Turn",new Rect(218,938,171,26),()=>game.PassTurn(),true);
        }

        bool CanPlayerAct(){return game.State.currentPhase==GamePhase.PlayerTurnIdle&&!game.State.CurrentPlayer.isAI;}

        void Reserved()
        {
            PlayerState p=game.State.players[0];
            Label(dynamicRoot,"Wild  "+GameRules.Get(p.tokens,ResourceType.WildShard),new Rect(1192,755,90,22),15,Gold(),TextAnchor.MiddleCenter,true);
            RectTransform jokerGuide=LayoutGuide(dynamicRoot,"JokerSlotsGuide",new Rect(1218,805,52,166),true,3.24f);
            for(int i=0;i<3;i++)
            {
                GameObject jokerSlot=Node(jokerGuide,"JokerSlot",new Rect(0,0,52,52));SetLayoutSize(jokerSlot,52,52);
                bool hasJoker=i<GameRules.Get(p.tokens,ResourceType.WildShard);
                if(hasJoker&&icons[(int)ResourceType.WildShard]!=null)DrawSprite(jokerSlot.transform,icons[(int)ResourceType.WildShard],new Rect(0,0,52,52));
                if(hasJoker&&game.State.currentPhase==GamePhase.PlayerDiscardExcess)
                {
                    var hit=ImageNode(jokerSlot.transform,"ReturnWildToken",new Rect(0,0,52,52),new Color(1f,.35f,.12f,.18f));
                    var returnButton=hit.gameObject.AddComponent<Button>();returnButton.targetGraphic=hit;
                    returnButton.onClick.AddListener(()=>{game.Discard(ResourceType.WildShard,1);AlchemySfx.Play("token_lay_1");});
                }
                else { /* Keep empty joker slots visually quiet. */ }
            }
            Label(dynamicRoot,"Reserved  "+p.reservedCards.Count+"/"+config.maxReservedCards,new Rect(1294,755,350,22),15,Gold(),TextAnchor.MiddleCenter,true);
            RectTransform reserveGuide=LayoutGuide(dynamicRoot,"ReservedCardsGuide",new Rect(1294,794,350,160),false,7f);
            for(int i=0;i<config.maxReservedCards;i++)
            {
                GameObject reserveSlot=Node(reserveGuide,"ReservedCardSlot",new Rect(0,0,112,150));SetLayoutSize(reserveSlot,112,150);
                Transform slot=reserveSlot.transform;
                if(i>=p.reservedCards.Count)continue;
                AlchemyCardSO card=p.reservedCards[i];
                Image hitTarget=slot.gameObject.AddComponent<Image>();hitTarget.color=new Color(1,1,1,0);hitTarget.raycastTarget=true;
                Canvas cardCanvas=slot.gameObject.AddComponent<Canvas>();cardCanvas.renderMode=canvas.renderMode;cardCanvas.overrideSorting=true;cardCanvas.sortingOrder=0;
                slot.gameObject.AddComponent<GraphicRaycaster>();
                RectTransform content=Node(slot,"ReservedCardContent",new Rect(0,0,150,201)).GetComponent<RectTransform>();
                content.localScale=new Vector3(112f/150f,(150f/201f)/1.08f,1f);
                Image frame=ImageNode(slot,"ReservedCardFrame",new Rect(0,0,112,150),Color.white);
                frame.sprite=frames[Mathf.Clamp(card.tier-1,0,frames.Length-1)];frame.preserveAspect=true;frame.raycastTarget=false;
                frame.transform.SetAsFirstSibling();
                if(frameKeyMaterial!=null)frame.material=frameKeyMaterial;
                Transform mini=content.transform;
                if(card.discountBonus!=ResourceType.WildShard)DrawSprite(mini,icons[(int)card.discountBonus],new Rect(108,5,30,30));
                if(card.victoryPoints>0)Label(mini,card.victoryPoints.ToString(),new Rect(63,2,24,27),17,Gold(),TextAnchor.MiddleCenter,true);
                int nameSize=Mathf.RoundToInt(Mathf.Clamp(10-Mathf.Max(0,card.cardName.Length-10)*.25f,7,10));
                Label(mini,card.cardName,new Rect(10,28,130,19),nameSize,new Color(.22f,.13f,.055f),TextAnchor.MiddleCenter,true);
                Rect miniWellRect=new Rect(32,59,86,72);Rect miniArtRect=new Rect(24,48,102,84);Color miniAttribute=resourceColors[(int)card.discountBonus];
                Color miniWellTint=new Color(miniAttribute.r*.58f+.05f,miniAttribute.g*.58f+.05f,miniAttribute.b*.58f+.05f,1f);
                Image miniWell=Panel(mini,"AttributeArtWell",miniWellRect,miniWellTint);miniWell.sprite=artWellSprite;
                var miniShadow=miniWell.gameObject.AddComponent<Shadow>();miniShadow.effectColor=new Color(0,0,0,.78f);miniShadow.effectDistance=new Vector2(1f,-1f);
                var miniOutline=miniWell.gameObject.AddComponent<Outline>();miniOutline.effectColor=new Color(miniAttribute.r*.62f+.2f,miniAttribute.g*.62f+.2f,miniAttribute.b*.62f+.2f,.85f);miniOutline.effectDistance=new Vector2(1f,1f);
                if(card.artwork!=null)DrawSprite(mini,CardArtwork(card.artwork),miniArtRect);
                var costs=card.costs.Where(c=>c.amount>0).Take(5).ToList();float cell=116f/Mathf.Max(1,costs.Count);
                for(int costIndex=0;costIndex<costs.Count;costIndex++)
                {
                    float iconSize=Mathf.Min(22f,cell-5f);float cx=17+costIndex*cell+(cell-iconSize)*.5f;
                    DrawSprite(mini,icons[(int)costs[costIndex].resource],new Rect(cx,143,iconSize,iconSize));
                    Rect badgeRect=new Rect(cx+iconSize-8,151,14,14);Image badge=ImageNode(mini,"ReservedCostBadge",badgeRect,Color.white);badge.sprite=countBubble;badge.preserveAspect=true;badge.raycastTarget=false;
                    Label(mini,costs[costIndex].amount.ToString(),badgeRect,8,Color.white,TextAnchor.MiddleCenter,true);
                }
                int reservedIndex=i;bool buy=CanPlayerAct()&&GameRules.CanBuy(p,card);
                RectTransform actions=Node(mini,"ReservedHoverActions",new Rect(15,108,120,26)).GetComponent<RectTransform>();
                Panel(actions,"ActionPlate",new Rect(0,0,120,26),new Color(.035f,.025f,.018f,.92f));
                Rect sourceRect=new Rect(1294+i*119,794,112,150);
                Button(actions,"Buy",new Rect(3,2,114,22),()=>{if(buy){StartPurchaseTween(card,sourceRect);selected.Clear();if(game.BuyReserved(reservedIndex))AlchemySfx.PlayRandom("card_slide_1","card_slide_2");}},buy,9);
                actions.gameObject.SetActive(false);
                var hover=slot.gameObject.AddComponent<AlchemyUiHover>();hover.hoverScale=1.15f;hover.raiseCanvas=true;hover.hoverBounds=dynamicRoot;hover.CaptureBase();hover.actions=actions.gameObject;
            }
        }

        void OwnedCards()
        {
            Panel(dynamicRoot,"OwnedOverlay",new Rect(0,0,1920,1000),new Color(0,0,0,.82f)).raycastTarget=true;Panel(dynamicRoot,"OwnedPanel",new Rect(275,70,1370,860),new Color(.035f,.045f,.055f,.99f));
            Label(dynamicRoot,"Owned Cards & Bonuses",new Rect(310,128,1000,50),28,Gold(),TextAnchor.MiddleLeft,true);
            Button(dynamicRoot,"Close",new Rect(1510,128,100,42),()=>{showOwned=false;Refresh();},true);
            var cards=game.State.players[0].ownedCards;
            for(int i=0;i<cards.Count;i++)
            {
                var card=cards[i];int col=i%4,row=i/4;Rect r=new Rect(310+col*330,190+row*122,318,112);Panel(dynamicRoot,"OwnedCard",r,new Color(.12f,.14f,.15f,.96f));
                if(card.artwork!=null)DrawSprite(dynamicRoot,CardArtwork(card.artwork),new Rect(r.x+8,r.y+9,50,56));
                Label(dynamicRoot,card.cardName,new Rect(r.x+66,r.y+8,242,24),14,Color.white,TextAnchor.MiddleLeft,true);
                DrawSprite(dynamicRoot,icons[(int)card.discountBonus],new Rect(r.x+66,r.y+41,24,24));
                Label(dynamicRoot,"Permanent +1   ·   "+card.victoryPoints+" VP",new Rect(r.x+96,r.y+40,210,26),12,Gold(),TextAnchor.MiddleLeft,false);
            }
        }

        void PatronModal()
        {
            Panel(dynamicRoot,"ModalShade",new Rect(0,0,1920,1000),new Color(0,0,0,.78f)).raycastTarget=true;Panel(dynamicRoot,"PatronDialog",new Rect(660,310,600,360),new Color(.12f,.1f,.075f,.99f));
            Label(dynamicRoot,"Choose a Patron",new Rect(690,348,540,45),22,Gold(),TextAnchor.MiddleCenter,true);
            float y=408;for(int i=0;i<game.State.availablePatrons.Count;i++)
            {int index=i;var patron=game.State.availablePatrons[i];if(!GameRules.MeetsPatron(game.State.CurrentPlayer,patron))continue;Button(dynamicRoot,patron.patronName+"  +"+patron.victoryPoints+" VP",new Rect(700,y,520,48),()=>{game.ChoosePatron(index);AlchemySfx.Play("noble_visit");},true);y+=56;}
        }

        void GameOver()
        {
            Panel(dynamicRoot,"GameOverShade",new Rect(0,0,1920,1000),new Color(0,0,0,.82f)).raycastTarget=true;Panel(dynamicRoot,"GameOverPanel",new Rect(600,320,720,360),new Color(.12f,.1f,.075f,.99f));
            Label(dynamicRoot,game.GetResult(),new Rect(630,370,660,70),28,Gold(),TextAnchor.MiddleCenter,true);
            float y=455;foreach(var p in game.State.players){Label(dynamicRoot,p.playerName+" · "+p.victoryPoints+" VP · "+p.ownedCards.Count+" cards",new Rect(680,y,560,34),17,Color.white,TextAnchor.MiddleCenter,true);y+=40;}
            Button(dynamicRoot,"New Game",new Rect(820,610,280,48),()=>onRestart?.Invoke(),true);
        }

        void StartPurchaseTween(AlchemyCardSO card,Rect source)
        {
            if(card==null||card.artwork==null)return;
            StartCoroutine(PurchaseTween(CardArtwork(card.artwork),source.center));
        }

        IEnumerator PurchaseTween(Sprite art,Vector2 start)
        {
            if(animationRoot==null)yield break;
            const float duration=.82f;
            var glow=ImageNode(animationRoot,"PurchasedCardFlyGlow",new Rect(start.x-52,start.y-68,104,136),new Color(1f,.62f,.2f,.85f));
            glow.sprite=buyableGlowSprite;glow.raycastTarget=false;
            var image=ImageNode(animationRoot,"PurchasedCardFly",new Rect(start.x-44,start.y-58,88,116),Color.white);
            image.sprite=art;image.preserveAspect=true;
            image.raycastTarget=false;
            var shadow=image.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.12f,.055f,.005f,.9f);shadow.effectDistance=new Vector2(3f,-3f);
            var outline=image.gameObject.AddComponent<Outline>();outline.effectColor=new Color(1f,.72f,.28f,.95f);outline.effectDistance=new Vector2(2f,2f);
            RectTransform rect=image.rectTransform,glowRect=glow.rectTransform;float elapsed=0f;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/duration);float eased=1f-Mathf.Pow(1f-t,3f);
                float pop=1f+.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.2f));
                Vector2 pos=Vector2.Lerp(start,new Vector2(1754,62),eased);pos.y-=Mathf.Sin(Mathf.PI*eased)*105f;
                float size=Mathf.Lerp(96f,34f,eased)*pop;
                Place(rect,new Rect(pos.x-size*.5f,pos.y-size*.66f,size,size*1.32f));
                float glowSize=size*1.22f;Place(glowRect,new Rect(pos.x-glowSize*.5f,pos.y-glowSize*.68f,glowSize,glowSize*1.36f));
                float rotation=Mathf.Sin(Mathf.PI*eased)*19f;
                rect.localRotation=Quaternion.Euler(0f,0f,rotation);glowRect.localRotation=rect.localRotation;
                float fade=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.78f,1f,t));
                image.color=new Color(1f,1f,1f,1f-fade);glow.color=new Color(1f,.62f,.2f,.85f*(1f-fade));
                yield return null;
            }
            Destroy(glow.gameObject);Destroy(image.gameObject);
        }

        GameObject Node(Transform parent,string name,Rect r)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);Place(go.GetComponent<RectTransform>(),r);return go;
        }
        RectTransform LayoutGuide(Transform parent,string name,Rect rect,bool vertical,float spacing)
        {
            var guide=Node(parent,name,rect).GetComponent<RectTransform>();
            if(vertical)
            {
                var layout=guide.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=spacing;layout.childAlignment=TextAnchor.UpperLeft;layout.childControlWidth=false;layout.childControlHeight=false;layout.childForceExpandWidth=false;layout.childForceExpandHeight=false;
            }
            else
            {
                var layout=guide.gameObject.AddComponent<HorizontalLayoutGroup>();layout.spacing=spacing;layout.childAlignment=TextAnchor.UpperLeft;layout.childControlWidth=false;layout.childControlHeight=false;layout.childForceExpandWidth=false;layout.childForceExpandHeight=false;
            }
            return guide;
        }
        static void SetLayoutSize(GameObject go,float width,float height)
        {
            var element=go.GetComponent<LayoutElement>();if(element==null)element=go.AddComponent<LayoutElement>();element.preferredWidth=width;element.preferredHeight=height;
        }
        Image Panel(Transform parent,string name,Rect r,Color color)
        {var image=ImageNode(parent,name,r,color);image.raycastTarget=false;return image;}
        Image Widget(Transform parent,string name,Rect rect,Color color,GameObject prefab)
        {
            GameObject go=prefab!=null?Instantiate(prefab,parent,false):new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.name=name;go.transform.SetParent(parent,false);Place(go.GetComponent<RectTransform>(),rect);
            Image image=go.GetComponent<Image>();if(image==null)image=go.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;
        }
        Image ImageNode(Transform parent,string name,Rect r,Color color)
        {var go=Node(parent,name,r);var image=go.AddComponent<Image>();image.color=color;return image;}
        void DrawSprite(Transform parent,Sprite sprite,Rect r,bool preserveAspect=true,bool frameAsset=false,bool deckBack=false,bool noKey=false)
        {if(sprite==null)return;var image=ImageNode(parent,"Sprite",r,Color.white);image.sprite=sprite;image.preserveAspect=preserveAspect;image.raycastTarget=false;Material material=noKey?null:deckBack?backKeyMaterial:frameAsset?frameKeyMaterial:blackKeyMaterial;if(material!=null)image.material=material;}
        void IconCount(Transform parent,Sprite sprite,int count,Rect r,int badgeSize=22,int fontSize=12)
        {if(sprite!=null)DrawSprite(parent,sprite,r);float offset=badgeSize*.68f;var badge=Panel(parent,"CountBadge",new Rect(r.xMax-offset,r.yMax-offset,badgeSize,badgeSize),new Color(.025f,.025f,.025f,.96f));badge.raycastTarget=false;Label(parent,count.ToString(),new Rect(r.xMax-offset,r.yMax-offset-1,badgeSize,badgeSize),fontSize,Color.white,TextAnchor.MiddleCenter,true);}
        Text Label(Transform parent,string value,Rect r,int size,Color color,TextAnchor anchor,bool bold)
        {
            value=ToEnglish(value);
            var go=Node(parent,"Text",r);
            var legacy=go.AddComponent<Text>();legacy.text=value;legacy.font=font;legacy.fontSize=Mathf.RoundToInt(size*1.35f);legacy.color=color;legacy.alignment=anchor;legacy.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;legacy.horizontalOverflow=HorizontalWrapMode.Wrap;legacy.verticalOverflow=VerticalWrapMode.Truncate;legacy.raycastTarget=false;
            if(bold||size>=13){var outline=go.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.78f);outline.effectDistance=new Vector2(.7f,.7f);}return legacy;
        }
        static string ToEnglish(string value)
        {
            if(value=="토큰을 모으거나 카드를 구매하고 예약하세요.")return "Collect tokens, buy cards, or reserve a card.";
            if(value=="자원 토큰을 가져왔습니다.")return "You collected resource tokens.";
            if(value=="같은 자원 2개를 가져왔습니다.")return "You collected two matching tokens.";
            if(value=="가능한 행동이 없어 턴을 넘겼습니다.")return "No legal actions remain. Turn passed.";
            if(value=="AI가 목표 카드를 예약했습니다.")return "Opponent reserved a target card.";
            if(value=="AI가 상대의 고득점 카드를 예약했습니다.")return "Opponent blocked a high-scoring card.";
            if(value=="AI가 승리 카드를 구매했습니다."||value=="AI가 예약한 승리 카드를 구매했습니다.")return "Opponent bought a winning card.";
            if(value.StartsWith("AI가 ")&&value.Contains("카드를 구매했습니다."))return value.Replace("AI가 ","Opponent ").Replace(" 카드를 구매했습니다."," purchased a card.");
            if(value.StartsWith("AI가 ")&&value.Contains("카드를 예약했습니다."))return value.Replace("AI가 ","Opponent ").Replace(" 카드를 예약했습니다."," reserved a card.");
            if(value.Contains("모셨습니다."))return value.StartsWith("You")?"You welcomed a Patron.":"An opponent welcomed a Patron.";
            if(value.StartsWith("토큰을 ")&&value.Contains("개 반납하세요."))return value.Replace("토큰을 ","Return ").Replace("개 반납하세요."," token(s) to the supply.");
            if(value.Contains("카드를 구매했습니다."))return value.Replace("카드를 구매했습니다."," card purchased.");
            if(value.Contains("카드를 예약했습니다."))return value.Replace("카드를 예약했습니다."," card reserved.");
            if(value.Contains("단계 덱에서 카드를 예약했습니다."))return value.Replace("단계 덱에서 카드를 예약했습니다."," deck card reserved.");
            if(value=="AI가 자원 토큰을 모았습니다.")return "Opponent collected resource tokens.";
            if(value=="AI가 같은 자원 2개를 모았습니다.")return "Opponent collected a matching pair.";
            if(value=="마지막 라운드!")return "Final round!";
            if(value=="토큰을 반납하세요.")return "Return tokens to the supply.";
            switch(value)
            {
                case "홍염의 약병":return "Ember Flask";case "푸른 안개":return "Blue Mist";case "새싹 촉매":return "Sprout Catalyst";
                case "황금 증류액":return "Gold Distillate";case "보랏빛 가루":return "Violet Powder";case "현자의 잉크":return "Sage Ink";
                case "용암 유리":return "Lava Glass";case "달빛 엘릭서":return "Moon Elixir";case "숲의 정수":return "Forest Essence";
                case "태양의 소금":return "Sun Salt";case "별빛 결정":return "Star Crystal";case "용의 숨결":return "Dragon Breath";
                case "불멸의 비약":return "Immortal Elixir";case "시간의 모래":return "Time Sand";case "심연의 수정":return "Abyss Crystal";
                case "왕실 만병통치약":return "Royal Panacea";case "현자의 돌":return "Sage Stone";case "영원의 꽃":return "Eternal Bloom";
                case "천체 망원경":return "Star Telescope";case "마력의 샘":return "Arcane Spring";case "연금술사의 꿈":return "Alchemist Dream";
                case "황혼의 왕관":return "Dusk Crown";case "용왕의 심장":return "Dragon Heart";case "세계수의 씨앗":return "Worldtree Seed";
                case "국왕의 후원":return "Royal Patron";case "전설의 대마법사":return "Grand Archmage";case "대상단의 은인":return "Merchant Benefactor";
                case "달의 여사제":return "Moon Priestess";case "불꽃의 군주":return "Flame Lord";
                default:return value;
            }
        }
        Button Button(Transform parent,string value,Rect r,UnityEngine.Events.UnityAction action,bool enabled,int fontSize=14)
        {
            var go=Node(parent,"Button",r);var image=go.AddComponent<Image>();bool trayAction=value=="+2"||value=="Cards";
            image.color=string.IsNullOrEmpty(value)?new Color(1,1,1,0):trayAction?(enabled?new Color(.12f,.095f,.065f,.96f):new Color(.08f,.075f,.065f,.88f)):enabled?new Color(.16f,.12f,.07f,.96f):new Color(.08f,.08f,.08f,.82f);
            if(trayAction){var outline=go.AddComponent<Outline>();outline.effectColor=new Color(.72f,.54f,.3f,enabled ? .85f : .4f);outline.effectDistance=new Vector2(1f,1f);}
            var button=go.AddComponent<Button>();button.targetGraphic=image;button.interactable=enabled;button.onClick.AddListener(action);
            Color labelColor=trayAction?(enabled?Gold():new Color(.72f,.68f,.59f)):enabled?Color.white:new Color(.55f,.53f,.5f);
            var label=Label(go.transform,value,new Rect(3,2,r.width-6,r.height-4),fontSize,labelColor,TextAnchor.MiddleCenter,true);label.raycastTarget=false;return button;
        }
        static void Place(RectTransform rt,Rect r){const float yScale=1.08f;rt.anchorMin=new Vector2(0,1);rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(r.x,-r.y*yScale);rt.sizeDelta=new Vector2(r.width,r.height*yScale);}
        static Color Gold(){return new Color(.96f,.82f,.51f);}
    }

}
