using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Diễn hoạt con ếch bằng code (không có xương/Animator) theo đúng tên state EventPlayer dùng cho ếch:
    /// đứng thở nhún, ngủ nhắm mắt, LĂN NHƯ BÁNH XE khi "bay", nhún khi nhảy/đáp, nhảy lóc cóc khi chạy,
    /// NGOẠM từng nhát khi ăn (há to + cúi người xuống → ngậm phập, má phồng, ngẩng lên; giữ ngậm tới nhát sau). Chỉ đụng transform con (Model…),
    /// không đụng transform gốc (gốc do EventPlayer di chuyển).
    /// </summary>
    public sealed class FrogMotion : MonoBehaviour, ICreatureMotion
    {
        [Serializable]
        public sealed class States
        {
            public string idle = "Idle 01 (Base)";
            public string lookAround = "Idle 02";
            public string run = "Run";
            public string jumpOff = "JumpOff";
            public string land = "Land";
            public string eat = "Eat";
            public string leap = "Leap";
            public string sleep = "SleepIdle";
            public string toSleep = "RevealToSleep";
            public string wake = "SleepToReveal";
        }

        [Header("Bộ phận")]
        [Tooltip("Object con chứa model (đã ngả về camera) — mọi nhún/lăn diễn trên object này")]
        [SerializeField] private Transform _model;
        [Tooltip("Hiện khi ngủ: mí mắt + đường mí nhắm")]
        [SerializeField] private GameObject[] _eyeLids = Array.Empty<GameObject>();
        [Tooltip("Ẩn khi ngủ: con ngươi + chấm sáng (nhô ra trước mí nên phải tắt hẳn)")]
        [SerializeField] private GameObject[] _openEyeParts = Array.Empty<GameObject>();
        [SerializeField] private Transform[] _cheeks = Array.Empty<Transform>();
        [Tooltip("Dáng HÁ TO (mesh Gape: cả mặt thành hốc miệng) — hiện thay mặt thường khi ăn")]
        [FormerlySerializedAs("_mouthOpen")]
        [SerializeField] private GameObject _gape;
        [Tooltip("Mặt thường (thân, mắt, miệng cười, má…) — ẩn khi há to")]
        [SerializeField] private GameObject[] _closedFace = Array.Empty<GameObject>();

        [Header("Ngả về camera")]
        [Tooltip("Ngả người ra sau (độ) để mặt ngẩng nhìn camera — tính theo hướng camera nên ếch quay mặt hướng nào cũng không bị nghiêng ngang")]
        [SerializeField] private float _leanToCamera = 45f;

        [Header("Cỡ trên bàn chơi")]
        [Tooltip("Cỡ ếch khi còn nằm trên bàn (so với cỡ trên cọc/trong nồi) — nhỏ hơn để các ô cạnh nhau không dính")]
        [SerializeField, Range(0.5f, 1f)] private float _boardScale = 0.85f;
        [Tooltip("Thời gian lớn dần về cỡ thường khi bắt đầu rời bàn")]
        [SerializeField] private float _growTime = 0.25f;

        [Header("Tên state (khớp EventPlayer)")]
        [SerializeField] private States _states = new States();

        [Header("Thở / nhún")]
        [SerializeField] private float _breathAmp = 0.035f;
        [SerializeField] private float _breathHz = 1.3f;
        [SerializeField] private float _sleepBreathAmp = 0.05f;
        [SerializeField] private float _sleepBreathHz = 0.55f;
        [SerializeField] private float _lookYaw = 12f;

        [Header("Lăn như bánh xe (khi bay)")]
        [Tooltip("Tốc độ lăn (độ/giây)")]
        [SerializeField] private float _rollSpeed = 900f;

        [Header("Nhún khi nhảy / đáp")]
        [SerializeField] private float _crouch = 0.22f;
        [Tooltip("Thời gian nén lấy đà (giây)")]
        [SerializeField] private float _windup = 0.08f;
        [Tooltip("Vươn dài khi đang nhảy (tỉ lệ)")]
        [SerializeField] private float _airStretch = 0.15f;
        [SerializeField] private float _landSquash = 0.25f;
        [SerializeField] private float _landTime = 0.35f;

        [Header("Chạy lóc cóc")]
        [SerializeField] private float _hopHz = 6f;
        [SerializeField] private float _hopSquash = 0.12f;

        [Header("Ngoạm (mỗi nhát ăn)")]
        [Tooltip("Thời gian một nhát ngoạm (giây): há + cúi xuống → ngậm → ngẩng lên")]
        [SerializeField] private float _biteTime = 0.3f;
        [Tooltip("Cúi người về phía hạt (độ)")]
        [SerializeField] private float _biteDip = 25f;
        [Tooltip("Ngậm phập lại sau ngần này giây kể từ đầu nhát (lúc cúi sâu nhất); trước đó há to")]
        [SerializeField] private float _shutAt = 0.14f;
        [Tooltip("Bẹp người lúc ngậm: bao lâu / bao nhiêu (tỉ lệ)")]
        [SerializeField] private float _shutHold = 0.1f;
        [SerializeField] private float _biteSquash = 0.1f;
        [Tooltip("Vươn cao khi há (tỉ lệ)")]
        [SerializeField] private float _gapeStretch = 0.08f;
        [Tooltip("Nảy lúc bật há / ngậm (tỉ lệ)")]
        [SerializeField] private float _gapePop = 0.12f;

        [Header("Chóng mặt (bị con khác hất)")]
        [Tooltip("Lắc nghiêng hai bên (độ) / xoay đầu qua lại (độ)")]
        [SerializeField] private float _dizzyTilt = 20f;
        [SerializeField] private float _dizzyYaw = 30f;
        [SerializeField] private float _dizzyHz = 2.4f;

        private float _dizzyLeft;
        private float _dizzyTotal = 1f;

        /// <summary>Đứng lảo đảo trong <paramref name="seconds"/> giây, chồng lên tư thế hiện tại.</summary>
        public void Daze(float seconds)
        {
            _dizzyTotal = Mathf.Max(0.01f, seconds);
            _dizzyLeft = _dizzyTotal;
        }

        [Header("Phồng má nhai")]
        [Tooltip("Sau mỗi nhát ăn, má phồng nhai trong ngần này giây (ăn tiếp thì giữ phồng)")]
        [SerializeField] private float _chewTime = 1.5f;
        [SerializeField] private float _cheekPuff = 0.6f;
        [Tooltip("Thân phình hai bên má khi nhai (tỉ lệ)")]
        [SerializeField] private float _bodyPuff = 0.06f;
        [SerializeField] private float _chewHz = 4f;

        private enum Mode { Idle, LookAround, Sleep, Crouch, Roll, Land, Run }

        private Mode _mode = Mode.Idle;
        private float _modeTime;
        private Vector3 _baseScale;
        private Quaternion _baseRot;
        private Vector3 _basePos;
        private Vector3 _pivot;   // tâm thân (toạ độ gốc, chưa ngả) — lăn/ngả quanh điểm này
        private Camera _cam;
        private float _roll;
        private float _bite = -1f;         // thời gian từ đầu nhát ngoạm (< 0: không ngoạm)
        private float _dip;
        private bool _shut;     // vừa ngậm (đang bẹp người)
        private bool _faceGape;
        private float _chewLeft;
        private MeshFilter _faceSkin;
        private Mesh _restSkin, _eatingSkin;
        private Vector3[] _restVertices, _puffOffsets, _vertices;
        private Vector3[] _restNormals, _fullNormals, _normals;
        private Vector3[] _blushRest, _blushTravel;
        private float _lastPuff;
        private bool _ready;
        private bool _leftBoard;
        private float _size = -1f;
        private bool _gaping;
        private float _gapeTime = 99f;     // thời gian từ lúc bật há / ngậm (cho nảy)

        /// <summary>Đứng yên (ếch xem trước trong ống nhả đồ): vẫn ngả về camera như ếch ngoài bàn, nhưng không thở, không ngó nghiêng.</summary>
        public bool Still { get; set; }

        private void Awake() => Capture();

        private void Capture()
        {
            if (_ready || _model == null) return;
            _baseScale = _model.localScale;
            _baseRot = _model.localRotation;
            _basePos = _model.localPosition;
            var rs = _model.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) if (r.gameObject.activeInHierarchy) b.Encapsulate(r.bounds);
                _pivot = transform.InverseTransformPoint(b.center);
            }
            else _pivot = _basePos;
            _faceSkin = _model.Find("Body")?.GetComponent<MeshFilter>();
            SetLids(false);
            SetMouthOpen(false);
            _ready = true;
        }

        public void Play(string state, float fade)
        {
            Capture();
            // rời bàn (chạy / lấy đà / lăn đi) → lớn dần về cỡ thường; sau đó không quay lại bàn nữa
            if (state == _states.run || state == _states.jumpOff || state == _states.leap) _leftBoard = true;
            if (state == _states.eat)   // ngoạm chồng lên tư thế hiện tại; lần đầu thì bật há to
            {
                SetMouthOpen(true);
                _bite = 0f;
                return;
            }
            if (state == _states.idle) Set(Mode.Idle);
            else if (state == _states.lookAround) Set(Mode.LookAround);
            else if (state == _states.sleep) { SetLids(true); Set(Mode.Sleep); }
            else if (state == _states.toSleep) { SetLids(true); Set(Mode.Sleep); }
            else if (state == _states.wake) { SetLids(false); Set(Mode.Land); }
            else if (state == _states.jumpOff) Set(Mode.Crouch);
            else if (state == _states.leap) Set(Mode.Roll);
            else if (state == _states.land) Set(Mode.Land);
            else if (state == _states.run) Set(Mode.Run);
            if (state != _states.sleep && state != _states.toSleep) SetLids(false);
        }

        private void Set(Mode m)
        {
            _mode = m;
            _modeTime = 0f;
        }

        /// <summary>
        /// Bày mặt ăn mừng: nhắm mắt trái / phải, giấu tròng mắt (để đắp mắt sao, tim…), giấu miệng thường (đắp miệng
        /// khác). Đang há miệng thì ngậm lại để thấy mặt.
        /// </summary>
        public void Face(bool closeLeft, bool closeRight, bool hideEyes, bool hideMouth, bool hideLidLines = false)
        {
            Capture();
            SetMouthOpen(false);
            ShowFace(false); // bật lại mặt thường ngay, rồi mới giấu từng phần
            SetLids(false);
            foreach (var l in _eyeLids)
                if (l != null && (l.name.EndsWith("_L") ? closeLeft : closeRight))
                    l.SetActive(!(hideLidLines && l.name.StartsWith("SleepLine"))); // mảnh đắp tự vẽ nét mắt
            foreach (var e in _openEyeParts)
                if (e != null && (hideEyes || (e.name.EndsWith("_L") ? closeLeft : closeRight))) e.SetActive(false);
            foreach (var part in _closedFace)
                if (part != null && part.name == "Mouth") part.SetActive(!hideMouth);
        }

        private void SetLids(bool closed)
        {
            foreach (var l in _eyeLids) if (l != null) l.SetActive(closed);
            foreach (var e in _openEyeParts) if (e != null) e.SetActive(!closed);
        }

        private void LateUpdate()
        {
            if (_model == null) return;
            Capture();
            var dt = Time.deltaTime;
            _modeTime += dt;
            var t = Time.time;
            var squash = 0f;          // > 0: bẹp xuống, < 0: vươn cao
            var yaw = 0f;
            var lift = 0f;
            switch (_mode)
            {
                case Mode.Idle:
                    squash = _breathAmp * Mathf.Sin(t * _breathHz * Mathf.PI * 2f);
                    break;
                case Mode.LookAround:
                    squash = _breathAmp * Mathf.Sin(t * _breathHz * Mathf.PI * 2f);
                    yaw = _lookYaw * Mathf.Sin(t * 0.9f * Mathf.PI * 2f);
                    break;
                case Mode.Sleep:
                    squash = _sleepBreathAmp * Mathf.Sin(t * _sleepBreathHz * Mathf.PI * 2f);
                    break;
                case Mode.Crouch:
                    // nén lấy đà rồi vươn dài khi bật lên không trung (tới khi có lệnh đáp)
                    squash = _modeTime < _windup
                        ? _crouch * Mathf.Sin(Mathf.Clamp01(_modeTime / _windup) * Mathf.PI * 0.5f)
                        : Mathf.Lerp(_crouch, -_airStretch, Mathf.Clamp01((_modeTime - _windup) / 0.08f));
                    break;
                case Mode.Land:
                {
                    var k = Mathf.Clamp01(_modeTime / Mathf.Max(0.01f, _landTime));
                    squash = _landSquash * Mathf.Exp(-5f * k) * Mathf.Cos(k * Mathf.PI * 3f);
                    if (k >= 1f) Set(Mode.Idle);
                    break;
                }
                case Mode.Run:
                {
                    var ph = _modeTime * _hopHz;
                    squash = _hopSquash * Mathf.Cos(ph * Mathf.PI * 2f);
                    lift = 0.06f * Mathf.Abs(Mathf.Sin(ph * Mathf.PI));
                    break;
                }
            }

            if (Still) { squash = 0f; yaw = 0f; lift = 0f; }   // xem trước trong ống: giữ dáng ngả về camera, không thở / ngó
            UpdateBite(dt);
            if (_shut) squash += _biteSquash * Mathf.Sin(Mathf.Clamp01((_bite - _shutAt) / Mathf.Max(0.01f, _shutHold)) * Mathf.PI);

            // lăn như bánh xe: quay quanh trục ngang của gốc; thôi lăn thì quay nốt về tư thế đứng
            if (_mode == Mode.Roll) _roll += _rollSpeed * dt;
            else if (Mathf.Abs(Mathf.DeltaAngle(0f, _roll)) > 0.5f) _roll = Mathf.MoveTowardsAngle(_roll, 0f, 720f * dt);
            else _roll = 0f;

            var targetSize = _leftBoard ? 1f : _boardScale;
            _size = _size < 0f ? targetSize : Mathf.MoveTowards(_size, targetSize, dt * (1f - _boardScale) / Mathf.Max(0.01f, _growTime));
            // nhai: thân phình hai bên má theo nhịp, nhỏ dần khi hết thời gian nhai
            _chewLeft = Mathf.Max(0f, _chewLeft - dt);
            var chew = Mathf.Clamp01(_chewLeft / Mathf.Max(0.01f, _chewTime * 0.3f)) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * _chewHz * Mathf.PI)));
            var sx = (1f + squash * 0.5f + _bodyPuff * chew) * _size;
            // há to: vươn cao + nảy đàn hồi lúc bật há / ngậm
            _gapeTime += dt;
            var pop = _gapePop * Mathf.Exp(-9f * _gapeTime) * Mathf.Sin(_gapeTime * 30f);
            var stretch = (_gaping ? _gapeStretch : 0f) + (_gaping ? pop : -pop * 0.6f);
            sx *= 1f - stretch * 0.4f;
            var sy = (1f - squash + stretch) * _size;
            _model.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z * sx);
            var wobble = 0f;
            if (_dizzyLeft > 0f)
            {
                _dizzyLeft -= dt;
                var strength = Mathf.Clamp01(_dizzyLeft / _dizzyTotal * 1.6f);
                var phase = (_dizzyTotal - _dizzyLeft) * _dizzyHz * Mathf.PI * 2f;
                wobble = Mathf.Sin(phase) * _dizzyTilt * strength;
                yaw += Mathf.Cos(phase) * _dizzyYaw * strength;
            }
            var spin = Quaternion.AngleAxis(wobble, Vector3.forward) * Quaternion.AngleAxis(_roll + _dip, Vector3.right) * Quaternion.AngleAxis(yaw, Vector3.up);
            // ngả về camera tính trong toạ độ THẾ GIỚI (trục ngang vuông góc hướng nhìn camera), đổi về toạ độ gốc
            var lean = Quaternion.identity;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && Mathf.Abs(_leanToCamera) > 0.01f)
            {
                var toCam = _cam.transform.position - transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 1e-6f)
                {
                    var worldLean = Quaternion.AngleAxis(_leanToCamera, Vector3.Cross(toCam.normalized, Vector3.up));
                    lean = Quaternion.Inverse(transform.rotation) * worldLean * transform.rotation;
                }
            }
            var rot = lean * spin;
            _model.localRotation = rot * _baseRot;
            // xoay quanh tâm thân (không quanh gốc dưới chân) → lăn tròn như bánh xe, ngả không bị trôi khỏi giữa đĩa
            _model.localPosition = _pivot + rot * (_basePos - _pivot) + Vector3.up * lift;

            UpdateCheeks();
        }

        /// <summary>
        /// Một nhát ăn: HÁ TO + cúi người về phía hạt → tới đáy thì NGẬM PHẬP (má phồng, bẹp người) → ngẩng lên, giữ ngậm
        /// (nhai) tới nhát sau thì lại há + cúi.
        /// </summary>
        private void UpdateBite(float dt)
        {
            _dip = 0f;
            _shut = false;
            if (_bite >= 0f)
            {
                _bite += dt;
                var down = Mathf.Max(0.01f, _shutAt);
                var up = Mathf.Max(0.01f, _biteTime - _shutAt);
                if (_bite < _shutAt)
                {
                    _dip = _biteDip * Smooth(_bite / down);
                }
                else
                {
                    if (_gaping) { SetMouthOpen(false); _chewLeft = _chewTime; }   // ngoạm vào: ngậm lại, nhai
                    var recovery = Mathf.Clamp01((_bite - _shutAt) / up);
                    _dip = _biteDip * (1f - Smooth(recovery / 0.42f) - 0.38f * Mathf.Sin(Mathf.PI * recovery));
                    _shut = _bite < _shutAt + _shutHold;
                    if (_bite >= _biteTime) _bite = -1f;
                }
            }
            ShowFace(_gaping);
        }

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        private void ShowFace(bool gape)
        {
            if (_ready && gape == _faceGape) return;
            _faceGape = gape;
            if (_gape != null) _gape.SetActive(gape);
            foreach (var g in _closedFace) if (g != null) g.SetActive(!gape);
        }

        private void SetMouthOpen(bool open)
        {
            if (_ready && open == _gaping) return;
            _gaping = open;
            _gapeTime = _ready ? 0f : 99f;
            if (!_ready) ShowFace(open);
            if (open) _chewLeft = 0f;
        }

        /// <summary>Má phồng khi nhai, nhịp nhàng theo nhai, xẹp dần khi hết thời gian nhai.</summary>
        private void UpdateCheeks()
        {
            var age = _chewTime - _chewLeft;
            var inflate = Smooth(age / 0.055f);
            var release = Smooth(_chewLeft / Mathf.Max(0.01f, _chewTime * 0.65f));
            var beat = 0.94f + 0.06f * Mathf.Cos(age * _chewHz * Mathf.PI * 2f);
            SetCheeks(inflate * release * beat);
        }

        // In Model space the lips face +Z. Fade the bulge before it reaches the eyes,
        // centre of the mouth and back of the head.
        private Vector3 CheekOffset(Vector3 p)
        {
            float x = Mathf.Abs(p.x);
            var region = new Vector3((x - 0.34f) / 0.34f, (p.y - 0.63f) / 0.31f, (p.z - 0.29f) / 0.37f);
            float weight = Smooth(1f - region.sqrMagnitude) * Smooth(x / 0.18f);
            return new Vector3(Mathf.Sign(p.x) * 0.15f, 0.008f, 0.09f) * (weight * _cheekPuff);
        }

        private void PrepareCheeks()
        {
            _restSkin = _faceSkin.sharedMesh;
            _eatingSkin = Instantiate(_restSkin);
            _eatingSkin.MarkDynamic();
            _restVertices = _restSkin.vertices;
            _restNormals = _restSkin.normals;
            _vertices = new Vector3[_restVertices.Length];
            _puffOffsets = new Vector3[_vertices.Length];
            _normals = new Vector3[_vertices.Length];
            var skinToModel = _model.worldToLocalMatrix * _faceSkin.transform.localToWorldMatrix;
            var modelToSkin = skinToModel.inverse;
            for (int i = 0; i < _vertices.Length; i++)
            {
                _puffOffsets[i] = modelToSkin.MultiplyVector(CheekOffset(skinToModel.MultiplyPoint3x4(_restVertices[i])));
                _vertices[i] = _restVertices[i] + _puffOffsets[i];
            }
            _eatingSkin.vertices = _vertices;
            _eatingSkin.RecalculateNormals();
            _fullNormals = _eatingSkin.normals;
            _eatingSkin.RecalculateBounds();
            _blushRest = new Vector3[_cheeks.Length];
            _blushTravel = new Vector3[_cheeks.Length];
            for (int i = 0; i < _cheeks.Length; i++)
            {
                var blush = _cheeks[i];
                if (!blush) continue;
                _blushRest[i] = blush.localPosition;
                var center = blush.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                var offset = CheekOffset(_model.InverseTransformPoint(blush.TransformPoint(center)));
                _blushTravel[i] = blush.parent.InverseTransformVector(_model.TransformVector(offset));
            }
        }

        private void SetCheeks(float puff)
        {
            if (Mathf.Approximately(puff, _lastPuff) || !_faceSkin) return;
            if (!_eatingSkin) PrepareCheeks();
            for (int i = 0; i < _cheeks.Length; i++)
                if (_cheeks[i]) _cheeks[i].localPosition = _blushRest[i] + _blushTravel[i] * puff;

            if (puff > 0f)
            {
                for (int i = 0; i < _vertices.Length; i++)
                {
                    _vertices[i] = _restVertices[i] + _puffOffsets[i] * puff;
                    _normals[i] = Vector3.LerpUnclamped(_restNormals[i], _fullNormals[i], puff);
                }
                _eatingSkin.vertices = _vertices;
                _eatingSkin.normals = _normals;
                if (_faceSkin.sharedMesh != _eatingSkin) _faceSkin.sharedMesh = _eatingSkin;
            }
            else _faceSkin.sharedMesh = _restSkin;
            _lastPuff = puff;
        }

        private void OnDestroy()
        {
            if (_eatingSkin) Destroy(_eatingSkin);
        }
    }
}
