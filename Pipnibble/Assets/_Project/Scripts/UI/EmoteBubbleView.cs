using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Một bong bóng cảm xúc: vành tô màu ếch + đĩa trắng + khuôn mặt, đuôi chỉ xuống đầu con ếch và bám theo nó.
    /// Bật nảy → lắc lư nhẹ → thu nhỏ biến mất. Không chặn chạm.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class EmoteBubbleView : MonoBehaviour
    {
        [SerializeField] private Image _ring;
        [SerializeField] private Image _face;

        [Header("Vị trí")]
        [Tooltip("Điểm trên đầu ếch mà đuôi bong bóng chỉ vào: cao hơn gốc con ếch bao nhiêu (đơn vị thế giới, theo trục lên của camera)")]
        [SerializeField] private float _headHeight = 1.7f;
        [Tooltip("Chừa mép màn hình (px canvas)")]
        [SerializeField] private float _screenMargin = 12f;

        [Header("Nhịp")]
        [SerializeField, Min(0.01f)] private float _popTime = 0.2f;
        [SerializeField, Min(0f)] private float _holdTime = 1.3f;
        [SerializeField, Min(0.01f)] private float _outTime = 0.18f;
        [Tooltip("Lắc lư khi đang hiện (độ)")]
        [SerializeField] private float _wiggle = 5f;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Transform _target;
        private Camera _worldCamera;
        private Vector3 _lastWorld;
        private float _time = -1f;

        public bool Busy => _time >= 0f;
        public Transform Target => Busy ? _target : null;

        private void Awake()
        {
            if (_rect != null) return;
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        public void Show(Transform target, Camera worldCamera, Sprite face, Color color)
        {
            Awake();
            _target = target;
            _worldCamera = worldCamera;
            _lastWorld = target.position;
            if (_face != null) _face.sprite = face;
            if (_ring != null) _ring.color = color;
            gameObject.SetActive(true);
            _time = 0f;
            Apply();
        }

        public void Hide()
        {
            _time = -1f;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!Busy) return;
            _time += Time.unscaledDeltaTime;
            if (_time >= _popTime + _holdTime + _outTime) { Hide(); return; }
            // con ếch biến mất (nhảy đi hẳn): cho bong bóng thu lại ngay tại chỗ cũ
            if (_target == null) _time = Mathf.Max(_time, _popTime + _holdTime);
            Apply();
        }

        private void Apply()
        {
            if (_target != null) _lastWorld = _target.position;
            float scale;
            if (_time < _popTime)
            {
                var k = _time / _popTime;
                scale = k < 0.65f ? Mathf.Lerp(0f, 1.18f, k / 0.65f) : Mathf.Lerp(1.18f, 1f, (k - 0.65f) / 0.35f);
            }
            else if (_time < _popTime + _holdTime) scale = 1f;
            else scale = 1f - Mathf.Clamp01((_time - _popTime - _holdTime) / _outTime);
            _rect.localScale = Vector3.one * scale;
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 9f) * _wiggle);
            _group.alpha = 1f;

            if (_worldCamera == null) return;
            var screen = _worldCamera.WorldToScreenPoint(_lastWorld + _worldCamera.transform.up * _headHeight);
            var parent = (RectTransform)_rect.parent;
            var canvas = parent.GetComponentInParent<Canvas>();
            var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var local);
            // pivot của bong bóng đặt ở chóp đuôi → vị trí = đúng điểm trên đầu ếch, kẹp trong màn hình
            var area = parent.rect;
            var size = _rect.rect.size;
            var half = size.x * 0.5f;
            local.x = Mathf.Clamp(local.x, area.xMin + half + _screenMargin, area.xMax - half - _screenMargin);
            local.y = Mathf.Min(local.y, area.yMax - size.y - _screenMargin);
            _rect.localPosition = local;
        }
    }
}
