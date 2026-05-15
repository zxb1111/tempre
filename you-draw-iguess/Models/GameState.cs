namespace YouDrawIGuess.Models
{
    public class GameState
    {
        public string CurrentWord { get; set; }       // 仅画师内部使用，不直接显示
        public string CurrentDrawer { get; set; }
        public string CurrentGuesser { get; set; }
        public int CurrentRoundScore { get; set; }
        public int TotalScore { get; set; }
        public int RemainingSeconds { get; set; }
        public int CurrentRound { get; set; }
        public int TotalRounds { get; set; }
        public int RemainingSkips { get; set; }
        public bool IsDrawingPhase { get; set; }      // 是否正在绘画/猜词阶段
        public bool IsGameActive { get; set; }
    }
}
