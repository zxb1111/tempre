using System;

namespace YouDrawIGuess.Models
{
    public class WordGuessedEventArgs : EventArgs
    {
        public string GuesserName { get; set; }
        public string Word { get; set; }
        public bool IsCorrect { get; set; }
        public int PointsEarned { get; set; }
    }
}