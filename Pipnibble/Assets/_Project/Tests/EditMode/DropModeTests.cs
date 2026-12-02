using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WTF.Core.Grid;
using WTF.Core.Level;
using WTF.Core.Session;

namespace WTF.Core.Tests
{
    /// <summary>Màn đặc biệt: ếch rơi xuống đĩa chờ, bàn chỉ có khối thức ăn.</summary>
    public sealed class DropModeTests
    {
        private static LevelModel Column(int[] foods, params int[] drops)
        {
            var objects = new List<ObjectPlacement>();
            for (var y = 0; y < foods.Length; y++)
                objects.Add(new ObjectPlacement(new ObjectSpec(ObjectKind.Food, foods[y]), new GridPos(0, foods.Length - 1 - y)));
            return new LevelModel("drop", 1, foods.Length, null, objects, null, null, drops);
        }

        [Test]
        public void Start_FillsThreeSeatsFromQueue()
        {
            var s = new GameSession(Column(new[] { 0 }, 0, 1, 2, 3));
            var events = s.Start();
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, events.OfType<FrogDropped>().Select(e => e.Color));
            Assert.AreEqual(0, s.Seats.FreeCount);
            Assert.AreEqual(3, s.Dropped);
            Assert.AreEqual(4, s.FrogsRemaining);
        }

        [Test]
        public void Tap_FrogFull_NextOneDropsAndEatsStoredSeeds()
        {
            // trên cùng 2 khối màu 3 (con thứ tư, chưa rơi), rồi 2 khối màu 0
            var s = new GameSession(Column(new[] { 3, 3, 0, 0 }, 0, 1, 2, 3));
            s.Start();
            s.Tap(new GridPos(0, 3));
            s.Tap(new GridPos(0, 2));
            s.Tap(new GridPos(0, 1));
            var events = s.Tap(new GridPos(0, 0));
            var drop = events.OfType<FrogDropped>().Single();
            Assert.AreEqual(3, drop.Color);
            Assert.AreEqual(2, events.OfType<FrogLeft>().Count(), "con màu 0 no đi, con màu 3 rơi xuống ăn hạt chờ rồi đi luôn");
            Assert.AreEqual(0, s.Pot.Total);
        }

        [Test]
        public void Tap_PotFilledWithUnwanted_Loses()
        {
            var s = new GameSession(Column(new[] { 5, 5, 5, 5, 5, 5, 0, 0 }, 0, 1, 2, 5, 5, 5));
            var all = new List<IGameEvent>(s.Start()); // ván này không cứu được: Core xử thua ngay từ đầu

            for (var y = 7; y >= 2; y--) all.AddRange(s.Tap(new GridPos(0, y)));
            Assert.AreEqual(GameState.Lost, s.State);
            Assert.AreEqual(1, all.OfType<GameLost>().Count());
        }

        [Test]
        public void Clone_KeepsQueuePosition()
        {
            var s = new GameSession(Column(new[] { 0, 0 }, 0, 1, 2, 3));
            s.Start();
            var copy = s.Clone();
            Assert.AreEqual(s.Dropped, copy.Dropped);
            Assert.AreEqual(s.StateKey(), copy.StateKey());
        }
    }
}
