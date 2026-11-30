using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Màn ếch rơi: mũi tên tam giác cùng màu con sắp rơi, lơ lửng trên đĩa chờ nó sẽ rơi xuống. Quay mặt về camera,
    /// nhấp nhô tại chỗ; đổi đĩa hay đổi màu thì nảy hiện lại.
    /// </summary>
    public sealed class DropMarker : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Phần tô màu (lõi mũi tên)")]
        [SerializeField] private Renderer[] _tinted = new Renderer[0];
        [SerializeField] private float _bob = 0.12f;
        [SerializeField] private float _bobHz = 1.6f;

        private MaterialPropertyBlock _mpb;
        private Camera _camera;
        private Vector3 _scale = Vector3.one;
        private Color _color = Color.clear;
        private float _pop = 1f;

        private void Awake() => _scale = transform.localScale;

        /// <summary>Hiện trên điểm <paramref name="at"/> với màu <paramref name="color"/>.</summary>
        public void Show(Vector3 at, Color color)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                _pop = 0f;
            }
            else if ((transform.position - at).sqrMagnitude > 0.04f) _pop = 0f; // sang đĩa khác: hiện lại tại chỗ, không lướt
            transform.position = at;
            if (color == _color) return;
            _color = color;
            _pop = 0f;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in _tinted)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                r.SetPropertyBlock(_mpb);
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            _color = Color.clear;
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) transform.rotation = _camera.transform.rotation;
            _pop = Mathf.MoveTowards(_pop, 1f, Time.deltaTime * 4f);
            var s = _pop < 1f ? 1f + 0.35f * Mathf.Sin(_pop * Mathf.PI) : 1f;
            transform.localScale = _scale * (s * Mathf.Lerp(0.3f, 1f, Mathf.Min(1f, _pop * 3f)));
            // nhấp nhô ở phần hình con; hệ con quay theo camera nên "lên" là lên trên màn hình
            if (transform.childCount > 0)
                transform.GetChild(0).localPosition = Vector3.up * (_bob * Mathf.Sin(Time.time * _bobHz * Mathf.PI * 2f) / Mathf.Max(0.01f, _scale.y));
        }
    }
}
