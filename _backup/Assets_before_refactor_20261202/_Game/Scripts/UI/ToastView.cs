using System.Collections;
using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Dòng nhắc ngắn giữa màn hình (vd. "All seats taken!" khi hết chỗ mà vẫn chạm ếch): bật nảy → giữ → mờ dần.
    /// Vị trí, chữ, nhịp chỉnh trên Inspector / Scene; không chặn chạm. Gọi lại khi đang hiện thì chạy lại từ đầu.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ToastView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [Tooltip("Hết chỗ cho ếch mà vẫn chạm ếch")]
        [SerializeField] private string _seatsFullText = "All seats taken!\n<size=70%>Feed a frog first</size>";
        [SerializeField, Min(0.01f)] private float _popTime = 0.18f;
        [SerializeField, Min(0f)] private float _holdTime = 0.9f;
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.35f;

        private CanvasGroup _group;
        private Coroutine _play;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;
        }

        public void ShowSeatsFull() => Show(_seatsFullText);

        public void Show(string text)
        {
            if (_group == null) Awake();
            gameObject.SetActive(true);
            if (_label != null) _label.text = text;
            if (_play != null) StopCoroutine(_play);
            _play = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            var t0 = transform;
            _group.alpha = 1f;
            for (var t = 0f; t < _popTime; t += Time.unscaledDeltaTime)
            {
                var k = t / _popTime;
                var s = k < 0.6f ? Mathf.Lerp(0.6f, 1.12f, k / 0.6f) : Mathf.Lerp(1.12f, 1f, (k - 0.6f) / 0.4f);
                t0.localScale = Vector3.one * s;
                yield return null;
            }
            t0.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(_holdTime);
            for (var t = 0f; t < _fadeTime; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / _fadeTime;
                yield return null;
            }
            _group.alpha = 0f;
            _play = null;
        }
    }
}
