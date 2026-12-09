using System;
using System.Collections.Generic;
using System.Linq;
using Battleships.Data;
using Battleships.Entities;
using Battleships.Factories;

namespace Battleships.Services
{
    public enum UserRole { Guest, User, Admin }

    public static class UserSession
    {
        public static GameAccount? CurrentUser { get; private set; }
        public static UserRole Role { get; private set; } = UserRole.Guest;

        public static void Login(GameAccount user) { CurrentUser = user; Role = UserRole.User; }
        public static void PromoteToAdmin() => Role = UserRole.Admin;
        public static void Logout() { CurrentUser = null; Role = UserRole.Guest; }
    }

    public interface IBattleRunner
    {
        bool PlayAgainstBot(string playerName);
    }

    public class PlayerService(IPlayerRepository repo)
    {
        public void Register(string username, string password, string type)
        {
            if (repo.GetByUserName(username) != null)
                throw new InvalidOperationException("Такий логін вже зайнятий.");

            int nextId = (repo.GetAll().LastOrDefault()?.Id ?? 0) + 1;
            repo.Create(PlayerFactory.CreatePlayer(nextId, username, password, type));
        }

        public void Login(string username, string password)
        {
            var user = repo.GetByUserName(username);
            if (user == null || user.Password != password)
                throw new InvalidOperationException("Невірний логін або пароль.");
            UserSession.Login(user);
        }

        public void Logout() => UserSession.Logout();

        public void LoginAsAdmin(string secret)
        {
            if (secret != "admin123")
                throw new UnauthorizedAccessException("Невірний пароль адміністратора.");
            UserSession.PromoteToAdmin();
        }

        public void UpdateProfile(string newName, string newPass)
        {
            var current = UserSession.CurrentUser ?? throw new InvalidOperationException("Ви не увійшли в систему.");
            var existing = repo.GetByUserName(newName);
            if (existing != null && existing.Id != current.Id)
                throw new InvalidOperationException("Цей логін вже використовується.");
            repo.Update(current.Id, newName, newPass);
        }

        public IReadOnlyList<GameAccount> GetAllPlayers() => repo.GetAll();
    }

    public class GameService(IMatchRepository repo, IBattleRunner runner)
    {
        public MatchRecord PlayMatch(string matchType)
        {
            var user = UserSession.CurrentUser ?? throw new InvalidOperationException("Спочатку увійдіть в акаунт.");
            var bot = PlayerFactory.CreatePlayer(0, "BOT", "bot123", "standard");
            int nextId = (repo.GetAll().LastOrDefault()?.MatchId ?? 0) + 1;

            _ = MatchFactory.CreateMatch(matchType, nextId, user, bot, user);

            bool playerWon = runner.PlayAgainstBot(user.UserName);
            var winner = playerWon ? user : bot;
            var match = MatchFactory.CreateMatch(matchType, nextId, user, bot, winner);

            if (playerWon) user.WinGame(match);
            else user.LoseGame(match);

            repo.Create(match);
            return match;
        }

        public IReadOnlyList<MatchRecord> GetMyMatches(GameAccount user) =>
            repo.GetAll().Where(m => m.Player1.Id == user.Id || m.Player2.Id == user.Id).ToList().AsReadOnly();

        public IReadOnlyList<MatchRecord> GetAllMatches() => repo.GetAll();
    }
}