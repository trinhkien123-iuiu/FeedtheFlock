using System;
using NUnit.Framework;
using WTF.Core.Pot;

namespace WTF.Core.Tests
{
    public class PotTests
    {
        [Test]
        public void Add_IncreasesTotalAndColorUnits()
        {
            var pot = new SeedPot(12);
            pot.Add(1, 2);
            pot.Add(3, 2);
            pot.Add(1, 2);
            Assert.AreEqual(6, pot.Total);
            Assert.AreEqual(4, pot.UnitsOf(1));
            Assert.AreEqual(2, pot.UnitsOf(3));
        }

        [Test]
        public void Add_OverCapacity_Throws()
        {
            var pot = new SeedPot(4);
            pot.Add(0, 4);
            Assert.IsFalse(pot.CanAccept(1));
            Assert.Throws<InvalidOperationException>(() => pot.Add(0, 1));
        }

        [Test]
        public void Take_ReturnsAtMostWhatIsAvailable()
        {
            var pot = new SeedPot(12);
            pot.Add(2, 2);
            Assert.AreEqual(2, pot.Take(2, 4));
            Assert.AreEqual(0, pot.Take(2, 4));
            Assert.AreEqual(0, pot.Total);
        }

        [Test]
        public void Perches_SeatUntilFull_ThenRefuse()
        {
            var perches = new Perches(2);
            Assert.IsTrue(perches.TrySeat(10, 0, 4, out var a));
            Assert.IsTrue(perches.TrySeat(11, 1, 4, out var b));
            Assert.IsFalse(perches.TrySeat(12, 2, 4, out _));
            Assert.AreEqual(0, a.Perch);
            Assert.AreEqual(1, b.Perch);
            perches.Release(0);
            Assert.AreEqual(1, perches.FreeCount);
        }

        [Test]
        public void Perches_OccupiedIsInSeatingOrder()
        {
            var perches = new Perches(3);
            perches.TrySeat(1, 0, 4, out _);
            perches.TrySeat(2, 0, 4, out _);
            perches.Release(0);
            perches.TrySeat(3, 0, 4, out _); // ngồi vào cọc 0 nhưng lên sau
            var order = perches.Occupied();
            Assert.AreEqual(2, order[0].ObjectId);
            Assert.AreEqual(3, order[1].ObjectId);
        }
    }
}
