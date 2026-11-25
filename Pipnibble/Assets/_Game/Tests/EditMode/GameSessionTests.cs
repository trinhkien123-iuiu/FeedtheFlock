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
        public void Tap_BirdThenFood_BirdEatsMatchingSeeds()
        {
            var s = Start("a00", "###");
            s.Tap(new GridPos(0, 1));
            var ev = s.Tap(new GridPos(1, 1));
            var ate = ev.OfType<BirdAte>().Single();
            Assert.AreEqual(2, ate.Units);
            Assert.AreEqual(0, s.Pot.Total);
            Assert.AreEqual(1, s.Perches.Occupied().Count);
        }

        [Test]
        public void BirdIgnoresOtherColors()
        {
            var s = Start("a1b", "###");
            s.Tap(new GridPos(0, 1));
            var ev = s.Tap(new GridPos(1, 1));
            Assert.IsEmpty(ev.OfType<BirdAte>());
            Assert.AreEqual(2, s.Pot.UnitsOf(1));
        }

        [Test]
        public void FedBird_LeavesAndFreesPerch_LastBirdWins()
        {
            var s = Start("a00", "###");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            var ev = s.Tap(new GridPos(2, 1));
            Assert.AreEqual(1, ev.OfType<BirdLeft>().Count());
            Assert.IsInstanceOf<GameWon>(ev.Last());
            Assert.AreEqual(GameState.Won, s.State);
            Assert.AreEqual(3, s.Perches.FreeCount);
        }

        [Test]
        public void SeedsWaitInPot_UntilMatchingBirdArrives()
        {
            var s = Start("00a", "###");
            s.Tap(new GridPos(0, 1));
            s.Tap(new GridPos(1, 1));
            Assert.AreEqual(4, s.Pot.Total);
            var ev = s.Tap(new GridPos(2, 1));
            Assert.AreEqual(4, ev.OfType<BirdAte>().Single().Units);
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
        public void PotFullAndNoBirdCanHelp_Loses()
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
        public void PerchesFull_BirdTapRejected()
        {
            var rules = new GameRules(perchCount: 1);
            var s = Start(rules, "ab00", "####");
            s.Tap(new GridPos(0, 1));
            Assert.IsFalse(s.CanTap(new GridPos(1, 1), out var reason));
            Assert.AreEqual(RejectReason.PerchesFull, reason);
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
        public void ElevatorColumn_RefillsSameCell()
        {
            var lift = new WellDefinition(new GridPos(1, 0), new GridPos(0, 0),
                new[] { ObjectSpec.Food(0) }, blocksCell: false);
            var s = new GameSession(AsciiLevel.Parse(new[] { lift }, "a.#", "#0#"));
            s.Start();
            s.Tap(new GridPos(0, 1));
            var ev = s.Tap(new GridPos(1, 0));
            Assert.AreEqual(1, ev.OfType<ObjectSpawned>().Count());
            Assert.AreEqual(ObjectKind.Food, s.Board.GetAt(new GridPos(1, 0)).Kind);
            s.Tap(new GridPos(1, 0));
            Assert.AreEqual(GameState.Won, s.State);
        }

        [Test]
        public void HasExitPath_IgnoresPotAndPerchLimits_ButNotWalls()
        {
            var s = Start(new GameRules(perchCount: 1),
                "ab#",
                "c##");
            s.Tap(new GridPos(0, 1)); // hết cọc
            Assert.IsTrue(s.HasExitPath(new GridPos(1, 1)), "chim ở hàng cửa vẫn có đường dù hết cọc");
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
            Assert.AreEqual(3, s.Perches.FreeCount);
            Assert.AreEqual(2, c.Perches.FreeCount);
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
