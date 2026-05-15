using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using YouDrawIGuess.Interfaces;
using YouDrawIGuess.Models;

namespace YouDrawIGuess.DataAccess
{
    public class WordRepository : IWordService
    {
        public List<Word> GetAllWords()
        {
            try
            {
                var words = new List<Word>();
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Id, Category, Word FROM Words ORDER BY Category, Word";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            words.Add(new Word
                            {
                                Id = reader.GetInt32(0),
                                Category = reader.GetString(1),
                                Content = reader.GetString(2)
                            });
                        }
                    }
                }
                return words;
            }
            catch (Exception ex)
            {
                throw new Exception($"读取词库失败：{ex.Message}", ex);
            }
        }

        public Word GetRandomWord()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Id, Category, Word FROM Words ORDER BY RANDOM() LIMIT 1";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Word
                            {
                                Id = reader.GetInt32(0),
                                Category = reader.GetString(1),
                                Content = reader.GetString(2)
                            };
                        }
                    }
                }

                throw new Exception("词库现在还是空的，请先去“管理词库”里添加词语后再开始游戏。");
            }
            catch (Exception ex)
            {
                throw new Exception($"获取随机词语失败：{ex.Message}", ex);
            }
        }

        public void AddWord(Word word)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "INSERT INTO Words (Category, Word) VALUES (@Category, @Word)";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Category", word.Category);
                        cmd.Parameters.AddWithValue("@Word", word.Content);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"添加词语失败：{ex.Message}", ex);
            }
        }

        public void UpdateWord(Word word)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "UPDATE Words SET Category=@Category, Word=@Word WHERE Id=@Id";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Category", word.Category);
                        cmd.Parameters.AddWithValue("@Word", word.Content);
                        cmd.Parameters.AddWithValue("@Id", word.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"修改词语失败：{ex.Message}", ex);
            }
        }

        public void DeleteWord(int id)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM Words WHERE Id=@Id";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"删除词语失败：{ex.Message}", ex);
            }
        }

        public List<Word> GetWordsByCategory(string category)
        {
            try
            {
                return GetAllWords().Where(w => w.Category == category).ToList();
            }
            catch (Exception ex)
            {
                throw new Exception($"按分类查询词语失败：{ex.Message}", ex);
            }
        }

        public void ImportWordsFromFile(string filePath)
        {
            try
            {
                var lines = System.IO.File.ReadAllLines(filePath);
                foreach (var line in lines)
                {
                    var parts = line.Split('|');
                    if (parts.Length == 2)
                    {
                        var word = new Word
                        {
                            Category = parts[0].Trim(),
                            Content = parts[1].Trim()
                        };
                        AddWord(word);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"导入失败：{ex.Message}", ex);
            }
        }
    }
}
