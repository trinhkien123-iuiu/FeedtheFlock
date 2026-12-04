using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Hiệu ứng mất tim giữa màn: tim bật ra, rung, nứt làm đôi rồi rơi xuống, "-1" bay lên, số tim còn lại đổi theo.
    /// Chạy theo giờ thật (kể cả khi game đang dừng), không chặn chạm.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HeartLossView : MonoBehaviour
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private Image _whole;
        [SerializeField] private Image _left;
        [SerializeField] private Image _right;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private TMP_Text _minus;
        [SerializeField, Min(0.1f)] private float _popTime = 0.25f;
        [SerializeField, Min(0.1f)] private float _shakeTime = 0.4f;
        [SerializeField, Min(0.1f)] private float _fallTime = 0.75f;

        private CanvasGroup _group;
        private Coroutine _play;
        // cỡ / vị trí đặt trên prefab (chỉnh tay) — anim chỉ cộng / nhân quanh mốc này
        private Vector3 _rootBase;
        private Vector2 _leftHome, _rightHome;
        private bool _captured;

        /// <summary>Thời gian từ lúc bắt đầu tới khi tan hẳn.</summary>
        public float Duration => _popTime + _shakeTime + _fallTime;

        private CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        /// <param name="left">số tim còn lại sau khi mất</param>
        /// <param name="onBreak">gọi đúng lúc tim vỡ (phát tiếng)</param>
        public void Play(int left, Action onBreak)
        {
            gameObject.SetActive(true);
            if (_play != null) StopCoroutine(_play);
            _play = StartCoroutine(Run(left, onBreak));
        }

        private IEnumerator Run(int left, Action onBreak)
        {
            if (!_captured)
            {
                _captured = true;
                _rootBase = _root.localScale;
                _leftHome = _left.rectTransform.anchoredPosition;
                _rightHome = _right.rectTransform.anchoredPosition;
            }
            Group.blocksRaycasts = false;
            Group.alpha = 1f;
            _whole.enabled = true;
            _left.enabled = _right.enabled = false;
            _minus.alpha = 0f;
            _count.text = (left + 1).ToString();
            _count.alpha = 1f;
            for (var t = 0f; t < _popTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _popTime;
                _root.localScale = _rootBase * (k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f));
                yield return null;
            }
            _root.localScale = _rootBase;
            for (var t = 0f; t < _shakeTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _shakeTime;
                _root.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 60f) * 12f * k);
                _root.localScale = _rootBase * (1f + 0.12f * k);
                yield return null;
            }
            _root.localEulerAngles = Vector3.zero;
            _whole.enabled = false;
            _left.enabled = _right.enabled = true;
            _count.text = left.ToString();
            onBreak?.Invoke();
            var home = _minus.rectTransform.anchoredPosition;
            for (var t = 0f; t < _fallTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _fallTime;
                Half(_left.rectTransform, _leftHome, -1f, k);
                Half(_right.rectTransform, _rightHome, 1f, k);
                _root.localScale = _rootBase * Mathf.Lerp(1.12f, 1f, k * 4f);
                _minus.alpha = Mathf.Clamp01(k * 6f) * (1f - Mathf.InverseLerp(0.7f, 1f, k));
                _minus.rectTransform.anchoredPosition = home + Vector2.up * (160f * (1f - (1f - k) * (1f - k)));
                Group.alpha = 1f - Mathf.InverseLerp(0.75f, 1f, k);
                yield return null;
            }
            _minus.rectTransform.anchoredPosition = home;
            Half(_left.rectTransform, _leftHome, -1f, 0f);
            Half(_right.rectTransform, _rightHome, 1f, 0f);
            Group.alpha = 0f;
            _play = null;
            gameObject.SetActive(false);
        }

        private static void Half(RectTransform half, Vector2 home, float side, float k)
        {
            half.anchoredPosition = home + new Vector2(side * 190f * k, 90f * k - 520f * k * k);
            half.localEulerAngles = new Vector3(0f, 0f, -side * 55f * k);
        }
    }
}
