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
        public void Seats_SeatUntilFull_ThenRefuse()
        {
            var seats = new Seats(2);
            Assert.IsTrue(seats.TrySeat(10, 0, 4, out var a));
            Assert.IsTrue(seats.TrySeat(11, 1, 4, out var b));
            Assert.IsFalse(seats.TrySeat(12, 2, 4, out _));
            Assert.AreEqual(0, a.Seat);
            Assert.AreEqual(1, b.Seat);
            seats.Release(0);
            Assert.AreEqual(1, seats.FreeCount);
        }

        [Test]
        public void Seats_OccupiedIsInSeatingOrder()
        {
            var seats = new Seats(3);
            seats.TrySeat(1, 0, 4, out _);
            seats.TrySeat(2, 0, 4, out _);
            seats.Release(0);
            seats.TrySeat(3, 0, 4, out _); // ngồi vào cọc 0 nhưng lên sau
            var order = seats.Occupied();
            Assert.AreEqual(2, order[0].ObjectId);
            Assert.AreEqual(3, order[1].ObjectId);
        }
    }
}
