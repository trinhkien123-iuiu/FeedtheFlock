using NUnit.Framework;
using UnityEditor;
using WTF.Data.Levels;

namespace WTF.Core.Tests
{
    public sealed class LevelNumberTests
    {
        [Test]
        public void NumbersRunWithoutGapsOrRepeats_IncludingSpecials_AcrossTwoLoops()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/_Project/Data/Levels/LevelCatalog.asset");
            var expected = 1;
            for (var level = 1; level <= catalog.Count * 2; level++)
            {
                Assert.AreEqual(expected++, catalog.DisplayNumber(level), "level " + level);
                var special = catalog.SpecialAfter(level);
                if (special >= 0) Assert.AreEqual(expected++, catalog.SpecialDisplayNumber(special, level + 1), "sau level " + level);
            }
        }
    }
}
