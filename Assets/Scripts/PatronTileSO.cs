using System.Collections.Generic;
using UnityEngine;

namespace AlchemyWorkshop
{
    [CreateAssetMenu(menuName = "Alchemy Workshop/Patron Tile")]
    public class PatronTileSO : ScriptableObject
    {
        public string patronId;
        public string patronName;
        public List<ResourceAmount> requiredDiscounts = new List<ResourceAmount>();
        public int victoryPoints = 3;
        public Sprite portrait;
    }
}
