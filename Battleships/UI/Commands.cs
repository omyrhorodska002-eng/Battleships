using System;
using System.Collections.Generic;
using System.Linq;
using Battleships.Services;

namespace Battleships.UI
{
    public interface ICommand
    {
        string Name { get; }
        string Description { get; }
        bool CanExecute(UserRole role);
        void Execute();
    }

    public class CommandManager
    {
        private readonly List<ICommand> _commands = new();

        public void Register(ICommand cmd) => _commands.Add(cmd);

        public void ShowCommands()
        {
            var available = _commands.Where(c => c.CanExecute(UserSession.Role)).ToList();

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine($"\n========================= ГОЛОВНЕ МЕНЮ ({UserSession.Role}) =========================");

            if (UserSession.Role == UserRole.Guest)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("Підказка: введіть цифру 1 для входу або 2 для створення нового акаунту.");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.WriteLine($"Ви увійшли як: {UserSession.CurrentUser!.UserName} | Ваш рейтинг: {UserSession.CurrentUser.CurrentRating}");
            }

            for (int i = 0; i < available.Count; i++)
            {
                Console.ForegroundColor = ConsoleColor.DarkBlue;
                Console.Write($"  [{i + 1}] ");
                Console.ForegroundColor = ConsoleColor.Black;
                Console.Write($"{available[i].Name,-13}");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($" | {available[i].Description}");
            }

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.Write("  [0] ");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.Write("exit         ");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine(" | Вийти з програми");
            Console.ForegroundColor = ConsoleColor.Black;
        }

        public void Execute(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                PrintError("Введіть номер пункту меню або назву команди.");
                return;
            }

            var available = _commands.Where(c => c.CanExecute(UserSession.Role)).ToList();
            ICommand? selected = null;

            if (int.TryParse(input, out int index) && index >= 1 && index <= available.Count)
            {
                selected = available[index - 1];
            }
            else
            {
                selected = available.FirstOrDefault(c => c.Name.Equals(input, StringComparison.OrdinalIgnoreCase));
            }

            if (selected == null)
            {
                PrintError("Невідома команда або недоступний пункт меню. Спробуйте ще раз.");
                return;
            }

            try
            {
                selected.Execute();
            }
            catch (Exception ex)
            {
                PrintError($"Помилка: {ex.Message}");
            }
        }

        private static void PrintError(string text)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(text);
            Console.ForegroundColor = ConsoleColor.Black;
        }
    }

    public class LoginCommand(PlayerService service) : ICommand
    {
        public string Name => "login";
        public string Description => "Увійти в акаунт";
        public bool CanExecute(UserRole r) => r == UserRole.Guest;
        public void Execute()
        {
            Console.Write("Введіть логін: "); string u = Console.ReadLine() ?? "";
            Console.Write("Введіть пароль: "); string p = Console.ReadLine() ?? "";
            service.Login(u, p);
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine($"Вхід виконано! Вітаємо, {UserSession.CurrentUser!.UserName}!");
            Console.ForegroundColor = ConsoleColor.Black;
        }
    }

    public class RegisterCommand(PlayerService service) : ICommand
    {
        public string Name => "register";
        public string Description => "Зареєструвати новий акаунт";
        public bool CanExecute(UserRole r) => r == UserRole.Guest;
        public void Execute()
        {
            Console.Write("Придумайте логін: "); string u = Console.ReadLine() ?? "";
            Console.Write("Придумайте пароль (мінімум 3 символи): "); string p = Console.ReadLine() ?? "";
            Console.WriteLine("Оберіть тип акаунту: 1 - standard (звичайний), 2 - vip (+5 до рейтингу), 3 - winstreak (бонус за серію)");
            Console.Write("Ваш вибір (1/2/3 або назва): ");
            string rawType = (Console.ReadLine() ?? "1").Trim().ToLower();
            string type = rawType switch
            {
                "1" => "standard",
                "2" => "vip",
                "3" => "winstreak",
                _ => rawType
            };

            service.Register(u, p, type);
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("Реєстрація успішна! Тепер натисніть '1' (login), щоб увійти.");
            Console.ForegroundColor = ConsoleColor.Black;
        }
    }

    public class PlayCommand(GameService service) : ICommand
    {
        public string Name => "play";
        public string Description => "Почати гру в Морський бій";
        public bool CanExecute(UserRole r) => r != UserRole.Guest;
        public void Execute()
        {
            Console.WriteLine("\nОберіть режим рейтингу:");
            Console.WriteLine("  [1] standard — рейтингова гра (змінює ваш рейтинг)");
            Console.WriteLine("  [2] training — тренувальна гра (без зміни рейтингу)");
            Console.Write("Ваш вибір (1 або 2): ");
            string rawType = (Console.ReadLine() ?? "1").Trim().ToLower();
            string type = rawType switch
            {
                "1" => "standard",
                "2" => "training",
                _ => rawType
            };

            var match = service.PlayMatch(type);
            var u = UserSession.CurrentUser!;

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine($"\nМатч #{match.MatchId} [{match.MatchType}] завершено!");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.WriteLine($"Переможець: {match.Winner.UserName} | Ваш актуальний рейтинг: {u.CurrentRating}");
        }
    }

    public class StatsCommand : ICommand
    {
        public string Name => "stats";
        public string Description => "Моя статистика та рейтинг";
        public bool CanExecute(UserRole r) => r != UserRole.Guest;
        public void Execute()
        {
            var u = UserSession.CurrentUser!;
            int wins = u.GameHistory.Count(g => g.IsWin);
            int losses = u.GameHistory.Count(g => !g.IsWin);

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("\n==================== ПРОФІЛЬ ГРАВЦЯ ====================");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.WriteLine($"ID: {u.Id} | Логін: {u.UserName} | Тип акаунту: {u.AccountType}");
            Console.WriteLine($"Поточний рейтинг: {u.CurrentRating} | Зіграно ігор: {u.GamesCount} (Перемог: {wins}, Поразок: {losses})");
        }
    }

    public class MyGamesCommand : ICommand
    {
        public string Name => "my_games";
        public string Description => "Історія моїх ігор";
        public bool CanExecute(UserRole r) => r != UserRole.Guest;
        public void Execute()
        {
            var history = UserSession.CurrentUser!.GameHistory;
            if (history.Count == 0)
            {
                Console.WriteLine("Ви ще не зіграли жодного матчу.");
                return;
            }

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("\n====================== ІСТОРІЯ МОЇХ ІГОР ======================");
            Console.ForegroundColor = ConsoleColor.Black;
            foreach (var item in history)
            {
                string outcome = item.IsWin ? "ПЕРЕМОГА" : "ПОРАЗКА ";
                string sign = item.ActualRatingDelta >= 0 ? "+" : "";
                Console.ForegroundColor = item.IsWin ? ConsoleColor.DarkGreen : ConsoleColor.Red;
                Console.Write($"#{item.MatchId,-3} | {outcome}");
                Console.ForegroundColor = ConsoleColor.Black;
                Console.WriteLine($" | Режим: {item.MatchType,-8} | Противник: {item.OpponentName,-10} | Зміна: {sign}{item.ActualRatingDelta,-4} | Рейтинг: {item.RatingAfterMatch,-4} | {item.PlayedAt:HH:mm:ss}");
            }
        }
    }

    public class UpdateCommand(PlayerService service) : ICommand
    {
        public string Name => "update";
        public string Description => "Змінити логін та пароль";
        public bool CanExecute(UserRole r) => r != UserRole.Guest;
        public void Execute()
        {
            Console.Write("Новий логін: "); string u = Console.ReadLine() ?? "";
            Console.Write("Новий пароль: "); string p = Console.ReadLine() ?? "";
            service.UpdateProfile(u, p);
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("Дані профілю успішно оновлено!");
            Console.ForegroundColor = ConsoleColor.Black;
        }
    }

    public class AdminCommand(PlayerService service) : ICommand
    {
        public string Name => "admin";
        public string Description => "Режим адміністратора (пароль: admin123)";
        public bool CanExecute(UserRole r) => r == UserRole.User;
        public void Execute()
        {
            Console.Write("Пароль адміністратора: ");
            service.LoginAsAdmin(Console.ReadLine() ?? "");
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("Права адміністратора активовано!");
            Console.ForegroundColor = ConsoleColor.Black;
        }
    }

    public class AllPlayersCommand(PlayerService service) : ICommand
    {
        public string Name => "all_players";
        public string Description => "[Admin] Список усіх гравців";
        public bool CanExecute(UserRole r) => r == UserRole.Admin;
        public void Execute()
        {
            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("\n==================== УСІ ГРАВЦІ В БАЗІ ====================");
            Console.ForegroundColor = ConsoleColor.Black;
            foreach (var p in service.GetAllPlayers())
                Console.WriteLine($"ID: {p.Id,-3} | {p.UserName,-12} | Тип: {p.AccountType,-9} | Рейтинг: {p.CurrentRating,-4} | Ігор: {p.GamesCount}");
        }
    }

    public class AllGamesCommand(GameService service) : ICommand
    {
        public string Name => "all_games";
        public string Description => "[Admin] Усі зіграні матчі";
        public bool CanExecute(UserRole r) => r == UserRole.Admin;
        public void Execute()
        {
            var matches = service.GetAllMatches();
            if (matches.Count == 0)
            {
                Console.WriteLine("Жодного матчу ще не зіграно.");
                return;
            }

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("\n==================== УСІ МАТЧІ В БАЗІ ====================");
            Console.ForegroundColor = ConsoleColor.Black;
            foreach (var m in matches)
                Console.WriteLine($"#{m.MatchId,-3} | [{m.MatchType,-8}] {m.Player1.UserName} vs {m.Player2.UserName} | Переможець: {m.Winner.UserName} | Ставка: {m.RatingChange}");
        }
    }

    public class LogoutCommand(PlayerService service) : ICommand
    {
        public string Name => "logout";
        public string Description => "Вийти з акаунту";
        public bool CanExecute(UserRole r) => r != UserRole.Guest;
        public void Execute()
        {
            service.Logout();
            Console.WriteLine("Ви вийшли з акаунту.");
        }
    }
}