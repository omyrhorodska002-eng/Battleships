using System;
using System.Collections.Generic;
using System.Linq;

namespace Battleships.Domain
{
    public readonly record struct Point(int X, int Y);

    public enum Direction { Horizontal, Vertical }
    public enum ShotResult { Miss, Hit, Sunk, Cancel }
    public enum GameStage { NotStarted, ArrangingShips, Battle, Finished }

    public class Ship
    {
        public int Size { get; }
        public Direction Direction { get; set; } = Direction.Horizontal;
        public Point? Position { get; set; }

        public Ship(int size)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
            Size = size;
        }

        public IEnumerable<Point> GetPositionPoints()
        {
            if (Position is not Point pos)
                return Enumerable.Empty<Point>();

            var points = new List<Point>(Size);
            for (int i = 0; i < Size; i++)
            {
                points.Add(Direction == Direction.Horizontal
                    ? new Point(pos.X + i, pos.Y)
                    : new Point(pos.X, pos.Y + i));
            }
            return points;
        }
    }

    public class Field
    {
        private readonly List<Ship> _ships = new();
        private readonly HashSet<Point> _shots = new();

        public int Width { get; }
        public int Height { get; }

        public Field(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public void AddShip(Ship ship) => _ships.Add(ship);

        public void ClearShips()
        {
            foreach (var ship in _ships)
                ship.Position = null;
        }

        public Ship? GetShipToPutOrNull() =>
            _ships.Where(s => s.Position == null).OrderByDescending(s => s.Size).FirstOrDefault();

        public bool PutShip(Ship ship, Point point)
        {
            ship.Position = point;
            if (!ship.GetPositionPoints().All(IsInsideBounds))
            {
                ship.Position = null;
                return false;
            }
            return true;
        }

        public IEnumerable<Ship> GetShipsAt(Point point) =>
            _ships.Where(s => s.Position != null && s.GetPositionPoints().Contains(point));

        public IEnumerable<Point> GetConflictingPoints()
        {
            var placed = _ships.Where(s => s.Position != null).ToList();
            var conflicts = new HashSet<Point>();

            for (int i = 0; i < placed.Count; i++)
            {
                var pointsA = placed[i].GetPositionPoints().ToHashSet();
                for (int j = 0; j < placed.Count; j++)
                {
                    if (i == j) continue;
                    var zoneB = GetNeighborhood(placed[j].GetPositionPoints());
                    foreach (var pt in pointsA)
                        if (zoneB.Contains(pt)) conflicts.Add(pt);
                }
            }
            return conflicts;
        }

        public ShotResult ShootTo(Point point)
        {
            if (!IsInsideBounds(point) || _shots.Contains(point))
                return ShotResult.Cancel;

            _shots.Add(point);
            var hitShip = _ships.FirstOrDefault(s => s.Position != null && s.GetPositionPoints().Contains(point));
            if (hitShip == null)
                return ShotResult.Miss;

            if (!IsAlive(hitShip))
            {
                foreach (var p in GetNeighborhood(hitShip.GetPositionPoints()).Where(IsInsideBounds))
                    _shots.Add(p);
                return ShotResult.Sunk;
            }

            return ShotResult.Hit;
        }

        public IEnumerable<Point> GetShots() => _shots;
        public bool IsAlive(Ship ship) => ship.Position != null && ship.GetPositionPoints().Any(p => !_shots.Contains(p));
        public bool HasAliveShips() => _ships.Any(IsAlive);
        public int GetAliveShipsCount() => _ships.Count(IsAlive);
        private bool IsInsideBounds(Point p) => p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height;

        private static HashSet<Point> GetNeighborhood(IEnumerable<Point> shipPoints)
        {
            var result = new HashSet<Point>();
            foreach (var p in shipPoints)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        result.Add(new Point(p.X + dx, p.Y + dy));
            return result;
        }
    }
}