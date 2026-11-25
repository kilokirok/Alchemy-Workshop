using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AlchemyWorkshop
{
    [Serializable]
    public class PlayerState
    {
        public string playerName;
        public bool isAI;
        public Dictionary<ResourceType, int> tokens = new Dictionary<ResourceType, int>();
        public List<AlchemyCardSO> ownedCards = new List<AlchemyCardSO>();
        public List<AlchemyCardSO> reservedCards = new List<AlchemyCardSO>();
        public List<PatronTileSO> claimedPatrons = new List<PatronTileSO>();
        public Dictionary<ResourceType, int> discounts = new Dictionary<ResourceType, int>();
        public Dictionary<int, int> tierCounts = new Dictionary<int, int>();
        public int victoryPoints;
        public int workshopStage = 1;
        public int TotalTokens { get { return tokens.Values.Sum(); } }
    }

    public class GameState
    {
        public Dictionary<ResourceType, int> supply = new Dictionary<ResourceType, int>();
        public Dictionary<int, List<AlchemyCardSO>> decks = new Dictionary<int, List<AlchemyCardSO>>();
        public Dictionary<int, AlchemyCardSO[]> marketSlots = new Dictionary<int, AlchemyCardSO[]>();
        public List<PatronTileSO> availablePatrons = new List<PatronTileSO>();
        public List<PlayerState> players = new List<PlayerState>();
        public int turnCount = 1;
        public int currentPlayerIndex;
        public bool isFinalRound;
        public int finalRoundLastPlayerIndex = -1;
        public GamePhase currentPhase = GamePhase.Setup;
        public string message = "";
        public PlayerState CurrentPlayer { get { return players[currentPlayerIndex]; } }
    }

    public static class GameRules
    {
        public static readonly ResourceType[] NormalResources = { ResourceType.RedMineral, ResourceType.BluePotion, ResourceType.GreenHerb, ResourceType.AmberSulfur, ResourceType.VioletCrystal };
        public static bool MeetsPatron(PlayerState player, PatronTileSO patron)
        {
            foreach (var required in patron.requiredDiscounts)
                if (Get(player.discounts, required.resource) < required.amount) return false;
            return true;
        }
        public static bool MeetsPatronWith(PlayerState player, AlchemyCardSO card, PatronTileSO patron)
        {
            foreach (var required in patron.requiredDiscounts)
            {
                int future = Get(player.discounts, required.resource) + (card.discountBonus == required.resource ? 1 : 0);
                if (future < required.amount) return false;
            }
            return true;
        }
        public static bool CanBuy(PlayerState player, AlchemyCardSO card)
        {
            if (card == null || card.tier > player.workshopStage) return false;
            int shortfall = Shortfall(player, card);
            return Get(player.tokens, ResourceType.WildShard) >= shortfall;
        }
        public static int Shortfall(PlayerState player, AlchemyCardSO card)
        {
            int result = 0;
            foreach (var resource in NormalResources)
            {
                int cost = 0;
                foreach (var entry in card.costs) if (entry.resource == resource) cost += entry.amount;
                int deficit = Math.Max(0, cost - Get(player.discounts, resource));
                result += Math.Max(0, deficit - Get(player.tokens, resource));
            }
            return result;
        }
        public static int Get(Dictionary<ResourceType, int> values, ResourceType type) { int value; return values.TryGetValue(type, out value) ? value : 0; }
        public static int Get(Dictionary<int, int> values, int tier) { int value; return values.TryGetValue(tier, out value) ? value : 0; }
        public static bool CanTakeTokens(GameState state)
        {
            int types = NormalResources.Count(r => Get(state.supply, r) > 0);
            bool pair = NormalResources.Any(r => Get(state.supply, r) >= 4);
            return types > 0 || pair;
        }
        public static int CardCost(AlchemyCardSO card, ResourceType resource)
        {
            int total = 0;
            foreach (var item in card.costs) if (item.resource == resource) total += item.amount;
            return total;
        }
    }

    public class AlchemyGame
    {
        public readonly GameConfigSO Config;
        public readonly AiDifficulty Difficulty;
        public readonly GameState State = new GameState();
        public event Action StateChanged;

        public AlchemyGame(GameConfigSO config, CardDatabaseSO database, int playerCount, AiDifficulty difficulty = AiDifficulty.Easy)
        {
            Config = config;
            Difficulty = difficulty;
            Config.playerCount = Mathf.Clamp(playerCount, 2, 4);
            Setup(database);
        }

        void Changed()
        {
            ValidateTokenConservation();
            if (StateChanged != null) StateChanged();
        }
        void ValidateTokenConservation()
        {
            foreach(ResourceType resource in Enum.GetValues(typeof(ResourceType)))
            {
                int total=GameRules.Get(State.supply,resource);
                foreach(PlayerState player in State.players)total+=GameRules.Get(player.tokens,resource);
                int expected=resource==ResourceType.WildShard?Config.initialWildSupply:Config.InitialBaseSupply;
                Debug.Assert(total==expected,"Token conservation failed for "+resource+": expected "+expected+", found "+total+".");
            }
        }
        void Setup(CardDatabaseSO database)
        {
            State.currentPhase = GamePhase.Setup;
            foreach (var resource in GameRules.NormalResources) State.supply[resource] = Config.InitialBaseSupply;
            State.supply[ResourceType.WildShard] = Config.initialWildSupply;
            for (int tier = 1; tier <= 3; tier++)
            {
                List<AlchemyCardSO> deck = database.cards.Where(c => c != null && c.tier == tier).ToList();
                Shuffle(deck);
                State.decks[tier] = deck;
                State.marketSlots[tier] = new AlchemyCardSO[Config.marketSlotsPerTier];
                for (int slot = 0; slot < Config.marketSlotsPerTier; slot++) State.marketSlots[tier][slot] = Draw(tier);
            }
            List<PatronTileSO> patrons = database.patrons.Where(p => p != null).ToList();
            Shuffle(patrons);
            State.availablePatrons = patrons.Take(Config.PatronTilesCount).ToList();
            for (int i = 0; i < Config.playerCount; i++)
            {
                var player = new PlayerState { playerName = i == 0 ? "You" : "Opponent " + i, isAI = i > 0, workshopStage = 1 };
                foreach (var resource in Enum.GetValues(typeof(ResourceType))) player.tokens[(ResourceType)resource] = 0;
                foreach (var resource in GameRules.NormalResources) player.discounts[resource] = 0;
                for (int tier = 1; tier <= 3; tier++) player.tierCounts[tier] = 0;
                State.players.Add(player);
            }
            State.currentPlayerIndex = 0;
            State.turnCount = 1;
            State.currentPhase = GamePhase.PlayerTurnIdle;
            State.message = "토큰을 모으거나 카드를 구매하고 예약하세요.";
            Changed();
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); T temp = list[i]; list[i] = list[j]; list[j] = temp; }
        }
        AlchemyCardSO Draw(int tier)
        {
            List<AlchemyCardSO> deck = State.decks[tier];
            if (deck.Count == 0) return null;
            AlchemyCardSO card = deck[0]; deck.RemoveAt(0); return card;
        }
        void Refill(int tier, int slot) { State.marketSlots[tier][slot] = Draw(tier); }

        public bool TakeDistinct(IList<ResourceType> selected)
        {
            if (!CanSelectTokens() || selected == null || selected.Count < 1 || selected.Count > Config.distinctTokensPerTurn || selected.Distinct().Count() != selected.Count) return false;
            foreach (var r in selected) if (!GameRules.NormalResources.Contains(r) || GameRules.Get(State.supply, r) < 1) return false;
            int availableTypes = GameRules.NormalResources.Count(r => GameRules.Get(State.supply, r) > 0);
            if (availableTypes >= 3 && selected.Count != 3) return false;
            if (availableTypes < 3 && selected.Count > availableTypes) return false;
            foreach (var r in selected) { State.supply[r]--; State.CurrentPlayer.tokens[r]++; }
            ResolvePlayerAction("자원 토큰을 가져왔습니다."); return true;
        }
        public bool BeginTokenSelection()
        {
            if (!CanAct()) return false;
            State.currentPhase = GamePhase.PlayerSelectingTokens;
            Changed();
            return true;
        }
        public void CancelTokenSelection()
        {
            if (State.currentPhase != GamePhase.PlayerSelectingTokens) return;
            State.currentPhase = GamePhase.PlayerTurnIdle;
            Changed();
        }
        public bool TakePair(ResourceType resource)
        {
            if (!CanAct() || !GameRules.NormalResources.Contains(resource) || GameRules.Get(State.supply, resource) < 4) return false;
            State.supply[resource] -= 2; State.CurrentPlayer.tokens[resource] += 2;
            ResolvePlayerAction("같은 자원 2개를 가져왔습니다."); return true;
        }
        public bool BuyMarket(int tier, int slot) { if (!CanAct() || slot < 0 || slot >= Config.marketSlotsPerTier) return false; var card = State.marketSlots[tier][slot]; if (!GameRules.CanBuy(State.CurrentPlayer, card)) return false; BuyCard(State.CurrentPlayer, card); Refill(tier, slot); ResolvePlayerAction(card.cardName + " 카드를 구매했습니다."); return true; }
        public bool BuyReserved(int index) { if (!CanAct() || index < 0 || index >= State.CurrentPlayer.reservedCards.Count) return false; var card = State.CurrentPlayer.reservedCards[index]; if (!GameRules.CanBuy(State.CurrentPlayer, card)) return false; State.CurrentPlayer.reservedCards.RemoveAt(index); BuyCard(State.CurrentPlayer, card); ResolvePlayerAction(card.cardName + " 카드를 구매했습니다."); return true; }
        void BuyCard(PlayerState player, AlchemyCardSO card)
        {
            int wild = GameRules.Shortfall(player, card);
            foreach (var resource in GameRules.NormalResources)
            {
                int deficit = Math.Max(0, GameRules.CardCost(card, resource) - GameRules.Get(player.discounts, resource));
                int regular = Math.Min(deficit, GameRules.Get(player.tokens, resource));
                player.tokens[resource] -= regular; State.supply[resource] += regular;
            }
            player.tokens[ResourceType.WildShard] -= wild; State.supply[ResourceType.WildShard] += wild;
            player.ownedCards.Add(card); player.discounts[card.discountBonus] = GameRules.Get(player.discounts, card.discountBonus) + 1;
            player.tierCounts[card.tier] = GameRules.Get(player.tierCounts, card.tier) + 1; player.victoryPoints += card.victoryPoints;
            if (GameRules.Get(player.tierCounts, 1) >= Config.tier2UnlockCardCount) player.workshopStage = Math.Max(player.workshopStage, 2);
            if (GameRules.Get(player.tierCounts, 2) >= Config.tier3UnlockCardCount) player.workshopStage = Math.Max(player.workshopStage, 3);
        }
        public bool ReserveMarket(int tier, int slot)
        {
            if (!CanReserve(tier) || slot < 0 || slot >= Config.marketSlotsPerTier) return false;
            var card = State.marketSlots[tier][slot]; if (card == null) return false;
            State.CurrentPlayer.reservedCards.Add(card); Refill(tier, slot); GiveWild(); ResolvePlayerAction(card.cardName + " 카드를 예약했습니다."); return true;
        }
        public bool ReserveBlind(int tier)
        {
            if (!CanReserve(tier) || State.decks[tier].Count == 0) return false;
            State.CurrentPlayer.reservedCards.Add(Draw(tier)); GiveWild(); ResolvePlayerAction(tier + "단계 덱에서 카드를 예약했습니다."); return true;
        }
        bool CanReserve(int tier) { return CanAct() && State.CurrentPlayer.reservedCards.Count < Config.maxReservedCards && tier >= 1 && tier <= 3 && (tier <= State.CurrentPlayer.workshopStage || Config.allowReserveLockedTier); }
        void GiveWild() { if (GameRules.Get(State.supply, ResourceType.WildShard) > 0) { State.supply[ResourceType.WildShard]--; State.CurrentPlayer.tokens[ResourceType.WildShard]++; } }
        public void Discard(ResourceType resource, int amount)
        {
            if (State.currentPhase != GamePhase.PlayerDiscardExcess || amount < 1 || GameRules.Get(State.CurrentPlayer.tokens, resource) < amount) return;
            State.CurrentPlayer.tokens[resource] -= amount; State.supply[resource] += amount;
            if (State.CurrentPlayer.TotalTokens <= Config.maxPlayerTokens) FinishResolvedAction(); else Changed();
        }
        public bool PassTurn()
        {
            if (!CanPassTurn()) return false;
            ResolvePlayerAction("가능한 행동이 없어 턴을 넘겼습니다."); return true;
        }
        public bool CanPassTurn()
        {
            return CanAct() && !GameRules.CanTakeTokens(State) && !HasAnyBuy() && !HasAnyReserveAction();
        }
        bool HasAnyBuy()
        {
            var p = State.CurrentPlayer;
            for (int tier = 1; tier <= p.workshopStage; tier++)
            {
                foreach (var c in State.marketSlots[tier]) if (GameRules.CanBuy(p, c)) return true;
                foreach (var c in p.reservedCards) if (GameRules.CanBuy(p, c)) return true;
            }
            return false;
        }
        bool HasAnyReserveAction()
        {
            PlayerState player = State.CurrentPlayer;
            if (player.reservedCards.Count >= Config.maxReservedCards) return false;
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier > player.workshopStage && !Config.allowReserveLockedTier) continue;
                if (State.decks[tier].Count > 0 || State.marketSlots[tier].Any(card => card != null)) return true;
            }
            return false;
        }
        bool CanSelectTokens()
        {
            return !State.CurrentPlayer.isAI &&
                   (State.currentPhase == GamePhase.PlayerTurnIdle || State.currentPhase == GamePhase.PlayerSelectingTokens);
        }
        bool CanAct() { return State.currentPhase == GamePhase.PlayerTurnIdle && !State.CurrentPlayer.isAI; }

        void ResolvePlayerAction(string actionMessage)
        {
            State.message = actionMessage;
            State.currentPhase = GamePhase.ActionResolving;
            if (State.CurrentPlayer.TotalTokens > Config.maxPlayerTokens) { State.currentPhase = GamePhase.PlayerDiscardExcess; State.message = "토큰을 " + (State.CurrentPlayer.TotalTokens - Config.maxPlayerTokens) + "개 반납하세요."; Changed(); return; }
            FinishResolvedAction();
        }
        void FinishResolvedAction()
        {
            var player = State.CurrentPlayer;
            List<PatronTileSO> matches = State.availablePatrons.Where(p => GameRules.MeetsPatron(player, p)).ToList();
            if (matches.Count > 1 && !player.isAI) { State.currentPhase = GamePhase.PlayerChoosingPatron; State.message = "모실 후원자를 선택하세요."; Changed(); return; }
            if (matches.Count > 0) ClaimPatron(player, matches[0]);
            if (player.victoryPoints >= Config.targetVictoryPoints && !State.isFinalRound)
            {
                StartFinalRound();
            }
            EndTurn();
        }
        void ClaimPatron(PlayerState player, PatronTileSO patron) { State.availablePatrons.Remove(patron); player.claimedPatrons.Add(patron); player.victoryPoints += patron.victoryPoints; State.message = player.playerName + "이(가) " + patron.patronName + "을(를) 모셨습니다."; }
        public void ChoosePatron(int index)
        {
            if (State.currentPhase != GamePhase.PlayerChoosingPatron || index < 0 || index >= State.availablePatrons.Count) return;
            var patron = State.availablePatrons[index]; if (!GameRules.MeetsPatron(State.CurrentPlayer, patron)) return;
            ClaimPatron(State.CurrentPlayer, patron);
            if (State.CurrentPlayer.victoryPoints >= Config.targetVictoryPoints && !State.isFinalRound) StartFinalRound();
            EndTurn();
        }
        void StartFinalRound()
        {
            State.isFinalRound = true;
            State.finalRoundLastPlayerIndex = (State.currentPlayerIndex - 1 + State.players.Count) % State.players.Count;
            State.message = "마지막 라운드!";
        }
        void EndTurn()
        {
            if (State.isFinalRound && State.currentPlayerIndex == State.finalRoundLastPlayerIndex) { State.currentPhase = GamePhase.GameOver; State.message = GetResult(); Changed(); return; }
            State.currentPlayerIndex = (State.currentPlayerIndex + 1) % State.players.Count;
            if (State.currentPlayerIndex == 0) State.turnCount++;
            State.currentPhase = State.CurrentPlayer.isAI ? GamePhase.AiTurnThinking : GamePhase.PlayerTurnIdle;
            Changed();
        }
        public string GetResult()
        {
            int high = State.players.Max(p => p.victoryPoints); var leaders = State.players.Where(p => p.victoryPoints == high).ToList();
            if (leaders.Count == 1) return leaders[0].playerName + " wins! (" + high + " VP)";
            int fewest = leaders.Min(p => p.ownedCards.Count); leaders = leaders.Where(p => p.ownedCards.Count == fewest).ToList();
            return leaders.Count == 1 ? leaders[0].playerName + " wins! (tie-break: fewest cards)" : "Draw!";
        }

        public void RunAiTurn()
        {
            if (State.currentPhase != GamePhase.AiTurnThinking) return;
            State.currentPhase = GamePhase.AiActionResolving;
            PlayerState ai = State.CurrentPlayer;

            if (TryBuyImmediateWin(ai)) return;

            AlchemyCardSO best = null; int bestTier = 0, bestSlot = -1, bestReserve = -1; float bestValue = float.MinValue;
            for (int tier = 1; tier <= ai.workshopStage; tier++) for (int slot = 0; slot < Config.marketSlotsPerTier; slot++)
            { var card = State.marketSlots[tier][slot]; if (GameRules.CanBuy(ai, card)) { float value = CardValue(ai, card); if (value > bestValue) { best = card; bestTier = tier; bestSlot = slot; bestReserve = -1; bestValue = value; } } }
            for (int i = 0; i < ai.reservedCards.Count; i++) { var card = ai.reservedCards[i]; if (GameRules.CanBuy(ai, card)) { float value = CardValue(ai, card); if (value > bestValue) { best = card; bestReserve = i; bestSlot = -1; bestValue = value; } } }
            if (best != null)
            {
                if (bestReserve >= 0) { ai.reservedCards.RemoveAt(bestReserve); BuyCard(ai, best); }
                else { BuyCard(ai, best); Refill(bestTier, bestSlot); }
                State.message = "AI가 " + best.cardName + " 카드를 구매했습니다.";
                FinishAiAction(); return;
            }
            if (ai.reservedCards.Count < Config.maxReservedCards)
            {
                AlchemyCardSO target = BestAffordableTarget(ai);
                int remainingForTarget=target==null?int.MaxValue:Difficulty==AiDifficulty.Hard
                    ?Math.Max(0,GameRules.Shortfall(ai,target)-GameRules.Get(ai.tokens,ResourceType.WildShard))
                    :GameRules.Shortfall(ai,target);
                if (target != null && remainingForTarget == 1)
                    for (int tier = 1; tier <= 3; tier++) for (int slot = 0; slot < Config.marketSlotsPerTier; slot++) if (State.marketSlots[tier][slot] == target)
                    {
                        ai.reservedCards.Add(target); Refill(tier, slot); GiveWild(); State.message = "AI가 목표 카드를 예약했습니다."; FinishAiAction(); return;
                    }
            }
            if (TryReserveOpponentThreat(ai)) return;
            CollectAiTokens(ai);
            FinishAiAction();
        }

        bool TryBuyImmediateWin(PlayerState player)
        {
            for (int tier = 1; tier <= player.workshopStage; tier++)
            {
                for (int slot = 0; slot < Config.marketSlotsPerTier; slot++)
                {
                    AlchemyCardSO card = State.marketSlots[tier][slot];
                    if (GameRules.CanBuy(player, card) && WinsThisTurn(player, card))
                    {
                        BuyCard(player, card);
                        Refill(tier, slot);
                        State.message = "AI가 승리 카드를 구매했습니다.";
                        FinishAiAction();
                        return true;
                    }
                }
            }
            for (int index = 0; index < player.reservedCards.Count; index++)
            {
                AlchemyCardSO card = player.reservedCards[index];
                if (GameRules.CanBuy(player, card) && WinsThisTurn(player, card))
                {
                    player.reservedCards.RemoveAt(index);
                    BuyCard(player, card);
                    State.message = "AI가 예약한 승리 카드를 구매했습니다.";
                    FinishAiAction();
                    return true;
                }
            }
            return false;
        }

        bool WinsThisTurn(PlayerState player, AlchemyCardSO card)
        {
            int points = player.victoryPoints + card.victoryPoints;
            int bestPatronPoints = 0;
            foreach (PatronTileSO patron in State.availablePatrons)
                if (!GameRules.MeetsPatron(player, patron) && GameRules.MeetsPatronWith(player, card, patron))
                    bestPatronPoints = Math.Max(bestPatronPoints, patron.victoryPoints);
            return points + bestPatronPoints >= Config.targetVictoryPoints;
        }

        bool TryReserveOpponentThreat(PlayerState player)
        {
            if (player.reservedCards.Count >= Config.maxReservedCards) return false;
            int nextPlayerIndex = (State.currentPlayerIndex + 1) % State.players.Count;
            PlayerState nextPlayer = State.players[nextPlayerIndex];
            int targetTier = 0, targetSlot = -1;
            float highestThreat = float.MinValue;
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier > player.workshopStage && !Config.allowReserveLockedTier) continue;
                for (int slot = 0; slot < Config.marketSlotsPerTier; slot++)
                {
                    AlchemyCardSO card = State.marketSlots[tier][slot];
                    if (card == null || !GameRules.CanBuy(nextPlayer, card)) continue;
                    bool couldWin = nextPlayer.victoryPoints + card.victoryPoints >= Config.targetVictoryPoints;
                    if (card.victoryPoints < 2 && !couldWin) continue;
                    float threat = card.victoryPoints * 3f + (couldWin ? 1000f : 0f);
                    if (threat > highestThreat) { highestThreat = threat; targetTier = tier; targetSlot = slot; }
                }
            }
            if (targetSlot < 0) return false;
            AlchemyCardSO reserved = State.marketSlots[targetTier][targetSlot];
            player.reservedCards.Add(reserved);
            Refill(targetTier, targetSlot);
            GiveWild();
            State.message = "AI가 상대의 고득점 카드를 예약했습니다.";
            FinishAiAction();
            return true;
        }
        float CardValue(PlayerState player, AlchemyCardSO card)
        {
            return Difficulty==AiDifficulty.Hard
                ?AiAgent.EvaluateHardAffordableCard(State,player,card)
                :AiAgent.EvaluateCard(State,player,card);
        }
        AlchemyCardSO BestAffordableTarget(PlayerState p)
        {
            return Difficulty==AiDifficulty.Hard
                ?AiAgent.FindHardTarget(State,p)
                :AiAgent.FindBestTarget(State,p);
        }
        void CollectAiTokens(PlayerState p)
        {
            var target = BestAffordableTarget(p);
            if(Difficulty==AiDifficulty.Hard)
            {
                List<ResourceType> distinct=AiAgent.ChooseHardDistinctTokens(State,p,target);
                ResourceType pair=AiAgent.ChooseHardPair(State,p,target);
                bool pairAvailable=GameRules.Get(State.supply,pair)>=Config.minSupplyForSameToken;
                List<ResourceType> pairTokens=new List<ResourceType>{pair,pair};
                int distinctProgress=AiAgent.TokenActionProgress(p,target,distinct);
                int pairProgress=pairAvailable?AiAgent.TokenActionProgress(p,target,pairTokens):-1;
                if(pairAvailable&&pairProgress>distinctProgress)
                {
                    State.supply[pair]-=Config.sameTokensPerTurn;p.tokens[pair]+=Config.sameTokensPerTurn;
                    State.message="AI가 같은 자원 2개를 모았습니다.";
                }
                else if(distinct.Count>0)
                {
                    foreach(ResourceType resource in distinct){State.supply[resource]--;p.tokens[resource]++;}
                    State.message="AI가 자원 토큰을 모았습니다.";
                }
                else if(pairAvailable)
                {
                    State.supply[pair]-=Config.sameTokensPerTurn;p.tokens[pair]+=Config.sameTokensPerTurn;
                    State.message="AI가 같은 자원 2개를 모았습니다.";
                }
                else
                {
                    var one=AiAgent.ChooseFallbackToken(State);
                    if(GameRules.Get(State.supply,one)>0){State.supply[one]--;p.tokens[one]++;State.message="AI가 자원 토큰을 모았습니다.";}
                    else State.message="AI가 턴을 넘겼습니다.";
                }
                return;
            }
            List<ResourceType> need=AiAgent.ChooseDistinctTokens(State,p,target);
            if (need.Count >= 3 && GameRules.NormalResources.Count(r => GameRules.Get(State.supply, r) > 0) >= 3)
            { foreach (var r in need.Take(3)) { State.supply[r]--; p.tokens[r]++; } State.message = "AI가 자원 토큰을 모았습니다."; }
            else
            {
                var pair = AiAgent.ChoosePair(State,p,target);
                if (GameRules.Get(State.supply, pair) >= 4) { State.supply[pair] -= 2; p.tokens[pair] += 2; State.message = "AI가 같은 자원 2개를 모았습니다."; }
                else { var one = AiAgent.ChooseFallbackToken(State); if (GameRules.Get(State.supply, one) > 0) { State.supply[one]--; p.tokens[one]++; State.message = "AI가 자원 토큰을 모았습니다."; } else State.message = "AI가 턴을 넘겼습니다."; }
            }
        }
        void FinishAiAction()
        {
            if (State.CurrentPlayer.TotalTokens > Config.maxPlayerTokens)
            {
                int excess = State.CurrentPlayer.TotalTokens - Config.maxPlayerTokens;
                foreach (ResourceType r in Enum.GetValues(typeof(ResourceType))) while (excess > 0 && GameRules.Get(State.CurrentPlayer.tokens, r) > 0) { State.CurrentPlayer.tokens[r]--; State.supply[r]++; excess--; }
            }
            var matches = State.availablePatrons.Where(p => GameRules.MeetsPatron(State.CurrentPlayer, p)).ToList();
            if (matches.Count > 0) ClaimPatron(State.CurrentPlayer, matches[0]);
            if (State.CurrentPlayer.victoryPoints >= Config.targetVictoryPoints && !State.isFinalRound) StartFinalRound();
            EndTurn();
        }
    }

}
