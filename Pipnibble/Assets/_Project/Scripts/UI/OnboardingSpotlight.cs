using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Màn tối phủ kín khung của nó, khoét một lỗ sáng hình elip (mép mờ dần). Màu / độ tối = Color của Graphic,
    /// độ mềm mép chỉnh trên Inspector; tâm + bán kính lỗ do <see cref="OnboardingView"/> đưa vào theo khối Hole trên prefab.
    /// Không bắt chạm (raycastTarget tắt) — chạm / giữ xuyên qua được.
    /// </summary>
    public sealed class OnboardingSpotlight : MaskableGraphic
    {
        [Tooltip("Mép lỗ mờ dần ra ngoài thêm ngần này lần bán kính")]
        [SerializeField, Min(1f)] private float _softEdge = 1.22f;
        [SerializeField, Range(16, 128)] private int _segments = 64;

        private Vector2 _center;
        private Vector2 _radius;

        /// <summary>Tâm và bán kính lỗ, theo toạ độ local của chính graphic này.</summary>
        public void Focus(Vector2 center, Vector2 radius)
        {
            if (center == _center && radius == _radius) return;
            _center = center;
            _radius = radius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var segments = Mathf.Max(16, _segments);
            var rect = rectTransform.rect;
            var clear = new Color(color.r, color.g, color.b, 0f);
            for (var i = 0; i < segments; i++)
            {
                var angle = Mathf.PI * 2f * i / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var horizontal = Mathf.Abs(direction.x) < 0.0001f ? float.MaxValue :
                    ((direction.x > 0f ? rect.xMax : rect.xMin) - _center.x) / direction.x;
                var vertical = Mathf.Abs(direction.y) < 0.0001f ? float.MaxValue :
                    ((direction.y > 0f ? rect.yMax : rect.yMin) - _center.y) / direction.y;
                var edge = _center + direction * Mathf.Max(0f, Mathf.Min(horizontal, vertical));
                var focusEdge = Vector2.Scale(direction, _radius);
                mesh.AddVert(_center + focusEdge, clear, Vector2.zero);
                mesh.AddVert(_center + focusEdge * _softEdge, color, Vector2.zero);
                mesh.AddVert(edge, color, Vector2.zero);
            }
            for (var i = 0; i < segments; i++)
            {
                var a = i * 3;
                var b = (i + 1) % segments * 3;
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(b, b + 1, a + 1);
                mesh.AddTriangle(a + 1, b + 1, a + 2);
                mesh.AddTriangle(b + 1, b + 2, a + 2);
            }
        }
    }
}
