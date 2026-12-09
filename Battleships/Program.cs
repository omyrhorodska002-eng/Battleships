using System;
using System.Text;
using Battleships.Data;
using Battleships.Services;
using Battleships.UI;

namespace Battleships
{
    internal class Program
    {
        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            // Встановлюємо білий фон консолі та контрастний текст
            Console.BackgroundColor = ConsoleColor.White;
            Console.ForegroundColor = ConsoleColor.Black;
            Console.Clear();

            var db = new DbContext();
            var playerService = new PlayerService(new PlayerRepository(db));
            var gameService = new GameService(new MatchRepository(db), new ConsoleBattleRunner());

            // Тестовий акаунт для швидкого входу
            playerService.Register("student", "1234", "vip");

            var menu = new CommandManager();
            menu.Register(new LoginCommand(playerService));
            menu.Register(new RegisterCommand(playerService));
            menu.Register(new PlayCommand(gameService));
            menu.Register(new StatsCommand());
            menu.Register(new MyGamesCommand());
            menu.Register(new UpdateCommand(playerService));
            menu.Register(new AdminCommand(playerService));
            menu.Register(new AllPlayersCommand(playerService));
            menu.Register(new AllGamesCommand(gameService));
            menu.Register(new LogoutCommand(playerService));

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("=====================================================================");
            Console.WriteLine("            МОРСЬКИЙ БІЙ (КУРСОВА РОБОТА З ООП НА C#)                ");
            Console.WriteLine("=====================================================================");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.WriteLine("Вітаємо у грі! Щоб почати, увійдіть в акаунт або зареєструйтеся.");
            Console.WriteLine("Для швидкого тестування натисніть '1' і введіть: логін student, пароль 1234");

            while (true)
            {
                menu.ShowCommands();
                Console.ForegroundColor = ConsoleColor.Black;
                Console.Write("\nОберіть номер дії або введіть команду (0 або 'exit' для виходу): ");
                string? input = Console.ReadLine()?.Trim();

                if (string.Equals(input, "0", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                menu.Execute(input);
            }
        }
    }
}