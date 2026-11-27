using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>Chùm sao quay vòng trên đầu con ếch đang chóng mặt: các con là sao, tự xếp đều trên một vòng dẹt, luôn quay mặt về camera.</summary>
    public sealed class OrbitStars : MonoBehaviour
    {
        [Tooltip("Cao hơn gốc con ếch bao nhiêu (đơn vị thế giới, theo trục lên của camera)")]
        [SerializeField] private float _height = 1.25f;
        [Tooltip("Bán kính ngang / dọc của vòng sao")]
        [SerializeField] private Vector2 _orbit = new Vector2(0.5f, 0.14f);
        [Tooltip("Tốc độ quay (độ/giây)")]
        [SerializeField] private float _speed = 420f;
        [Tooltip("Kéo sát về camera để sao không bị thân ếch / thành nồi che")]
        [SerializeField] private float _towardCamera = 1.5f;

        private Transform _target;
        private float _angle;
        private float _left = 1f;
        private Camera _cam;

        public void Follow(Transform target, float seconds)
        {
            _target = target;
            _left = seconds;
            Place();
        }

        private void LateUpdate()
        {
            _left -= Time.deltaTime;
            if (_target == null || _left <= 0f) { Destroy(gameObject); return; }
            _angle += _speed * Time.deltaTime;
            Place();
        }

        private void Place()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _target == null) return;
            var view = _cam.transform;
            transform.SetPositionAndRotation(_target.position + view.up * _height - view.forward * _towardCamera, view.rotation);
            var n = transform.childCount;
            for (var i = 0; i < n; i++)
            {
                var a = (_angle + 360f * i / n) * Mathf.Deg2Rad;
                transform.GetChild(i).localPosition = new Vector3(Mathf.Cos(a) * _orbit.x, Mathf.Sin(a) * _orbit.y, 0f);
            }
        }
    }
}
