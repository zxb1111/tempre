using System;

namespace YouDrawIGuess.Server.Models
{
    public class RoomInfo
    {
        public string RoomId { get; set; }
        public string Drawer { get; set; }
        public string Guesser { get; set; }
        public string CurrentWord { get; set; }
        public string Phase { get; set; }
        public int RemainingSeconds { get; set; }
        public int TotalScore { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}