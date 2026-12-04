using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Xu / tim bay về ô đếm: một chùm bung ra quanh điểm xuất phát rồi lần lượt hút về đích, mỗi cái tới nơi thì đích
    /// nảy một nhịp và báo về (cộng số, phát tiếng).
    /// </summary>
    public sealed class RewardFlyView : MonoBehaviour
    {
        [Tooltip("Mẫu một món bay (đang tắt)")]
        [SerializeField] private Image _template;
        [SerializeField] private float _spread = 220f;
        [SerializeField, Min(0.05f)] private float _burstTime = 0.28f;
        [SerializeField, Min(0.05f)] private float _flyTime = 0.45f;
        [SerializeField, Min(0f)] private float _stagger = 0.06f;

        /// <param name="arrived">gọi mỗi khi một món tới đích (đã tới / tổng số)</param>
        public void Play(Sprite sprite, RectTransform from, RectTransform to, int count, Action<int, int> arrived)
        {
            if (_template == null || to == null || count <= 0) return;
            gameObject.SetActive(true);
            for (var i = 0; i < count; i++) StartCoroutine(Fly(sprite, from, to, i, count, arrived));
        }

        private int _landed;
        // cỡ đặt trên prefab / scene của đích (chỉnh tay) — nhịp nảy nhân quanh cỡ này
        private readonly System.Collections.Generic.Dictionary<RectTransform, Vector3> _toBase = new System.Collections.Generic.Dictionary<RectTransform, Vector3>();

        private IEnumerator Fly(Sprite sprite, RectTransform from, RectTransform to, int index, int count, Action<int, int> arrived)
        {
            if (index == 0) _landed = 0;
            if (!_toBase.ContainsKey(to)) _toBase[to] = to.localScale;
            var toBase = _toBase[to];
            var itemBase = _template.rectTransform.localScale;
            var item = Instantiate(_template, transform);
            item.sprite = sprite;
            item.gameObject.SetActive(true);
            var rect = item.rectTransform;
            var start = from != null ? from.position : transform.position;
            var scale = transform.lossyScale.x;
            var angle = (index + UnityEngine.Random.value * 0.7f) / count * Mathf.PI * 2f;
            var out_ = start + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (_spread * scale * UnityEngine.Random.Range(0.5f, 1f));
            for (var t = 0f; t < _burstTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _burstTime;
                rect.position = Vector3.Lerp(start, out_, 1f - (1f - k) * (1f - k));
                rect.localScale = itemBase * Mathf.Min(1f, k * 2f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(index * _stagger);
            var spin = UnityEngine.Random.Range(-360f, 360f);
            for (var t = 0f; t < _flyTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _flyTime;
                rect.position = Vector3.Lerp(out_, to.position, k * k);
                rect.localScale = itemBase * Mathf.Lerp(1f, 0.65f, k);
                rect.localEulerAngles = new Vector3(0f, 0f, spin * k);
                yield return null;
            }
            Destroy(item.gameObject);
            _landed++;
            arrived?.Invoke(_landed, count);
            for (var t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                if (to == null) yield break;
                to.localScale = toBase * (1f + 0.22f * Mathf.Sin(t / 0.15f * Mathf.PI));
                yield return null;
            }
            if (to != null) to.localScale = toBase;
        }
    }
}
