using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Panel mất tim toàn màn hình sau khi bấm Bỏ rơi: trái tim vỡ kèm "-1", nút Thử lại ở dưới, nút X ở trên (về Home).
    /// Diễn: tim bật ra nguyên vẹn → rung → vết nứt đập xuống kèm "-1" → tim đập nhẹ liên tục (như video mẫu).
    /// Chạy theo giờ thật (game đang dừng sau khi thua).
    /// </summary>
    public sealed class DefeatView : PanelView
    {
        [SerializeField] private RectTransform _heart;
        [SerializeField] private Image _whole;
        [Tooltip("Vết nứt phủ lên trái tim (hiện khi tim vỡ)")]
        [SerializeField] private RectTransform _crack;
        [SerializeField] private TMP_Text _minus;
        [Tooltip("Thử lại màn")]
        [SerializeField] private Button _retry;
        [Tooltip("Nút X ở trên — về Home")]
        [SerializeField] private Button _close;
        [SerializeField, Min(0.1f)] private float _popTime = 0.3f;
        [SerializeField, Min(0.05f)] private float _holdTime = 0.18f;
        [SerializeField, Min(0.1f)] private float _shakeTime = 0.4f;
        [Tooltip("Tim đập: biên độ (tỉ lệ) và chu kỳ (giây) — đo từ video mẫu")]
        [SerializeField, Range(0f, 0.1f)] private float _beatAmount = 0.012f;
        [SerializeField, Min(0.1f)] private float _beatPeriod = 0.66f;

        private Action _onBreak;
        private Coroutine _play;
        // cỡ đặt trên prefab (chỉnh tay) — anim chỉ nhân lên quanh cỡ này
        private Vector3 _heartBase, _crackBase, _minusBase;
        private bool _captured;

        public event Action RetryClicked;
        public event Action CloseClicked;

        private void Awake()
        {
            Bind(_retry, () => RetryClicked?.Invoke());
            Bind(_close, () => CloseClicked?.Invoke());
        }

        /// <param name="lostHeart">true = vừa mất một tim (tim vỡ, hiện "-1")</param>
        /// <param name="onBreak">gọi đúng lúc vết nứt đập xuống (phát tiếng)</param>
        public void Open(bool lostHeart, Action onBreak)
        {
            _onBreak = onBreak;
            Show();
            if (_play != null) StopCoroutine(_play);
            _play = StartCoroutine(Run(lostHeart));
        }

        private IEnumerator Run(bool lostHeart)
        {
            if (!_captured)
            {
                _captured = true;
                _heartBase = _heart.localScale;
                _crackBase = _crack.localScale;
                _minusBase = _minus.rectTransform.localScale;
            }
            _crack.gameObject.SetActive(false);
            _minus.alpha = 0f;
            _heart.localScale = Vector3.zero;
            _heart.localEulerAngles = Vector3.zero;

            // 1) tim bật ra nguyên vẹn
            for (var t = 0f; t < _popTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _popTime;
                _heart.localScale = _heartBase * (k < 0.7f ? Mathf.Lerp(0f, 1.15f, k / 0.7f) : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f));
                yield return null;
            }
            _heart.localScale = _heartBase;

            if (lostHeart)
            {
                // 2) rung mạnh dần
                yield return new WaitForSecondsRealtime(_holdTime);
                for (var t = 0f; t < _shakeTime; t += Time.unscaledDeltaTime)
                {
                    var k = t / _shakeTime;
                    _heart.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 62f) * 9f * k);
                    _heart.localScale = _heartBase * (1f + 0.09f * k);
                    yield return null;
                }
                _heart.localEulerAngles = Vector3.zero;

                // 3) vết nứt đập xuống + "-1" bật ra
                _crack.gameObject.SetActive(true);
                _onBreak?.Invoke();
                const float slam = 0.32f;
                for (var t = 0f; t < slam; t += Time.unscaledDeltaTime)
                {
                    var k = t / slam;
                    var ease = 1f - (1f - k) * (1f - k);
                    _heart.localScale = _heartBase * Mathf.Lerp(1.09f, 0.96f, Mathf.Sin(k * Mathf.PI * 0.5f)) ;
                    _crack.localScale = _crackBase * Mathf.Lerp(1.6f, 1f, ease);
                    _crack.GetComponent<Graphic>().color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 6f));
                    _minus.alpha = Mathf.Clamp01(k * 4f);
                    _minus.rectTransform.localScale = _minusBase * (k < 0.6f ? Mathf.Lerp(0.3f, 1.3f, k / 0.6f) : Mathf.Lerp(1.3f, 1f, (k - 0.6f) / 0.4f));
                    yield return null;
                }
                _crack.localScale = _crackBase;
                _minus.alpha = 1f;
                _minus.rectTransform.localScale = _minusBase;
            }

            // 4) tim đập nhẹ liên tục
            var beat = 0f;
            while (true)
            {
                beat += Time.unscaledDeltaTime;
                var phase = beat / _beatPeriod * Mathf.PI * 2f;
                _heart.localScale = _heartBase * (1f + _beatAmount * Mathf.Sin(phase));
                yield return null;
            }
        }
    }
}
