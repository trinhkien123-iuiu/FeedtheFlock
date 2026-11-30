using System.Collections.Generic;
using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Đặt thanh no ngay trên đỉnh đầu ếch (tính theo màn hình, không che mặt / vương miện) và đẩy các thanh đang chồng
    /// nhau lên thành tầng. Gắn trên object thanh no (con của ếch).
    /// </summary>
    public sealed class HungerBarLayout : MonoBehaviour
    {
        [Tooltip("Cao bao nhiêu so với chân ếch, đo trên màn hình (nhân theo cỡ ếch)")]
        [SerializeField] private float _height = 1.16f;
        [Tooltip("Cao thêm khi ếch đội vương miện")]
        [SerializeField] private float _crownExtra = 0.34f;
        [Tooltip("Khoảng chiếm chỗ của một thanh trên màn hình (rộng, cao) — chồng nhau thì thanh trên nhích lên")]
        [SerializeField] private Vector2 _size = new Vector2(0.7f, 0.25f);
        [Tooltip("Kéo về phía camera ngần này để không bị thân ếch khác che")]
        [SerializeField, Min(0f)] private float _towardCamera = 4f;
        [Tooltip("Tốc độ trượt sang tầng mới")]
        [SerializeField, Min(0.1f)] private float _ease = 14f;

        private static readonly List<HungerBarLayout> Active = new List<HungerBarLayout>();
        private static int _frame = -1;

        private Camera _camera;
        private BoardObjectView _owner;
        private Vector2 _want;   // toạ độ trên mặt phẳng camera
        private float _lift, _target;

        private void OnEnable()
        {
            _lift = _target = 0f;
            Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null || _frame == Time.frameCount) return;
            _frame = Time.frameCount;
            Arrange(_camera);
        }

        private static void Arrange(Camera cam)
        {
            var right = cam.transform.right;
            var up = cam.transform.up;
            foreach (var bar in Active)
            {
                var p = bar.Anchor(up);
                bar._want = new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, up));
            }
            // thanh thấp (ếch đứng trước) giữ chỗ trước, thanh cao hơn tránh nó
            Active.Sort((a, b) => a._want.y.CompareTo(b._want.y));
            for (var i = 0; i < Active.Count; i++)
            {
                var bar = Active[i];
                var y = bar._want.y;
                for (var pass = 0; pass <= i; pass++)
                {
                    var moved = false;
                    for (var j = 0; j < i; j++)
                    {
                        var other = Active[j];
                        var oy = other._want.y + other._target;
                        if (Mathf.Abs(bar._want.x - other._want.x) < bar._size.x && Mathf.Abs(y - oy) < bar._size.y - 0.001f)
                        {
                            y = oy + bar._size.y;
                            moved = true;
                        }
                    }
                    if (!moved) break;
                }
                bar._target = y - bar._want.y;
                bar._lift = Mathf.Lerp(bar._lift, bar._target, 1f - Mathf.Exp(-bar._ease * Time.deltaTime));
                bar.transform.position = bar.Anchor(up) + up * bar._lift - cam.transform.forward * bar._towardCamera;
            }
        }

        private Vector3 Anchor(Vector3 up)
        {
            if (_owner == null) _owner = GetComponentInParent<BoardObjectView>();
            var root = _owner != null ? _owner.transform : transform.parent;
            var height = _height + (_owner != null && _owner.Crowned ? _crownExtra : 0f);
            return root.position + up * (height * root.lossyScale.y);
        }
    }
}
