using UnityEngine;
using UnityEngine.UI;
using WTF.Core.Grid;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Hiển thị một vật trên bàn (chim hoặc khối thức ăn). Gắn trên prefab variant của CubicBird / FoodPrefab gốc;
    /// renderer cần nhuộm màu, animator, thanh no… kéo trong Inspector.
    /// </summary>
    public sealed class BoardObjectView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Renderer nhuộm theo màu level (thân chim / khối bánh)")]
        [SerializeField] private Renderer[] _tintRenderers;
        [SerializeField] private Animator _animator;

        [Header("Thanh no (chỉ chim)")]
        [SerializeField] private GameObject _hungerBar;
        [SerializeField] private Image _hungerFill;

        [Header("Hòm (vật ẩn)")]
        [SerializeField] private Transform _crateAnchor;

        [Header("Nhún lắc khi chạm được (khối có đường ra)")]
        [Tooltip("Phần hình để nhún lắc (không phải gốc — gốc còn dùng cho di chuyển)")]
        [SerializeField] private Transform _wobbleTarget;
        [SerializeField, Range(0f, 0.2f)] private float _wobbleSquash = 0.05f;
        [SerializeField, Range(0f, 15f)] private float _wobbleTilt = 4f;
        [SerializeField, Min(0.1f)] private float _wobbleSpeed = 2.2f;

        private bool _wobble;
        private float _wobblePhase;
        private float _wobbleWeight;
        private Vector3 _wobbleBaseScale;
        private Quaternion _wobbleBaseRot;
        private bool _wobbleBaseSaved;

        /// <summary>Bật/tắt nhún lắc nhẹ (khối đang chạm được).</summary>
        public void SetWobble(bool on)
        {
            if (_wobbleTarget == null) return;
            if (!_wobbleBaseSaved)
            {
                _wobbleBaseScale = _wobbleTarget.localScale;
                _wobbleBaseRot = _wobbleTarget.localRotation;
                _wobbleBaseSaved = true;
                _wobblePhase = Random.value * 10f;
            }
            _wobble = on;
        }

        private void Update()
        {
            if (_wobbleTarget == null || !_wobbleBaseSaved) return;
            var on = _wobble && !Busy;
            _wobbleWeight = Mathf.MoveTowards(_wobbleWeight, on ? 1f : 0f, Time.deltaTime * 4f);
            if (_wobbleWeight <= 0f && !on) return;
            _wobblePhase += Time.deltaTime * _wobbleSpeed * Mathf.PI * 2f;
            var squash = Mathf.Sin(_wobblePhase) * _wobbleSquash * _wobbleWeight;
            var tilt = Mathf.Sin(_wobblePhase * 0.5f + 1.3f) * _wobbleTilt * _wobbleWeight;
            _wobbleTarget.localScale = new Vector3(_wobbleBaseScale.x * (1f - squash * 0.5f), _wobbleBaseScale.y * (1f + squash), _wobbleBaseScale.z * (1f - squash * 0.5f));
            _wobbleTarget.localRotation = _wobbleBaseRot * Quaternion.Euler(0f, 0f, tilt);
        }

        private GameObject _crate;
        private MaterialPropertyBlock _mpb;
        private float _fillFullWidth = -1f;

        public int Id { get; private set; }
        public ObjectKind Kind { get; private set; }
        public int ColorId { get; private set; }
        public Color Tint { get; private set; }
        /// <summary>Đang diễn một chuỗi hành động; hành động kế tiếp của cùng vật phải chờ.</summary>
        public bool Busy { get; set; }

        public void Init(int id, ObjectKind kind, int colorId, Color tint)
        {
            Id = id;
            Kind = kind;
            ColorId = colorId;
            Tint = tint;
            name = $"{kind}{colorId}_#{id}";
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in _tintRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, tint);
                r.SetPropertyBlock(_mpb);
            }
            if (_hungerFill != null) _hungerFill.color = tint;
            SetHunger(0f, false);
        }

        public void SetHidden(bool hidden, GameObject cratePrefab)
        {
            if (hidden && _crate == null && cratePrefab != null)
            {
                var anchor = _crateAnchor != null ? _crateAnchor : transform;
                _crate = Instantiate(cratePrefab, anchor.position, anchor.rotation, transform);
            }
            if (!hidden && _crate != null)
            {
                Destroy(_crate);
                _crate = null;
            }
            foreach (var r in _tintRenderers)
                if (r != null) r.enabled = !hidden;
        }

        public void SetHunger(float fill01, bool visible)
        {
            if (_hungerBar != null) _hungerBar.SetActive(visible);
            if (_hungerFill == null) return;
            if (_hungerFill.type == Image.Type.Filled)
            {
                _hungerFill.fillAmount = Mathf.Clamp01(fill01);
                return;
            }
            var rt = _hungerFill.rectTransform;
            if (_fillFullWidth < 0f) _fillFullWidth = rt.sizeDelta.x;
            rt.sizeDelta = new Vector2(_fillFullWidth * Mathf.Clamp01(fill01), rt.sizeDelta.y);
        }

        /// <summary>Chim đang ngủ (chưa có đường ra).</summary>
        public bool Asleep { get; private set; }

        /// <summary>Đổi trạng thái ngủ/thức. <paramref name="instant"/>: nhảy thẳng tới trạng thái (lúc dựng level).</summary>
        public void SetAsleep(bool asleep, bool instant, string sleepIdle, string toSleep, string wake, string idle)
        {
            if (Kind != ObjectKind.Bird || asleep == Asleep) return;
            Asleep = asleep;
            if (instant) { PlayAnim(asleep ? sleepIdle : idle, 0f); return; }
            PlayAnim(asleep ? toSleep : wake);
            if (_wakeRoutine != null) StopCoroutine(_wakeRoutine);
            _wakeRoutine = StartCoroutine(After(asleep ? 0.8f : 1.1f, asleep ? sleepIdle : idle));
        }

        private Coroutine _wakeRoutine;

        private System.Collections.IEnumerator After(float seconds, string state)
        {
            yield return new WaitForSeconds(seconds);
            if (!Busy) PlayAnim(state);
            _wakeRoutine = null;
        }

        /// <summary>Dừng chuyển trạng thái ngủ/thức đang chờ (khi chim bắt đầu chạy đi).</summary>
        public void CancelPendingAnim()
        {
            if (_wakeRoutine != null) StopCoroutine(_wakeRoutine);
            _wakeRoutine = null;
            Asleep = false;
        }

        public void PlayAnim(string state, float fade = 0.1f)
        {
            if (_animator != null && !string.IsNullOrEmpty(state)) _animator.CrossFadeInFixedTime(state, fade);
        }
    }
}
