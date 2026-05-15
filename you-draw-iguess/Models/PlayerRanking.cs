using System;

namespace YouDrawIGuess.Models
{
    public class PlayerRanking
    {
        public int Rank { get; set; }
        public string PlayerName { get; set; }
        public int TotalScore { get; set; }
        public int BestScore { get; set; }
        public int TotalGames { get; set; }
        public DateTime LastPlayTime { get; set; }
    }
}
