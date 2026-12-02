using UnityEngine;

namespace WTF.Presentation.Pot
{
    /// <summary>
    /// Đường viền trong của lòng nồi (toạ độ x, z của gốc vật lý nồi) cho nồi không tròn.
    /// PotView dùng để giữ hạt, chọn chỗ rơi và chỗ ếch đứng nằm gọn trong lòng. Không gán = coi nồi hình tròn.
    /// </summary>
    public sealed class PotShape : MonoBehaviour
    {
        [Tooltip("Các điểm viền trong, đi một vòng (menu dựng bàn tự ghi)")]
        [SerializeField] private Vector2[] _outline = new Vector2[0];

        private Vector2 _center;
        private bool _ready;

        public bool IsValid => _outline.Length >= 3;

        public void SetOutline(Vector2[] outline)
        {
            _outline = outline;
            _ready = false;
        }

        private Vector2 Center
        {
            get
            {
                if (_ready) return _center;
                var sum = Vector2.zero;
                foreach (var p in _outline) sum += p;
                _center = sum / Mathf.Max(1, _outline.Length);
                _ready = true;
                return _center;
            }
        }

        /// <summary>Điểm nằm trong viền và cách viền ít nhất <paramref name="margin"/>.</summary>
        public bool Contains(Vector2 p, float margin)
        {
            var inside = false;
            var min = margin * margin;
            for (int i = 0, j = _outline.Length - 1; i < _outline.Length; j = i++)
            {
                Vector2 a = _outline[i], b = _outline[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                if (margin <= 0f) continue;
                var ab = b - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                if ((p - a - ab * t).sqrMagnitude < min) return false;
            }
            return inside;
        }

        /// <summary>Đưa điểm vào trong (kéo dần về tâm lòng nồi tới khi cách viền đủ <paramref name="margin"/>).</summary>
        public Vector2 Clamp(Vector2 p, float margin)
        {
            if (Contains(p, margin)) return p;
            var c = Center;
            float low = 0f, high = 1f;
            for (var i = 0; i < 14; i++)
            {
                var mid = (low + high) * 0.5f;
                if (Contains(Vector2.Lerp(c, p, mid), margin)) low = mid;
                else high = mid;
            }
            return Vector2.Lerp(c, p, low);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            for (int i = 0, j = _outline.Length - 1; i < _outline.Length; j = i++)
                Gizmos.DrawLine(transform.TransformPoint(new Vector3(_outline[j].x, 0.1f, _outline[j].y)),
                    transform.TransformPoint(new Vector3(_outline[i].x, 0.1f, _outline[i].y)));
        }
    }
}
