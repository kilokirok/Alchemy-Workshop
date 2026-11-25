using UnityEngine;

namespace AlchemyWorkshop
{
    [CreateAssetMenu(menuName = "Alchemy Workshop/Game Config")]
    public class GameConfigSO : ScriptableObject
    {
        [Range(2, 4)] public int playerCount = 2;
        public int tokensPerColorOverride;
        public int noblesCountOverride;
        public int targetVictoryPoints = 15;
        public int initialWildSupply = 5;
        public int maxPlayerTokens = 10;
        public int distinctTokensPerTurn = 3;
        public int sameTokensPerTurn = 2;
        public int minSupplyForSameToken = 4;
        public int marketSlotsPerTier = 4;
        public int maxReservedCards = 3;
        public bool allowReserveLockedTier = true;
        public int tier2UnlockCardCount = 3;
        public int tier3UnlockCardCount = 3;
        public float aiThinkDelaySeconds = 0.8f;

        public int InitialBaseSupply { get { return tokensPerColorOverride > 0 ? tokensPerColorOverride : playerCount == 2 ? 4 : playerCount == 3 ? 5 : 7; } }
        public int PatronTilesCount { get { return noblesCountOverride > 0 ? noblesCountOverride : playerCount + 1; } }
    }
}
