using System.Collections.Generic;
using YouDrawIGuess.Models;

namespace YouDrawIGuess.Interfaces
{
    public interface IGameRecordService
    {
        void AddScore(GameRecord record);
        List<GameRecord> GetTopScores(int topCount);
        List<PlayerRanking> GetPlayerRankings(int topCount);
        void ExportToCsv(string filePath);
    }
}
