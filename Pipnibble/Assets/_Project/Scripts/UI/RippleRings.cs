using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Vòng sóng toả ra như gợn nước: các vòng (Image con, đặt sẵn trên prefab — muốn thêm vòng thì nhân bản) lần lượt
    /// phóng to từ <c>_startScale</c> tới <c>_endScale</c> và mờ dần, lặp mãi, lệch pha đều nhau.
    /// Kích thước gốc / sprite / vị trí từng vòng chỉnh tay trên prefab; code chỉ nhân scale + alpha quanh trạng thái đó.
    /// </summary>
    public sealed class RippleRings : MonoBehaviour
    {
        [Tooltip("Các vòng; trống = lấy mọi Image con")]
        [SerializeField] private Image[] _rings = new Image[0];
        [Tooltip("Một vòng đi hết từ tâm ra ngoài trong ngần này giây")]
        [SerializeField, Min(0.1f)] private float _period = 1.6f;
        [SerializeField, Min(0f)] private float _startScale = 0.35f;
        [SerializeField, Min(0f)] private float _endScale = 1.6f;
        [Tooltip("Màu vòng (alpha = độ đậm lúc mới nở)")]
        [SerializeField] private Color _color = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("Độ đậm theo tiến trình 0→1 (mặc định: hiện nhanh rồi mờ dần)")]
        [SerializeField] private AnimationCurve _alpha = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f));
        [Tooltip("Phóng to theo tiến trình 0→1 (ease-out: nở nhanh rồi chậm lại)")]
        [SerializeField] private AnimationCurve _grow = new AnimationCurve(
            new Keyframe(0f, 0f, 2f, 2f), new Keyframe(1f, 1f, 0f, 0f));

        private Vector3[] _base;
        private float _startedAt;

        private void Awake()
        {
            if (_rings == null || _rings.Length == 0) _rings = GetComponentsInChildren<Image>(true);
            _base = new Vector3[_rings.Length];
            for (var i = 0; i < _rings.Length; i++) _base[i] = _rings[i].rectTransform.localScale;
        }

        private void OnEnable()
        {
            _startedAt = Time.unscaledTime;
            Tick();
        }

        private void Update() => Tick();

        private void Tick()
        {
            if (_base == null) return;
            var n = _rings.Length;
            var t = (Time.unscaledTime - _startedAt) / _period;
            for (var i = 0; i < n; i++)
            {
                var ring = _rings[i];
                if (ring == null) continue;
                var phase = t - (float)i / n;          // vòng sau nở trễ hơn vòng trước
                if (phase < 0f) { ring.canvasRenderer.SetAlpha(0f); continue; }   // chưa tới lượt
                var k = phase - Mathf.Floor(phase);
                ring.rectTransform.localScale = _base[i] * Mathf.LerpUnclamped(_startScale, _endScale, _grow.Evaluate(k));
                ring.color = _color;
                ring.canvasRenderer.SetAlpha(_alpha.Evaluate(k));
            }
        }
    }
}
