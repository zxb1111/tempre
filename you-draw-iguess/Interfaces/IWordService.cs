using System.Collections.Generic;
using YouDrawIGuess.Models;

namespace YouDrawIGuess.Interfaces
{
    public interface IWordService
    {
        List<Word> GetAllWords();
        Word GetRandomWord();
        void AddWord(Word word);
        void UpdateWord(Word word);
        void DeleteWord(int id);
        List<Word> GetWordsByCategory(string category);
        void ImportWordsFromFile(string filePath);
    }
}
