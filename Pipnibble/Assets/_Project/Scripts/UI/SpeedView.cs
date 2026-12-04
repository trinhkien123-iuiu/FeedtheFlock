using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>Nhãn "x1.6" kèm hai mũi tên chạy khi người chơi giữ tay trên bàn để tua nhanh. Không chặn chạm.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SpeedView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private RectTransform[] _arrows = new RectTransform[0];
        [SerializeField] private string _format = "x{0:0.#}";
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.12f;

        private CanvasGroup _group;
        private float _target;
        private Vector2[] _home;
        private Vector3[] _homeScale;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;
            _home = new Vector2[_arrows.Length];
            _homeScale = new Vector3[_arrows.Length];
            for (var i = 0; i < _arrows.Length; i++)
            {
                _home[i] = _arrows[i].anchoredPosition;
                _homeScale[i] = _arrows[i].localScale;
            }
        }

        public void Set(bool on, float speed)
        {
            _target = on ? 1f : 0f;
            if (on && _label != null) _label.text = string.Format(System.Globalization.CultureInfo.InvariantCulture, _format, speed);
        }

        private void Update()
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, _target, Time.unscaledDeltaTime / _fadeTime);
            if (_group.alpha <= 0f) return;
            for (var i = 0; i < _arrows.Length; i++)
            {
                var k = Mathf.Repeat(Time.unscaledTime * 2.4f - i * 0.28f, 1f);
                _arrows[i].anchoredPosition = _home[i] + Vector2.right * (14f * Mathf.Sin(k * Mathf.PI));
                _arrows[i].localScale = _homeScale[i] * (0.9f + 0.2f * Mathf.Sin(k * Mathf.PI));
            }
        }
    }
}
