using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Ảnh nền phủ kín khung cha trên mọi tỉ lệ màn mà không méo: phóng đều từ cỡ đặt sẵn khi khung cha rộng / cao hơn
    /// (kể cả phần lệch tâm). Cỡ và vị trí chỉnh trên RectTransform như bình thường.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CoverParent : MonoBehaviour
    {
        private RectTransform _rect;
        private Vector2 _parent;

        private void OnEnable()
        {
            _rect = (RectTransform)transform;
            _parent = Vector2.zero;
            Fit();
        }

        private void LateUpdate() => Fit();

        private void Fit()
        {
            var parent = _rect.parent as RectTransform;
            if (parent == null) return;
            var area = parent.rect.size;
            if (area == _parent) return;
            _parent = area;
            var size = _rect.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            var offset = _rect.anchoredPosition;
            var scale = Mathf.Max(1f, (area.x + 2f * Mathf.Abs(offset.x)) / size.x, (area.y + 2f * Mathf.Abs(offset.y)) / size.y);
            _rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
