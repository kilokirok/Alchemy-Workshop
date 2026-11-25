using System.Collections.Generic;
using UnityEngine;

namespace AlchemyWorkshop
{
    [CreateAssetMenu(menuName = "Alchemy Workshop/Alchemy Card")]
    public class AlchemyCardSO : ScriptableObject
    {
        public string cardId;
        public string cardName;
        [Range(1, 3)] public int tier = 1;
        public List<ResourceAmount> costs = new List<ResourceAmount>();
        public ResourceType discountBonus;
        [Min(0)] public int victoryPoints;
        public Sprite artwork;
    }
}
