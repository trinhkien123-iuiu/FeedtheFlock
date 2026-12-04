using System;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Màn mây chuyển cảnh, dựng theo ThemeTransitionOverlay của Block Jam: 4 mảnh mây ghép khít nhau phủ kín màn.
    /// Vị trí lúc che kín đặt sẵn trên prefab (chỉnh tay được); mỗi mảnh có độ lệch "lúc mở" (tản ra góc của nó).
    /// Nhịp và đường cong lấy từ clip gốc CloudCurtain_Close / CloudCurtain_Open (0.5 s mỗi clip):
    /// - Đóng: mảnh trượt vào (smoothstep 0.017→0.417 s), mây hiện dần 0.117→0.317 s, nền 0.25→0.4 s.
    /// - Mở: mảnh hơi lùi vào rồi bung ra (0.017→0.5 s, ease-out), mây mờ 0.2→0.4 s, nền mờ 0.1→0.25 s.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CloudCurtainView : MonoBehaviour
    {
        [Serializable]
        public struct Piece
        {
            public Graphic graphic;
            [Tooltip("Lúc mở, mảnh nằm ở vị trí che kín + độ lệch này (đơn vị canvas)")]
            public Vector2 openOffset;
        }

        [SerializeField] private Piece[] _pieces = new Piece[0];
        [Tooltip("Nền tím nhạt sau mây")]
        [SerializeField] private Graphic _background;
        [Tooltip("Giữ kín ngần này (giây) rồi mới đổi cảnh")]
        [SerializeField, Min(0f)] private float _closeDelay = 0.2f;
        [Tooltip("Đổi cảnh xong chờ ngần này (giây) rồi mới mở")]
        [SerializeField, Min(0f)] private float _openDelay = 0.1f;

        private const float ClipLength = 0.5f;

        private enum Phase { Idle, Closing, HoldClosed, HoldOpen, Opening }

        private Phase _phase;
        private float _t;
        private Action _covered;
        private CanvasGroup _group;
        private Vector2[] _closed;

        public bool Busy => _phase != Phase.Idle;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _closed = new Vector2[_pieces.Length];
            for (var i = 0; i < _pieces.Length; i++) _closed[i] = _pieces[i].graphic.rectTransform.anchoredPosition;
            SetVisible(false);
        }

        /// <summary>Mây ụp vào; che kín thì gọi <paramref name="covered"/> (đổi cảnh ở đó) rồi tự tản ra.</summary>
        public void Play(Action covered)
        {
            _covered = covered;
            Next(Phase.Closing);
            SetVisible(true);
            Apply(1f, 0f, 0f);
        }

        private void Update()
        {
            if (_phase == Phase.Idle) return;
            _t += Time.unscaledDeltaTime;
            var t = _t;
            switch (_phase)
            {
                case Phase.Closing:
                    Apply(1f - Smooth(t, 0.017f, 0.4f), Smooth(t, 0.117f, 0.2f), Smooth(t, 0.25f, 0.15f));
                    if (t < ClipLength) return;
                    Next(Phase.HoldClosed);
                    break;
                case Phase.HoldClosed:
                    if (t < _closeDelay) return;
                    Next(Phase.HoldOpen);
                    var cb = _covered;
                    _covered = null;
                    cb?.Invoke();
                    break;
                case Phase.HoldOpen:
                    if (t < _openDelay) return;
                    Next(Phase.Opening);
                    break;
                case Phase.Opening:
                    Apply(OpenAway(t), 1f - Smooth(t, 0.2f, 0.2f), 1f - Smooth(t, 0.1f, 0.15f));
                    if (t < ClipLength) return;
                    _phase = Phase.Idle;
                    SetVisible(false);
                    break;
            }
        }

        private void Next(Phase phase)
        {
            _phase = phase;
            _t = 0f;
        }

        private static float Smooth(float t, float start, float length)
        {
            var u = Mathf.Clamp01((t - start) / length);
            return u * u * (3f - 2f * u);
        }

        /// <summary>Đường cong mở của clip gốc: lùi vào ~1.5% (0.017→0.1 s) rồi bung ra, chậm dần ở cuối (0.1→0.5 s).</summary>
        private static float OpenAway(float t)
        {
            if (t < 0.1f)
            {
                var d = Mathf.Max(0f, t - 0.017f);
                return (180f * d - 15f) * d * d;   // = (101520 d³ − 8460 d²) / 564
            }
            var u = Mathf.Clamp01((t - 0.1f) / 0.4f);
            return ((-1.5f * u + 2f) * u + 0.5f) * u;
        }

        /// <param name="away">0 = che kín (vị trí trên prefab), 1 = tản hết ra (cộng <c>openOffset</c>)</param>
        private void Apply(float away, float cloudAlpha, float backgroundAlpha)
        {
            for (var i = 0; i < _pieces.Length; i++)
            {
                var g = _pieces[i].graphic;
                g.rectTransform.anchoredPosition = _closed[i] + _pieces[i].openOffset * away;
                g.canvasRenderer.SetAlpha(cloudAlpha);
            }
            if (_background != null) _background.canvasRenderer.SetAlpha(backgroundAlpha);
        }

        private void SetVisible(bool on)
        {
            _group.alpha = on ? 1f : 0f;
            _group.blocksRaycasts = on;
            foreach (Transform child in transform) child.gameObject.SetActive(on);
        }
    }
}
