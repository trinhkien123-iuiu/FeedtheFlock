using UnityEngine;
using WTF.Core.Grid;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Quy đổi ô lưới ↔ toạ độ thế giới. Gốc (<see cref="_origin"/>) và kích thước ô chỉnh trong Scene/Inspector.
    /// Mỗi level có <c>gridOffsetX</c> riêng (để cửa ra thẳng ống dẫn) → gọi <see cref="SetLevelOffset"/> khi nạp level.
    /// </summary>
    public sealed class BoardLayout : MonoBehaviour
    {
        [Tooltip("Tâm ô (0,0) khi gridOffsetX = 0")]
        [SerializeField] private Transform _origin;
        [SerializeField, Min(0.01f)] private float _cellSize = 1f;

        private float _offsetX;

        public float CellSize => _cellSize;
        public Transform Origin => _origin != null ? _origin : transform;

        public void SetLevelOffset(float gridOffsetX) => _offsetX = gridOffsetX;

        public Vector3 CellToWorld(GridPos cell) =>
            Origin.TransformPoint(new Vector3((cell.X + _offsetX) * _cellSize, 0f, cell.Y * _cellSize));

        /// <summary>Điểm ngay trên hàng cửa ra (cột của ô cuối đường đi) — chỗ vật rời bàn.</summary>
        public Vector3 ExitPoint(GridPos lastCell) => CellToWorld(new GridPos(lastCell.X, lastCell.Y + 1));

        public GridPos WorldToCell(Vector3 world)
        {
            var local = Origin.InverseTransformPoint(world);
            return new GridPos(Mathf.RoundToInt(local.x / _cellSize - _offsetX), Mathf.RoundToInt(local.z / _cellSize));
        }

        public Quaternion Rotation => Origin.rotation;
    }
}
