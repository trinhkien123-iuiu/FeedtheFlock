namespace WTF.Core.Grid
{
    /// <summary>Loại module tường cho một ô con (1/4 ô) — khớp prefab Modul_* của bản gốc.</summary>
    public enum WallPiece { Filler, Line, Corner, Inner }

    /// <summary>Hướng (cũng là góc xoay quanh trục Y của module gốc: NE=0°, SE=90°, SW=180°, NW=270°; N=0°, E=90°, S=180°, W=270°).</summary>
    public enum WallFacing { N, E, S, W, NE, SE, SW, NW }

    public readonly struct WallTile
    {
        public readonly WallPiece Piece;
        public readonly WallFacing Facing;
        public WallTile(WallPiece piece, WallFacing facing) { Piece = piece; Facing = facing; }

        /// <summary>Góc xoay Y (độ) giống GridBuilder của bản gốc.</summary>
        public float YRotation => Facing switch
        {
            WallFacing.N or WallFacing.NE => 0f,
            WallFacing.E or WallFacing.SE => 90f,
            WallFacing.S or WallFacing.SW => 180f,
            _ => 270f,
        };

        public override string ToString() => $"{Piece}_{Facing}";
    }

    /// <summary>
    /// Autotile tường theo ô con (mỗi ô tường chia 2×2), suy ra từ _GeneratedTiles trong scene gốc:
    /// xét ô kề ngang (H), dọc (V) và chéo (D) theo góc phần tư; ngoài lưới coi là trống.
    /// </summary>
    public static class WallAutoTiler
    {
        /// <param name="quadX">0 = nửa trái (W), 1 = nửa phải (E)</param>
        /// <param name="quadY">0 = nửa dưới (S), 1 = nửa trên (N)</param>
        public static WallTile Resolve(Board board, GridPos cell, int quadX, int quadY)
        {
            var dx = quadX == 1 ? 1 : -1;
            var dy = quadY == 1 ? 1 : -1;
            var h = IsWall(board, new GridPos(cell.X + dx, cell.Y));
            var v = IsWall(board, new GridPos(cell.X, cell.Y + dy));
            var d = IsWall(board, new GridPos(cell.X + dx, cell.Y + dy));
            var diag = quadY == 1 ? (quadX == 1 ? WallFacing.NE : WallFacing.NW) : (quadX == 1 ? WallFacing.SE : WallFacing.SW);

            if (h && v) return new WallTile(d ? WallPiece.Filler : WallPiece.Inner, d ? WallFacing.N : diag);
            if (!h && !v) return new WallTile(WallPiece.Corner, diag);
            if (h) return new WallTile(WallPiece.Line, quadY == 1 ? WallFacing.N : WallFacing.S);
            return new WallTile(WallPiece.Line, quadX == 1 ? WallFacing.E : WallFacing.W);
        }

        /// <summary>Tường = ô bị chặn TRONG lưới (ngoài lưới không tính là tường).</summary>
        public static bool IsWall(Board board, GridPos p) => board.IsInside(p) && board.IsBlocked(p);
    }
}
