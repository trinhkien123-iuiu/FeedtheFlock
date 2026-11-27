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
        private Vector2 _base;
        private Rect _applied;
        private int _height;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _base = _rect.anchoredPosition;
            Apply();
        }

        private void Update()
        {
            if (_applied != Screen.safeArea || _height != Screen.height) Apply();
        }

        private void Apply()
        {
            _applied = Screen.safeArea;
            _height = Screen.height;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            var notch = Mathf.Max(0f, Screen.height - _applied.yMax) / Mathf.Max(0.01f, scale);
            _rect.anchoredPosition = _base + Vector2.down * (notch + _extra);
        }
    }
}
