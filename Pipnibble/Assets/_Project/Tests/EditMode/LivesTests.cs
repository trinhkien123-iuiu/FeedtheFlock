using NUnit.Framework;
using WTF.Core.Meta;

namespace WTF.Core.Tests
{
    public sealed class LivesTests
    {
        private const long Regen = 1800;
        private static Lives New() => new Lives(5, Regen, Lives.Full(5));

        [Test]
        public void LosingFromFull_StartsRegenTimer()
        {
            var lives = New();
            Assert.IsTrue(lives.TryLose(1000));
            Assert.AreEqual(4, lives.Count);
            Assert.AreEqual(Regen, lives.SecondsToNext(1000));
        }

        [Test]
        public void SecondLoss_DoesNotRestartTimer()
        {
            var lives = New();
            lives.TryLose(1000);
            lives.TryLose(1600);
            Assert.AreEqual(Regen - 600, lives.SecondsToNext(1600));
        }

        [Test]
        public void Regenerates_OneLifePerPeriod_UpToMax()
        {
            var lives = New();
            for (var i = 0; i < 3; i++) lives.TryLose(0);
            lives.Refresh(Regen * 2 + 10);
            Assert.AreEqual(4, lives.Count);
            Assert.AreEqual(Regen - 10, lives.SecondsToNext(Regen * 2 + 10));
            lives.Refresh(Regen * 100);
            Assert.AreEqual(5, lives.Count);
            Assert.AreEqual(0, lives.SecondsToNext(Regen * 100));
        }

        [Test]
        public void NoLives_CannotPlay_UntilRegen()
        {
            var lives = New();
            for (var i = 0; i < 5; i++) lives.TryLose(0);
            Assert.IsFalse(lives.CanPlay(10));
            Assert.IsFalse(lives.TryLose(10));
            Assert.IsTrue(lives.CanPlay(Regen));
        }

        [Test]
        public void Unlimited_BlocksLoss_ThenExpires()
        {
            var lives = New();
            lives.AddUnlimited(0, 3600);
            Assert.IsFalse(lives.TryLose(100));
            Assert.AreEqual(5, lives.Count);
            Assert.IsTrue(lives.TryLose(3601));
        }

        [Test]
        public void SaveAndLoad_KeepsState()
        {
            var lives = New();
            lives.TryLose(50);
            var copy = new Lives(5, Regen, lives.Data);
            Assert.AreEqual(4, copy.Count);
            Assert.AreEqual(Regen - 10, copy.SecondsToNext(60));
        }

        [Test]
        public void ClockMovedBack_TimerIsCappedToOnePeriod()
        {
            var lives = New();
            lives.TryLose(100000);
            lives.Refresh(10);
            Assert.AreEqual(Regen, lives.SecondsToNext(10));
        }
    }
}
