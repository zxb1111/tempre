using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;

namespace YouDrawIGuess.DataAccess
{
    public static class DatabaseHelper
    {
        private static string _dbPath = Path.Combine(Application.StartupPath, "Data", "game.db");
        private static string _connectionString = $"Data Source={_dbPath};Version=3;";

        public static SQLiteConnection GetConnection()
        {
            EnsureDatabaseExists();
            return new SQLiteConnection(_connectionString);
        }

        private static void EnsureDatabaseExists()
        {
            try
            {
                string directory = Path.GetDirectoryName(_dbPath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                bool isNewDatabase = !File.Exists(_dbPath);

                if (isNewDatabase)
                    SQLiteConnection.CreateFile(_dbPath);

                EnsureSchema();

                if (isNewDatabase)
                    InsertDefaultWords();
            }
            catch (Exception ex)
            {
                throw new Exception($"初始化数据库失败：{ex.Message}", ex);
            }
        }

        private static void EnsureSchema()
        {
            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string sql = @"
                        CREATE TABLE IF NOT EXISTS Words (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Category TEXT NOT NULL,
                            Word TEXT NOT NULL UNIQUE
                        );
                        CREATE TABLE IF NOT EXISTS GameRecords (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlayerName TEXT NOT NULL,
                            Score INTEGER NOT NULL,
                            GameDate TEXT NOT NULL
                        );
                        CREATE TABLE IF NOT EXISTS Scores (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlayerName TEXT NOT NULL,
                            Score INTEGER NOT NULL,
                            GameDate TEXT NOT NULL
                        );
                    ";
                    using (var cmd = new SQLiteCommand(sql, conn))
                        cmd.ExecuteNonQuery();

                    string migrateSql = @"
                        INSERT INTO GameRecords (PlayerName, Score, GameDate)
                        SELECT s.PlayerName, s.Score, s.GameDate
                        FROM Scores s
                        WHERE NOT EXISTS (
                            SELECT 1 FROM GameRecords g
                            WHERE g.PlayerName = s.PlayerName
                              AND g.Score = s.Score
                              AND g.GameDate = s.GameDate
                        );
                    ";
                    using (var migrateCmd = new SQLiteCommand(migrateSql, conn))
                        migrateCmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"创建数据表失败：{ex.Message}", ex);
            }
        }

        private static void InsertDefaultWords()
        {
            var defaultWords = new (string Category, string Word)[]
            {
                ("动物", "猫"),
                ("动物", "狗"),
                ("动物", "兔子"),
                ("动物", "熊猫"),
                ("动物", "老虎"),
                ("日常", "手机"),
                ("日常", "电脑"),
                ("日常", "杯子"),
                ("日常", "书本"),
                ("日常", "雨伞"),
                ("食物", "苹果"),
                ("食物", "披萨"),
                ("食物", "汉堡"),
                ("食物", "冰淇淋"),
                ("职业", "医生"),
                ("职业", "老师"),
                ("职业", "警察")
            };

            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string sql = "INSERT OR IGNORE INTO Words (Category, Word) VALUES (@Category, @Word)";
                    foreach (var word in defaultWords)
                    {
                        using (var cmd = new SQLiteCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Category", word.Category);
                            cmd.Parameters.AddWithValue("@Word", word.Word);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"写入默认词库失败：{ex.Message}", ex);
            }
        }
    }
}
