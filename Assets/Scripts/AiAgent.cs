using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AlchemyWorkshop
{
    /// <summary>Contains deterministic AI evaluation and resource planning rules.</summary>
    public static class AiAgent
    {
        public static float EvaluateCard(GameState state, PlayerState player, AlchemyCardSO card)
        {
            float patronContribution=0f;
            foreach(PatronTileSO patron in state.availablePatrons)
                if(!GameRules.MeetsPatron(player,patron)&&GameRules.MeetsPatronWith(player,card,patron))patronContribution+=1f;

            bool unlocksTier=(card.tier==1&&GameRules.Get(player.tierCounts,1)==2)||
                             (card.tier==2&&GameRules.Get(player.tierCounts,2)==2);
            int actualDiscountedCost=card.costs.Sum(item=>System.Math.Max(0,item.amount-GameRules.Get(player.discounts,item.resource)));
            return card.victoryPoints*3f+patronContribution*2.5f+1.5f+(unlocksTier?4f:0f)-actualDiscountedCost*.5f;
        }

        public static AlchemyCardSO FindBestTarget(GameState state,PlayerState player)
        {
            AlchemyCardSO best=null;
            float bestValue=float.MinValue;
            for(int tier=1;tier<=3;tier++)
                foreach(AlchemyCardSO card in state.marketSlots[tier])
                {
                    if(card==null)continue;
                    float value=EvaluateCard(state,player,card)-GameRules.Shortfall(player,card)*2f;
                    if(value>bestValue){bestValue=value;best=card;}
                }
            return best;
        }

        public static AlchemyCardSO FindHardTarget(GameState state,PlayerState player)
        {
            AlchemyCardSO best=null;
            int bestRemaining=int.MaxValue;
            float bestPatronProgress=float.MinValue;
            float bestValue=float.MinValue;
            for(int tier=1;tier<=player.workshopStage;tier++)
                foreach(AlchemyCardSO card in state.marketSlots[tier])
                {
                    if(card==null)continue;
                    int remaining=Math.Max(0,GameRules.Shortfall(player,card)-GameRules.Get(player.tokens,ResourceType.WildShard));
                    float patronProgress=PatronProgress(state,player,card);
                    float value=EvaluateCard(state,player,card);
                    if(remaining<bestRemaining||
                       (remaining==bestRemaining&&(patronProgress>bestPatronProgress||
                       (Mathf.Approximately(patronProgress,bestPatronProgress)&&value>bestValue))))
                    {
                        best=card;bestRemaining=remaining;bestPatronProgress=patronProgress;bestValue=value;
                    }
                }
            return best;
        }

        public static float EvaluateHardAffordableCard(GameState state,PlayerState player,AlchemyCardSO card)
        {
            int payment=GameRules.Shortfall(player,card)+RegularTokensToSpend(player,card);
            return -payment*1000f+PatronProgress(state,player,card)*100f+card.victoryPoints*10f+EvaluateCard(state,player,card);
        }

        static int RegularTokensToSpend(PlayerState player,AlchemyCardSO card)
        {
            int total=0;
            foreach(ResourceType resource in GameRules.NormalResources)
            {
                int deficit=Math.Max(0,GameRules.CardCost(card,resource)-GameRules.Get(player.discounts,resource));
                total+=Math.Min(deficit,GameRules.Get(player.tokens,resource));
            }
            return total;
        }

        static float PatronProgress(GameState state,PlayerState player,AlchemyCardSO card)
        {
            float score=0f;
            foreach(PatronTileSO patron in state.availablePatrons)
            {
                if(GameRules.MeetsPatron(player,patron))continue;
                int before=0,after=0;
                foreach(ResourceAmount requirement in patron.requiredDiscounts)
                {
                    int current=GameRules.Get(player.discounts,requirement.resource);
                    before+=Math.Max(0,requirement.amount-current);
                    int future=current+(card.discountBonus==requirement.resource?1:0);
                    after+=Math.Max(0,requirement.amount-future);
                }
                score+=(before-after)*1.5f;
                if(after==0)score+=2f;
            }
            return score;
        }

        public static List<ResourceType> ChooseDistinctTokens(GameState state,PlayerState player,AlchemyCardSO target)
        {
            List<ResourceType> needed=new List<ResourceType>();
            if(target!=null)
                foreach(ResourceType resource in GameRules.NormalResources)
                    if(GameRules.Get(state.supply,resource)>0&&
                       GameRules.Get(player.tokens,resource)+GameRules.Get(player.discounts,resource)<GameRules.CardCost(target,resource))
                        needed.Add(resource);

            List<ResourceType> selected=needed.Take(3).ToList();
            foreach(ResourceType resource in GameRules.NormalResources)
                if(selected.Count<3&&!selected.Contains(resource)&&GameRules.Get(state.supply,resource)>0)
                    selected.Add(resource);
            return selected;
        }

        public static List<ResourceType> ChooseHardDistinctTokens(GameState state,PlayerState player,AlchemyCardSO target)
        {
            List<ResourceType> available=GameRules.NormalResources.Where(resource=>GameRules.Get(state.supply,resource)>0).ToList();
            int count=available.Count>=3?3:available.Count;
            return available.OrderByDescending(resource=>target==null?0:
                    Math.Max(0,GameRules.CardCost(target,resource)-GameRules.Get(player.discounts,resource)-GameRules.Get(player.tokens,resource)))
                .Take(count).ToList();
        }

        public static ResourceType ChooseHardPair(GameState state,PlayerState player,AlchemyCardSO target)
        {
            return GameRules.NormalResources
                .Where(resource=>GameRules.Get(state.supply,resource)>=4)
                .OrderByDescending(resource=>target!=null?
                    Math.Min(2,Math.Max(0,GameRules.CardCost(target,resource)-GameRules.Get(player.discounts,resource)-GameRules.Get(player.tokens,resource))):0)
                .FirstOrDefault();
        }

        public static int TokenActionProgress(PlayerState player,AlchemyCardSO target,IList<ResourceType> resources)
        {
            if(target==null||resources==null)return 0;
            int before=Math.Max(0,GameRules.Shortfall(player,target)-GameRules.Get(player.tokens,ResourceType.WildShard));
            int after=before;
            foreach(ResourceType resource in GameRules.NormalResources)
            {
                int added=resources.Count(item=>item==resource);
                int deficit=Math.Max(0,GameRules.CardCost(target,resource)-GameRules.Get(player.discounts,resource)-GameRules.Get(player.tokens,resource));
                after-=Math.Min(added,deficit);
            }
            return before-Math.Max(0,after);
        }

        public static ResourceType ChoosePair(GameState state,PlayerState player,AlchemyCardSO target)
        {
            return GameRules.NormalResources
                .Where(resource=>GameRules.Get(state.supply,resource)>=4)
                .OrderByDescending(resource=>target!=null&&
                    GameRules.CardCost(target,resource)>GameRules.Get(player.discounts,resource)+GameRules.Get(player.tokens,resource))
                .FirstOrDefault();
        }

        public static ResourceType ChooseFallbackToken(GameState state)
        {
            return GameRules.NormalResources.FirstOrDefault(resource=>GameRules.Get(state.supply,resource)>0);
        }
    }
}
