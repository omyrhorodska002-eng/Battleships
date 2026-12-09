using Battleships.Domain;

namespace Battleships.Domain
{
    public class BattlePlayer
    {
        public string Name { get; }
        public Field Field { get; }

        public BattlePlayer(string name, Field field)
        {
            Name = name;
            Field = field;
        }
    }

    public class BattleGame
    {
        public BattlePlayer? FirstPlayer { get; private set; }
        public BattlePlayer? SecondPlayer { get; private set; }
        public BattlePlayer? CurrentPlayer { get; private set; }
        public BattlePlayer? Winner { get; private set; }
        public GameStage Stage { get; private set; } = GameStage.NotStarted;

        public void Start(string firstPlayerName, string secondPlayerName)
        {
            FirstPlayer = new BattlePlayer(firstPlayerName, CreateStandardField());
            SecondPlayer = new BattlePlayer(secondPlayerName, CreateStandardField());
            CurrentPlayer = FirstPlayer;
            Winner = null;
            Stage = GameStage.ArrangingShips;
        }

        private static Field CreateStandardField()
        {
            var field = new Field(10, 10);
            int[] shipSizes = [4, 3, 3, 2, 2, 2, 1, 1, 1, 1];
            foreach (int size in shipSizes)
                field.AddShip(new Ship(size));
            return field;
        }

        public void EndArrangingCurrentPlayerShips()
        {
            if (Stage != GameStage.ArrangingShips || FirstPlayer == null || SecondPlayer == null)
                return;

            if (CurrentPlayer == FirstPlayer)
            {
                CurrentPlayer = SecondPlayer;
            }
            else
            {
                CurrentPlayer = FirstPlayer;
                Stage = GameStage.Battle;
            }
        }

        public ShotResult ShootTo(Point target)
        {
            if (Stage != GameStage.Battle || FirstPlayer == null || SecondPlayer == null || CurrentPlayer == null)
                return ShotResult.Cancel;

            var defender = CurrentPlayer == FirstPlayer ? SecondPlayer : FirstPlayer;
            var result = defender.Field.ShootTo(target);

            if (result == ShotResult.Miss)
            {
                CurrentPlayer = defender;
            }
            else if ((result == ShotResult.Hit || result == ShotResult.Sunk) && !defender.Field.HasAliveShips())
            {
                Winner = CurrentPlayer;
                Stage = GameStage.Finished;
            }

            return result;
        }
    }
}