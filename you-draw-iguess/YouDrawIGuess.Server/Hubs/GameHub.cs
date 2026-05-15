using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using YouDrawIGuess.Server.Models;

namespace YouDrawIGuess.Server.Hubs
{
    public class GameHub : Hub
    {
        private static readonly ConcurrentDictionary<string, RoomInfo> _rooms = new();
        private static readonly ConcurrentDictionary<string, string> _connectionToRoom = new();
        private static readonly ConcurrentDictionary<string, System.Timers.Timer> _roomTimers = new();

        public async Task<string> CreateRoom(string drawerName, string word)
        {
            string roomId = new Random().Next(100000, 999999).ToString();

            var room = new RoomInfo
            {
                RoomId = roomId,
                Drawer = drawerName,
                Guesser = null,
                CurrentWord = word,
                Phase = "Waiting",
                RemainingSeconds = 0,
                CreatedAt = DateTime.Now
            };

            _rooms.TryAdd(roomId, room);
            _connectionToRoom[Context.ConnectionId] = roomId;
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);

            await Clients.Caller.SendAsync("RoomCreated", roomId);
            return roomId;
        }

        public async Task<bool> JoinRoom(string roomId, string guesserName)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
            {
                await Clients.Caller.SendAsync("Error", "房间不存在");
                return false;
            }

            if (room.Guesser != null)
            {
                await Clients.Caller.SendAsync("Error", "房间已满");
                return false;
            }

            room.Guesser = guesserName;
            _connectionToRoom[Context.ConnectionId] = roomId;
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);

            await Clients.Group(roomId).SendAsync("PlayerJoined", new
            {
                Drawer = room.Drawer,
                Guesser = guesserName
            });

            return true;
        }

        public async Task StartGame(string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
                return;

            if (room.Guesser == null)
            {
                await Clients.Caller.SendAsync("Error", "等待猜词者加入...");
                return;
            }

            room.Phase = "Drawing";
            room.RemainingSeconds = 60;

            await Clients.Group(roomId).SendAsync("GameStarted", new
            {
                Phase = "Drawing",
                RemainingSeconds = 60,
                CurrentDrawer = room.Drawer,
                CurrentGuesser = room.Guesser
            });

            await Clients.Caller.SendAsync("ShowWordToDrawer", room.CurrentWord);

            StartRoomTimer(roomId);
        }

        public async Task SendDrawing(string roomId, DrawingData drawingData)
        {
            await Clients.OthersInGroup(roomId).SendAsync("ReceiveDrawing", drawingData);
        }

        public async Task ClearCanvas(string roomId)
        {
            await Clients.OthersInGroup(roomId).SendAsync("CanvasCleared");
        }

        public async Task UndoDrawing(string roomId)
        {
            await Clients.OthersInGroup(roomId).SendAsync("UndoReceived");
        }

        public async Task SendGuess(string roomId, string guess)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
                return;

            bool isCorrect = string.Equals(guess, room.CurrentWord, StringComparison.OrdinalIgnoreCase);

            if (isCorrect)
            {
                StopRoomTimer(roomId);
                int points = CalculatePoints(room.RemainingSeconds);
                room.TotalScore += points;

                await Clients.Group(roomId).SendAsync("GuessResult", new
                {
                    IsCorrect = true,
                    GuesserName = room.Guesser,
                    Guess = guess,
                    Points = points,
                    CorrectWord = room.CurrentWord
                });

                await EndRound(roomId);
            }
            else
            {
                await Clients.Group(roomId).SendAsync("GuessResult", new
                {
                    IsCorrect = false,
                    GuesserName = room.Guesser,
                    Guess = guess,
                    Points = 0,
                    CorrectWord = (string)null
                });
            }
        }

        public async Task EndDrawingEarly(string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
                return;

            if (room.Phase != "Drawing")
                return;

            StopRoomTimer(roomId);
            room.Phase = "Guessing";
            room.RemainingSeconds = 60;

            await Clients.Group(roomId).SendAsync("PhaseChanged", new
            {
                Phase = "Guessing",
                RemainingSeconds = 60,
                Message = "画师提前结束作画，进入猜词阶段！"
            });

            StartRoomTimer(roomId);
        }

        private static int CalculatePoints(int remainingSeconds)
        {
            if (remainingSeconds > 50) return 15;
            if (remainingSeconds > 40) return 12;
            if (remainingSeconds > 30) return 10;
            if (remainingSeconds > 20) return 8;
            if (remainingSeconds > 10) return 6;
            return 5;
        }

        private void StartRoomTimer(string roomId)
        {
            var timer = new System.Timers.Timer(1000);
            timer.Elapsed += async (sender, e) =>
            {
                if (!_rooms.TryGetValue(roomId, out var room))
                {
                    timer.Dispose();
                    return;
                }

                if (room.RemainingSeconds <= 1)
                {
                    timer.Dispose();
                    _roomTimers.TryRemove(roomId, out _);
                    await OnTimeOut(roomId);
                    return;
                }

                room.RemainingSeconds--;
                await Clients.Group(roomId).SendAsync("TimerUpdate", room.RemainingSeconds);
            };
            timer.Start();
            _roomTimers[roomId] = timer;
        }

        private void StopRoomTimer(string roomId)
        {
            if (_roomTimers.TryRemove(roomId, out var timer))
            {
                timer.Stop();
                timer.Dispose();
            }
        }

        private async Task OnTimeOut(string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
                return;

            if (room.Phase == "Drawing")
            {
                room.Phase = "Guessing";
                room.RemainingSeconds = 60;
                await Clients.Group(roomId).SendAsync("PhaseChanged", new
                {
                    Phase = "Guessing",
                    RemainingSeconds = 60,
                    Message = "作画时间结束！进入猜词阶段！"
                });
                StartRoomTimer(roomId);
            }
            else if (room.Phase == "Guessing")
            {
                await Clients.Group(roomId).SendAsync("GameMessage", new
                {
                    Type = "Timeout",
                    Message = $"猜词时间结束！正确答案是：{room.CurrentWord}"
                });
                await EndRound(roomId);
            }
        }

        private async Task EndRound(string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out var room))
                return;

            room.Phase = "Ended";

            await Clients.Group(roomId).SendAsync("RoundEnded", new
            {
                TotalScore = room.TotalScore,
                Message = $"游戏结束！总分：{room.TotalScore}分"
            });
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            if (_connectionToRoom.TryRemove(Context.ConnectionId, out var roomId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
            }
            await base.OnDisconnectedAsync(exception);
        }
    }
}
