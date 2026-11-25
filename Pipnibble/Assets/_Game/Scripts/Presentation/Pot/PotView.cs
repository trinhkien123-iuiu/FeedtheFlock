using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WTF.Presentation.Util;

namespace WTF.Presentation.Pot
{
    /// <summary>
    /// Nồi + cọc đậu + ống dẫn + máy nghiền. Mọi mốc vị trí và collider là đối tượng đặt sẵn trong Scene, số liệu trong Inspector.
    /// Diễn theo video gốc: khối chui vào máy (bộ đếm tăng) → máy nhún → hạt phun thành dòng từ vòi, bay vòng qua miệng nồi
    /// về phía con chim cùng màu → hạt là vật thể vật lý: rơi, nảy, lăn, lan thành lớp, bị đống khác và thân chim đẩy dạt.
    /// </summary>
    public sealed class PotView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Mốc trong Scene")]
        [Tooltip("Chỗ chim đứng trên từng cọc (BirdSlotA/B/C → Transform)")]
        [SerializeField] private Transform[] _perches;
        [Tooltip("Ống dẫn từ cửa bàn tới máy (Path A → F)")]
        [SerializeField] private Transform[] _chute;
        [Tooltip("Cửa kính của máy nghiền — khối chui vào đây")]
        [SerializeField] private Transform _grinderWindow;
        [Tooltip("Vòi phun hạt trên nóc máy")]
        [SerializeField] private Transform _spout;
        [Tooltip("Hai con lăn trong cửa kính (grinderPiece trên, grinderPiece2 dưới) — quay khi nghiền")]
        [SerializeField] private Transform[] _grinderParts;
        [Tooltip("Tâm đáy nồi")]
        [SerializeField] private Transform _potCenter;
        [Tooltip("Gốc collider đáy + thành nồi; trục up = trục của nồi (nồi gốc nghiêng 30°)")]
        [SerializeField] private Transform _physicsRoot;
        [SerializeField] private Transform _flyAwayTarget;
        [Header("Hạt dính & hút vào mỏ")]
        [Tooltip("Lực kéo hạt về cụm hạt cùng màu ở gần (0 = tắt)")]
        [SerializeField, Min(0f)] private float _cohesion = 14f;
        [SerializeField, Min(0.1f)] private float _cohesionRadius = 0.42f;
        [Tooltip("Hãm vận tốc lệch so với hàng xóm (cụm trôi cùng nhau)")]
        [SerializeField, Min(0f)] private float _cohesionDamping = 4f;
        [Tooltip("Miệng chim: lệch theo hướng mặt / theo trục nồi so với gốc chim")]
        [SerializeField] private float _mouthForward = 0.32f;
        [SerializeField] private float _mouthHeight = 0.32f;
        [Tooltip("Thời gian một hạt bị hút vào mỏ")]
        [SerializeField] private Vector2 _suckTime = new Vector2(0.16f, 0.28f);
        [Tooltip("Hạt xa mỏ hơn 1 đơn vị thì vào miệng trễ ngần này giây (hàng hạt nối đuôi)")]
        [SerializeField, Min(0f)] private float _suckDelayPerUnit = 0.35f;
        [Tooltip("Lệch ngẫu nhiên thêm cho mỗi hạt")]
        [SerializeField, Min(0f)] private float _suckStagger = 0.09f;
        [Tooltip("Mỗi nhát mổ kéo nhẹ các hạt cùng màu quanh mỏ về phía mỏ (bán kính, lực)")]
        [SerializeField, Min(0f)] private float _peckPullRadius = 0.7f;
        [SerializeField, Min(0f)] private float _peckPullImpulse = 0.9f;

        [Header("Hạt bị chim đẩy")]
        [Tooltip("Tốc độ lăn tối đa của hạt trên đáy (chim lấn vào thì hạt chỉ dạt ra vừa phải)")]
        [SerializeField, Min(0.1f)] private float _maxRollSpeed = 1.2f;
        [Tooltip("Tốc độ bật lên tối đa theo trục nồi")]
        [SerializeField, Min(0f)] private float _maxPopSpeed = 0.5f;

        [Tooltip("Bán kính trong của nồi: hạt vượt quá (hoặc lọt dưới đáy) thì được đặt lại vào trong")]
        [SerializeField, Min(0.5f)] private float _containRadius = 2.45f;
        [Tooltip("Khoảng cách giữa các khối xếp hàng chờ trên băng chuyền")]
        [SerializeField, Min(0.1f)] private float _queueSpacing = 0.95f;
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
        [Tooltip("Đỉnh cung bay cao hơn max(vòi, miệng nồi) bao nhiêu")]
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

        [Header("Bộ đếm n/12")]
        [SerializeField] private TMP_Text _counter;

        private readonly List<SeedBody> _seeds = new List<SeedBody>();
        private MaterialPropertyBlock _mpb;
        private int _capacity = 12;
        private int _shownUnits;

        public int PerchCount => _perches.Length;
        public Transform Perch(int i) => _perches[Mathf.Clamp(i, 0, _perches.Length - 1)];
        public IReadOnlyList<Transform> Chute => _chute;
        public Vector3 Center => _potCenter.position;
        public Vector3 Up => _physicsRoot != null ? _physicsRoot.up : Vector3.up;
        public Vector3 FlyAwayPoint => _flyAwayTarget.position;
        public Vector3 GrinderWindow => (_grinderWindow != null ? _grinderWindow : _chute[_chute.Length - 1]).position;
        private Vector3 SpoutPoint => (_spout != null ? _spout : _chute[_chute.Length - 1]).position;
        private Transform SeedParent => _seedContainer != null ? _seedContainer : transform;

        // ---------------------------------------------------------------- bộ đếm (theo hình ảnh)
        public void ResetPot(int capacity)
        {
            StopAllCoroutines();
            foreach (var s in _seeds) if (s) Destroy(s.gameObject);
            _seeds.Clear();
            _grinderBusy = false;
            _queue.Clear();
            _nextChuteEntry = 0f;
            _capacity = capacity;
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
            if (_counter != null) _counter.text = $"{_shownUnits}/{_capacity}";
        }

        // ---------------------------------------------------------------- giữ hạt trong nồi
        /// <summary>
        /// Chốt an toàn: hạt đã rơi xuống nồi mà lọt xuyên đáy / ra ngoài thành (chim đè mạnh lên đống) thì đặt lại lên mặt đáy.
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
                if (h > -0.35f && r < _containRadius) continue;
                if (r > _containRadius - 0.2f) flat = flat.normalized * (_containRadius - 0.3f);
                s.transform.position = Center + flat + up * 0.1f;
                s.Body.velocity = Vector3.zero;
                s.Body.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>
        /// Chim nhảy / xoay người lấn vào đống hạt thì physics đẩy hạt ra — chỉ cho hạt dạt ra vừa phải:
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
        /// <summary>Chiếu một điểm xuống mặt phẳng đáy nồi và giới hạn trong bán kính <paramref name="maxRadius"/>.</summary>
        public Vector3 OnFloor(Vector3 p, float maxRadius)
        {
            var up = Up;
            var flat = p - Center;
            flat -= up * Vector3.Dot(flat, up);
            if (flat.magnitude > maxRadius) flat = flat.normalized * maxRadius;
            return Center + flat;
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

        public IEnumerator EnterGrinder(Transform block)
        {
            var from = block.position;
            var fromRot = block.rotation;
            var s = block.localScale;
            var toRot = _grinderWindow != null ? _grinderWindow.rotation : fromRot;
            yield return Tween.Run(_enterTime, k =>
            {
                if (!block) return;
                block.position = Vector3.Lerp(from, GrinderWindow, k);
                block.rotation = Quaternion.Slerp(fromRot, toRot, k);
                block.localScale = s * Mathf.Lerp(1f, _blockScaleInWindow, k);
                SpinRollers(Time.deltaTime);
            }, Tween.EaseOutQuad);
        }

        /// <summary>Hai con lăn quay ngược chiều nhau quanh trục dài của chúng (như video gốc).</summary>
        private void SpinRollers(float dt)
        {
            if (_grinderParts == null) return;
            for (var i = 0; i < _grinderParts.Length; i++)
            {
                var r = _grinderParts[i];
                if (r == null) continue;
                var dir = i % 2 == 0 ? 1f : -1f;
                r.Rotate(_rollerAxis, dir * _rollerSpeed * dt, Space.Self);
            }
        }

        // ---------------------------------------------------------------- phun hạt (vật lý)
        /// <summary>
        /// Khối nằm trong cửa kính bị ép dẹt dần trong lúc hạt phun ra từ lỗ vòi trên nóc máy thành một dòng,
        /// bay gần như thẳng lên rồi uốn về phía <paramref name="aim"/> (chỗ con chim cùng màu).
        /// Mỗi hạt bay theo quỹ đạo tính sẵn, chạm đáy thì giao cho vật lý (nảy/lăn/lan).
        /// </summary>
        public IEnumerator Spray(int colorId, Color tint, int units, Vector3 aim, Transform block = null)
        {
            _mpb ??= new MaterialPropertyBlock();
            var up = Up;
            var g = -up * _gravity;
            var center = OnFloor(aim, _aimRadius);
            var count = units * _piecesPerUnit;
            var blockScale = block != null ? block.localScale : Vector3.one;
            var blockPos = block != null ? block.position : Vector3.zero;
            for (var i = 0; i < count; i++)
            {
                // khối bị ép dẹt dần theo tiến độ phun, rung nhẹ giữa 2 con lăn
                var k = (i + 1f) / count;
                if (block != null)
                {
                    block.localScale = new Vector3(blockScale.x * (1f + 0.3f * k), blockScale.y * Mathf.Lerp(1f, 0.12f, k), blockScale.z * (1f + 0.15f * k));
                    block.position = blockPos + Random.insideUnitSphere * 0.015f;
                }
                SpinRollers(_streamInterval);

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
                seed.Gravity = g;
                foreach (var r in seed.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, tint);
                    r.SetPropertyBlock(_mpb);
                }
                StartCoroutine(seed.Fly(start, v0, t, _landingKeep));
                _seeds.Add(seed);
                if (_streamInterval > 0f) yield return new WaitForSeconds(_streamInterval);
            }
            if (block != null) Destroy(block.gameObject);
            _grinderBusy = false; // dòng phun xong → khối kế tiếp được vào máy
        }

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
                var p = Center + RandomOnFloor(_aimRadius);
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
        /// <paramref name="radius"/>, trừ điểm theo khoảng cách. Chim mổ vào đây để mỗi nhát hút được cả cụm,
        /// không đi nhặt từng hạt lẻ rơi vãi. <paramref name="count"/> = số hạt trong cụm đó.
        /// </summary>
        public SeedBody DensestLanded(int colorId, Vector3 from, float radius, float distancePenalty, out int count)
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

        // ---------------------------------------------------------------- chim ăn
        /// <summary>
        /// Một nhát mổ: hút tối đa <paramref name="max"/> hạt màu này nằm trong bán kính <paramref name="radius"/> quanh mỏ
        /// (gần nhất trước, không vượt <paramref name="limit"/>). Trả về số hạt đã lấy.
        /// </summary>
        public int Peck(int colorId, Vector3 beak, float radius, int max, Transform mouth, int limit)
        {
            var list = Available(colorId);
            list.Sort((x, y) => (x.transform.position - beak).sqrMagnitude.CompareTo((y.transform.position - beak).sqrMagnitude));
            var got = 0;
            var r2 = radius * radius;
            foreach (var s in list)
            {
                if (got >= max || got >= limit) break;
                var d = s.transform.position - beak;
                d -= Up * Vector3.Dot(d, Up);
                if (got > 0 && d.sqrMagnitude > r2) break; // hạt đầu tiên luôn lấy (mục tiêu đã nhắm)
                s.Take();
                // hút nối đuôi như qua ống hút: hạt gần mỏ vào trước, hạt xa trễ theo khoảng cách (như bản gốc)
                StartCoroutine(Swallow(s.transform, mouth, Mathf.Sqrt(d.sqrMagnitude) * _suckDelayPerUnit + Random.Range(0f, _suckStagger)));
                got++;
            }
            PullTowards(colorId, beak);
            return got;
        }

        /// <summary>Nhát mổ làm các hạt cùng màu quanh mỏ bị kéo nhích về phía mỏ (cảm giác hút).</summary>
        private void PullTowards(int colorId, Vector3 beak)
        {
            if (_peckPullImpulse <= 0f) return;
            var r2 = _peckPullRadius * _peckPullRadius;
            foreach (var s in _seeds)
            {
                if (s == null || s.ColorId != colorId || !s.Landed || s.Taken) continue;
                var d = beak - s.transform.position;
                d -= Up * Vector3.Dot(d, Up);
                var m2 = d.sqrMagnitude;
                if (m2 > r2 || m2 < 1e-4f) continue;
                var k = 1f - Mathf.Sqrt(m2) / _peckPullRadius;
                s.Body.WakeUp();
                s.Body.AddForce(d.normalized * (_peckPullImpulse * k) + Up * (0.1f * k), ForceMode.VelocityChange);
            }
        }

        /// <summary>Bộ đếm n/12 giảm khi chim ăn hết 1 đơn vị hạt.</summary>
        public void CountEaten(int units) => ChangeShown(-units);

        /// <summary>
        /// Hạt bị hút vào mỏ: nhích nhẹ lên, rồi lao nhanh dần về mỏ (tăng tốc), giữ nguyên cỡ phần lớn quãng đường,
        /// tới gần mỏ thì bị kéo dài theo hướng hút và teo nhanh mất hút — như bị "húp" vào thật.
        /// </summary>
        private IEnumerator Swallow(Transform piece, Transform mouth, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (!piece) yield break;
            var from = piece.position;
            var s0 = piece.localScale;
            var dur = Random.Range(_suckTime.x, _suckTime.y);
            var lift = Up * Random.Range(0f, 0.04f);              // trượt sát mặt đáy, gần như không nhấc lên
            yield return Tween.Run(dur, k =>
            {
                if (!piece || !mouth) return;
                var target = mouth.position + mouth.forward * _mouthForward + Up * _mouthHeight;
                var e = k * k;                                       // tăng tốc dần về mỏ
                var p = Vector3.Lerp(from, target, e) + lift * Mathf.Sin(k * Mathf.PI);
                piece.position = p;
                var shrink = k < 0.55f ? 1f : Mathf.Lerp(1f, 0.05f, (k - 0.55f) / 0.45f); // giữ cỡ, tới miệng mới teo nhanh
                var stretch = 1f + 0.35f * k;                          // hơi kéo dài theo hướng hút
                var dir = target - p;
                if (dir.sqrMagnitude > 1e-6f) piece.rotation = Quaternion.LookRotation(dir);
                piece.localScale = new Vector3(s0.x * shrink / Mathf.Sqrt(stretch), s0.y * shrink / Mathf.Sqrt(stretch), s0.z * shrink * stretch);
            }, t => t);
            if (piece)
            {
                _seeds.Remove(piece.GetComponent<SeedBody>());
                Destroy(piece.gameObject);
            }
        }
    }
}
