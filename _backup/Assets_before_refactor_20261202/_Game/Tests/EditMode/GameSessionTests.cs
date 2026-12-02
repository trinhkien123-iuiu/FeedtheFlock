using System.Linq;
using NUnit.Framework;
using WTF.Core.Grid;
using WTF.Core.Level;
using WTF.Core.Session;

namespace WTF.Core.Tests
{
    public class GameSessionTests
    {
        private static GameSession Start(params string[] rows) => Start(new GameRules(), rows);

        private static GameSession Start(GameRules rules, params string[] rows)
        {
            var s = new GameSession(AsciiLevel.Parse(rows), rules);
            s.Start();
            return s;
        }

        [Test]
        public void Tap_FoodWithClearPath_AddsSeedsToPot()
        {
            var s = Start("0a0", "###");
            var ev = s.Tap(new GridPos(0, 1));
            Assert.IsInstanceOf<ObjectExited>(ev[0]);
            var seeds = ev.OfType<SeedsAdded>().Single();
            Assert.AreEqual(0, seeds.Color);
            Assert.AreEqual(2, s.Pot.Total);
            Assert.IsNull(s.Board.GetAt(new GridPos(0, 1)));
        }

        [Test]
        public void Tap_FrogThenFood_FrogEatsMatchingSeeds()
        {
            var s = Start("a00", "###");
            s.Tap(new GridPos(0, 1));
            var ev = s.Tap(new GridPos(1, 1));
            var ate = ev.OfType<FrogAte>().Single();
            Assert.AreEqual(2, ate.Units);
            Assert.AreEqual(0, s.Pot.Total);
            Assert.AreEqual(1, s.Seats.Occupied().Count);
        }

        [Test]
        public void FrogIgnoresOtherColors()
        {
            var s = Start("a1b", "###");
            s.Tap(new GridPos(0, 1));
            var ev = s.Tap(new GridPos(1, 1));
            Assert.IsEmpty(ev.OfType<FrogAte>());
            Assert.AreEqual(2, s.Pot.UnitsOf(1));
        }

        [Test]
        public void FedFrog_LeavesAndFreesSeat_LastFrogWins()
        {
            var s = Start("a00", "###");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            var ev = s.Tap(new GridPos(2, 1));
            Assert.AreEqual(1, ev.OfType<FrogLeft>().Count());
            Assert.IsInstanceOf<GameWon>(ev.Last());
            Assert.AreEqual(GameState.Won, s.State);
            Assert.AreEqual(3, s.Seats.FreeCount);
        }

        [Test]
        public void SeedsWaitInPot_UntilMatchingFrogArrives()
        {
            var s = Start("00a", "###");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            Assert.AreEqual(4, s.Pot.Total);
            var ev = s.Tap(new GridPos(2, 1));
            Assert.AreEqual(4, ev.OfType<FrogAte>().Single().Units);
            Assert.AreEqual(GameState.Won, s.State);
        }

        [Test]
        public void Tap_ObjectWithoutPath_IsRejected()
        {
            var s = Start(
                "#a#",
                "#0#",
                "#0#");
            var ev = s.Tap(new GridPos(1, 0));
            Assert.AreEqual(RejectReason.NoPath, ((TapRejected)ev.Single()).Reason);
            Assert.AreEqual(0, s.TapCount);
        }

        [Test]
        public void Tap_EmptyCell_IsRejected()
        {
            var s = Start(".a0", "#.0");
            Assert.AreEqual(RejectReason.EmptyCell, ((TapRejected)s.Tap(new GridPos(0, 1)).Single()).Reason);
        }

        [Test]
        public void Tap_FoodWhenPotFull_IsRejected()
        {
            var rules = new GameRules(potCapacity: 4, unitsPerFood: 2);
            var s = Start(rules, "1122a00b", "########");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            Assert.IsFalse(s.CanTap(new GridPos(2, 1), out var reason));
            Assert.AreEqual(RejectReason.PotFull, reason);
        }

        [Test]
        public void PotFullAndNoFrogCanHelp_Loses()
        {
            var rules = new GameRules(potCapacity: 4, unitsPerFood: 2);
            var s = Start(rules,
                "1122",
                "##a#",
                "##0#",
                "##b#");
            // Đổ 2 khối màu 1 (đầy nồi) → không còn nước đi hợp lệ nào.
            s.Tap(new GridPos(0, 3));
            var ev = s.Tap(new GridPos(1, 3));
            Assert.AreEqual(GameState.Lost, s.State);
            Assert.AreEqual(LoseReason.PotFull, ev.OfType<GameLost>().Single().Reason);
        }

        [Test]
        public void SeatsFull_FrogTapRejected()
        {
            var rules = new GameRules(seatCount: 1);
            var s = Start(rules, "ab00", "####");
            s.Tap(new GridPos(0, 1));
            Assert.IsFalse(s.CanTap(new GridPos(1, 1), out var reason));
            Assert.AreEqual(RejectReason.SeatsFull, reason);
        }

        [Test]
        public void SeatsFull_OnlyUselessFoodLeft_LosesAtOnce()
        {
            var s = Start(new GameRules(seatCount: 1), "a1b", "###");
            var ev = s.Tap(new GridPos(0, 1)); // ếch màu 0 chiếm cọc duy nhất, chỉ còn khối màu 1
            Assert.AreEqual(GameState.Lost, s.State);
            Assert.AreEqual(LoseReason.SeatsFull, ev.OfType<GameLost>().Single().Reason);
        }

        [Test]
        public void SeatsFull_MatchingFoodBehindOthers_KeepsPlaying()
        {
            var s = Start(new GameRules(seatCount: 1), "a1", "#0");
            s.Tap(new GridPos(0, 1));
            Assert.AreEqual(GameState.Playing, s.State, "bỏ khối màu 1 là lộ khối ếch đang cần");
        }

        [Test]
        public void SeatsFull_PotTooSmallToDigToMatchingFood_Loses()
        {
            var s = Start(new GameRules(potCapacity: 2, seatCount: 1), "a1", "#0");
            s.Tap(new GridPos(0, 1));
            Assert.AreEqual(GameState.Lost, s.State, "đổ khối cản đường thì nồi đầy, không lấy được khối cần");
        }

        [Test]
        public void FreeSeatButNoFrogReachable_OnlyUselessFoodLeft_LosesAtOnce()
        {
            var s = Start(new GameRules(seatCount: 2), "a1#", "##b");
            var ev = s.Tap(new GridPos(0, 1)); // còn cọc trống nhưng ếch b bị kín, khối màu 1 không ai ăn
            Assert.AreEqual(GameState.Lost, s.State);
            Assert.AreEqual(LoseReason.NoMoves, ev.OfType<GameLost>().Single().Reason);
        }

        [Test]
        public void HiddenObject_RevealsWhenItGetsAPath()
        {
            var s = new GameSession(AsciiLevel.Parse(
                "#0#",
                "#?a#",
                "#0#"));
            var start = s.Start();
            Assert.IsEmpty(start.OfType<ObjectRevealed>());
            Assert.IsTrue(s.Board.GetAt(new GridPos(1, 1)).Hidden);
            Assert.IsFalse(s.CanTap(new GridPos(1, 1), out var reason));
            Assert.AreEqual(RejectReason.Hidden, reason);

            var ev = s.Tap(new GridPos(1, 2));
            Assert.AreEqual(1, ev.OfType<ObjectRevealed>().Count());
            Assert.IsFalse(s.Board.GetAt(new GridPos(1, 1)).Hidden);
        }

        [Test]
        public void Well_SpawnsIntoFrontCell_WhenItBecomesFree()
        {
            var well = new WellDefinition(new GridPos(0, 1), GridPos.Right,
                new[] { ObjectSpec.Food(0), ObjectSpec.Food(0) });
            var s = new GameSession(AsciiLevel.Parse(new[] { well }, "..a", "#.#"));
            var start = s.Start();
            Assert.AreEqual(1, start.OfType<ObjectSpawned>().Count());
            Assert.AreEqual(ObjectKind.Food, s.Board.GetAt(new GridPos(1, 1)).Kind);

            var ev = s.Tap(new GridPos(1, 1));
            Assert.AreEqual(1, ev.OfType<ObjectSpawned>().Count());
            Assert.AreEqual(0, s.Board.Wells[0].Remaining);
        }

        [Test]
        public void Elevator_BringsWholeWaveUp_OnlyWhenAllItsCellsAreClear()
        {
            // sàn 2×2 ở góc trái; hàng trên là cửa ra
            var lift = new ElevatorDefinition(new GridPos(0, 0), 2, new[]
            {
                new ObjectPlacement(ObjectSpec.Frog(0), new GridPos(0, 1)),
                new ObjectPlacement(ObjectSpec.Food(0), new GridPos(1, 0)),
                new ObjectPlacement(ObjectSpec.Food(0), new GridPos(1, 1)),
            });
            var s = new GameSession(AsciiLevel.Parse(null, new[] { lift }, "12", "34"));
            s.Start();
            Assert.AreEqual(1, s.FrogsTotal);
            Assert.IsEmpty(s.Tap(new GridPos(0, 1)).OfType<ElevatorRose>(), "còn vật trên sàn");
            Assert.IsEmpty(s.Tap(new GridPos(1, 1)).OfType<ElevatorRose>(), "còn một vật trên sàn");

            Assert.IsEmpty(s.Tap(new GridPos(0, 0)).OfType<ElevatorRose>(), "còn một vật trên sàn");

            var rose = s.Tap(new GridPos(1, 0)).OfType<ElevatorRose>().Single();
            Assert.AreEqual(3, rose.Objects.Count);
            Assert.AreEqual(ObjectKind.Frog, s.Board.GetAt(new GridPos(0, 1)).Kind);
            Assert.IsNotNull(s.Board.GetAt(new GridPos(1, 0)));
            Assert.IsNull(s.Board.GetAt(new GridPos(0, 0)), "ô không có vật chờ thì để trống");
            Assert.IsTrue(s.Board.Elevators[0].Done);
            Assert.AreEqual(GameState.Playing, s.State, "còn ếch vừa lên");
        }

        [Test]
        public void HasExitPath_IgnoresPotAndSeatLimits_ButNotWalls()
        {
            var s = Start(new GameRules(seatCount: 1),
                "ab#",
                "c##");
            s.Tap(new GridPos(0, 1)); // hết cọc
            Assert.IsTrue(s.HasExitPath(new GridPos(1, 1)), "ếch ở hàng cửa vẫn có đường dù hết cọc");
            Assert.IsTrue(s.HasExitPath(new GridPos(0, 0)), "ô trên đã trống");
            Assert.IsFalse(s.HasExitPath(new GridPos(2, 1)), "tường");
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var s = Start("a00", "###");
            var c = s.Clone();
            c.Tap(new GridPos(0, 1));
            Assert.IsNotNull(s.Board.GetAt(new GridPos(0, 1)));
            Assert.AreEqual(3, s.Seats.FreeCount);
            Assert.AreEqual(2, c.Seats.FreeCount);
        }

        [Test]
        public void TapAfterGameOver_IsRejected()
        {
            var s = Start("a00", "###");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            s.Tap(new GridPos(2, 1));
            Assert.AreEqual(GameState.Won, s.State);
            Assert.IsFalse(s.CanTap(new GridPos(0, 1), out var reason));
            Assert.AreEqual(RejectReason.GameOver, reason);
        }
    }
}
