using UnityEngine;
using WTF.Presentation.Audio;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Lá sen đỡ ếch trên mặt nước: nổi bập bềnh; khi ếch rời đi thì nhún lên rồi ngụp nghiêng xuống nước,
    /// để lại vòng sóng lan, ít giọt nước bắn và tiếng "tõm".
    /// </summary>
    public sealed class LilyPadView : MonoBehaviour
    {
        private static readonly int SinkId = Shader.PropertyToID("_Sink");

        [SerializeField] private Transform _leaf;
        [Tooltip("Các vòng sóng (sprite nằm ngửa), để tắt sẵn")]
        [SerializeField] private SpriteRenderer[] _ripples = new SpriteRenderer[0];
        [SerializeField] private ParticleSystem _splash;

        [Header("Nổi")]
        [SerializeField, Min(0.01f)] private float _appearTime = 0.25f;
        [SerializeField] private float _bobHeight = 0.006f;
        [SerializeField] private float _swayAngle = 3f;

        [Header("Chìm")]
        [SerializeField, Min(0.05f)] private float _sinkTime = 0.75f;
        [Tooltip("Lá hạ xuống tới độ cao này (mặt đáy nước che dần mép lá)")]
        [SerializeField] private float _sinkDepth = -0.09f;
        [SerializeField] private float _sinkTilt = 16f;
        [SerializeField, Range(0.3f, 1f)] private float _sinkScale = 0.8f;

        [Header("Sóng")]
        [SerializeField, Min(0.05f)] private float _rippleTime = 0.8f;
        [SerializeField] private float _rippleDelay = 0.16f;
        [Tooltip("Cỡ vòng sóng lúc bắt đầu / lúc tan (đơn vị thế giới)")]
        [SerializeField] private Vector2 _rippleSize = new Vector2(0.9f, 2.5f);
        [SerializeField, Range(0f, 1f)] private float _rippleAlpha = 0.75f;
        [Tooltip("Lệch ngẫu nhiên cao độ tiếng ngụp đã chỉnh ở SoundPlayer")]
        [SerializeField] private Vector2 _soundPitch = new Vector2(0.95f, 1.08f);

        private static SoundPlayer _sound;
        private MaterialPropertyBlock _block;
        private Renderer _leafRenderer;
        private Vector3 _home, _scale;
        private Quaternion _rotation;
        private float _age, _sinking = -1f, _seed;
        private Vector3 _tiltAxis = Vector3.right;
        private bool _useWaterEffects = true;

        private void Awake()
        {
            _home = _leaf.localPosition;
            _scale = _leaf.localScale;
            _rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            _seed = Random.Range(0f, 10f);
            _leafRenderer = _leaf.GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            foreach (var r in _ripples) r.gameObject.SetActive(false);
            _leaf.localScale = Vector3.zero;
        }

        /// <summary>Ếch rời lá: chìm xuống rồi tự huỷ. <paramref name="away"/> = hướng ếch đi (mép phía đó chìm trước).</summary>
        public void Sink(Vector3 away, bool useWaterEffects = true)
        {
            if (_sinking >= 0f) return;
            _sinking = 0f;
            _useWaterEffects = useWaterEffects;
            away.y = 0f;
            if (away.sqrMagnitude > 1e-4f) _tiltAxis = Vector3.Cross(Vector3.up, away.normalized);
            if (_useWaterEffects && _splash != null) _splash.Play();
            if (_sound == null) _sound = FindObjectOfType<SoundPlayer>();
            if (_sound != null) _sound.Play(SoundId.PadSink, Random.Range(_soundPitch.x, _soundPitch.y));
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_sinking < 0f)
            {
                var k = Mathf.Clamp01(_age / _appearTime);
                var pop = k < 1f ? 1f + 0.18f * Mathf.Sin(k * Mathf.PI) : 1f;
                var t = Time.time * 2.1f + _seed;
                _leaf.localScale = _scale * (Mathf.SmoothStep(0f, 1f, k) * pop);
                _leaf.localPosition = _home + Vector3.up * (Mathf.Sin(t) * _bobHeight);
                _leaf.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * _swayAngle, 0f) * _rotation;
                return;
            }

            _sinking += Time.deltaTime;
            var s = Mathf.Clamp01(_sinking / _sinkTime);
            // nhún bật lên một nhịp (vừa mất sức nặng) rồi mới ngụp xuống
            var lift = s < 0.18f ? Mathf.Sin(s / 0.18f * Mathf.PI) * 0.05f : 0f;
            var down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.14f, 1f, s));
            var wobble = Mathf.Sin(s * 14f) * (1f - s) * 5f;
            _leaf.localPosition = _home + Vector3.up * (lift + (_sinkDepth - _home.y) * down);
            _leaf.localRotation = Quaternion.AngleAxis(_sinkTilt * Mathf.Sin(down * Mathf.PI * 0.75f) + wobble, _tiltAxis) * _rotation;
            _leaf.localScale = _scale * Mathf.Lerp(1f, _sinkScale, down);
            _leafRenderer.GetPropertyBlock(_block);
            _block.SetFloat(SinkId, down);
            _leafRenderer.SetPropertyBlock(_block);
            if (s >= 1f) _leafRenderer.enabled = false;

            var done = s >= 1f;
            for (var i = 0; _useWaterEffects && i < _ripples.Length; i++)
            {
                var r = _ripples[i];
                var p = (_sinking - 0.08f - i * _rippleDelay) / _rippleTime;
                var live = p > 0f && p < 1f;
                if (r.gameObject.activeSelf != live) r.gameObject.SetActive(live);
                if (p < 1f) done = false;
                if (!live) continue;
                var ease = 1f - (1f - p) * (1f - p);
                r.transform.localScale = Vector3.one * Mathf.Lerp(_rippleSize.x, _rippleSize.y, ease);
                var c = r.color;
                c.a = _rippleAlpha * (1f - p) * Mathf.Clamp01(p * 6f);
                r.color = c;
            }
            if (done) Destroy(gameObject);
        }
    }
}
