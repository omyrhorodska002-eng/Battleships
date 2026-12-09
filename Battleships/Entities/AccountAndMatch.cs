using System;
using System.Collections.Generic;

namespace Battleships.Entities
{
    public record PlayerGameHistoryItem(
        int MatchId,
        string MatchType,
        string OpponentName,
        bool IsWin,
        int ActualRatingDelta,
        int RatingAfterMatch,
        DateTime PlayedAt
    );

    public abstract class GameAccount
    {
        public int Id { get; }
        public string AccountType { get; }

        private string _userName = string.Empty;
        public string UserName
        {
            get => _userName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Логін не може бути порожнім.");
                _userName = value.Trim();
            }
        }

        private string _password = string.Empty;
        public string Password
        {
            get => _password;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length < 3)
                    throw new ArgumentException("Пароль має бути мінімум 3 символи.");
                _password = value;
            }
        }

        private int _currentRating = 100;
        public int CurrentRating
        {
            get => _currentRating;
            protected set => _currentRating = value < 1 ? 1 : value;
        }

        public int GamesCount { get; protected set; }

        private readonly List<PlayerGameHistoryItem> _gameHistory = new();
        public IReadOnlyList<PlayerGameHistoryItem> GameHistory => _gameHistory.AsReadOnly();

        protected GameAccount(int id, string userName, string password, string accountType)
        {
            Id = id;
            UserName = userName;
            Password = password;
            AccountType = accountType;
        }

        protected void RecordHistory(MatchRecord match, bool isWin, int ratingBefore)
        {
            string opponent = match.Player1.Id == Id ? match.Player2.UserName : match.Player1.UserName;
            int actualDelta = CurrentRating - ratingBefore;
            _gameHistory.Add(new PlayerGameHistoryItem(
                match.MatchId,
                match.MatchType,
                opponent,
                isWin,
                actualDelta,
                CurrentRating,
                match.PlayedAt
            ));
        }

        public virtual void WinGame(MatchRecord match)
        {
            int before = CurrentRating;
            CurrentRating += match.RatingChange;
            GamesCount++;
            RecordHistory(match, true, before);
        }

        public virtual void LoseGame(MatchRecord match)
        {
            int before = CurrentRating;
            CurrentRating -= match.RatingChange;
            GamesCount++;
            RecordHistory(match, false, before);
        }
    }

    public class StandardAccount(int id, string userName, string password)
        : GameAccount(id, userName, password, "Standard");

    public class VipAccount(int id, string userName, string password)
        : GameAccount(id, userName, password, "VIP")
    {
        public override void WinGame(MatchRecord match)
        {
            int before = CurrentRating;
            CurrentRating += match.RatingChange + (match.RatingChange > 0 ? 5 : 0);
            GamesCount++;
            RecordHistory(match, true, before);
        }

        public override void LoseGame(MatchRecord match)
        {
            int before = CurrentRating;
            CurrentRating -= Math.Max(0, match.RatingChange - 5);
            GamesCount++;
            RecordHistory(match, false, before);
        }
    }

    public class WinStreakAccount(int id, string userName, string password)
        : GameAccount(id, userName, password, "WinStreak")
    {
        private int _streak;

        public override void WinGame(MatchRecord match)
        {
            int before = CurrentRating;
            _streak++;
            CurrentRating += match.RatingChange + (match.RatingChange > 0 ? (_streak - 1) * 2 : 0);
            GamesCount++;
            RecordHistory(match, true, before);
        }

        public override void LoseGame(MatchRecord match)
        {
            int before = CurrentRating;
            _streak = 0;
            CurrentRating -= match.RatingChange;
            GamesCount++;
            RecordHistory(match, false, before);
        }
    }

    public abstract class MatchRecord
    {
        public int MatchId { get; }
        public GameAccount Player1 { get; }
        public GameAccount Player2 { get; }
        public GameAccount Winner { get; }
        public int RatingChange { get; }
        public DateTime PlayedAt { get; } = DateTime.Now;
        public abstract string MatchType { get; }

        protected MatchRecord(int matchId, GameAccount p1, GameAccount p2, GameAccount winner)
        {
            MatchId = matchId;
            Player1 = p1;
            Player2 = p2;
            Winner = winner;
            RatingChange = CalculateRatingChange();
        }

        protected abstract int CalculateRatingChange();
    }

    public class StandardMatch(int id, GameAccount p1, GameAccount p2, GameAccount winner)
        : MatchRecord(id, p1, p2, winner)
    {
        public override string MatchType => "Standard";
        protected override int CalculateRatingChange() => Random.Shared.Next(15, 26);
    }

    public class TrainingMatch(int id, GameAccount p1, GameAccount p2, GameAccount winner)
        : MatchRecord(id, p1, p2, winner)
    {
        public override string MatchType => "Training";
        protected override int CalculateRatingChange() => 0;
    }
}