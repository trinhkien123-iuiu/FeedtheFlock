using NUnit.Framework;
using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Tests
{
    /// <summary>Đối chiếu với tên SubTile_* trong _GeneratedTiles của scene gốc.</summary>
    public class WallAutoTilerTests
    {
        private static Board BoardOf(params string[] rows) => new GameSession(AsciiLevel.Parse(rows)).Board;

        [Test]
        public void IsolatedCornerOfMap_IsCornerSW()
        {
            var b = BoardOf("##", "##");
            Assert.AreEqual("Corner_SW", WallAutoTiler.Resolve(b, new GridPos(0, 0), 0, 0).ToString());
            Assert.AreEqual("Corner_NE", WallAutoTiler.Resolve(b, new GridPos(1, 1), 1, 1).ToString());
        }

        [Test]
        public void WallBesideFloorAbove_IsLineN()
        {
            var b = BoardOf(
                "#.#",
                "###");
            // ô (0,0) góc NE: kề ngang (1,0) là tường, kề dọc (0,1) là tường, chéo (1,1) trống → Inner_NE
            Assert.AreEqual("Inner_NE", WallAutoTiler.Resolve(b, new GridPos(0, 0), 1, 1).ToString());
            // ô (1,0) góc NW: ngang (0,0) tường, dọc (1,1) trống → Line_N
            Assert.AreEqual("Line_N", WallAutoTiler.Resolve(b, new GridPos(1, 0), 0, 1).ToString());
        }

        [Test]
        public void WallSurroundedByWalls_IsFiller()
        {
            var b = BoardOf("###", "###", "###");
            Assert.AreEqual(WallPiece.Filler, WallAutoTiler.Resolve(b, new GridPos(1, 1), 1, 0).Piece);
        }

        [Test]
        public void MapEdgeWithWallAbove_IsLineW()
        {
            var b = BoardOf("##", "##");
            Assert.AreEqual("Line_W", WallAutoTiler.Resolve(b, new GridPos(0, 0), 0, 1).ToString());
        }

        [Test]
        public void Rotations_MatchOriginalModules()
        {
            Assert.AreEqual(0f, new WallTile(WallPiece.Corner, WallFacing.NE).YRotation);
            Assert.AreEqual(90f, new WallTile(WallPiece.Corner, WallFacing.SE).YRotation);
            Assert.AreEqual(180f, new WallTile(WallPiece.Line, WallFacing.S).YRotation);
            Assert.AreEqual(270f, new WallTile(WallPiece.Inner, WallFacing.NW).YRotation);
        }
    }
}
