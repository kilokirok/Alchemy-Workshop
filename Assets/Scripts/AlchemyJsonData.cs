using System;
using System.Collections.Generic;

namespace AlchemyWorkshop
{
    // JSON DTOs intentionally use public fields so Unity JsonUtility and
    // Newtonsoft.Json can both deserialize the supplied fixed-key schema.
    [Serializable]
    public sealed class AlchemyJsonData
    {
        public string version;
        public List<AlchemyJsonResource> resources = new List<AlchemyJsonResource>();
        public List<AlchemyJsonSetup> setupByPlayers = new List<AlchemyJsonSetup>();
        public List<AlchemyJsonCard> cards = new List<AlchemyJsonCard>();
        public List<AlchemyJsonNoble> nobles = new List<AlchemyJsonNoble>();
    }

    [Serializable]
    public sealed class AlchemyJsonResource
    {
        public string id;
        public string displayName;
        public string shortName;
    }

    [Serializable]
    public sealed class AlchemyJsonSetup
    {
        public int playerCount;
        public int tokensPerColor;
        public int wildTokens;
        public int noblesCount;
    }

    [Serializable]
    public sealed class AlchemyJsonResourceSet
    {
        public int green;
        public int blue;
        public int purple;
        public int red;
        public int amber;
    }

    [Serializable]
    public sealed class AlchemyJsonCard
    {
        public string id;
        public string name;
        public int tier;
        public string bonus;
        public int points;
        public AlchemyJsonResourceSet cost = new AlchemyJsonResourceSet();
    }

    [Serializable]
    public sealed class AlchemyJsonNoble
    {
        public string id;
        public string name;
        public int points;
        public AlchemyJsonResourceSet requirements = new AlchemyJsonResourceSet();
    }
}
