using System;
using System.Collections.Generic;
using System.Linq;
using Battleships.Entities;

namespace Battleships.Data
{
    public class DbContext
    {
        public List<GameAccount> Players { get; } = new();
        public List<MatchRecord> Matches { get; } = new();
    }

    public interface IPlayerRepository
    {
        void Create(GameAccount player);
        GameAccount? GetByUserName(string userName);
        IReadOnlyList<GameAccount> GetAll();
        void Update(int id, string newName, string newPassword);
    }

    public class PlayerRepository(DbContext context) : IPlayerRepository
    {
        public void Create(GameAccount player) => context.Players.Add(player);

        public GameAccount? GetByUserName(string userName) =>
            context.Players.FirstOrDefault(p => p.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase));

        public IReadOnlyList<GameAccount> GetAll() => context.Players.AsReadOnly();

        public void Update(int id, string newName, string newPassword)
        {
            var player = context.Players.FirstOrDefault(p => p.Id == id)
                ?? throw new InvalidOperationException("Гравця не знайдено.");
            player.UserName = newName;
            player.Password = newPassword;
        }
    }

    public interface IMatchRepository
    {
        void Create(MatchRecord match);
        IReadOnlyList<MatchRecord> GetAll();
    }

    public class MatchRepository(DbContext context) : IMatchRepository
    {
        public void Create(MatchRecord match) => context.Matches.Add(match);
        public IReadOnlyList<MatchRecord> GetAll() => context.Matches.AsReadOnly();
    }
}