using System.Collections.Generic;
using NUnit.Framework;
using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Tests
{
    public class PathFinderTests
    {
        private static Board BoardOf(params string[] rows) => new GameSession(AsciiLevel.Parse(rows)).Board;

        [Test]
        public void ObjectOnExitRow_HasPathOfOneCell()
        {
            var board = BoardOf("#0#", "###");
            var path = new List<GridPos>();
            Assert.IsTrue(new PathFinder().TryFindExitPath(board, new GridPos(1, 1), path));
            CollectionAssert.AreEqual(new[] { new GridPos(1, 1) }, path);
        }

        [Test]
        public void ObjectBelowEmptyCorridor_FindsShortestPathUp()
        {
            var board = BoardOf(
                "#.#",
                "#.#",
                "#0#");
            var path = new List<GridPos>();
            Assert.IsTrue(new PathFinder().TryFindExitPath(board, new GridPos(1, 0), path));
            CollectionAssert.AreEqual(new[] { new GridPos(1, 0), new GridPos(1, 1), new GridPos(1, 2) }, path);
        }

        [Test]
        public void ObjectBlockedByAnotherObject_HasNoPath()
        {
            var board = BoardOf(
                "#1#",
                "#0#");
            Assert.IsFalse(new PathFinder().TryFindExitPath(board, new GridPos(1, 0), null));
        }

        [Test]
        public void PathGoesAroundWalls()
        {
            var board = BoardOf(
                "##.",
                "#..",
                "0.#");
            var path = new List<GridPos>();
            Assert.IsTrue(new PathFinder().TryFindExitPath(board, new GridPos(0, 0), path));
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(new GridPos(2, 2), path[path.Count - 1]);
        }

        [Test]
        public void WallsAndWellsAreNotWalkable()
        {
            var board = BoardOf(
                "###",
                "#0#");
            Assert.IsFalse(new PathFinder().TryFindExitPath(board, new GridPos(1, 0), null));
        }
    }
}
