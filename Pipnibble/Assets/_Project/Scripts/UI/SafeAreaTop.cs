using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Đẩy khối UI neo mép trên xuống khỏi vùng camera / tai thỏ (Screen.safeArea). Vị trí đặt sẵn trên prefab là vị trí
    /// khi máy không có vùng khuyết; chỉ cộng thêm phần lệch theo đơn vị canvas.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaTop : MonoBehaviour
    {
        [Tooltip("Cộng thêm khoảng cách (đơn vị canvas) ngoài vùng khuyết")]
        [SerializeField] private float _extra;

        private RectTransform _rect;
        private Canvas _canvas;
        private Vector2 _base;
        private float _lastInset = float.NaN;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _base = _rect.anchoredPosition;
        }

        private void LateUpdate()
        {
            var area = Screen.safeArea;
            var scale = _canvas.scaleFactor;
            if (area.height <= 0f || scale <= 0f) return;
            var inset = Mathf.Max(0f, Screen.height - area.yMax) / scale + _extra;
            if (Mathf.Approximately(inset, _lastInset)) return;
            _rect.anchoredPosition = _base + Vector2.down * inset;
            _lastInset = inset;
        }
    }
}
