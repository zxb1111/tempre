using System;
using System.Collections.Generic;
using System.Timers;
using System.Windows.Forms;
using YouDrawIGuess.Interfaces;
using YouDrawIGuess.Models;
using YouDrawIGuess.Utils;

namespace YouDrawIGuess.Services
{
    public class GameService
    {
        public event EventHandler<WordGuessedEventArgs> WordGuessed;
        public event EventHandler RoundEnded;
        public event EventHandler<GameState> GameStateChanged;
        public event EventHandler<string> ShowWordToDrawer;
        public event EventHandler<string> PhaseChanged;
        public event EventHandler<int> TimeTick;
        public event EventHandler<string> AskGuesserToTurnAround;
        public event EventHandler GameEnded;

        private const int DrawingSeconds = 60;
        private const int GuessingSeconds = 60;
        private const int DefaultTotalRounds = 2;
        private const int MaxSkipCount = 3;
        private const int SkipPenalty = 2;

        private readonly System.Timers.Timer _roundTimer;
        private readonly GameState _currentState = new GameState();
        private readonly IWordService _wordService;
        private readonly IGameRecordService _gameRecordService;
        private readonly List<string> _players = new List<string>();
        private Word _currentWord;
        private int _remainingSeconds;
        private int _currentPlayerIndex;
        private int _completedWordsInGame;
        private int _skipCount;
        private string _currentDrawer = "";
        private string _currentGuesser = "";

        private enum RoundSegment { None, Drawing, Guessing }
        private RoundSegment _segment = RoundSegment.None;

        public GameService(IWordService wordService, IGameRecordService gameRecordService)
        {
            _wordService = wordService;
            _gameRecordService = gameRecordService;
            _roundTimer = new System.Timers.Timer(1000);
            _roundTimer.Elapsed += OnTimerTick;
            _roundTimer.AutoReset = true;
            _currentState.IsGameActive = false;
            _currentState.RemainingSeconds = 0;
            _currentState.TotalRounds = DefaultTotalRounds;
            _currentState.RemainingSkips = MaxSkipCount;
        }

        public void AddPlayer(string playerName)
        {
            if (!string.IsNullOrWhiteSpace(playerName) && !_players.Contains(playerName))
                _players.Add(playerName.Trim());
        }

        public void SetPlayers(IEnumerable<string> players)
        {
            _players.Clear();
            if (players == null) return;

            foreach (var player in players)
            {
                var name = (player ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(name) || _players.Contains(name))
                    continue;
                _players.Add(name);
            }
        }

        public void StartGame(int totalRounds)
        {
            if (_players.Count < 2)
            {
                MessageBox.Show("至少需要2名玩家才能开始游戏！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _currentState.IsGameActive = true;
            _currentState.TotalScore = 0;
            _currentState.CurrentRoundScore = 0;
            _currentState.CurrentRound = 0;
            _currentState.TotalRounds = totalRounds <= 0 ? DefaultTotalRounds : totalRounds;
            _currentPlayerIndex = 0;
            _completedWordsInGame = 0;
            _skipCount = 0;
            _currentState.RemainingSkips = MaxSkipCount;
            StartNewRound();
        }

        public bool CanSkipCurrentWord()
        {
            return _currentState.IsGameActive && (_segment == RoundSegment.Drawing || _segment == RoundSegment.Guessing) && _skipCount < MaxSkipCount;
        }

        public bool SkipCurrentWord()
        {
            if (!CanSkipCurrentWord()) return false;
            _roundTimer.Stop();
            _skipCount++;
            _currentState.RemainingSkips = MaxSkipCount - _skipCount;
            _currentState.TotalScore = Math.Max(0, _currentState.TotalScore - SkipPenalty);
            _currentState.CurrentRoundScore = -SkipPenalty;
            PhaseChanged?.Invoke(this, $"⏭️ 画师 [{_currentDrawer}] 跳过当前词语，扣 {SkipPenalty} 分。剩余跳过次数：{_currentState.RemainingSkips} 次。");
            GameStateChanged?.Invoke(this, _currentState);
            EndRound();
            return true;
        }

        private void StartNewRound()
        {
            if (!_currentState.IsGameActive) return;
            _roundTimer.Stop();
            _segment = RoundSegment.None;
            _currentDrawer = _players[_currentPlayerIndex];
            _currentGuesser = _players[(_currentPlayerIndex + 1) % _players.Count];

            try
            {
                _currentWord = _wordService.GetRandomWord();
                _currentState.CurrentWord = _currentWord.Content;
                _currentState.CurrentDrawer = _currentDrawer;
                _currentState.CurrentGuesser = _currentGuesser;
                _currentState.CurrentRoundScore = 0;
                _currentState.CurrentRound = _completedWordsInGame + 1;
                _currentState.IsDrawingPhase = true;
                _currentState.RemainingSeconds = DrawingSeconds;
                _currentState.RemainingSkips = MaxSkipCount - _skipCount;
            }
            catch (Exception ex)
            {
                _currentState.IsGameActive = false;
                MessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            GameStateChanged?.Invoke(this, _currentState);
            PhaseChanged?.Invoke(this, $"第 {_currentState.CurrentRound}/{_currentState.TotalRounds} 回合：画师 [{_currentDrawer}] 准备作画，猜词者 [{_currentGuesser}] 请先转身。");
            AskGuesserToTurnAround?.Invoke(this, _currentGuesser);
        }

        public void ShowWordAfterTurnAround()
        {
            if (_currentState.IsGameActive && _currentWord != null)
                ShowWordToDrawer?.Invoke(this, _currentWord.Content);
        }

        public void StartDrawingPhase()
        {
            if (!_currentState.IsGameActive || _currentWord == null) return;
            _segment = RoundSegment.Drawing;
            _remainingSeconds = DrawingSeconds;
            _currentState.IsDrawingPhase = true;
            _currentState.RemainingSeconds = _remainingSeconds;
            PhaseChanged?.Invoke(this, $"🎨 第 {_currentState.CurrentRound}/{_currentState.TotalRounds} 回合：画师 [{_currentDrawer}] 作画中，剩余 {_remainingSeconds} 秒。");
            GameStateChanged?.Invoke(this, _currentState);
            _roundTimer.Start();
            TimeTick?.Invoke(this, _remainingSeconds);
        }

        public void EndDrawingEarly()
        {
            if (_currentState.IsGameActive && _segment == RoundSegment.Drawing)
            {
                _roundTimer.Stop();
                EnterGuessingPhase();
            }
        }

        private void OnTimerTick(object sender, ElapsedEventArgs e)
        {
            _remainingSeconds--;
            _currentState.RemainingSeconds = _remainingSeconds;
            TimeTick?.Invoke(this, _remainingSeconds);
            if (_remainingSeconds > 0) return;
            _roundTimer.Stop();
            if (_segment == RoundSegment.Drawing) EnterGuessingPhase();
            else if (_segment == RoundSegment.Guessing)
            {
                PhaseChanged?.Invoke(this, $"⏰ 猜词时间结束！正确答案是: {_currentWord.Content}");
                SoundHelper.PlayTimeout();
                EndRound();
            }
        }

        private void EnterGuessingPhase()
        {
            _segment = RoundSegment.Guessing;
            _remainingSeconds = GuessingSeconds;
            _currentState.IsDrawingPhase = false;
            _currentState.RemainingSeconds = _remainingSeconds;
            PhaseChanged?.Invoke(this, $"🧠 第 {_currentState.CurrentRound}/{_currentState.TotalRounds} 回合猜词时间：请 [{_currentGuesser}] 在 {_remainingSeconds} 秒内作答！");
            GameStateChanged?.Invoke(this, _currentState);
            _roundTimer.Start();
            TimeTick?.Invoke(this, _remainingSeconds);
        }

        public bool CheckGuess(string guessWord, string guesserName)
        {
            if (!_currentState.IsGameActive || _segment != RoundSegment.Guessing)
            {
                MessageBox.Show("当前不是猜词时间！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (!string.Equals(guesserName, _currentGuesser, StringComparison.Ordinal))
            {
                MessageBox.Show($"现在轮到 [{_currentGuesser}] 猜词！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            bool isCorrect = IsGuessMatch(guessWord, _currentWord.Content);
            if (isCorrect)
            {
                int points = CalculatePoints();
                _currentState.TotalScore += points;
                _currentState.CurrentRoundScore = points;
                SoundHelper.PlayCorrect();
                WordGuessed?.Invoke(this, new WordGuessedEventArgs { GuesserName = guesserName, Word = _currentWord.Content, IsCorrect = true, PointsEarned = points });
                PhaseChanged?.Invoke(this, $"🎉 恭喜 [{_currentGuesser}] 猜中了！本回合 +{points} 分，当前总分 {_currentState.TotalScore}。");
                EndRound();
                return true;
            }

            WordGuessed?.Invoke(this, new WordGuessedEventArgs { GuesserName = guesserName, Word = guessWord?.Trim(), IsCorrect = false, PointsEarned = 0 });
            return false;
        }

        private static bool IsGuessMatch(string guess, string answer)
        {
            if (string.IsNullOrWhiteSpace(answer)) return false;
            return string.Equals((guess ?? string.Empty).Trim(), answer.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private int CalculatePoints()
        {
            if (_remainingSeconds > 50) return 15;
            if (_remainingSeconds > 40) return 12;
            if (_remainingSeconds > 30) return 10;
            if (_remainingSeconds > 20) return 8;
            if (_remainingSeconds > 10) return 6;
            return 5;
        }

        private void EndRound()
        {
            _roundTimer.Stop();
            _segment = RoundSegment.None;
            RoundEnded?.Invoke(this, EventArgs.Empty);
            _completedWordsInGame++;
            _currentPlayerIndex = (_currentPlayerIndex + 1) % _players.Count;
            if (_completedWordsInGame >= _currentState.TotalRounds) { FinishGame(); return; }
            var delay = new System.Timers.Timer(3000) { AutoReset = false };
            delay.Elapsed += (_, __) => { try { delay.Dispose(); } catch { } if (_currentState.IsGameActive) StartNewRound(); };
            delay.Start();
        }

        private void FinishGame()
        {
            _currentState.IsGameActive = false;
            SaveGameRecord();
            GameStateChanged?.Invoke(this, _currentState);
            PhaseChanged?.Invoke(this, $"🏁 游戏结束！本局共 {_currentState.TotalRounds} 回合，总分 {_currentState.TotalScore}，已写入排行榜。");
            GameEnded?.Invoke(this, EventArgs.Empty);
        }

        private void SaveGameRecord()
        {
            try
            {
                foreach (var player in _players)
                {
                    _gameRecordService.AddScore(new GameRecord
                    {
                        PlayerName = player,
                        Score = _currentState.TotalScore,
                        Date = DateTime.Now
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"游戏结束，但保存战绩失败：{ex.Message}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public GameState GetCurrentState() => _currentState;
        public string GetCurrentDrawer() => _currentDrawer;
        public string GetCurrentGuesser() => _currentGuesser;
        public string GetCurrentWord() => _currentWord?.Content;
    }
}
