using System.Collections.Generic;
using UnityEngine;

namespace AlchemyWorkshop
{
    [CreateAssetMenu(menuName = "Alchemy Workshop/Card Database")]
    public class CardDatabaseSO : ScriptableObject
    {
        public List<AlchemyCardSO> cards = new List<AlchemyCardSO>();
        public List<PatronTileSO> patrons = new List<PatronTileSO>();
    }
}
