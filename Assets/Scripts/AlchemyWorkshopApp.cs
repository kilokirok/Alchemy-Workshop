using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AlchemyWorkshop
{
    public class AlchemyWorkshopApp : MonoBehaviour
    {
        [SerializeField] GameConfigSO assignedConfig;
        [SerializeField] CardDatabaseSO assignedDatabase;
        [SerializeField, Range(2,4)] int startingPlayerCount = 2;
        AlchemyGame game;
        GameConfigSO config;
        CardDatabaseSO database;
        float aiReadyAt;
        AlchemyWorkshopCanvasView canvasView;
        readonly Sprite[] resourceIcons = new Sprite[6];
        readonly Sprite[] cardFrames = new Sprite[3];
        readonly Sprite[] cardBacks = new Sprite[3];
        Sprite patronFrame;
        Sprite screenBackground;
        Sprite[] stageTwoBackgrounds;
        Sprite[] stageThreeBackgrounds;
        readonly System.Random backgroundRandom=new System.Random();
        int lastObservedPlayerIndex;
        int lastObservedHumanStage;
        string lastObservedMessage;
        bool resultsTransitionStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartGame()
        {
            if(SceneManager.GetActiveScene().name!="Workshop")return;
            if (FindFirstObjectByType<AlchemyWorkshopApp>() == null) new GameObject("Alchemy Workshop Game").AddComponent<AlchemyWorkshopApp>();
        }

        void Awake()
        {
            AlchemyBgm.EnsurePlaying();
            AlchemySession.LoadSettings();
            AlchemyAudioSettings.Apply();
            startingPlayerCount = AlchemySession.SelectedPlayerCount;
            config = assignedConfig != null ? assignedConfig : Resources.Load<GameConfigSO>("Alchemy/GameConfig");
            if (config == null) config = ScriptableObject.CreateInstance<GameConfigSO>();
            for (int i = 0; i < resourceIcons.Length; i++) resourceIcons[i] = LoadSprite("Alchemy/Icons/" + ((ResourceType)i).ToString());
            cardFrames[0] = LoadSprite("Alchemy/Frames/CardFrame_Tier1");
            cardFrames[1] = LoadSprite("Alchemy/Frames/CardFrame_Tier2");
            cardFrames[2] = LoadSprite("Alchemy/Frames/CardFrame_Tier3");
            cardBacks[0] = LoadSprite("Alchemy/CardBacks/CardBack_Green");
            cardBacks[1] = LoadSprite("Alchemy/CardBacks/CardBack_Blue");
            cardBacks[2] = LoadSprite("Alchemy/CardBacks/CardBack_Gold");
            patronFrame = LoadSprite("Alchemy/Frames/PatronTileFrame");
            Sprite fallbackBackground=LoadSprite("Alchemy/Backgrounds/WorkshopBackground");
            screenBackground=LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_04_no-watermark");
            if(screenBackground==null)screenBackground=fallbackBackground;
            stageTwoBackgrounds=new Sprite[]
            {
                LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_02_no-watermark"),
                LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_06_no-watermark"),
                LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_08_no-watermark")
            };
            stageThreeBackgrounds=new Sprite[]
            {
                LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_03_no-watermark"),
                LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_05_no-watermark")
            };
            database = assignedDatabase;
            if(database==null)
            {
                TextAsset jsonAsset=Resources.Load<TextAsset>("Alchemy/AlchemyData");
                if(jsonAsset!=null)
                {
                    AlchemyJsonData jsonData=JsonUtility.FromJson<AlchemyJsonData>(jsonAsset.text);
                    if(jsonData!=null&&jsonData.cards!=null&&jsonData.cards.Count>0&&jsonData.nobles!=null)
                    {
                        database=CreateDatabaseFromJson(jsonData);
                        AlchemyJsonSetup setup=jsonData.setupByPlayers!=null?jsonData.setupByPlayers.FirstOrDefault(item=>item.playerCount==startingPlayerCount):null;
                        if(setup!=null)
                        {
                            config.initialWildSupply=setup.wildTokens;
                            config.tokensPerColorOverride=setup.tokensPerColor;
                            config.noblesCountOverride=setup.noblesCount;
                        }
                    }
                }
            }
            if(database==null)database=Resources.Load<CardDatabaseSO>("Alchemy/CardDatabase");
            if (database == null) database = CreateStarterDatabase();
            game = new AlchemyGame(config, database, startingPlayerCount, AlchemySession.SelectedDifficulty);
            lastObservedPlayerIndex=game.State.currentPlayerIndex;
            lastObservedHumanStage=game.State.players[0].workshopStage;
            lastObservedMessage=game.State.message;
            gameObject.AddComponent<AlchemySfx>();
            game.StateChanged += Repaint;
            canvasView = gameObject.AddComponent<AlchemyWorkshopCanvasView>();
            canvasView.Initialize(game, config, resourceIcons, cardFrames, cardBacks, patronFrame, screenBackground, RestartGame, OpenPauseMenu);
            AlchemySfx.Play("card_fan_1");
            Application.targetFrameRate = 60;
        }

        Sprite LoadSprite(string resourcePath)
        {
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
        }

        void OnDestroy() { if (game != null) game.StateChanged -= Repaint; }
        void Repaint()
        {
            if(game==null)return;
            GameState state=game.State;
            if(state.currentPhase==GamePhase.GameOver)
            {
                if(!resultsTransitionStarted)
                {
                    resultsTransitionStarted=true;
                    AlchemySession.StoreResults(state, game.GetResult());
                    SceneManager.LoadScene("Results");
                }
                return;
            }
            bool playerTurnStarted=state.currentPhase==GamePhase.PlayerTurnIdle&&!state.CurrentPlayer.isAI&&
                lastObservedPlayerIndex!=state.currentPlayerIndex;
            if(playerTurnStarted)AlchemySfx.Play("turn_start");
            if(state.players.Count>0&&state.players[0].workshopStage>lastObservedHumanStage)
            {
                lastObservedHumanStage=state.players[0].workshopStage;
                SetLevelBackground(lastObservedHumanStage);
                if(canvasView!=null)canvasView.ShowStageUnlockBanner(lastObservedHumanStage);
            }
            if(state.message!=lastObservedMessage&&canvasView!=null)canvasView.ShowActionToast(state.message);
            lastObservedMessage=state.message;
            lastObservedPlayerIndex=state.currentPlayerIndex;
            if(canvasView!=null)canvasView.Refresh();
        }

        void RestartGame()
        {
            if(game!=null)game.StateChanged-=Repaint;
            game=new AlchemyGame(config,database,config.playerCount,AlchemySession.SelectedDifficulty);
            screenBackground=LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_04_no-watermark");
            if(screenBackground==null)screenBackground=LoadSprite("Alchemy/Backgrounds/WorkshopBackground");
            if(canvasView!=null)canvasView.SetBackground(screenBackground);
            lastObservedPlayerIndex=game.State.currentPlayerIndex;
            lastObservedHumanStage=game.State.players[0].workshopStage;
            lastObservedMessage=game.State.message;
            game.StateChanged+=Repaint;
            if(canvasView!=null)canvasView.SetGame(game);
            AlchemySfx.Play("card_fan_1");
        }

        public void RestartCurrentGame(){RestartGame();}

        void OpenPauseMenu()
        {
            if(SceneManager.GetSceneByName("PauseMenu").isLoaded)return;
            Time.timeScale=0f;
            SceneManager.LoadSceneAsync("PauseMenu",LoadSceneMode.Additive);
        }

        void SetLevelBackground(int stage)
        {
            Sprite[] choices=stage>=3?stageThreeBackgrounds:stage==2?stageTwoBackgrounds:null;
            if(choices!=null&&choices.Length>0)
            {
                List<Sprite> available=choices.Where(sprite=>sprite!=null).ToList();
                if(available.Count>0)screenBackground=available[backgroundRandom.Next(available.Count)];
            }
            else if(stage<=1)
            {
                screenBackground=LoadSprite("Alchemy/Backgrounds/Variants/WorkshopScreen_04_no-watermark");
                if(screenBackground==null)screenBackground=LoadSprite("Alchemy/Backgrounds/WorkshopBackground");
            }
            if(canvasView!=null)canvasView.SetBackground(screenBackground);
        }

        void Update()
        {
            if (game == null || game.State.currentPhase != GamePhase.AiTurnThinking) return;
            if (aiReadyAt == 0) aiReadyAt = Time.time + config.aiThinkDelaySeconds;
            if (Time.time >= aiReadyAt) { aiReadyAt = 0; game.RunAiTurn(); }
        }

        CardDatabaseSO CreateStarterDatabase()
        {
            var db=ScriptableObject.CreateInstance<CardDatabaseSO>();
            string[] names={"Ember Flask","Blue Mist","Sprout Catalyst","Gold Distillate","Violet Powder","Sage Ink","Lava Glass","Moon Elixir","Forest Essence","Sun Salt","Star Crystal","Dragon Breath","Immortal Elixir","Time Sand","Abyss Crystal","Royal Panacea","Sage Stone","Eternal Bloom","Star Telescope","Arcane Spring","Alchemist Dream","Dusk Crown","Dragon Heart","Worldtree Seed"};
            string[] artNames={"Art_01_GreenArcaneVessel","Art_02_DoublePotion","Art_03_TwinElixirs","Art_04_MortarAndFlasks","Art_05_ArcaneSword","Art_06_EnchantedGrimoire","Art_07_FireIceOre","Art_08_BubblingCauldron","Art_09_RoyalJewels","Art_10_OrbitingGem","Art_11_Mandrake","Art_12_AlchemyFormula","Art_13_CrystalCluster","Art_14_FlamingTome","Art_15_ArcaneCrystalBook","Art_16_CandleBook","Art_17_GoldChest","Art_18_ArcaneTree","Art_19_HerbRack","Art_20_Hourglass","Art_21_GoldIngots"};
            int seed=0;
            for(int tier=1;tier<=3;tier++) for(int n=0;n<7;n++)
            {
                var c=ScriptableObject.CreateInstance<AlchemyCardSO>(); c.cardId="T"+tier+"-"+n; c.cardName=names[seed]; c.tier=tier;
                c.artwork=LoadSprite("Alchemy/CardArt/"+artNames[seed%artNames.Length]); seed++;
                c.discountBonus=(ResourceType)(n%5); c.victoryPoints=tier==1?(n%4==0?1:0):tier==2?(n%3==0?2:1):(n%2==0?4:3);
                int costCount=tier+1;
                for(int k=0;k<costCount;k++){var resource=(ResourceType)((n+k*2+tier)%5);var item=c.costs.FirstOrDefault(x=>x.resource==resource);if(item==null)c.costs.Add(new ResourceAmount(resource,tier+k/2));else item.amount+=1;}
                db.cards.Add(c);
            }
            string[] patronNames={"Royal Patron","Grand Archmage","Merchant Benefactor","Moon Priestess","Flame Lord"};
            for(int i=0;i<patronNames.Length;i++){var p=ScriptableObject.CreateInstance<PatronTileSO>();p.patronId="P"+i;p.patronName=patronNames[i];p.portrait=LoadSprite("Alchemy/Patrons/Patron_0"+(i+1));p.victoryPoints=3;p.requiredDiscounts.Add(new ResourceAmount((ResourceType)(i%5),2));p.requiredDiscounts.Add(new ResourceAmount((ResourceType)((i+2)%5),2));db.patrons.Add(p);}
            return db;
        }

        CardDatabaseSO CreateDatabaseFromJson(AlchemyJsonData data)
        {
            var db=ScriptableObject.CreateInstance<CardDatabaseSO>();
            string[] artNames={"Art_01_GreenArcaneVessel","Art_02_DoublePotion","Art_03_TwinElixirs","Art_04_MortarAndFlasks","Art_05_ArcaneSword","Art_06_EnchantedGrimoire","Art_07_FireIceOre","Art_08_BubblingCauldron","Art_09_RoyalJewels","Art_10_OrbitingGem","Art_11_Mandrake","Art_12_AlchemyFormula","Art_13_CrystalCluster","Art_14_FlamingTome","Art_15_ArcaneCrystalBook","Art_16_CandleBook","Art_17_GoldChest","Art_18_ArcaneTree","Art_19_HerbRack","Art_20_Hourglass","Art_21_GoldIngots"};
            for(int i=0;i<data.cards.Count;i++)
            {
                AlchemyJsonCard source=data.cards[i];if(source==null)continue;
                var card=ScriptableObject.CreateInstance<AlchemyCardSO>();
                card.cardId=source.id;card.cardName=source.name;card.tier=source.tier;card.victoryPoints=source.points;card.discountBonus=ToResourceType(source.bonus);
                if(source.cost!=null)AddResourceAmounts(card.costs,source.cost);
                card.artwork=LoadSprite("Alchemy/CardArt/"+artNames[i%artNames.Length]);
                db.cards.Add(card);
            }
            for(int i=0;i<data.nobles.Count;i++)
            {
                AlchemyJsonNoble source=data.nobles[i];if(source==null)continue;
                var noble=ScriptableObject.CreateInstance<PatronTileSO>();
                noble.patronId=source.id;noble.patronName=source.name;noble.victoryPoints=source.points;
                if(source.requirements!=null)AddResourceAmounts(noble.requiredDiscounts,source.requirements);
                noble.portrait=LoadSprite("Alchemy/Patrons/Patron_0"+(i%5+1));
                db.patrons.Add(noble);
            }
            return db;
        }

        static void AddResourceAmounts(List<ResourceAmount> target,AlchemyJsonResourceSet values)
        {
            AddResourceAmount(target,ResourceType.GreenHerb,values.green);
            AddResourceAmount(target,ResourceType.BluePotion,values.blue);
            AddResourceAmount(target,ResourceType.VioletCrystal,values.purple);
            AddResourceAmount(target,ResourceType.RedMineral,values.red);
            AddResourceAmount(target,ResourceType.AmberSulfur,values.amber);
        }

        static void AddResourceAmount(List<ResourceAmount> target,ResourceType type,int amount)
        {
            if(amount>0)target.Add(new ResourceAmount(type,amount));
        }

        static ResourceType ToResourceType(string id)
        {
            switch(id)
            {
                case "green":return ResourceType.GreenHerb;
                case "blue":return ResourceType.BluePotion;
                case "purple":return ResourceType.VioletCrystal;
                case "red":return ResourceType.RedMineral;
                case "amber":return ResourceType.AmberSulfur;
                default:throw new System.ArgumentException("Unknown resource id in AlchemyData.json: "+id);
            }
        }
    }
}
