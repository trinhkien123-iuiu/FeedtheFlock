using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Chữ khen bật lên khi ếch ăn no nhảy đi ("Nice!", "Great!"… leo dần theo combo).
    /// Bật nảy tại chỗ con ếch → bay lên và mờ dần. Chữ, màu, nhịp đều chỉnh trên Inspector; không chặn chạm.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ComboView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [Tooltip("Chữ theo combo 1, 2, 3…; combo vượt quá thì dùng chữ cuối")]
        [SerializeField] private string[] _words =
            { "Nice!", "Good!", "Great!", "Awesome!", "Amazing!", "Excellent!", "Fantastic!", "Wonderful!", "Perfect!", "Legendary!" };
        [Tooltip("Màu chữ theo combo (cùng thứ tự với _words)")]
        [SerializeField] private Color[] _colors =
        {
            new Color(1f, 0.93f, 0.35f), new Color(1f, 0.72f, 0.2f), new Color(1f, 0.45f, 0.55f),
            new Color(0.75f, 0.5f, 1f), new Color(0.35f, 0.9f, 1f),
        };
        [Tooltip("Combo ≥ 2 thì thêm dòng 'xN' sau chữ")]
        [SerializeField] private bool _showMultiplier = true;
        [Tooltip("Lệch so với vị trí con ếch trên màn hình (px canvas)")]
        [SerializeField] private Vector2 _offset = new Vector2(0f, 120f);
        [SerializeField, Min(0.01f)] private float _popTime = 0.22f;
        [SerializeField, Min(0f)] private float _holdTime = 0.35f;
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.5f;
        [SerializeField] private float _rise = 90f;
        [Tooltip("Combo càng cao chữ càng to (cộng thêm mỗi bậc)")]
        [SerializeField] private float _scalePerCombo = 0.08f;

        /// <summary>Đang diễn (chữ còn trên màn hình).</summary>
        public bool Busy => _play != null;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Coroutine _play;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;
        }

        /// <summary>Hiện chữ cho combo <paramref name="combo"/> tại điểm màn hình <paramref name="screenPoint"/>.</summary>
        public void Show(int combo, Vector2 screenPoint) => Show(combo, screenPoint, 0f);

        /// <summary>Như trên, đẩy chữ xuống thêm <paramref name="lift"/> px (để không chồng chữ khác đang hiện).</summary>
        public void Show(int combo, Vector2 screenPoint, float lift)
        {
            if (_rect == null) Awake();
            gameObject.SetActive(true);
            var i = Mathf.Clamp(combo - 1, 0, Mathf.Max(0, _words.Length - 1));
            if (_label != null)
            {
                var word = _words.Length > 0 ? _words[i] : string.Empty;
                _label.text = _showMultiplier && combo >= 2 ? $"{word}\n<size=70%>x{combo}</size>" : word;
                if (_colors.Length > 0) _label.color = _colors[Mathf.Min(i, _colors.Length - 1)];
            }
            var parent = (RectTransform)_rect.parent;
            var canvas = GetComponentInParent<Canvas>();
            var uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCam, out var local);
            var big = 1f + _scalePerCombo * (combo - 1);
            var at = ClampInside(parent.rect, local + _offset - Vector2.up * lift, big);
            if (_play != null) StopCoroutine(_play);
            _play = StartCoroutine(Play(at, big));
        }

        /// <summary>Giữ cả chữ (kể cả lúc nảy quá cỡ và lúc bay lên) nằm gọn trong màn hình.</summary>
        private Vector2 ClampInside(Rect area, Vector2 at, float big)
        {
            var size = _label != null ? _label.GetPreferredValues(_label.text) : _rect.rect.size;
            var half = size * (0.5f * big * 1.25f);
            const float margin = 70f; // chừa thêm cho viền chữ + độ nảy
            at.x = Mathf.Clamp(at.x, area.xMin + half.x + margin, Mathf.Max(area.xMin + half.x + margin, area.xMax - half.x - margin));
            at.y = Mathf.Min(at.y, area.yMax - half.y - margin - _rise);
            return at;
        }

        private IEnumerator Play(Vector2 at, float big)
        {
            _rect.anchoredPosition = at;
            _group.alpha = 1f;
            // bật nảy: 0 → quá cỡ → về cỡ
            for (var t = 0f; t < _popTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _popTime;
                var s = k < 0.6f ? Mathf.Lerp(0f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
                _rect.localScale = Vector3.one * (s * big);
                yield return null;
            }
            _rect.localScale = Vector3.one * big;
            yield return new WaitForSecondsRealtime(_holdTime);
            // bay lên + mờ dần
            for (var t = 0f; t < _fadeTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _fadeTime;
                _rect.anchoredPosition = at + Vector2.up * (_rise * k);
                _group.alpha = 1f - k * k;
                yield return null;
            }
            _group.alpha = 0f;
            _play = null;
        }
    }
}
