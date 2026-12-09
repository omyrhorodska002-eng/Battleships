using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Battleships.Domain;
using Battleships.Services;

namespace Battleships.UI
{
    public class ConsoleBattleRunner : IBattleRunner
    {
        private static readonly Dictionary<char, char> LetterMap = new()
        {
            ['A'] = 'A',
            ['А'] = 'A',
            ['B'] = 'B',
            ['В'] = 'B',
            ['Б'] = 'B',
            ['C'] = 'C',
            ['С'] = 'C',
            ['D'] = 'D',
            ['Д'] = 'D',
            ['E'] = 'E',
            ['Е'] = 'E',
            ['Є'] = 'E',
            ['F'] = 'F',
            ['Ф'] = 'F',
            ['G'] = 'G',
            ['Г'] = 'G',
            ['Ґ'] = 'G',
            ['H'] = 'H',
            ['Н'] = 'H',
            ['I'] = 'I',
            ['І'] = 'I',
            ['И'] = 'I',
            ['J'] = 'J',
            ['Й'] = 'J'
        };

        public bool PlayAgainstBot(string playerName)
        {
            Console.WriteLine("\nОберіть формат гри:");
            Console.WriteLine("  [1] Проти розумного комп'ютера (BOT)");
            Console.WriteLine("  [2] Удвох з другом на одному комп'ютері (2 гравці)");
            Console.Write("Ваш вибір (1 або 2): ");
            bool twoPlayers = (Console.ReadLine()?.Trim() == "2");

            string secondPlayerName = "BOT";
            if (twoPlayers)
            {
                Console.Write("Введіть ім'я другого гравця: ");
                string? p2 = Console.ReadLine()?.Trim();
                secondPlayerName = string.IsNullOrWhiteSpace(p2) ? "Гравець 2" : p2;
            }

            var game = new BattleGame();
            game.Start(playerName, secondPlayerName);

            AutoArrange(game.FirstPlayer!.Field);
            game.EndArrangingCurrentPlayerShips();

            AutoArrange(game.SecondPlayer!.Field);
            game.EndArrangingCurrentPlayerShips();

            string playerStatus = $"Кораблі розставлено за правилами (1x4, 2x3, 3x2, 4x1). Першим ходить {game.FirstPlayer.Name}.";
            ConsoleColor playerStatusColor = ConsoleColor.DarkBlue;

            string botLog = "Бот ще не робив пострілів.";
            ConsoleColor botLogColor = ConsoleColor.DarkGray;
            Point? lastBotShot = null;

            var botAi = new SmartBot();

            while (game.Stage == GameStage.Battle)
            {
                Console.Clear();
                DrawHeader(playerName, secondPlayerName);
                DrawStatusPanel(playerStatus, playerStatusColor, botLog, botLogColor, showBotLog: !twoPlayers);

                bool isFirstTurn = game.CurrentPlayer == game.FirstPlayer;

                if (twoPlayers)
                {
                    if (isFirstTurn)
                        DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, game.FirstPlayer.Name, game.SecondPlayer.Name, showLeftShips: true, showRightShips: false, highlightLeftPoint: null);
                    else
                        DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, game.FirstPlayer.Name, game.SecondPlayer.Name, showLeftShips: false, showRightShips: true, highlightLeftPoint: null);
                }
                else
                {
                    DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, playerName, "BOT", showLeftShips: true, showRightShips: false, highlightLeftPoint: lastBotShot);
                }

                if (isFirstTurn || twoPlayers)
                {
                    string activeName = game.CurrentPlayer!.Name;
                    Console.ForegroundColor = ConsoleColor.Black;
                    Console.Write($"\n[{activeName}] Введіть координату пострілу (наприклад A5 або J10, або 'exit' щоб здатися): ");
                    string? input = Console.ReadLine()?.Trim().ToUpper();

                    if (input == "EXIT" || input == "0")
                    {
                        return !isFirstTurn;
                    }

                    if (!TryParseCoordinate(input, out Point target, out string normalizedCoord))
                    {
                        playerStatus = "Невірний формат! Введіть літеру A-J та число 1-10 (наприклад A5 або B10).";
                        playerStatusColor = ConsoleColor.DarkRed;
                        continue;
                    }

                    var res = game.ShootTo(target);
                    switch (res)
                    {
                        case ShotResult.Cancel:
                            playerStatus = $"У клітинку {normalizedCoord} вже стріляли (або це зона потопленого корабля)!";
                            playerStatusColor = ConsoleColor.DarkYellow;
                            break;
                        case ShotResult.Miss:
                            playerStatus = $"{activeName} вистрілив у {normalizedCoord}: Промах!";
                            playerStatusColor = ConsoleColor.DarkGray;
                            if (twoPlayers && game.Stage == GameStage.Battle)
                            {
                                PromptSwitchPlayer(game.CurrentPlayer!.Name);
                            }
                            break;
                        case ShotResult.Hit:
                            playerStatus = $"{activeName} влучив у {normalizedCoord}! Корабель поранено — стріляйте ще!";
                            playerStatusColor = ConsoleColor.DarkGreen;
                            break;
                        case ShotResult.Sunk:
                            playerStatus = $"{activeName} вистрілив у {normalizedCoord}: КОРАБЕЛЬ ПОТОПЛЕНО! Стріляйте ще!";
                            playerStatusColor = ConsoleColor.DarkGreen;
                            break;
                    }
                }
                else
                {
                    List<string> turnActions = new();

                    while (game.Stage == GameStage.Battle && game.CurrentPlayer == game.SecondPlayer)
                    {
                        Console.Clear();
                        DrawHeader(playerName, secondPlayerName);
                        DrawStatusPanel(playerStatus, playerStatusColor, "ХІД КОМП'ЮТЕРА: Бот аналізує поле...", ConsoleColor.DarkMagenta, showBotLog: true);
                        DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, playerName, "BOT", showLeftShips: true, showRightShips: false, highlightLeftPoint: lastBotShot);
                        Console.WriteLine("\nЗачекайте, комп'ютер робить хід...");
                        Thread.Sleep(850);

                        Point botPt = botAi.ChooseTarget(game.FirstPlayer.Field);
                        ShotResult res = game.ShootTo(botPt);
                        botAi.RegisterResult(botPt, res);
                        lastBotShot = botPt;

                        string coord = $"{(char)('A' + botPt.X)}{botPt.Y + 1}";

                        if (res == ShotResult.Hit || res == ShotResult.Sunk)
                        {
                            string hitText = res == ShotResult.Sunk ? "ПОТОПИВ!" : "ВЛУЧИВ!";
                            turnActions.Add($"{coord} ({hitText})");
                            botLog = "Хід бота: " + string.Join(" -> ", turnActions);
                            botLogColor = ConsoleColor.Red;

                            Console.Clear();
                            DrawHeader(playerName, secondPlayerName);
                            DrawStatusPanel(playerStatus, playerStatusColor, botLog + " — Бот стріляє ще раз!", ConsoleColor.Red, showBotLog: true);
                            DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, playerName, "BOT", showLeftShips: true, showRightShips: false, highlightLeftPoint: lastBotShot);
                            Thread.Sleep(1100);
                        }
                        else
                        {
                            turnActions.Add($"{coord} (Промах)");
                            botLog = "Останній хід бота: " + string.Join(" -> ", turnActions);
                            botLogColor = turnActions.Count > 1 ? ConsoleColor.Red : ConsoleColor.DarkBlue;
                        }
                    }
                }
            }

            Console.Clear();
            DrawHeader(playerName, secondPlayerName);
            DrawStatusPanel(playerStatus, playerStatusColor, botLog, botLogColor, showBotLog: !twoPlayers);
            DrawBoards(game.FirstPlayer.Field, game.SecondPlayer.Field, playerName, secondPlayerName, showLeftShips: true, showRightShips: true, highlightLeftPoint: lastBotShot);

            bool firstWon = game.Winner == game.FirstPlayer;
            Console.WriteLine();
            Console.ForegroundColor = firstWon ? ConsoleColor.DarkGreen : ConsoleColor.Red;
            Console.WriteLine($"ГРУ ЗАВЕРШЕНО! ПЕРЕМОЖЕЦЬ: {game.Winner!.Name.ToUpper()}!");
            Console.ForegroundColor = ConsoleColor.Black;

            return firstWon;
        }

        private static void PromptSwitchPlayer(string nextPlayerName)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("\n=====================================================================");
            Console.WriteLine($"  ПЕРЕДАЧА ХОДУ: Тепер черга гравця {nextPlayerName}");
            Console.WriteLine("=====================================================================");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.WriteLine("Передайте керування наступному гравцю та натисніть Enter...");
            Console.ReadLine();
        }

        private static void DrawHeader(string p1, string p2)
        {
            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("=====================================================================");
            Console.WriteLine($"  МОРСЬКИЙ БІЙ  |  {p1}  vs  {p2}");
            Console.WriteLine("=====================================================================");
            Console.ForegroundColor = ConsoleColor.Black;
        }

        private static void DrawStatusPanel(string playerMsg, ConsoleColor playerColor, string botMsg, ConsoleColor botColor, bool showBotLog)
        {
            Console.Write("Ваш хід:   ");
            Console.ForegroundColor = playerColor;
            Console.WriteLine(playerMsg);
            Console.ForegroundColor = ConsoleColor.Black;

            if (showBotLog)
            {
                Console.Write("Хід бота:  ");
                Console.ForegroundColor = botColor;
                Console.WriteLine(botMsg);
                Console.ForegroundColor = ConsoleColor.Black;
            }
            Console.WriteLine();
        }

        private static void AutoArrange(Field field)
        {
            while (true)
            {
                field.ClearShips();
                bool success = true;

                while (field.GetShipToPutOrNull() is Ship ship)
                {
                    bool placed = false;
                    for (int attempt = 0; attempt < 200; attempt++)
                    {
                        ship.Direction = Random.Shared.Next(2) == 0 ? Direction.Horizontal : Direction.Vertical;
                        var pt = new Point(Random.Shared.Next(10), Random.Shared.Next(10));
                        if (field.PutShip(ship, pt) && !field.GetConflictingPoints().Any())
                        {
                            placed = true;
                            break;
                        }
                        ship.Position = null;
                    }

                    if (!placed)
                    {
                        success = false;
                        break;
                    }
                }

                if (success)
                    return;
            }
        }

        private static bool TryParseCoordinate(string? input, out Point point, out string normalized)
        {
            point = default;
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(input)) return false;

            string cleaned = input.Replace(" ", "").ToUpper();
            if (cleaned.Length < 2 || cleaned.Length > 3) return false;

            char letterChar;
            string numberPart;

            if (char.IsLetter(cleaned[0]))
            {
                letterChar = cleaned[0];
                numberPart = cleaned[1..];
            }
            else if (char.IsLetter(cleaned[^1]))
            {
                letterChar = cleaned[^1];
                numberPart = cleaned[..^1];
            }
            else
            {
                return false;
            }

            if (!LetterMap.TryGetValue(letterChar, out char engLetter))
                return false;

            if (!int.TryParse(numberPart, out int row) || row < 1 || row > 10)
                return false;

            point = new Point(engLetter - 'A', row - 1);
            normalized = $"{engLetter}{row}";
            return true;
        }

        private static void DrawBoards(Field leftField, Field rightField, string leftTitle, string rightTitle, bool showLeftShips, bool showRightShips, Point? highlightLeftPoint)
        {
            var leftShots = leftField.GetShots().ToHashSet();
            var rightShots = rightField.GetShots().ToHashSet();

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine($"      ПОЛЕ: {leftTitle,-18}            ПОЛЕ: {rightTitle,-18}");
            Console.WriteLine("   A B C D E F G H I J                 A B C D E F G H I J");
            Console.WriteLine("  +-------------------+               +-------------------+");

            for (int y = 0; y < 10; y++)
            {
                Console.ForegroundColor = ConsoleColor.DarkBlue;
                Console.Write($"{y + 1,2}|");

                for (int x = 0; x < 10; x++)
                {
                    var p = new Point(x, y);
                    bool ship = leftField.GetShipsAt(p).Any();
                    bool shot = leftShots.Contains(p);
                    bool isHighlighted = highlightLeftPoint.HasValue && highlightLeftPoint.Value == p;
                    WriteCell(ship, shot, hideIntactShips: !showLeftShips, isLastCol: x == 9, isHighlighted: isHighlighted);
                }

                Console.ForegroundColor = ConsoleColor.DarkBlue;
                Console.Write($"|             {y + 1,2}|");

                for (int x = 0; x < 10; x++)
                {
                    var p = new Point(x, y);
                    bool ship = rightField.GetShipsAt(p).Any();
                    bool shot = rightShots.Contains(p);
                    WriteCell(ship, shot, hideIntactShips: !showRightShips, isLastCol: x == 9, isHighlighted: false);
                }

                Console.ForegroundColor = ConsoleColor.DarkBlue;
                Console.WriteLine("|");
            }

            Console.WriteLine("  +-------------------+               +-------------------+");
            Console.ForegroundColor = ConsoleColor.Black;
            Console.WriteLine($"  Живих кораблів: {leftField.GetAliveShipsCount()}/10                  Живих кораблів: {rightField.GetAliveShipsCount()}/10");

            DrawLegend();
        }

        private static void WriteCell(bool hasShip, bool isShot, bool hideIntactShips, bool isLastCol, bool isHighlighted)
        {
            if (isHighlighted)
            {
                Console.BackgroundColor = ConsoleColor.Yellow;
            }

            if (hasShip && isShot)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write("X");
            }
            else if (hasShip && !hideIntactShips)
            {
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                Console.Write("■");
            }
            else if (isShot)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("•");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Blue;
                Console.Write("~");
            }

            Console.BackgroundColor = ConsoleColor.White;
            Console.ForegroundColor = ConsoleColor.Black;

            if (!isLastCol)
            {
                Console.Write(" ");
            }
        }

        private static void DrawLegend()
        {
            Console.ForegroundColor = ConsoleColor.Black;
            Console.Write("\nПозначення: ");
            Console.ForegroundColor = ConsoleColor.Blue; Console.Write("~ вода  ");
            Console.ForegroundColor = ConsoleColor.DarkGreen; Console.Write("■ ваш корабель  ");
            Console.ForegroundColor = ConsoleColor.DarkGray; Console.Write("• промах  ");
            Console.ForegroundColor = ConsoleColor.Red; Console.Write("X влучання  ");
            Console.BackgroundColor = ConsoleColor.Yellow;
            Console.ForegroundColor = ConsoleColor.Black;
            Console.Write(" ");
            Console.BackgroundColor = ConsoleColor.White;
            Console.WriteLine(" останній постріл бота");
        }
    }

    // Розумний бот із визначенням напрямку пораненого корабля
    internal class SmartBot
    {
        private readonly List<Point> _currentHits = new();

        public Point ChooseTarget(Field enemyField)
        {
            var shots = enemyField.GetShots().ToHashSet();

            // Якщо є активні влучання в непотоплений корабель — добиваємо його
            if (_currentHits.Count > 0)
            {
                var candidates = GetSmartCandidates(shots);
                if (candidates.Count > 0)
                    return candidates[Random.Shared.Next(candidates.Count)];

                _currentHits.Clear();
            }

            // Пошук у шаховому порядку для швидшого виявлення багатопалубних кораблів
            var checkerboard = new List<Point>();
            var allAvailable = new List<Point>();

            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    var pt = new Point(x, y);
                    if (!shots.Contains(pt))
                    {
                        allAvailable.Add(pt);
                        if ((x + y) % 2 == 0)
                            checkerboard.Add(pt);
                    }
                }
            }

            if (checkerboard.Count > 0)
                return checkerboard[Random.Shared.Next(checkerboard.Count)];

            return allAvailable[Random.Shared.Next(allAvailable.Count)];
        }

        public void RegisterResult(Point shot, ShotResult result)
        {
            if (result == ShotResult.Sunk)
            {
                // Корабель потоплено — очищаємо список поточних цілей
                _currentHits.Clear();
            }
            else if (result == ShotResult.Hit)
            {
                _currentHits.Add(shot);
            }
        }

        private List<Point> GetSmartCandidates(HashSet<Point> shots)
        {
            var candidates = new List<Point>();

            if (_currentHits.Count == 1)
            {
                // Поки влучили лише в 1 палубу — перевіряємо 4 напрямки навколо неї
                var h = _currentHits[0];
                AddIfValid(candidates, shots, h.X + 1, h.Y);
                AddIfValid(candidates, shots, h.X - 1, h.Y);
                AddIfValid(candidates, shots, h.X, h.Y + 1);
                AddIfValid(candidates, shots, h.X, h.Y - 1);
            }
            else
            {
                // Влучили в 2+ палуби — напрямок відомий, стріляємо тільки по краях корабля
                bool isHorizontal = _currentHits[0].Y == _currentHits[1].Y;

                if (isHorizontal)
                {
                    int y = _currentHits[0].Y;
                    int minX = _currentHits.Min(p => p.X);
                    int maxX = _currentHits.Max(p => p.X);
                    AddIfValid(candidates, shots, minX - 1, y);
                    AddIfValid(candidates, shots, maxX + 1, y);
                }
                else
                {
                    int x = _currentHits[0].X;
                    int minY = _currentHits.Min(p => p.Y);
                    int maxY = _currentHits.Max(p => p.Y);
                    AddIfValid(candidates, shots, x, minY - 1);
                    AddIfValid(candidates, shots, x, maxY + 1);
                }
            }

            return candidates;
        }

        private static void AddIfValid(List<Point> list, HashSet<Point> shots, int x, int y)
        {
            if (x >= 0 && x < 10 && y >= 0 && y < 10)
            {
                var pt = new Point(x, y);
                if (!shots.Contains(pt))
                    list.Add(pt);
            }
        }
    }
}