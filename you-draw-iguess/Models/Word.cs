using System;

namespace YouDrawIGuess.Models
{
    public class Word
    {
        public int Id { get; set; }
        public string Content { get; set; }    // 原文档中是 Content
        public string Category { get; set; }    // 注意：原文档中是 Difficulty，但根据 DatabaseHelper 应该用 Category
    }
}