using UnityEngine;
using UnityEngine.UI;
using WTF.Core.Grid;
using WTF.Data.Config;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Hiển thị một vật trên bàn (ếch hoặc khối thức ăn). Gắn trên prefab Frog / Food;
    /// renderer cần nhuộm màu, animator, thanh no… kéo trong Inspector.
    /// </summary>
    public sealed class BoardObjectView : MonoBehaviour
    {

        [Tooltip("Renderer nhuộm theo màu level (thân ếch / khối bánh)")]
        [SerializeField] private Renderer[] _tintRenderers;
        [SerializeField] private Animator _animator;
        [Tooltip("Ẩn cả object này khi vật nằm trong hòm (để trống = chỉ tắt các renderer tô màu)")]
        [SerializeField] private GameObject _hideWhenHidden;

        [Tooltip("Điểm miệng thật (vd. ếch). Để trống = tính miệng theo gốc + độ lệch cấu hình trên PotView (như ếch)")]
        [SerializeField] private Transform _mouth;

        private ICreatureMotion _motion;

        /// <summary>Hạt bay vào đây khi ăn.</summary>
        public Transform Mouth => _mouth != null ? _mouth : transform;
        /// <summary>True nếu <see cref="Mouth"/> là điểm miệng thật (không cộng thêm độ lệch của PotView).</summary>
        public bool HasMouthPoint => _mouth != null;

        [Header("Thanh no (chỉ ếch)")]
        [SerializeField] private GameObject _hungerBar;
        [SerializeField] private Image _hungerFill;
        [Tooltip("Vạch BÁO TRƯỚC phần sắp được ăn (nằm dưới fill): hiện ngay lúc chạm khối, không đợi hạt rơi")]
        [SerializeField] private Image _hungerPreview;
        [SerializeField, Range(0f, 1f)] private float _previewWhiten = 0.62f;
        [Tooltip("Đã được đưa ĐỦ phần (chỗ của nó coi như trống): vạch báo trước sáng hơn và nhấp nháy")]
        [SerializeField, Range(0f, 1f)] private float _doneWhiten = 0.82f;
        [SerializeField, Min(0.1f)] private float _donePulseHz = 2.5f;

        private float _previewFullWidth = -1f;
        private bool _hungerDone;

        [Header("Hòm (vật ẩn)")]
        [SerializeField] private Transform _crateAnchor;
        [Tooltip("Hòm vỡ: mảnh gỗ + bụi hiện ra lúc mở (để trống = hòm biến mất không hiệu ứng)")]
        [SerializeField] private GameObject _crateBreak;

        [Header("Bóng tiếp đất")]
        [Tooltip("Bóng tiếp đất (tấm phẳng ngang giữa thân): chỉ dùng khi nằm trên bàn, rời bàn thì tắt")]
        [SerializeField] private GameObject _groundShadow;

        [Header("Nhún lắc khi chạm được (khối có đường ra)")]
        [Tooltip("Phần hình để nhún lắc (không phải gốc — gốc còn dùng cho di chuyển)")]
        [SerializeField] private Transform _wobbleTarget;
        [SerializeField, Range(0f, 0.2f)] private float _wobbleSquash = 0.05f;
        [SerializeField, Range(0f, 15f)] private float _wobbleTilt = 4f;
        [SerializeField, Min(0.1f)] private float _wobbleSpeed = 2.2f;

        [Header("Dây leo (khối chưa có đường ra)")]
        [Tooltip("Dây leo quấn khối bị chặn; có đường thì rút xuống nước (để trống = không dùng)")]
        [SerializeField] private VineBind _vinePrefab;
        [SerializeField] private GameObject _vineFlowerPrefab;
        private VineBind _vine;
        internal bool UseWaterVines { private get; set; } = true;

        /// <summary>Khối chưa có đường ra thì bị dây leo quấn. <paramref name="instant"/>: lúc dựng level.</summary>
        public void SetBound(bool bound, bool instant)
        {
            if (_vinePrefab == null) return;
            if (_vine == null)
            {
                if (!bound) return;
                _vine = Instantiate(_vinePrefab, transform.position, transform.rotation, transform);
                _vine.SetTipDecoration(UseWaterVines, _vineFlowerPrefab);
                if (instant) _vine.SetBound(true, true);
                else _vine.GrowFromWater();
                return;
            }
            _vine.SetBound(bound, instant);
        }

        /// <summary>Khối bắt đầu rời bàn: dây ở lại chỗ cũ và rút nốt xuống nước.</summary>
        public void ReleaseVine()
        {
            if (_vine == null) return;
            _vine.transform.SetParent(transform.parent, true);
            _vine.ReleaseAndDestroy();
            _vine = null;
        }

        private bool _wobble;
        private float _wobblePhase;
        private float _wobbleWeight;
        private Vector3 _wobbleBaseScale;
        private Quaternion _wobbleBaseRot;
        private bool _wobbleBaseSaved;

        /// <summary>Bật/tắt nhún lắc nhẹ (khối đang chạm được).</summary>
        /// <summary>Bật/tắt bóng tiếp đất (rời bàn lên băng chuyền thì tắt, kẻo lộ thành đường kẻ ngang thân khối).</summary>
        public void SetGroundShadow(bool on)
        {
            if (_groundShadow != null) _groundShadow.SetActive(on);
        }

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
            if (_hungerDone && _hungerPreview != null)
            {
                var c = Pale(_doneWhiten);
                c.a *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * _donePulseHz * Mathf.PI));
                _hungerPreview.color = c;
            }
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
        private float _fillFullWidth = -1f;

        public int Id { get; private set; }
        public ObjectKind Kind { get; private set; }
        public int ColorId { get; private set; }
        public Color Tint { get; private set; }
        /// <summary>Đang diễn một chuỗi hành động; hành động kế tiếp của cùng vật phải chờ.</summary>
        public bool Busy { get; set; }

        public void Init(int id, ObjectKind kind, int colorId, Color tint, ColorPalette palette = null)
        {
            Id = id;
            Kind = kind;
            ColorId = colorId;
            Tint = tint;
            name = $"{kind}{colorId}_#{id}";
            // vật liệu "thân" = vật liệu của các phần một-material (tay, chân, gò mắt…); dùng để tìm đúng slot ở mesh nhiều material
            Material body = null;
            foreach (var r in _tintRenderers)
                if (r != null && r.sharedMaterials.Length == 1) { body = r.sharedMaterial; break; }
            foreach (var r in _tintRenderers)
            {
                if (r == null) continue;
                // renderer nhiều material (thân: thân + bụng; dáng há miệng: lòng miệng + thân + lưỡi): chỉ tô slot là vật liệu thân
                var mats = r.sharedMaterials;
                if (mats.Length > 1)
                {
                    var slot = body != null ? System.Array.IndexOf(mats, body) : -1;
                    if (slot < 0) slot = 0;
                    Util.TintMaterials.Apply(r, tint, slot, palette, colorId);
                    continue;
                }
                // vật liệu nhuộm dùng chung theo màu (không dùng property block → giữ SRP Batcher)
                Util.TintMaterials.Apply(r, tint, palette: palette, colorId: colorId);
            }
            if (_hungerFill != null) _hungerFill.color = tint;
            SetHunger(0f, false);
            SetHungerPreview(0f, false);
        }

        /// <summary>Đang nằm trong hòm: không được lộ bất cứ dấu hiệu nào cho biết bên trong là gì.</summary>
        public bool Hidden { get; private set; }

        private GameObject _crown;

        /// <summary>Ếch đội vương miện (được thưởng xu khi ăn no).</summary>
        public bool Crowned => _crown != null;

        /// <summary>Đội vương miện: gắn vào phần hình để nhún theo thân; còn trong hòm thì ẩn cùng thân.</summary>
        public void SetCrown(GameObject prefab)
        {
            if (_crown != null || prefab == null) return;
            var model = transform.Find("Model");
            _crown = Instantiate(prefab, model != null ? model : transform, false);
            _crown.name = "Crown";
        }

        public void SetHidden(bool hidden, GameObject cratePrefab)
        {
            Hidden = hidden;
            if (hidden && _crate == null && cratePrefab != null)
            {
                var anchor = _crateAnchor != null ? _crateAnchor : transform;
                // hòm quay theo prefab, không theo vật bên trong (ếch quay 180° — hòm quay theo là phân biệt được)
                _crate = Instantiate(cratePrefab, anchor.position, cratePrefab.transform.rotation, transform);
            }
            if (!hidden && _crate != null)
            {
                if (_crateBreak != null) Instantiate(_crateBreak, _crate.transform.position, _crate.transform.rotation, transform.parent);
                Destroy(_crate);
                _crate = null;
            }
            foreach (var r in _tintRenderers)
                if (r != null) r.enabled = !hidden;
            if (_hideWhenHidden != null) _hideWhenHidden.SetActive(!hidden);
            // bóng chân của ếch và của khối khác cỡ, khác ảnh: trong hòm thì tắt để hai loại hòm giống hệt nhau
            var shadow = transform.Find("HolderShadow");
            if (shadow != null) shadow.gameObject.SetActive(!hidden);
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

        /// <summary>
        /// Vạch báo trước trên thanh no: tới đâu sau khi ăn hết phần Core đã chia (hiện ngay lúc chạm).
        /// <paramref name="done"/>: đã đủ phần → đổi màu "xong" và nhấp nháy.
        /// </summary>
        public void SetHungerPreview(float fill01, bool done)
        {
            _hungerDone = done;
            if (_hungerPreview == null) return;
            _hungerPreview.color = Pale(done ? _doneWhiten : _previewWhiten);
            if (_hungerPreview.type == Image.Type.Filled)
            {
                _hungerPreview.fillAmount = Mathf.Clamp01(fill01);
                return;
            }
            var rt = _hungerPreview.rectTransform;
            if (_previewFullWidth < 0f) _previewFullWidth = rt.sizeDelta.x;
            rt.sizeDelta = new Vector2(_previewFullWidth * Mathf.Clamp01(fill01), rt.sizeDelta.y);
        }

        private Color Pale(float whiten) => Color.Lerp(Tint, Color.white, whiten);

        /// <summary>Ếch đang ngủ (chưa có đường ra).</summary>
        public bool Asleep { get; private set; }

        /// <summary>Đổi trạng thái ngủ/thức. <paramref name="instant"/>: nhảy thẳng tới trạng thái (lúc dựng level).</summary>
        public void SetAsleep(bool asleep, bool instant, string sleepIdle, string toSleep, string wake, string idle)
        {
            if (Kind != ObjectKind.Frog || asleep == Asleep) return;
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

        /// <summary>Dừng chuyển trạng thái ngủ/thức đang chờ (khi ếch bắt đầu chạy đi).</summary>
        public void CancelPendingAnim()
        {
            if (_wakeRoutine != null) StopCoroutine(_wakeRoutine);
            _wakeRoutine = null;
            Asleep = false;
        }

        public void PlayAnim(string state, float fade = 0.1f)
        {
            if (string.IsNullOrEmpty(state)) return;
            if (_animator != null) { _animator.CrossFadeInFixedTime(state, fade); return; }
            // không có Animator (vd. ếch): diễn bằng code
            _motion ??= GetComponent<ICreatureMotion>();
            _motion?.Play(state, fade);
        }
    }
}
