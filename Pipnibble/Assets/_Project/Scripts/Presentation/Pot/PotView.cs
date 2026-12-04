using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WTF.Data.Config;
using WTF.Presentation.Util;

namespace WTF.Presentation.Pot
{
    /// <summary>
    /// Nồi + cọc ngồi + ống dẫn + máy nghiền. Mọi mốc vị trí và collider là đối tượng đặt sẵn trong Scene, số liệu trong Inspector.
    /// Diễn theo video gốc: khối chui vào máy (bộ đếm tăng) → máy nhún → hạt phun thành dòng từ vòi, bay vòng qua miệng nồi
    /// về phía con ếch cùng màu → hạt là vật thể vật lý: rơi, nảy, lăn, lan thành lớp, bị đống khác và thân ếch đẩy dạt.
    /// </summary>
    public sealed class PotView : MonoBehaviour
    {

        [Header("Mốc trong Scene")]
        [Tooltip("Chỗ ếch đứng trên từng cọc (SeatA/B/C → Transform)")]
        [SerializeField] private Transform[] _seatPoints;
        [Tooltip("Chỗ ếch đứng CHỜ trong nồi khi chưa có cọc trống thật (mốc được chiếu xuống đáy nồi)")]
        [SerializeField] private Transform[] _waitSpots = new Transform[0];
        [Tooltip("Ống dẫn từ cửa bàn tới máy (Path A → F)")]
        [SerializeField] private Transform[] _chute;
        [Tooltip("Cửa kính của máy nghiền — khối chui vào đây")]
        [SerializeField] private Transform _grinderWindow;
        [Tooltip("Vòi phun hạt trên nóc máy")]
        [SerializeField] private Transform _spout;
        [Tooltip("Hai con lăn trong cửa kính (grinderPiece trên, grinderPiece2 dưới) — quay khi nghiền")]
        [SerializeField] private Transform[] _grinderParts;
        [Header("Hiệu ứng máy nghiền")]
        [Tooltip("Vụn + bụi văng ra ở cửa máy trong lúc nghiền (tô màu khối)")]
        [SerializeField] private ParticleSystem _grindCrumbs;
        [Tooltip("Vỏ máy phập phồng khi nghiền (vỏ + núm…); con lăn KHÔNG nằm trong này, giữ nguyên")]
        [SerializeField] private Transform[] _grinderBody = new Transform[0];
        [SerializeField, Range(0f, 0.2f)] private float _bodyPulse = 0.05f;
        [SerializeField, Min(1f)] private float _bodyPulseHz = 11f;
        [Tooltip("Tâm đáy nồi")]
        [SerializeField] private Transform _potCenter;
        [Tooltip("Gốc collider đáy + thành nồi; trục up = trục của nồi (nồi gốc nghiêng 30°)")]
        [SerializeField] private Transform _physicsRoot;
        [SerializeField] private Transform _leaveTarget;
        [Header("Hạt dính & hút vào miệng")]
        [Tooltip("Lực kéo hạt về cụm hạt cùng màu ở gần (0 = tắt)")]
        [SerializeField, Min(0f)] private float _cohesion = 14f;
        [SerializeField, Min(0.1f)] private float _cohesionRadius = 0.42f;
        [Tooltip("Hãm vận tốc lệch so với hàng xóm (cụm trôi cùng nhau)")]
        [SerializeField, Min(0f)] private float _cohesionDamping = 4f;
        [Tooltip("Miệng ếch: lệch theo hướng mặt / theo trục nồi so với gốc ếch")]
        [SerializeField] private float _mouthForward = 0.32f;
        [SerializeField] private float _mouthHeight = 0.32f;
        [Tooltip("Thời gian một hạt bị hút vào miệng")]
        [SerializeField] private Vector2 _suckTime = new Vector2(0.16f, 0.28f);
        [Tooltip("Hạt xa miệng hơn 1 đơn vị thì vào miệng trễ ngần này giây (hàng hạt nối đuôi)")]
        [SerializeField, Min(0f)] private float _suckDelayPerUnit = 0.35f;
        [Tooltip("Lệch ngẫu nhiên thêm cho mỗi hạt")]
        [SerializeField, Min(0f)] private float _suckStagger = 0.09f;
        [Tooltip("Mỗi nhát ngoạm kéo nhẹ các hạt cùng màu quanh miệng về phía miệng (bán kính, lực)")]
        [SerializeField, Min(0f)] private float _bitePullRadius = 0.7f;
        [SerializeField, Min(0f)] private float _bitePullImpulse = 0.9f;

        [Header("Hạt bị ếch đẩy")]
        [Tooltip("Tốc độ lăn tối đa của hạt trên đáy (ếch lấn vào thì hạt chỉ dạt ra vừa phải)")]
        [SerializeField, Min(0.1f)] private float _maxRollSpeed = 1.2f;
        [Tooltip("Tốc độ bật lên tối đa theo trục nồi")]
        [SerializeField, Min(0f)] private float _maxPopSpeed = 0.5f;

        [Tooltip("Bán kính trong của nồi: hạt vượt quá (hoặc lọt dưới đáy) thì được đặt lại vào trong")]
        [SerializeField, Min(0.5f)] private float _containRadius = 2.45f;
        [Tooltip("Viền trong của nồi không tròn (để trống = nồi tròn theo bán kính trên)")]
        [SerializeField] private PotShape _shape;
        [Tooltip("Có viền: chỗ hạt rơi và chỗ ếch đứng cách viền ít nhất ngần này")]
        [SerializeField, Min(0f)] private float _shapeStandMargin = 0.4f;
        [Tooltip("Khoảng cách giữa các khối xếp hàng chờ trên băng chuyền")]
        [SerializeField, Min(0.1f)] private float _queueSpacing = 0.95f;
        [Tooltip("Kiểu khối bị nghiền: cắn dần từ đầu tới đuôi, đàn hồi theo răng cưa con lăn")]
        [SerializeField] private GrindDeformer.Style _grind = new GrindDeformer.Style();
        [Tooltip("Độ dày khối khi nằm trên băng chuyền (nhân với chiều cao gốc). Điểm _chute là tâm khối ở độ dày này.")]
        [SerializeField, Range(0.4f, 1f)] private float _chuteThickness = 0.8f;
        [Tooltip("Khối đầu hàng đứng lùi khỏi cuối băng chuyền ngần này (không ép vào khối đang nằm trong máy nghiền)")]
        [SerializeField, Min(0f)] private float _queueFrontGap = 0.35f;

        [Header("Máy nghiền")]
        [Tooltip("Thời gian khối trượt từ cuối ống vào cửa kính")]
        [SerializeField, Min(0f)] private float _enterTime = 0.15f;
        [Tooltip("Cỡ khối khi nằm trong cửa kính (so với cỡ trên bàn)")]
        [SerializeField, Range(0.1f, 1f)] private float _blockScaleInWindow = 0.7f;
        [Tooltip("Tốc độ quay con lăn (độ/giây)")]
        [SerializeField] private float _rollerSpeed = 720f;
        [Tooltip("Dịch thêm khối khi vào cửa máy, theo trục của khối: x = ngang, y = lên, z = vào trong (đơn vị thế giới). 0 = đúng tâm khe 2 con lăn")]
        [SerializeField] private Vector3 _grindOffset;
        [Tooltip("Xoay thêm khối khi vào cửa máy (độ, theo trục của khối: x = chúi/ngửa, y = quay quanh trục đứng, z = nghiêng). 0 = giữ tư thế trên băng chuyền")]
        [SerializeField] private Vector3 _grindRotation;
        [Tooltip("Trong lúc nghiền khối còn tiến thẳng vào trong máy thêm ngần này (đơn vị thế giới)")]
        [SerializeField] private float _grindPull = 0.2f;
        [Tooltip("Nhịp tiến vào: 1 = đều từ đầu tới hết hạt, lớn hơn = chậm lúc đầu, nhanh dần về cuối, nhỏ hơn 1 = nhanh lúc đầu")]
        [SerializeField, Range(0.3f, 4f)] private float _grindPullEase = 1.4f;
        [Tooltip("Khối bắt đầu bị ép ngay khi trượt vào cửa: tiến độ nghiền đạt ngần này lúc tới cửa (tránh góc khối đâm xuyên vỏ máy)")]
        [SerializeField, Range(0f, 0.5f)] private float _enterProgress = 0.22f;
        [Tooltip("Khối rung nhẹ giữa 2 con lăn khi bị nghiền")]
        [SerializeField, Min(0f)] private float _grindShake = 0.008f;
        [Tooltip("Trục quay con lăn trong toạ độ của con lăn (trục dài của mesh)")]
        [SerializeField] private Vector3 _rollerAxis = Vector3.forward;

        [Header("Hạt (vật lý)")]
        [Tooltip("Prefab hạt có Rigidbody + Collider + SeedBody")]
        [SerializeField] private SeedBody _seedPrefab;
        [SerializeField, Min(1)] private int _piecesPerUnit = 22;
        [Tooltip("Khoảng cách giữa 2 hạt liên tiếp trong dòng phun (giây)")]
        [SerializeField, Min(0f)] private float _streamInterval = 0.02f;
        [Tooltip("Độ cao miệng nồi so với tâm đáy (dọc trục nồi) — quỹ đạo hạt luôn vượt qua mức này")]
        [SerializeField, Min(0f)] private float _rimHeight = 0.4f;
        [Tooltip("Đỉnh cung hạt bay cao hơn max(vòi, miệng nồi) bao nhiêu")]
        [SerializeField, Min(0.1f)] private float _arcHeight = 1.1f;
        [Tooltip("Dao động ngẫu nhiên độ cao đỉnh cung (dòng phun toả ra)")]
        [SerializeField, Range(0f, 1f)] private float _arcJitter = 0.2f;
        [Tooltip("Gia tốc rơi theo trục nồi")]
        [SerializeField, Min(0.1f)] private float _gravity = 16f;
        [Tooltip("Hạt bắn ra lệch khỏi miệng vòi tối đa bao xa")]
        [SerializeField, Min(0f)] private float _spoutSpread = 0.06f;
        [Tooltip("Độ toả của chỗ hạt rơi quanh điểm nhắm")]
        [SerializeField, Min(0f)] private float _aimSpread = 0.4f;
        [Tooltip("Điểm nhắm không vượt quá bán kính này (tính từ tâm đáy nồi)")]
        [SerializeField, Min(0.1f)] private float _aimRadius = 1.7f;
        [Tooltip("Tỉ lệ vận tốc giữ lại lúc chạm đáy (hạt lăn/lan ra theo đà)")]
        [SerializeField, Range(0f, 1f)] private float _landingKeep = 0.22f;
        [SerializeField] private Transform _seedContainer;

        [Header("Bộ đếm n/6 (đếm theo khối: 1 khối = 1, dù bên trong một khối là 2 phần hạt)")]
        [SerializeField] private TMP_Text _counter;

        [Header("Bộ đếm chỗ ếch (đang dùng / tổng)")]
        [Tooltip("Chữ trên biển chỗ ếch. Ếch đã đủ phần không tính → cộng lại chỗ ngay lúc chạm")]
        [SerializeField] private TMP_Text _seatCounter;
        [SerializeField] private string _seatFormat = "{0}/{1}";
        [Tooltip("Màu nháy khi hết chỗ mà vẫn chạm ếch")]
        [SerializeField] private Color _seatFullColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField, Min(0.05f)] private float _seatFlashTime = 0.6f;
        [Tooltip("Phần nảy khi nháy (biển hoặc chữ)")]
        [SerializeField] private Transform _seatPopTarget;

        private Color _seatBaseColor;
        private bool _seatColorSaved;
        private Vector3 _seatPopBase;
        private Coroutine _seatFlash;

        private readonly List<SeedBody> _seeds = new List<SeedBody>();
        [SerializeField] private Material _tongueMaterial;
        private int _capacity = 12;
        private int _shownUnits;
        private int _unitsPerBlock = 1;

        public int SeatCount => _seatPoints.Length;
        public int WaitSpotCount => _waitSpots.Length;
        /// <summary>Chỗ chờ thứ i trên mép nồi (thiếu thì dùng chỗ cuối, không có thì dùng cọc giữa).</summary>
        public Transform WaitSpot(int i) =>
            _waitSpots.Length > 0 ? _waitSpots[Mathf.Clamp(i, 0, _waitSpots.Length - 1)] : SeatPoint(_seatPoints.Length / 2);
        public Transform SeatPoint(int i) => _seatPoints[Mathf.Clamp(i, 0, _seatPoints.Length - 1)];
        public IReadOnlyList<Transform> Chute => _chute;
        public Vector3 Center => _potCenter.position;

        /// <summary>Điểm màn hình của bộ đếm n/6 (hướng dẫn chỉ vào); false = chưa có bộ đếm.</summary>
        public bool CounterScreenPoint(Camera cam, out Vector2 screen)
        {
            screen = default;
            if (_counter == null) return false;
            var canvas = _counter.canvas;
            var overlay = canvas != null && canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
            var c = overlay ? null : (canvas != null && canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : cam);
            screen = RectTransformUtility.WorldToScreenPoint(c, _counter.transform.position);
            return true;
        }
        public Vector3 Up => _physicsRoot != null ? _physicsRoot.up : Vector3.up;
        public Vector3 LeavePoint => _leaveTarget.position;
        public Vector3 GrinderWindow => (_grinderWindow != null ? _grinderWindow : _chute[_chute.Length - 1]).position;
        private Vector3 SpoutPoint => (_spout != null ? _spout : _chute[_chute.Length - 1]).position;
        private Transform SeedParent => _seedContainer != null ? _seedContainer : transform;

        // ---------------------------------------------------------------- bộ đếm (theo hình ảnh)
        /// <param name="capacity">sức chứa tính theo phần hạt (luật Core)</param>
        /// <param name="unitsPerBlock">số phần hạt của một khối — bộ đếm hiện theo khối</param>
        public void ResetPot(int capacity, int unitsPerBlock = 1)
        {
            _unitsPerBlock = Mathf.Max(1, unitsPerBlock);
            StopAllCoroutines();
            foreach (var s in _seeds) if (s) Destroy(s.gameObject);
            _seeds.Clear();
            _grinderBusy = false;
            _queue.Clear();
            _nextChuteEntry = 0f;
            _capacity = capacity;
            _shownUnits = 0;
            RefreshCounter();
            if (_seatColorSaved)
            {
                _seatCounter.color = _seatBaseColor;
                if (_seatPopTarget != null) _seatPopTarget.localScale = _seatPopBase;
            }
            _seatFlash = null;
        }

        /// <summary>Hồi sinh: dọn sạch hạt trong nồi, bộ đếm về 0 (không đụng ếch / băng chuyền).</summary>
        public void ClearSeeds()
        {
            foreach (var s in _seeds) if (s) Destroy(s.gameObject);
            _seeds.Clear();
            _shownUnits = 0;
            RefreshCounter();
        }

        /// <summary>Khối đã vào máy: bộ đếm tăng ngay (như bản gốc), hạt phun ra sau.</summary>
        public void CountIn(int units) => ChangeShown(units);

        private void ChangeShown(int delta)
        {
            _shownUnits = Mathf.Max(0, _shownUnits + delta);
            RefreshCounter();
        }

        private void RefreshCounter()
        {
            // khối ếch mới ăn dở vẫn tính là 1 khối cho tới khi hết hẳn
            if (_counter != null) _counter.text = $"{(_shownUnits + _unitsPerBlock - 1) / _unitsPerBlock}/{_capacity / _unitsPerBlock}";
        }

        // ---------------------------------------------------------------- bộ đếm chỗ ếch
        public void SetSeats(int used, int total)
        {
            if (_seatCounter != null) _seatCounter.text = string.Format(_seatFormat, used, total);
        }

        /// <summary>Hết chỗ mà vẫn chạm ếch: chữ nháy đỏ + biển nảy.</summary>
        public void FlashSeatsFull()
        {
            if (_seatCounter == null) return;
            if (!_seatColorSaved)
            {
                _seatBaseColor = _seatCounter.color;
                _seatPopBase = _seatPopTarget != null ? _seatPopTarget.localScale : Vector3.one;
                _seatColorSaved = true;
            }
            if (_seatFlash != null) StopCoroutine(_seatFlash);
            _seatFlash = StartCoroutine(SeatFlash());
        }

        private System.Collections.IEnumerator SeatFlash()
        {
            for (var t = 0f; t < _seatFlashTime; t += Time.deltaTime)
            {
                var k = t / _seatFlashTime;
                var blink = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f));
                _seatCounter.color = Color.Lerp(_seatBaseColor, _seatFullColor, blink);
                if (_seatPopTarget != null) _seatPopTarget.localScale = _seatPopBase * (1f + 0.15f * Mathf.Sin(k * Mathf.PI) * (1f - k));
                yield return null;
            }
            _seatCounter.color = _seatBaseColor;
            if (_seatPopTarget != null) _seatPopTarget.localScale = _seatPopBase;
            _seatFlash = null;
        }

        // ---------------------------------------------------------------- giữ hạt trong nồi
        /// <summary>
        /// Chốt an toàn: hạt đã rơi xuống nồi mà lọt xuyên đáy / ra ngoài thành (ếch đè mạnh lên đống) thì đặt lại lên mặt đáy.
        /// </summary>
        private void FixedUpdate()
        {
            var up = Up;
            ApplyCohesion();
            for (var i = 0; i < _seeds.Count; i++)
            {
                var s = _seeds[i];
                if (s == null || !s.Landed || s.Taken) continue;
                LimitScatter(s, up);
                var d = s.transform.position - Center;
                var h = Vector3.Dot(d, up);
                var flat = d - up * h;
                var r = flat.magnitude;
                if (Shaped)
                {
                    if (h > -0.35f && InShape(Center + flat, 0f)) continue;
                    flat = IntoShape(Center + flat, 0.2f) - Center;
                }
                else
                {
                    if (h > -0.35f && r < _containRadius) continue;
                    if (r > _containRadius - 0.2f) flat = flat.normalized * (_containRadius - 0.3f);
                }
                s.transform.position = Center + flat + up * 0.1f;
                s.Body.velocity = Vector3.zero;
                s.Body.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>
        /// Ếch nhảy / xoay người lấn vào đống hạt thì physics đẩy hạt ra — chỉ cho hạt dạt ra vừa phải:
        /// giới hạn tốc độ lăn trên đáy và tốc độ bật lên theo trục nồi.
        /// </summary>
        private void LimitScatter(SeedBody s, Vector3 up)
        {
            var b = s.Body;
            if (b.isKinematic || b.IsSleeping()) return;
            var v = b.velocity;
            var vUp = Vector3.Dot(v, up);
            var vFlat = v - up * vUp;
            var changed = false;
            if (vFlat.sqrMagnitude > _maxRollSpeed * _maxRollSpeed) { vFlat = vFlat.normalized * _maxRollSpeed; changed = true; }
            if (vUp > _maxPopSpeed) { vUp = _maxPopSpeed; changed = true; }
            if (changed) b.velocity = vFlat + up * vUp;
        }

        /// <summary>
        /// Hạt cùng màu hơi "dính" vào nhau như hạt dẻo: hạt đang lăn bị kéo nhẹ về tâm các hạt cùng màu ở gần
        /// và bị hãm bớt vận tốc tương đối → dồn thành cụm, không tơi rời như bi.
        /// Chỉ xử lý hạt còn đang chuyển động (hạt đã nằm yên thì bỏ qua cho nhẹ).
        /// </summary>
        private void ApplyCohesion()
        {
            if (_cohesion <= 0f) return;
            var r2 = _cohesionRadius * _cohesionRadius;
            for (var i = 0; i < _seeds.Count; i++)
            {
                var a = _seeds[i];
                if (a == null || !a.Landed || a.Taken || a.Body.isKinematic || a.Body.IsSleeping()) continue;
                var pa = a.transform.position;
                var sum = Vector3.zero;
                var vel = Vector3.zero;
                var n = 0;
                for (var j = 0; j < _seeds.Count; j++)
                {
                    var b = _seeds[j];
                    if (b == null || b == a || b.ColorId != a.ColorId || !b.Landed || b.Taken) continue;
                    var d = b.transform.position - pa;
                    if (d.sqrMagnitude > r2) continue;
                    sum += d;
                    vel += b.Body.velocity;
                    n++;
                }
                if (n == 0) continue;
                a.Body.AddForce(sum / n * _cohesion, ForceMode.Acceleration);
                // hãm vận tốc tương đối với hàng xóm → cả cụm trôi cùng nhau như dính
                a.Body.AddForce((vel / n - a.Body.velocity) * _cohesionDamping, ForceMode.Acceleration);
            }
        }

        // ---------------------------------------------------------------- hình học nồi
        private bool Shaped => _shape != null && _shape.IsValid;

        private Vector2 ShapePoint(Vector3 world)
        {
            var local = _shape.transform.InverseTransformPoint(world);
            return new Vector2(local.x, local.z);
        }

        private bool InShape(Vector3 world, float margin) => _shape.Contains(ShapePoint(world), margin);

        /// <summary>Kéo một điểm trên mặt đáy vào trong viền nồi (giữ nguyên độ cao dọc trục).</summary>
        private Vector3 IntoShape(Vector3 world, float margin)
        {
            var local = _shape.transform.InverseTransformPoint(world);
            var p = _shape.Clamp(new Vector2(local.x, local.z), margin);
            return _shape.transform.TransformPoint(new Vector3(p.x, local.y, p.y));
        }

        /// <summary>Chiếu một điểm xuống mặt phẳng đáy nồi và giới hạn trong bán kính <paramref name="maxRadius"/>.</summary>
        public Vector3 OnFloor(Vector3 p, float maxRadius)
        {
            var up = Up;
            var flat = p - Center;
            flat -= up * Vector3.Dot(flat, up);
            if (flat.magnitude > maxRadius) flat = flat.normalized * maxRadius;
            return Shaped ? IntoShape(Center + flat, _shapeStandMargin) : Center + flat;
        }

        private Vector3 RandomOnFloor(float radius)
        {
            var up = Up;
            var side = Vector3.Cross(up, Vector3.right).sqrMagnitude > 1e-4f ? Vector3.Cross(up, Vector3.right).normalized : Vector3.forward;
            var other = Vector3.Cross(up, side);
            var c = Random.insideUnitCircle * radius;
            return side * c.x + other * c.y;
        }

        // ---------------------------------------------------------------- máy nghiền
        private bool _grinderBusy;

        /// <summary>Máy chỉ nghiền 1 khối mỗi lần (như bản gốc): khối sau đợi ở cuối ống tới khi dòng phun trước xong.</summary>
        public IEnumerator AcquireGrinder()
        {
            while (_grinderBusy) yield return null;
            _grinderBusy = true;
        }

        public void ReleaseGrinder() => _grinderBusy = false;

        /// <summary>Khối trượt từ cuối ống vào cửa kính của máy (chưa nghiền — bị ép trong lúc phun).</summary>
        // ---------------------------------------------------------------- hàng chờ trên băng chuyền
        // Như bản gốc: khối đầu đứng chờ ngay trước cửa máy nghiền, khối sau xếp nối đuôi xuống dưới băng chuyền,
        // cách nhau một khoảng _queueSpacing; máy rảnh thì khối đầu chui vào và cả hàng nhích lên một chỗ.
        private readonly List<Transform> _queue = new List<Transform>();

        public bool GrinderBusy => _grinderBusy;

        private float _nextChuteEntry;

        /// <summary>Đợi tới lượt lên băng chuyền: hai khối liền nhau lên cách nhau đúng một khoảng _queueSpacing.</summary>
        public IEnumerator WaitChuteEntry(float speed)
        {
            while (Time.time < _nextChuteEntry) yield return null;
            _nextChuteEntry = Time.time + _queueSpacing / Mathf.Max(0.01f, speed);
        }

        /// <summary>Khối vào băng chuyền: xếp cuối hàng.</summary>
        public void JoinQueue(Transform block) { if (!_queue.Contains(block)) _queue.Add(block); }
        public void LeaveQueue(Transform block) => _queue.Remove(block);

        /// <summary>Vị trí trong hàng (0 = khối đầu, đứng sát cửa máy nghiền).</summary>
        public int QueueIndex(Transform block)
        {
            _queue.RemoveAll(b => b == null);
            return _queue.IndexOf(block);
        }

        /// <summary>Tổng chiều dài băng chuyền (tính từ điểm đầu tới điểm cuối của _chute).</summary>
        public float ChuteLength
        {
            get
            {
                var len = 0f;
                for (var i = 1; i < _chute.Length; i++) len += Vector3.Distance(_chute[i - 1].position, _chute[i].position);
                return len;
            }
        }

        /// <summary>Chỗ đứng của khối thứ <paramref name="index"/> trong hàng, tính bằng quãng đường từ đầu băng chuyền.</summary>
        public float SlotDistance(int index) => Mathf.Max(0f, ChuteLength - _queueFrontGap - Mathf.Max(0, index) * _queueSpacing);

        /// <summary>
        /// Tư thế khối ở quãng <paramref name="d"/> trên băng chuyền: vị trí và hướng nội suy giữa các điểm _chute.
        /// Mỗi điểm trong scene là TÂM khối nằm trên mặt đường (trục up vuông góc mặt đường, forward theo chiều đi)
        /// → khối nằm úp sát mặt đường, nghiêng theo dốc và theo khúc cua, không cắm vào đường.
        /// </summary>
        public void ChutePose(float d, out Vector3 position, out Quaternion rotation)
        {
            var acc = 0f;
            for (var i = 1; i < _chute.Length; i++)
            {
                var a = _chute[i - 1];
                var b = _chute[i];
                var len = Vector3.Distance(a.position, b.position);
                if (d <= acc + len || i == _chute.Length - 1)
                {
                    var k = len < 1e-5f ? 1f : Mathf.Clamp01((d - acc) / len);
                    position = Vector3.Lerp(a.position, b.position, k);
                    rotation = Quaternion.Slerp(a.rotation, b.rotation, k);
                    return;
                }
                acc += len;
            }
            position = _chute[_chute.Length - 1].position;
            rotation = _chute[_chute.Length - 1].rotation;
        }

        /// <summary>Trượt khối trên băng chuyền từ quãng <paramref name="from"/> tới <paramref name="to"/>.</summary>
        public IEnumerator MoveOnChute(Transform block, float from, float to, float speed)
        {
            var dur = Mathf.Abs(to - from) / Mathf.Max(0.01f, speed);
            yield return Tween.Run(dur, k =>
            {
                if (!block) return;
                ChutePose(Mathf.Lerp(from, to, k), out var p, out var r);
                block.position = p;
                block.rotation = r;
            }, t => t);
        }

        /// <summary>Từ mép bàn lên đầu băng chuyền (xoay dần về tư thế mặt đường).</summary>
        public IEnumerator EnterChute(Transform block, float speed)
        {
            var from = block.position;
            var fromRot = block.rotation;
            var s0 = block.localScale;
            var s1 = new Vector3(s0.x, s0.y * _chuteThickness, s0.z); // trên băng chuyền khối dẹt bớt cho vừa miệng máy nghiền
            ChutePose(0f, out var to, out var toRot);
            var dur = Vector3.Distance(from, to) / Mathf.Max(0.01f, speed);
            yield return Tween.Run(dur, k =>
            {
                if (!block) return;
                block.position = Vector3.Lerp(from, to, k);
                block.rotation = Quaternion.Slerp(fromRot, toRot, k);
                block.localScale = Vector3.Lerp(s0, s1, k);
            }, t => t);
        }

        private GrindDeformer _grinding;

        /// <summary>Tâm khe giữa 2 con lăn (điểm giữa cửa máy); chưa gán con lăn thì dùng cửa kính.</summary>
        private Vector3 GrinderGap
        {
            get
            {
                var sum = Vector3.zero;
                var n = 0;
                if (_grinderParts != null)
                    foreach (var part in _grinderParts) if (part != null) { sum += part.position; n++; }
                return n > 0 ? sum / n : GrinderWindow;
            }
        }

        /// <summary>
        /// Khối từ đầu hàng trượt vào cửa máy nghiền, GIỮ NGUYÊN tư thế như các khối trên băng chuyền (đáy song song
        /// mặt đường, mặt vuông phía trước đi vào trước) rồi bị con lăn cắn dần từ mặt trước tới đuôi (GrindDeformer).
        /// </summary>
        public IEnumerator EnterGrinder(Transform block)
        {
            var from = block.position;
            _grinding = null;
            var fromRot = block.rotation;
            var s = block.localScale;
            // mặc định KHÔNG xoay khối khi vào máy (đoạn cuối băng chuyền đã song song 2 con lăn); _grindRotation để chỉnh tay
            var rot = fromRot * Quaternion.Euler(_grindRotation);
            var mf = DrawnMesh(block);
            var target = GrindPosition(block, mf, rot, block.lossyScale * _blockScaleInWindow);
            var deformer = AttachDeformer(mf, rot);
            yield return Tween.Run(_enterTime, k =>
            {
                if (!block) return;
                block.position = Vector3.Lerp(from, target, k);
                block.rotation = Quaternion.Slerp(fromRot, rot, k);
                block.localScale = s * Mathf.Lerp(1f, _blockScaleInWindow, k);
                if (deformer != null) deformer.Progress = _enterProgress * k * k;
            }, Tween.EaseOutQuad);
            if (!block) yield break;
            _grinding = deformer;
        }

        /// <summary>
        /// Quãng khối đã bị kéo vào trong ở tiến độ <paramref name="p"/> (0..1 của đoạn nghiền = thời gian phun hết hạt):
        /// đi thẳng vào mặt cửa máy (vuông góc với trục con lăn), khuất hẳn đúng lúc hạt cuối rời máy.
        /// </summary>
        private Vector3 GrindPull(float p)
        {
            var k = Mathf.Pow(Mathf.Clamp01(p), _grindPullEase);
            return GrinderInward * (_grindPull * k);
        }

        /// <summary>Hướng từ ngoài vào trong máy, nằm ngang so với cửa (tính từ trục con lăn; chưa gán thì theo cửa kính).</summary>
        private Vector3 GrinderInward
        {
            get
            {
                var forward = _grinderWindow != null ? _grinderWindow.forward : Vector3.forward;
                if (_grinderParts == null || _grinderParts.Length == 0 || _grinderParts[0] == null) return forward;
                var up = _grinderWindow != null ? _grinderWindow.up : Up;
                var inward = Vector3.Cross(_grinderParts[0].TransformDirection(_rollerAxis), up).normalized;
                return Vector3.Dot(inward, forward) >= 0f ? inward : -inward;
            }
        }

        /// <summary>Mesh đang được VẼ của khối (gốc prefab có MeshFilter không renderer).</summary>
        private static MeshFilter DrawnMesh(Transform block)
        {
            foreach (var f in block.GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>();
                if (r != null && r.enabled && f.sharedMesh != null) return f;
            }
            return null;
        }

        /// <summary>Vị trí gốc khối để TÂM hình nằm giữa khe 2 con lăn (cộng _grindOffset).</summary>
        private Vector3 GrindPosition(Transform block, MeshFilter mf, Quaternion rot, Vector3 worldScale)
        {
            var center = mf != null
                ? block.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center))
                : Vector3.zero;
            return GrinderGap - rot * Vector3.Scale(center, worldScale) + rot * _grindOffset;
        }

        private GrindDeformer AttachDeformer(MeshFilter mf, Quaternion rot)
        {
            if (mf == null) return null;
            // trục ngang của CHÍNH khối sau khi xoay, đầu nhọn của lát về phía phải cửa (vào trong máy, như video gốc)
            var across = rot * Vector3.right;
            if (_grinderWindow != null && Vector3.Dot(across, _grinderWindow.right) < 0f) across = -across;
            return GrindDeformer.Attach(mf, across, rot * Vector3.up, _grind);
        }

        // ---------------------------------------------------------------- xem trước để chỉnh tay (cửa sổ WTF/Grinder Tuner)
        /// <summary>Đặt một khối thử đứng trong cửa máy theo số hiện tại; <paramref name="baseScale"/> = cỡ khối trên bàn.</summary>
        public GrindDeformer PreviewInGrinder(Transform block, Vector3 baseScale)
        {
            var chuteScale = new Vector3(baseScale.x, baseScale.y * _chuteThickness, baseScale.z);
            block.localScale = chuteScale;
            block.rotation = PreviewRotation();
            var deformer = AttachDeformer(DrawnMesh(block), block.rotation);
            PreviewPlace(block, chuteScale);
            return deformer;
        }

        /// <summary>Cập nhật vị trí / cỡ khối thử theo số đang chỉnh (đổi góc xoay thì tạo lại khối).</summary>
        public void PreviewPlace(Transform block, Vector3 chuteScale, float progress = 0f)
        {
            var rot = PreviewRotation();
            var scale = chuteScale * _blockScaleInWindow;
            block.localScale = scale;
            block.rotation = rot;
            block.position = GrindPosition(block, DrawnMesh(block), rot, block.lossyScale)
                             + GrindPull(Mathf.InverseLerp(_enterProgress, 1f, progress));
        }

        private Quaternion PreviewRotation()
        {
            ChutePose(SlotDistance(0), out _, out var chute);
            return chute * Quaternion.Euler(_grindRotation);
        }

        /// <summary>Điểm khối đầu hàng đứng chờ trước cửa máy (để thử cả đoạn trượt vào).</summary>
        public void PreviewChuteHead(out Vector3 position, out Quaternion rotation) => ChutePose(SlotDistance(0), out position, out rotation);

        /// <summary>Cỡ khối khi nằm trên băng chuyền.</summary>
        public Vector3 ChuteScale(Vector3 baseScale) => new Vector3(baseScale.x, baseScale.y * _chuteThickness, baseScale.z);

        /// <summary>
        /// Tiến độ nghiền chạy theo thời gian (mượt từng khung hình), không theo từng hạt phun.
        /// Khối KHÔNG đứng yên: bị con lăn kéo dần vào trong máy theo chiều sâu (qua khe, khuất sau con lăn)
        /// trong lúc bị ép bẹp — nhìn từ ngoài là khối bị nuốt dần, không phải bị thu nhỏ.
        /// </summary>
        private IEnumerator RunGrind(GrindDeformer d, Transform block, float duration, Color tint)
        {
            var start = block != null ? block.position : Vector3.zero;
            GrindStarted?.Invoke();
            // vụn cùng màu khối văng ra ở cửa máy suốt lúc nghiền
            ParticleSystem crumbs = null;
            if (_grindCrumbs != null && _grinderWindow != null)
            {
                crumbs = Instantiate(_grindCrumbs, _grinderWindow.position, Quaternion.LookRotation(-GrinderInward + Up * 0.6f, Up), transform);
                foreach (var ps in crumbs.GetComponentsInChildren<ParticleSystem>())
                {
                    if (ps.name.Contains("Dust") || ps.name.Contains("Water")) continue; // bụi, nước giữ màu riêng
                    var main = ps.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(tint, Color.Lerp(tint, Color.white, 0.35f));
                }
                crumbs.Play(true);
            }
            // vỏ máy phập phồng quanh tâm chung (các phần cùng to ra, không tách rời nhau)
            var bodyScale = new Vector3[_grinderBody.Length];
            var bodyPos = new Vector3[_grinderBody.Length];
            var pivot = Vector3.zero;
            var parts = 0;
            for (var i = 0; i < _grinderBody.Length; i++)
            {
                var b = _grinderBody[i];
                if (b == null) continue;
                bodyScale[i] = b.localScale;
                bodyPos[i] = b.position;
                var rend = b.GetComponent<Renderer>();
                pivot += rend != null ? rend.bounds.center : b.position;
                parts++;
            }
            if (parts > 0) pivot /= parts;
            var nextTick = 0f;
            var from = d != null ? d.Progress : 0f; // đã ép một phần lúc trượt vào cửa
            for (var t = 0f; t < duration && d != null; t += Time.deltaTime)
            {
                var p = t / duration;
                d.Progress = Mathf.Lerp(from, 1f, p);
                if (t >= nextTick) { nextTick = t + _grindTickInterval; GrindTick?.Invoke(); }
                if (block != null) block.position = start + GrindPull(p) + Random.insideUnitSphere * _grindShake * Mathf.Sin(p * Mathf.PI);
                // máy phập phồng như đang nhai, mạnh lúc đầu rồi dịu dần
                var beat = Mathf.Abs(Mathf.Sin(t * _bodyPulseHz * Mathf.PI)) * Mathf.Lerp(1f, 0.4f, p);
                var squash = new Vector3(1f + _bodyPulse * beat, 1f - _bodyPulse * 0.7f * beat, 1f + _bodyPulse * beat);
                for (var i = 0; i < _grinderBody.Length; i++)
                {
                    var b = _grinderBody[i];
                    if (b == null) continue;
                    b.localScale = Vector3.Scale(bodyScale[i], squash);
                    b.position = pivot + Vector3.Scale(bodyPos[i] - pivot, squash);
                }
                yield return null;
            }
            if (d != null) d.Progress = 1f;
            for (var i = 0; i < _grinderBody.Length; i++)
                if (_grinderBody[i] != null) { _grinderBody[i].localScale = bodyScale[i]; _grinderBody[i].position = bodyPos[i]; }
            if (crumbs != null)
            {
                crumbs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(crumbs.gameObject, 1.5f);
            }
        }

        /// <summary>Con lăn quay LIÊN TỤC như bản gốc (cả lúc máy rảnh).</summary>
        private void Update() => SpinRollers(Time.deltaTime);

        private float[] _rollerDir;

        /// <summary>
        /// Hai con lăn quay ngược chiều nhau quanh trục dài, chiều quay chọn sao cho mặt con lăn ở khe giữa
        /// cùng kéo vào trong máy (như đang nuốt khối).
        /// </summary>
        private void SpinRollers(float dt)
        {
            if (_grinderParts == null || _grinderParts.Length == 0) return;
            if (_rollerDir == null || _rollerDir.Length != _grinderParts.Length) _rollerDir = RollerDirections();
            for (var i = 0; i < _grinderParts.Length; i++)
            {
                var r = _grinderParts[i];
                if (r == null) continue;
                r.Rotate(_rollerAxis, _rollerDir[i] * _rollerSpeed * dt, Space.Self);
            }
        }

        private float[] RollerDirections()
        {
            var dirs = new float[_grinderParts.Length];
            var gap = Vector3.zero;
            var n = 0;
            foreach (var r in _grinderParts) if (r != null) { gap += r.position; n++; }
            if (n > 0) gap /= n;
            var inward = _grinderWindow != null ? _grinderWindow.forward : Vector3.forward; // vào trong máy, xa camera
            for (var i = 0; i < _grinderParts.Length; i++)
            {
                var r = _grinderParts[i];
                if (r == null) { dirs[i] = 1f; continue; }
                var axis = r.TransformDirection(_rollerAxis);
                var toGap = gap - r.position;
                // xoay dương quanh trục: điểm ở khe dịch theo cross(axis, toGap)
                dirs[i] = Vector3.Dot(Vector3.Cross(axis, toGap), inward) >= 0f ? 1f : -1f;
            }
            return dirs;
        }

        // ---------------------------------------------------------------- phun hạt (vật lý)
        /// <summary>
        /// Khối nằm trong cửa kính bị ép dẹt dần trong lúc hạt phun ra từ lỗ vòi trên nóc máy thành một dòng,
        /// bay gần như thẳng lên rồi uốn về phía <paramref name="aim"/> (chỗ con ếch cùng màu).
        /// Mỗi hạt bay theo quỹ đạo tính sẵn, chạm đáy thì giao cho vật lý (nảy/lăn/lan).
        /// </summary>
        public IEnumerator Spray(int colorId, Color tint, int units, Vector3 aim, Transform block = null, ColorPalette palette = null)
        {
            var up = Up;
            var g = -up * _gravity;
            var center = OnFloor(aim, _aimRadius);
            var count = units * _piecesPerUnit;
            SprayStarted?.Invoke();
            var blockScale = block != null ? block.localScale : Vector3.one;
            var blockPos = block != null ? block.position : Vector3.zero;
            var grinding = block != null && _grinding != null && _grinding.transform.IsChildOf(block) ? _grinding : null;
            // khối đi vào máy tới hết đúng bằng thời gian phun hết hạt ra khỏi lỗ vòi
            if (grinding != null) StartCoroutine(RunGrind(grinding, block, Mathf.Max(0.1f, count * _streamInterval), tint));
            // hạt ra theo ĐỒNG HỒ (khung hình chậm thì nhả bù nhiều hạt một khung) → phun xong đúng count × _streamInterval,
            // khớp thời gian nghiền: khối khuất hẳn cùng lúc hạt cuối rời máy
            var elapsed = 0f;
            for (var i = 0; i < count; i++)
            {
                while (_streamInterval > 0f && elapsed < i * _streamInterval) { yield return null; elapsed += Time.deltaTime; }
                // khối bị con lăn cắn dần từ đầu tới đuôi theo tiến độ phun (GrindDeformer), rung nhẹ giữa 2 hàng con lăn
                var k = (i + 1f) / count;
                if (block != null)
                {
                    if (grinding == null)
                    {
                        block.localScale = new Vector3(blockScale.x * (1f + 0.3f * k), blockScale.y * Mathf.Lerp(1f, 0.12f, k), blockScale.z * (1f + 0.15f * k));
                        block.position = blockPos + Random.insideUnitSphere * 0.01f;
                    }
                }

                var start = SpoutPoint + Random.insideUnitSphere * _spoutSpread;
                var target = OnFloor(center + RandomOnFloor(_aimSpread), _aimRadius + _aimSpread) + up * 0.15f;
                // Quỹ đạo theo độ cao đỉnh (dọc trục nồi): đỉnh luôn cao hơn miệng nồi → hạt không xuyên thành nồi
                var h0 = Vector3.Dot(start - Center, up);
                var h1 = Vector3.Dot(target - Center, up);
                var apex = Mathf.Max(h0, _rimHeight) + _arcHeight * Random.Range(1f - _arcJitter, 1f + _arcJitter);
                var vUp = Mathf.Sqrt(2f * _gravity * (apex - h0));
                var t = vUp / _gravity + Mathf.Sqrt(2f * (apex - h1) / _gravity);
                var flat = target - start;
                flat -= up * Vector3.Dot(flat, up);
                var v0 = flat / t + up * vUp;

                var seed = Instantiate(_seedPrefab, start, Random.rotation, SeedParent);
                seed.ColorId = colorId;
                seed.OnLanded = RaiseSeedLanded;
                seed.Gravity = g;
                // vật liệu nhuộm dùng chung theo màu: hàng trăm hạt cùng màu vẫn gộp chung SRP Batcher
                foreach (var r in seed.TintRenderers)
                    Util.TintMaterials.Apply(r, tint, palette: palette, colorId: colorId);
                StartCoroutine(seed.Fly(start, v0, t, _landingKeep));
                _seeds.Add(seed);
            }
            while (elapsed < count * _streamInterval) { yield return null; elapsed += Time.deltaTime; }
            if (block != null) Destroy(block.gameObject);
            _grinderBusy = false; // dòng phun xong → khối kế tiếp được vào máy
        }

        // ---------------------------------------------------------------- sự kiện âm thanh (EventPlayer phát)
        /// <summary>Bắt đầu phun một mẻ hạt.</summary>
        public event System.Action SprayStarted;

        /// <summary>Khối bắt đầu bị con lăn cắn.</summary>
        public event System.Action GrindStarted;
        /// <summary>Máy đang nghiền: nhịp đều mỗi <c>_grindTickInterval</c> giây.</summary>
        public event System.Action GrindTick;
        /// <summary>Một hạt vừa chạm đáy.</summary>
        public event System.Action SeedLanded;

        [Tooltip("Khoảng cách giữa 2 tiếng răng nghiền (giây)")]
        [SerializeField, Min(0.03f)] private float _grindTickInterval = 0.09f;

        private void RaiseSeedLanded() => SeedLanded?.Invoke();

        /// <summary>Đã có hạt màu này nằm trên đáy nồi (chưa bị ăn) chưa.</summary>
        public bool HasLandedSeeds(int colorId)
        {
            foreach (var s in _seeds) if (s != null && s.ColorId == colorId && s.Landed && !s.Taken) return true;
            return false;
        }

        private List<SeedBody> Available(int colorId)
        {
            _seeds.RemoveAll(s => s == null);
            var list = new List<SeedBody>();
            foreach (var s in _seeds) if (s.ColorId == colorId && s.Landed && !s.Taken) list.Add(s);
            return list;
        }

        public int PiecesPerUnit => _piecesPerUnit;

        /// <summary>
        /// Chỗ trống trong nồi cho một đống hạt mới màu <paramref name="colorId"/>: nếu đã có hạt màu này thì dồn vào đống đó,
        /// không thì chọn điểm xa các hạt màu khác nhất (mỗi màu một đống riêng như bản gốc).
        /// </summary>
        public Vector3 FreeSpot(int colorId)
        {
            _seeds.RemoveAll(x => x == null);
            Vector3 sum = Vector3.zero; var mine = 0;
            foreach (var s in _seeds) if (s.ColorId == colorId && s.Landed && !s.Taken) { sum += s.transform.position; mine++; }
            if (mine > 0) return OnFloor(sum / mine, _aimRadius);
            var best = Center; var bestScore = float.MinValue;
            for (var i = 0; i < 24; i++)
            {
                var p = OnFloor(Center + RandomOnFloor(_aimRadius), _aimRadius);
                var near = float.MaxValue;
                foreach (var s in _seeds)
                    if (s.ColorId != colorId && s.Landed && !s.Taken) near = Mathf.Min(near, (s.transform.position - p).sqrMagnitude);
                var score = near == float.MaxValue ? -(p - Center).sqrMagnitude : near;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        /// <summary>Hạt màu này đã nằm trên đáy, gần <paramref name="p"/> nhất (null nếu chưa có).</summary>
        public SeedBody NearestLanded(int colorId, Vector3 p)
        {
            SeedBody best = null;
            var bestD = float.MaxValue;
            foreach (var s in _seeds)
            {
                if (s == null || s.ColorId != colorId || !s.Landed || s.Taken) continue;
                var d = (s.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>
        /// Chỗ hạt màu này DÀY nhất gần <paramref name="from"/>: hạt có nhiều hàng xóm cùng màu nhất trong bán kính
        /// <paramref name="radius"/>, trừ điểm theo khoảng cách. Ếch ngoạm vào đây để mỗi nhát hút được cả cụm,
        /// không đi nhặt từng hạt lẻ rơi vãi. <paramref name="count"/> = số hạt trong cụm đó.
        /// <paramref name="allowed"/>: bỏ qua cụm ở chỗ không cho phép (vd. con khác đang đứng đó).
        /// </summary>
        public SeedBody DensestLanded(int colorId, Vector3 from, float radius, float distancePenalty, out int count,
            System.Predicate<Vector3> allowed = null)
        {
            var list = Available(colorId);
            count = 0;
            if (list.Count == 0) return null;
            var up = Up;
            var r2 = radius * radius;
            SeedBody best = null;
            var bestScore = float.MinValue;
            foreach (var a in list)
            {
                var pa = a.transform.position;
                if (allowed != null && !allowed(pa)) continue;
                var n = 0;
                foreach (var b in list)
                {
                    var d = b.transform.position - pa;
                    d -= up * Vector3.Dot(d, up);
                    if (d.sqrMagnitude <= r2) n++;
                }
                var f = pa - from;
                f -= up * Vector3.Dot(f, up);
                var score = n - f.magnitude * distancePenalty;
                if (score > bestScore) { bestScore = score; best = a; count = n; }
            }
            return best;
        }

        // ---------------------------------------------------------------- ếch ăn
        /// <summary>
        /// Một nhát ngoạm: hút tối đa <paramref name="max"/> hạt màu này nằm trong bán kính <paramref name="radius"/> quanh miệng
        /// (gần nhất trước, không vượt <paramref name="limit"/>). Trả về số hạt đã lấy.
        /// </summary>
        public int Bite(int colorId, Vector3 mouthPos, float radius, int max, Transform mouth, int limit, bool exactMouth = false, System.Action onImpact = null)
        {
            var list = Available(colorId);
            list.Sort((x, y) => (x.transform.position - mouthPos).sqrMagnitude.CompareTo((y.transform.position - mouthPos).sqrMagnitude));
            var got = 0;
            var r2 = radius * radius;
            foreach (var s in list)
            {
                if (got >= max || got >= limit) break;
                var d = s.transform.position - mouthPos;
                d -= Up * Vector3.Dot(d, Up);
                if (got > 0 && d.sqrMagnitude > r2) break; // hạt đầu tiên luôn lấy (mục tiêu đã nhắm)
                s.Take();
                // hút nối đuôi như qua ống hút: hạt gần miệng vào trước, hạt xa trễ theo khoảng cách (như bản gốc)
                bool lead = got == 0;
                float delay = lead ? 0f : Mathf.Min(0.07f, got * _suckStagger + d.magnitude * _suckDelayPerUnit);
                StartCoroutine(Swallow(s.transform, mouth, delay, exactMouth, lead, lead ? onImpact : null));
                got++;
            }
            if (got > 0 && mouth) PullTowards(colorId, mouth.position);
            return got;
        }

        /// <summary>Nhát ngoạm làm các hạt cùng màu quanh miệng bị kéo nhích về phía miệng (cảm giác hút).</summary>
        private void PullTowards(int colorId, Vector3 mouthPos)
        {
            if (_bitePullImpulse <= 0f) return;
            var r2 = _bitePullRadius * _bitePullRadius;
            foreach (var s in _seeds)
            {
                if (s == null || s.ColorId != colorId || !s.Landed || s.Taken) continue;
                var d = mouthPos - s.transform.position;
                d -= Up * Vector3.Dot(d, Up);
                var m2 = d.sqrMagnitude;
                if (m2 > r2 || m2 < 1e-4f) continue;
                var k = 1f - Mathf.Sqrt(m2) / _bitePullRadius;
                s.Body.WakeUp();
                s.Body.AddForce(d.normalized * (_bitePullImpulse * k) + Up * (0.1f * k), ForceMode.VelocityChange);
            }
        }

        /// <summary>Bộ đếm giảm khi ếch ăn hết 1 đơn vị hạt (hiện theo khối, nên 2 đơn vị mới giảm 1).</summary>
        public void CountEaten(int units) => ChangeShown(-units);

        /// <summary>
        /// Hạt bị hút vào miệng: nhích nhẹ lên, rồi lao nhanh dần về miệng (tăng tốc), giữ nguyên cỡ phần lớn quãng đường,
        /// tới gần miệng thì bị kéo dài theo hướng hút và teo nhanh mất hút — như bị "húp" vào thật.
        /// </summary>
        private LineRenderer Tongue(Transform mouth)
        {
            if (!_tongueMaterial || !mouth) return null;
            var existing = mouth.Find("BiteTongue");
            if (existing) return existing.GetComponent<LineRenderer>();
            var root = new GameObject("BiteTongue");
            root.transform.SetParent(mouth, false);
            var line = root.AddComponent<LineRenderer>();
            line.sharedMaterial = _tongueMaterial;
            line.positionCount = 2;
            line.startWidth = 0.075f;
            line.endWidth = 0.045f;
            line.numCapVertices = 3;
            return line;
        }

        private IEnumerator Swallow(Transform piece, Transform mouth, float delay, bool exactMouth, bool lead, System.Action onImpact)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (!piece) yield break;
            var from = piece.position;
            var s0 = piece.localScale;
            var dur = Random.Range(_suckTime.x, _suckTime.y);
            var tongue = lead && exactMouth ? Tongue(mouth) : null;
            if (tongue) tongue.enabled = true;
            var lift = Up * Random.Range(0f, 0.04f);              // trượt sát mặt đáy, gần như không nhấc lên
            var swirl = Random.Range(0.12f, 0.28f) * (Random.value < 0.5f ? -1f : 1f);   // lượn cong xoáy vào miệng
            yield return Tween.Run(dur, k =>
            {
                if (!piece || !mouth) return;
                var target = exactMouth ? mouth.position : mouth.position + mouth.forward * _mouthForward + Up * _mouthHeight;
                var pull = Mathf.Clamp01((k - 0.30f) / 0.70f);
                var e = pull * pull;                                       // tăng tốc dần về miệng
                var p = Vector3.Lerp(from, target, e) + lift * Mathf.Sin(k * Mathf.PI);
                var side = Vector3.Cross(Up, target - from);
                if (side.sqrMagnitude > 1e-6f) p += side.normalized * (swirl * Mathf.Sin(e * Mathf.PI) * (1f - e));
                piece.position = p;
                if (tongue)
                {
                    tongue.SetPosition(0, target);
                    tongue.SetPosition(1, Vector3.Lerp(target, p, Mathf.Clamp01(k / 0.19f)));
                }
                var shrink = Mathf.Lerp(1f, 0.08f, Mathf.InverseLerp(0.80f, 1f, k)); // giữ cỡ, tới miệng mới teo nhanh
                var stretch = 1f + 0.85f * e;                          // hơi kéo dài theo hướng hút
                var dir = target - p;
                if (dir.sqrMagnitude > 1e-6f) piece.rotation = Quaternion.LookRotation(dir);
                piece.localScale = new Vector3(s0.x * shrink / Mathf.Sqrt(stretch), s0.y * shrink / Mathf.Sqrt(stretch), s0.z * shrink * stretch);
            }, t => t);
            if (tongue) tongue.enabled = false;
            if (piece && mouth) onImpact?.Invoke();
            if (piece)
            {
                _seeds.Remove(piece.GetComponent<SeedBody>());
                Destroy(piece.gameObject);
            }
        }
    }
}
