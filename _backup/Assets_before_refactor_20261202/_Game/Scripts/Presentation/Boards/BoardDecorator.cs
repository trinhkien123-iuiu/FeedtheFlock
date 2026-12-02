using System;
using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Rải hoạ tiết trang trí (lá sen, hoa sen…) trên mặt tường quanh bàn chơi, tránh xa ô đi được.
    /// Cùng một level luôn rải giống nhau. Hình, cỡ, mật độ chỉnh trên Inspector; để trống danh sách = không trang trí.
    /// </summary>
    public sealed class BoardDecorator : MonoBehaviour
    {
        [Serializable]
        public sealed class Deco
        {
            public GameObject prefab;
            [Tooltip("Tỉ lệ xuất hiện so với các hoạ tiết khác")] [Min(0f)] public float weight = 1f;
            [Tooltip("Cỡ ngẫu nhiên (đơn vị thế giới)")] public Vector2 size = new Vector2(0.8f, 1.2f);
            [Tooltip("Xoay ngẫu nhiên quanh trục đứng")] public bool randomYaw = true;
        }

        [SerializeField] private BoardLayout _layout;
        [SerializeField] private Deco[] _decos = Array.Empty<Deco>();
        [Tooltip("Vùng được rải trên mặt phẳng bàn (x, z nhỏ nhất)")]
        [SerializeField] private Vector2 _areaMin = new Vector2(-4.8f, 0.5f);
        [SerializeField] private Vector2 _areaMax = new Vector2(4.8f, 12.2f);
        [SerializeField, Min(0)] private int _maxCount = 26;
        [Tooltip("Hai hoạ tiết cách nhau ít nhất")]
        [SerializeField, Min(0.1f)] private float _spacing = 1.35f;
        [Tooltip("Cách tâm ô đi được ít nhất (mỗi chiều)")]
        [SerializeField, Min(0.5f)] private float _clearance = 1.15f;
        [Tooltip("Độ cao đặt (ngay trên mặt tường)")]
        [SerializeField] private float _height = 0.6f;

        private readonly List<Vector3> _placed = new List<Vector3>();
        private readonly List<Vector3> _open = new List<Vector3>();

        public void Decorate(Core.Grid.Board board, Transform parent)
        {
            var total = 0f;
            foreach (var d in _decos) if (d != null && d.prefab != null) total += d.weight;
            if (total <= 0f || _layout == null) return;

            var seed = board.Width * 31 + board.Height;
            _open.Clear();
            for (var y = 0; y < board.Height; y++)
            for (var x = 0; x < board.Width; x++)
            {
                var cell = new GridPos(x, y);
                if (board.IsBlocked(cell)) continue;
                _open.Add(_layout.CellToWorld(cell));
                seed = unchecked(seed * 131 + x * 17 + y);
            }

            var random = new System.Random(seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            _placed.Clear();
            for (var tries = 0; tries < 60 * _maxCount && _placed.Count < _maxCount; tries++)
            {
                var at = new Vector3(Next(_areaMin.x, _areaMax.x), 0f, Next(_areaMin.y, _areaMax.y));
                if (!Fits(at)) continue;
                var pick = Next(0f, total);
                foreach (var d in _decos)
                {
                    if (d == null || d.prefab == null) continue;
                    pick -= d.weight;
                    if (pick > 0f) continue;
                    // lệch cao một chút để hai hình chạm nhau không nhấp nháy
                    var go = Instantiate(d.prefab, at + Vector3.up * (_height + _placed.Count * 0.0004f), Quaternion.identity, parent);
                    var yaw = d.randomYaw ? Next(0f, 360f) : 0f;
                    go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * d.prefab.transform.rotation;
                    go.transform.localScale = d.prefab.transform.localScale * Next(d.size.x, d.size.y);
                    break;
                }
                _placed.Add(at);
            }
        }

        private bool Fits(Vector3 at)
        {
            foreach (var w in _open)
                if (Mathf.Abs(w.x - at.x) < _clearance && Mathf.Abs(w.z - at.z) < _clearance) return false;
            foreach (var p in _placed)
                if ((p - at).sqrMagnitude < _spacing * _spacing) return false;
            return true;
        }
    }
}
