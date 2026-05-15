using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using YouDrawIGuess.Interfaces;
using YouDrawIGuess.Models;

namespace YouDrawIGuess.DataAccess
{
    public class GameRecordRepository : IGameRecordService
    {
        public void AddScore(GameRecord record)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "INSERT INTO GameRecords (PlayerName, Score, GameDate) VALUES (@Name, @Score, @Date)";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", record.PlayerName);
                        cmd.Parameters.AddWithValue("@Score", record.Score);
                        cmd.Parameters.AddWithValue("@Date", record.Date.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"保存游戏记录失败：{ex.Message}", ex);
            }
        }

        public List<GameRecord> GetTopScores(int topCount)
        {
            try
            {
                var records = new List<GameRecord>();
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    int limit = topCount < 1 ? 1 : topCount;
                    if (limit > 500)
                        limit = 500;

                    string sql = $"SELECT Id, PlayerName, Score, GameDate FROM GameRecords ORDER BY Score DESC, GameDate DESC LIMIT {limit}";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(new GameRecord
                            {
                                Id = reader.GetInt32(0),
                                PlayerName = reader.GetString(1),
                                Score = reader.GetInt32(2),
                                Date = DateTime.Parse(reader.GetString(3))
                            });
                        }
                    }
                }
                return records;
            }
            catch (Exception ex)
            {
                throw new Exception($"读取排行榜失败：{ex.Message}", ex);
            }
        }

        public List<PlayerRanking> GetPlayerRankings(int topCount)
        {
            try
            {
                var groupedStats = GetTopScores(500)
                    .GroupBy(r => r.PlayerName)
                    .Select(g => new PlayerRanking
                    {
                        PlayerName = g.Key,
                        TotalScore = g.Sum(r => r.Score),
                        BestScore = g.Max(r => r.Score),
                        TotalGames = g.Count(),
                        LastPlayTime = g.Max(r => r.Date)
                    })
                    .OrderByDescending(s => s.TotalScore)
                    .ThenByDescending(s => s.BestScore)
                    .ThenByDescending(s => s.LastPlayTime)
                    .ToList();

                for (int i = 0; i < groupedStats.Count; i++)
                    groupedStats[i].Rank = i + 1;

                int limit = topCount < 1 ? groupedStats.Count : topCount;
                return groupedStats.Take(limit).ToList();
            }
            catch (Exception ex)
            {
                throw new Exception($"统计玩家排行失败：{ex.Message}", ex);
            }
        }

        public void ExportToCsv(string filePath)
        {
            try
            {
                var records = GetPlayerRankings(100);
                using (var writer = new StreamWriter(filePath))
                {
                    writer.WriteLine("排名,玩家昵称,累计总分,单局最高分,总场次,最近游玩时间");
                    foreach (var record in records)
                    {
                        writer.WriteLine($"{record.Rank},{record.PlayerName},{record.TotalScore},{record.BestScore},{record.TotalGames},{record.LastPlayTime:yyyy-MM-dd HH:mm:ss}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"导出排行榜失败：{ex.Message}", ex);
            }
        }
    }
}
