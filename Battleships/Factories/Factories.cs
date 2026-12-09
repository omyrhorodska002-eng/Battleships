using System;
using Battleships.Entities;

namespace Battleships.Factories
{
    public static class PlayerFactory
    {
        public static GameAccount CreatePlayer(int id, string username, string password, string type) =>
            type.Trim().ToLower() switch
            {
                "standard" => new StandardAccount(id, username, password),
                "vip" => new VipAccount(id, username, password),
                "winstreak" => new WinStreakAccount(id, username, password),
                _ => throw new ArgumentException("Невідомий тип акаунту. Оберіть: standard, vip або winstreak.")
            };
    }

    public static class MatchFactory
    {
        public static MatchRecord CreateMatch(string type, int id, GameAccount p1, GameAccount p2, GameAccount winner) =>
            type.Trim().ToLower() switch
            {
                "standard" => new StandardMatch(id, p1, p2, winner),
                "training" => new TrainingMatch(id, p1, p2, winner),
                _ => throw new ArgumentException("Невідомий тип гри. Оберіть: standard або training.")
            };
    }
}