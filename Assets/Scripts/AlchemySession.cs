using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AlchemyWorkshop
{
    public sealed class AlchemyResultEntry
    {
        public string playerName;
        public int victoryPoints;
        public int cardCount;
        public int rank;
        public bool isHuman;
    }

    public static class AlchemySession
    {
        const string PlayerCountKey = "AlchemyWorkshop.PlayerCount";
        const string AiDifficultyKey = "AlchemyWorkshop.AiDifficulty";
        const string HighScoreKey = "AlchemyWorkshop.HighScore";

        public static int SelectedPlayerCount { get; private set; } = 2;
        public static AiDifficulty SelectedDifficulty { get; private set; } = AiDifficulty.Easy;
        public static List<AlchemyResultEntry> LastResults { get; private set; } = new List<AlchemyResultEntry>();
        public static string LastResultSummary { get; private set; } = "";
        public static int HighScore { get { return PlayerPrefs.GetInt(HighScoreKey, 0); } }

        public static void LoadSettings()
        {
            SelectedPlayerCount = Mathf.Clamp(PlayerPrefs.GetInt(PlayerCountKey, 2), 2, 4);
            SelectedDifficulty = (AiDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(AiDifficultyKey, (int)AiDifficulty.Easy), (int)AiDifficulty.Easy, (int)AiDifficulty.Hard);
        }

        public static void SelectPlayerCount(int count)
        {
            SelectedPlayerCount = Mathf.Clamp(count, 2, 4);
            PlayerPrefs.SetInt(PlayerCountKey, SelectedPlayerCount);
            PlayerPrefs.Save();
        }

        public static void SelectDifficulty(AiDifficulty difficulty)
        {
            SelectedDifficulty = difficulty;
            PlayerPrefs.SetInt(AiDifficultyKey, (int)difficulty);
            PlayerPrefs.Save();
        }

        public static void StoreResults(GameState state, string summary)
        {
            var ordered = state.players
                .Select((player, index) => new { player, index })
                .OrderByDescending(item => item.player.victoryPoints)
                .ThenBy(item => item.player.ownedCards.Count)
                .ToList();

            LastResults = new List<AlchemyResultEntry>(ordered.Count);
            int rank = 1;
            for (int i = 0; i < ordered.Count; i++)
            {
                var item = ordered[i];
                if (i > 0 && (item.player.victoryPoints != ordered[i - 1].player.victoryPoints ||
                              item.player.ownedCards.Count != ordered[i - 1].player.ownedCards.Count))
                    rank = i + 1;

                LastResults.Add(new AlchemyResultEntry
                {
                    playerName = item.player.playerName,
                    victoryPoints = item.player.victoryPoints,
                    cardCount = item.player.ownedCards.Count,
                    rank = rank,
                    isHuman = item.index == 0
                });
            }

            LastResultSummary = summary;
            int personalScore = state.players.Count > 0 ? state.players[0].victoryPoints : 0;
            if (personalScore > HighScore)
            {
                PlayerPrefs.SetInt(HighScoreKey, personalScore);
                PlayerPrefs.Save();
            }
        }
    }
}
