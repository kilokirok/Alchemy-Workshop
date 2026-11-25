using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyWorkshop
{
    public enum ResourceType { RedMineral, BluePotion, GreenHerb, AmberSulfur, VioletCrystal, WildShard }
    public enum GamePhase { Setup, PlayerTurnIdle, PlayerSelectingTokens, PlayerDiscardExcess, PlayerChoosingPatron, ActionResolving, AiTurnThinking, AiActionResolving, GameOver }
    public enum AiDifficulty { Easy, Hard }

    [Serializable]
    public class ResourceAmount
    {
        public ResourceType resource;
        [Min(0)] public int amount;
        public ResourceAmount() { }
        public ResourceAmount(ResourceType resource, int amount) { this.resource = resource; this.amount = amount; }
    }

}
