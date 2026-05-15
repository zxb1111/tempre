using System;

namespace YouDrawIGuess.Models
{
    // 类名已从 ScoreRecord 重命名为 GameRecord
    public class GameRecord
    {
        public int Id { get; set; }
        public string PlayerName { get; set; }
        public int Score { get; set; }
        public DateTime Date { get; set; }
    }
}