using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.Presentation.Audio;
using WTF.Presentation.Boards;
using WTF.Presentation.Objects;
using WTF.Presentation.Pot;
using WTF.Presentation.Util;

namespace WTF.Presentation.Flow
{
    /// <summary>Cảm xúc ếch muốn khoe (thứ tự khớp bộ icon trong EmoteSet).</summary>
    public enum FrogMood { Smug, Shock, Angry, Cry, Wink, Yummy }

    /// <summary>
    /// Diễn lại danh sách sự kiện Core trả về sau mỗi lần chạm. Không tự quyết định luật —
    /// chỉ biến <see cref="IGameEvent"/> thành chuyển động / animation / âm thanh.
    /// Nhiều lần chạm có thể diễn song song; hành động của cùng một con ếch xếp hàng qua cờ Busy,
    /// còn ếch ăn thì chờ hạt cùng màu chạm đáy rồi ngoạm dần (BiteLoop).
    /// </summary>
    public sealed class EventPlayer : MonoBehaviour
    {
        [Serializable]
        public sealed class Timings
        {
            [Tooltip("Tốc độ đi trên bàn (ô/giây)")] public float boardSpeed = 12f;
            [Tooltip("Tốc độ khối thức ăn trên ống (đơn vị/giây)")] public float chuteSpeed = 11f;
            public float frogJumpTime = 0.45f;
            [Tooltip("Tốc độ nhảy từ bàn lên cọc (đơn vị/giây)")] public float frogLeapSpeed = 14f;
            public float frogJumpHeight = 1.6f;
            public float hopIntoPotTime = 0.35f;
            public float leaveTime = 0.9f;
            public float spawnSlideTime = 0.25f;
            public float revealTime = 0.25f;
            [Tooltip("Thang máy: chờ vật cuối rời sàn rồi mới mở cửa")] public float elevatorDelay = 0.2f;
            [Tooltip("Thang máy: thời gian lượt mới trồi lên")] public float elevatorRiseTime = 0.22f;
            [Tooltip("Thang máy: lượt mới bắt đầu thấp hơn sàn bao nhiêu")] public float elevatorDepth = 1.1f;
            public float rejectShake = 0.12f;
            [Tooltip("Khối nhún lấy đà trước khi vọt đi")] public float foodAnticipation = 0.07f;
            [Tooltip("Hạt cùng màu đầu tiên chạm đáy → sau ngần này giây ếch nhảy xuống ngoạm")] public float eatReactDelay = 0.5f;
        }

        [Serializable]
        public sealed class FrogStates
        {
            public string idle = "Idle 01 (Base)";
            [Tooltip("Đứng trong nồi chờ mẻ hạt tiếp")] public string lookAround = "Idle 02";
            public string run = "Run";
            public string jumpOff = "JumpOff";
            public string land = "Land";
            public string eat = "Eat";
            public string leap = "Leap";
            public string sleep = "SleepIdle";
            public string toSleep = "RevealToSleep";
            public string wake = "SleepToReveal";
        }

        [Serializable]
        public sealed class Facing
        {
            [Tooltip("Góc Y để ếch quay mặt về camera khi đứng yên (model gốc nhìn theo +Z, camera ở phía −Z → 180)")]
            public float idleYaw = 180f;
            [Tooltip("Thời gian xoay người khi đổi hướng")]
            public float turnTime = 0.12f;
        }

        [Serializable]
        public sealed class BiteStyle
        {
            [Tooltip("Hạt xa hơn tầm này thì nhảy một bước tới")] public float reach = 0.6f;
            [Tooltip("Đứng cách hạt bao xa khi ngoạm")] public float standOff = 0.38f;
            [Tooltip("Miệng cách gốc ếch bao xa (theo hướng mặt)")] public float mouthOffset = 0.35f;
            [Tooltip("Bán kính quanh miệng lấy hạt mỗi lần ngoạm")] public float biteRadius = 0.45f;
            public int seedsPerBiteMin = 3;
            public int seedsPerBiteMax = 6;
            [Tooltip("Mỗi nhát hút hạt trong bán kính này quanh chỗ ngoạm (gần trước) — rộng hơn biteRadius để gom cả hạt lác đác")] public float gatherRadius = 1.1f;
            [Tooltip("Chọn chỗ ngoạm: mỗi đơn vị khoảng cách trừ ngần này 'hạt' khi so độ dày cụm")] public float distancePenalty = 4f;
            [Tooltip("Quanh chỗ ngoạm chưa đủ seedsPerBiteMin hạt thì đợi tối đa ngần này giây cho hạt rơi thêm")] public float waitForCluster = 0.35f;
            [Tooltip("Thời gian từ lúc bắt đầu cúi tới lúc hạt vào miệng")] public float headDownTime = 0.16f;
            [Tooltip("Một nhịp ngoạm dài bao lâu")] public float biteTime = 0.42f;
            [Tooltip("Mặt lệch ngẫu nhiên tối đa so với hướng hạt (độ)")] public float faceJitter = 18f;
            [Tooltip("Ngoạm bao nhiêu nhịp thì ngẩng lên ngó một lần")] public int lookUpEvery = 3;
            public float lookTime = 0.3f;
            [Tooltip("Khi ngẩng lên, lệch ngẫu nhiên quanh hướng nhìn ra người chơi (độ)")] public float lookYaw = 35f;
            public float stepSpeed = 3.2f;
            public float stepHeight = 0.18f;
            [Tooltip("Không có hạt quá ngần này giây thì thôi")] public float waitTimeout = 3f;
            [Tooltip("Cụm hạt đã có con khác đứng: ở trong tầm này thì đứng tại chỗ hút từ xa, không chen vào")] public float suckReach = 2.2f;
            [Tooltip("Xa hơn tầm hút: đợi ngần này giây cho chỗ trống, vẫn kín thì nhảy vòng qua đầu con kia")] public float blockedWait = 0.8f;
            [Tooltip("Độ cao cú nhảy qua đầu khi đường thẳng có con khác chắn")] public float hopOverHeight = 1.4f;
            [Tooltip("Vừa bị con khác hất thì ngần này giây không quay lại chỗ nó")] public float avoidTime = 3f;
            [Tooltip("Chỗ đứng trong nồi cách tâm nồi tối đa bao xa — nhân vật to (ếch) để nhỏ hơn cho thân không tràn qua vành")]
            public float standRadius = 2.1f;
            [Tooltip("Nhảy đổi chỗ trong nồi: thời gian nhảy tối thiểu / tối đa (giây)")]
            public float hopTimeMin = 0.18f;
            public float hopTimeMax = 0.45f;
            [Tooltip("Nén người lấy đà trước khi bật nhảy (giây) — 0 = bật ngay")]
            public float hopWindup = 0f;
        }

        [SerializeField] private BoardLayout _layout;
        [SerializeField] private BoardObjectFactory _factory;
        [SerializeField] private BoardBuilder _board;
        [SerializeField] private PotView _pot;
        [Tooltip("Va chạm giữa các con ếch trong nồi (để trống = đi xuyên nhau)")]
        [SerializeField] private PotCrowd _crowd;
        [Tooltip("Tiết mục ếch no nhảy lên nổ phép / mưa xu (để trống = nhảy đi như cũ)")]
        [SerializeField] private FrogCelebration _celebration;
        [SerializeField] private GameObject _crownPrefab;

        [Header("Màn ếch rơi")]
        [Tooltip("Ếch xuất hiện cao hơn chỗ đáp ngần này rồi rơi thẳng xuống")]
        [SerializeField, Min(1f)] private float _dropHeight = 9f;
        [SerializeField, Min(0.05f)] private float _dropTime = 0.3f;
        [Tooltip("Chờ ngẫu nhiên trước khi rơi (giây) cho bất ngờ; con nhường chỗ vừa nhảy đi thì cộng thêm")]
        [SerializeField] private Vector2 _dropDelay = new Vector2(0.2f, 0.6f);
        [Tooltip("Đĩa coi là trống khi không còn con ếch nào đứng trong bán kính này")]
        [SerializeField, Min(0f)] private float _dropClearance = 0.9f;
        [Tooltip("Bóng trên đĩa lớn dần trong lúc ếch rơi")]
        [SerializeField] private GameObject _dropShadow;
        [Tooltip("Bụi + sao khi đáp")]
        [SerializeField] private GameObject _dropLand;
        [Tooltip("Mũi tên báo trước màu con sắp rơi, lơ lửng trên đĩa nó sẽ rơi xuống")]
        [SerializeField] private DropMarker _dropMarker;
        [Tooltip("Mũi tên cao hơn đĩa ngần này (trên đầu ếch đang ngồi + thanh no)")]
        [SerializeField] private float _markerHeight = 1.65f;
        [Tooltip("Độ cao mặt bãi cỏ (xu rơi lên đó)")]
        [SerializeField] private float _grassHeight = 0.62f;
        [Tooltip("Độ cao nóc khối / hòm / ống trên bàn (xu rơi trúng thì nảy trên đó)")]
        [SerializeField] private float _objectHeight = 1f;
        [SerializeField] private Timings _timings = new Timings();
        [SerializeField] private FrogStates _frogStates = new FrogStates();
        [SerializeField] private Facing _facing = new Facing();
        [SerializeField] private BiteStyle _bites = new BiteStyle();
        [Tooltip("Âm thanh (để trống = im lặng)")]
        [SerializeField] private SoundPlayer _sound;
        [Tooltip("Dòng hạt rơi cách ếch cùng màu bao xa (về phía lòng nồi)")]
        [SerializeField, Min(0f)] private float _aimBesideFrog = 0.75f;

        private Quaternion IdleRotation => Quaternion.Euler(0f, _facing.idleYaw, 0f);

        /// <summary>Hướng nhìn (chỉ xoay quanh trục Y) theo một hướng trên mặt phẳng ngang.</summary>
        private static Quaternion Look(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;
        }

        private IEnumerator Turn(Transform t, Quaternion to)
        {
            var from = t.rotation;
            yield return Tween.Run(_facing.turnTime, k => { if (t) t.rotation = Quaternion.Slerp(from, to, k); });
        }

        private readonly Dictionary<int, BoardObjectView> _onPot = new Dictionary<int, BoardObjectView>();
        /// <summary>Ếch đã nhảy xuống nồi (ở lại tới khi no).</summary>
        private readonly HashSet<int> _inPot = new HashSet<int>();
        /// <summary>Số mẻ ăn Core đã báo mà ếch chưa diễn xong.</summary>
        private readonly Dictionary<int, int> _pendingEats = new Dictionary<int, int>();
        private int PendingEats(int id) => _pendingEats.TryGetValue(id, out var n) ? n : 0;
        private IGameSessionReadOnly _session;
        private int _running;

        /// <summary>Không còn chuyển động nào đang diễn.</summary>
        public bool IsIdle => _running == 0;
        public int LastDepartedFrogColorId { get; private set; } = -1;

        private int _foodsWaiting;

        /// <summary>
        /// Số khối thức ăn đã rời bàn nhưng CHƯA vào máy nghiền (đang chạy tới / xếp hàng trên băng chuyền).
        /// Khối đang bị nghiền không tính. App dùng để giới hạn hàng chờ.
        /// </summary>
        public int FoodsWaiting => _foodsWaiting;

        /// <summary>
        /// Chỗ ngồi THẬT trên màn hình. Core nhả cọc ngay khi ếch được đưa đủ hạt (luật: chỗ trống ngay khi ếch đủ phần),
        /// còn ếch thì vẫn ngồi chờ hạt rơi. Con đã đủ phần nhả cọc ngay khi nhảy xuống nồi (nó không quay lại nữa).
        /// Ếch mới lên mà chưa có cọc trống thật → nhảy thẳng vào lòng nồi (ăn luôn nếu có hạt, không thì đứng chờ trong nồi),
        /// cọc nào trống thì nhảy lên.
        /// </summary>
        private readonly List<int> _seatOwners = new List<int>();   // id ếch trên từng cọc, -1 = trống
        private readonly List<int> _waitSeat = new List<int>();    // id ếch ở từng chỗ chờ trong nồi, -1 = trống
        private readonly List<int> _waitOrder = new List<int>();   // thứ tự ếch chờ (lên trước được cọc trước)

        private static void Fill(List<int> seats, int count)
        {
            while (seats.Count < count) seats.Add(-1);
        }

        /// <summary>Ếch Core báo đã đủ phần: không bao giờ quay lại cọc.</summary>
        private readonly HashSet<int> _fullFrogs = new HashSet<int>();

        private bool HasSeat(int frogId) => _seatOwners.Contains(frogId);

        /// <summary>Giữ một cọc đang trống thật; hết cọc thì giữ một chỗ chờ trong nồi.</summary>
        private void TakeSeat(int frogId)
        {
            Fill(_seatOwners, _pot.SeatCount);
            var idx = _seatOwners.IndexOf(-1);
            if (idx >= 0)
            {
                _seatOwners[idx] = frogId;
                _seatOf[frogId] = idx;
                return;
            }
            Fill(_waitSeat, Mathf.Max(1, _pot.WaitSpotCount));
            var w = _waitSeat.IndexOf(-1);
            if (w < 0) { _waitSeat.Add(frogId); w = _waitSeat.Count - 1; }   // thiếu chỗ chờ đặt sẵn → dồn chung chỗ cuối
            else _waitSeat[w] = frogId;
            _waitOrder.Add(frogId);
        }

        /// <summary>Ếch không cần chỗ nữa: nhả chỗ; cọc vừa trống thì ếch chờ lâu nhất được cọc.</summary>
        private void LeaveSeat(int frogId)
        {
            var w = _waitSeat.IndexOf(frogId);
            if (w >= 0) _waitSeat[w] = -1;
            _waitOrder.Remove(frogId);
            var idx = _seatOwners.IndexOf(frogId);
            if (idx < 0) return;
            _seatOwners[idx] = -1;
            _seatOf.Remove(frogId);
            if (_waitOrder.Count == 0) return;
            var next = _waitOrder[0];
            _waitOrder.RemoveAt(0);
            var nw = _waitSeat.IndexOf(next);
            if (nw >= 0) _waitSeat[nw] = -1;
            _seatOwners[idx] = next;
            _seatOf[next] = idx;
            Track(MoveToSeat(next));
        }

        /// <summary>Chỗ của ếch lúc này: trên cọc của nó, hoặc điểm đứng chờ trong lòng nồi.</summary>
        private Vector3 SeatPosition(int frogId)
        {
            if (_seatOf.TryGetValue(frogId, out var p)) return _pot.SeatPoint(p).position;
            var w = _waitSeat.IndexOf(frogId);
            if (w < 0) Debug.LogWarning($"[WTF] Ếch #{frogId} chưa được cấp chỗ → đứng tạm ở chỗ chờ đầu tiên");
            return WaitPosition(w);
        }

        /// <summary>Mốc WaitSpot (đặt trong Scene) chiếu xuống đáy nồi.</summary>
        private Vector3 WaitPosition(int w) => _pot.OnFloor(_pot.WaitSpot(Mathf.Max(0, w)).position, _bites.standRadius);

        // ---------- cho công cụ debug (chỉ đọc)
        /// <summary>Một con ếch đang ở nồi, nhìn từ phía HIỂN THỊ.</summary>
        public struct PotFrog
        {
            public int Id;
            public BoardObjectView View;
            /// <summary>Cọc / chỗ chờ đang giữ trên màn hình (-1 = không giữ).</summary>
            public int Seat, WaitSpot;
            public bool InPot;
            public int PendingEats;
            /// <summary>Vị trí đứng đúng của chỗ đang giữ (null nếu không giữ chỗ nào).</summary>
            public Vector3? Spot;
        }

        public void GetPotFrogs(List<PotFrog> into)
        {
            into.Clear();
            foreach (var kv in _onPot)
            {
                var seat = _seatOwners.IndexOf(kv.Key);
                var wait = _waitSeat.IndexOf(kv.Key);
                into.Add(new PotFrog
                {
                    Id = kv.Key, View = kv.Value, Seat = seat, WaitSpot = wait,
                    InPot = _inPot.Contains(kv.Key), PendingEats = PendingEats(kv.Key),
                    Spot = seat >= 0 ? _pot.SeatPoint(seat).position : wait >= 0 ? WaitPosition(wait) : (Vector3?)null,
                });
            }
            into.Sort((a, b) => a.Id.CompareTo(b.Id));
        }

        /// <summary>Ếch chờ vừa được cọc: rảnh (không đang nhảy, không còn mẻ hạt nào phải ăn) thì nhảy từ trong nồi lên cọc.</summary>
        private IEnumerator MoveToSeat(int frogId)
        {
            BoardObjectView v;
            while (!_onPot.TryGetValue(frogId, out v)) yield return null;
            while (v != null && (v.Busy || Dazed(v) || PendingEats(frogId) > 0)) yield return null;
            if (v == null || !_onPot.ContainsKey(frogId) || _fullFrogs.Contains(frogId) || !HasSeat(frogId)) yield break;
            var seat = SeatPosition(frogId);
            if (Vector3.Distance(v.transform.position, seat) < 0.05f) yield break;   // đã ở đúng cọc (vừa ăn xong nhảy về)
            v.Busy = true;
            _inPot.Remove(frogId);
            yield return JumpTo(v, seat, _timings.frogJumpHeight * 0.6f, _timings.hopIntoPotTime);
            v.PlayAnim(_frogStates.land);
            yield return Turn(v.transform, IdleRotation);
            v.PlayAnim(_frogStates.idle);
            v.Busy = false;
        }

        /// <summary>Số chỗ ếch đang dùng theo luật (Core): ếch đã đủ phần không tính → bộ đếm cộng lại chỗ ngay.</summary>
        private void RefreshSeatCounter()
        {
            if (_session == null) return;
            var total = _session.Rules.SeatCount;
            _pot.SetSeats(total - _session.Seats.FreeCount, total);
        }

        /// <summary>Hồi sinh: nồi được dọn sạch hạt (Core đã đổ nồi), ếch thôi mếu.</summary>
        public void ReviveFx()
        {
            _pot.ClearSeeds();
            foreach (var v in _onPot.Values) if (v != null && !v.Busy) v.PlayAnim(_frogStates.idle);
            RefreshSleep(false);
            RefreshSeatCounter();
        }

        /// <summary>Chạm ếch khi hết chỗ: lắc ếch + bộ đếm chỗ nháy đỏ.</summary>
        public void FlashSeatsFull() => _pot.FlashSeatsFull();

        /// <summary>Chạm bị từ chối ở tầng App (vd. băng chuyền đầy): lắc vật + tiếng "không được".</summary>
        public void RejectTap(int objectId)
        {
            var v = _factory.Get(objectId);
            if (v != null && !v.Busy) Shake(v);
            Sfx(SoundId.Rejected);
        }

        // ---------- lắc báo "không được": mỗi vật một cú lắc, luôn tính từ ĐÚNG Ô của nó
        private readonly Dictionary<int, Coroutine> _shakes = new Dictionary<int, Coroutine>();

        /// <summary>Chạm dồn lúc đang lắc: dừng cú cũ, đặt lại giữa ô rồi mới lắc — không cộng dồn thành đứng lệch.</summary>
        private void Shake(BoardObjectView v)
        {
            StopShake(v);
            if (_session != null && _session.Board.TryGet(v.Id, out var o)) v.transform.position = _layout.CellToWorld(o.Position);
            // không Track: lắc không giữ chân bảng kết quả, và dừng giữa chừng không làm lệch bộ đếm IsIdle
            _shakes[v.Id] = StartCoroutine(Tween.Shake(v.transform, _timings.rejectShake, 0.3f));
        }

        private void StopShake(BoardObjectView v)
        {
            if (!_shakes.TryGetValue(v.Id, out var running)) return;
            if (running != null) StopCoroutine(running);
            _shakes.Remove(v.Id);
        }

        public event Action<IGameEvent> Played;

        public void ResetLevel(IGameSessionReadOnly session, bool useWaterEffects = true)
        {
            StopAllCoroutines();
            _shakes.Clear();
            _running = 0;
            LastDepartedFrogColorId = -1;
            _onPot.Clear();
            _inPot.Clear();
            _pendingEats.Clear();
            _seatOf.Clear();
            _seatOwners.Clear();
            _waitSeat.Clear();
            _waitOrder.Clear();
            _fullFrogs.Clear();
            _crowned.Clear();
            if (_crowd != null) _crowd.Clear();
            if (_celebration != null) _celebration.Clear();
            _claims.Clear();
            _avoid.Clear();
            _foodsWaiting = 0;
            _dropWaiting.Clear();
            _departures = 0;
            _burst = 0;
            _dropSeat.Clear();
            _dropsStarted = 0;
            if (_marker != null) _marker.Hide();
            _factory.ClearAll();
            _factory.UseWaterEffects = useWaterEffects;
            _pot.ResetPot(session.Rules.PotCapacity, session.Rules.UnitsPerFood);
            _session = session;
            foreach (var o in session.Board.Objects)
            {
                var rot = o.Kind == ObjectKind.Frog ? _layout.Rotation * IdleRotation : _layout.Rotation;
                var v = _factory.Create(o.Id, new ObjectSpec(o.Kind, o.Color, o.Hidden), _layout.CellToWorld(o.Position), rot);
                if (o.Kind == ObjectKind.Frog) v.PlayAnim(_frogStates.idle, 0f);
            }
            RefreshSleep(true);
            RefreshSeatCounter();
        }

        /// <summary>
        /// Ếch chưa có đường ra thì ngủ (mắt nhắm), có đường thì thức dậy — như bản gốc.
        /// Chỉ là hiển thị: hỏi Core xem ô của ếch có đường tới cửa ra không.
        /// </summary>
        private void RefreshSleep(bool instant)
        {
            if (_session == null) return;
            foreach (var v in _factory.OnBoard)
            {
                if (v.Busy || !v.gameObject.activeInHierarchy) continue; // đang chờ dưới thang máy thì chưa diễn gì
                if (!_session.Board.TryGet(v.Id, out var o)) continue;
                var free = !o.Hidden && _session.HasExitPath(o.Position);
                if (v.Kind == ObjectKind.Food)
                {
                    v.SetWobble(free);                                      // khối chạm được thì nhún lắc nhẹ
                    v.SetBound(!free && !o.Hidden && !v.Hidden, instant);
                    continue;
                }
                v.SetAsleep(!free, instant, _frogStates.sleep, _frogStates.toSleep, _frogStates.wake, _frogStates.idle);
            }
        }

        public void Play(IReadOnlyList<IGameEvent> events)
        {
            // Mỗi lần chạm = 1 chuỗi; trong chuỗi, vật rời bàn trước rồi mới tới nồi / ếch ăn.
            Track(PlayBatch(events));
        }

        private void Track(IEnumerator routine) => StartCoroutine(Tracked(routine));

        private readonly HashSet<int> _crowned = new HashSet<int>();

        /// <summary>Ếch đội vương miện vừa nổ mưa xu.</summary>
        public event Action CrownCollected;
        /// <summary>Tiết mục ếch no (App cần biết lúc kết màn để dẹp HUD / nhấc nền tối).</summary>
        public FrogCelebration Celebration => _celebration;

        /// <summary>Cho các ếch này đội vương miện (gọi sau <see cref="ResetLevel"/>).</summary>
        public void Crown(IReadOnlyList<int> frogIds)
        {
            foreach (var id in frogIds)
            {
                _crowned.Add(id);
                var v = _factory.Get(id);
                if (v != null) v.SetCrown(_crownPrefab);
            }
        }

        private float CoinSurface(Vector3 p, out bool water)
        {
            var cell = _layout.WorldToCell(p);
            // ô trống và dải nước phía trên bàn là nước; ô có khối / hòm / ống thì xu nảy trên nóc; còn lại là bãi cỏ
            var atGroundLevel = _session == null || cell.Y >= _session.Board.Height || _session.Board.IsFree(cell);
            water = atGroundLevel && _factory.UseWaterEffects;
            if (atGroundLevel) return 0.03f;
            return _session.Board.IsBlocked(cell) ? _grassHeight : _objectHeight;
        }

        /// <summary>Một con ếch ăn no, bắt đầu nhảy đi (vị trí thế giới lúc đó).</summary>
        public event Action<Vector3> FrogFinished;

        private void Sfx(SoundId id) { if (_sound != null) _sound.Play(id); }

        /// <summary>Một con ếch có cảm xúc đáng khoe (con ếch, cảm xúc, quan trọng). Hiện hay không do UI quyết.</summary>
        public event Action<BoardObjectView, FrogMood, bool> Mood;

        private void Feel(BoardObjectView v, FrogMood mood, bool important = false)
        {
            if (v != null) Mood?.Invoke(v, mood, important);
        }

        private bool Dazed(BoardObjectView v) => _crowd != null && _crowd.IsDazed(v);

        private readonly List<BoardObjectView> _standing = new List<BoardObjectView>();

        // ---------- giành chỗ ăn: mỗi con "xí" cụm hạt của mình, con khác tìm cụm khác
        private readonly Dictionary<int, Vector3> _claims = new Dictionary<int, Vector3>();
        /// <summary>Con vừa bị hất: tránh chỗ con thắng tới thời điểm này.</summary>
        private readonly Dictionary<int, (Vector3 point, float until)> _avoid = new Dictionary<int, (Vector3, float)>();

        /// <summary>Chỗ các con KHÁC đang đứng trong nồi và cụm hạt chúng đang nhắm.</summary>
        private List<Vector3> Occupied(int selfId)
        {
            var list = new List<Vector3>();
            foreach (var id in _inPot)
            {
                if (id == selfId || !_onPot.TryGetValue(id, out var o) || o == null) continue;
                list.Add(o.transform.position);
                if (_claims.TryGetValue(id, out var c)) list.Add(c);
            }
            if (_avoid.TryGetValue(selfId, out var a) && Time.time < a.until) list.Add(a.point);
            return list;
        }

        private bool Free(Vector3 point, List<Vector3> occupied)
        {
            if (_crowd == null) return true;
            foreach (var o in occupied)
                if (_crowd.FlatDistance(o, point) < _crowd.Spacing) return false;
            return true;
        }

        /// <summary>Hai con cọ nhau: cả hai nhún một cái (kèm tia sao của PotCrowd) để thấy là đụng.</summary>
        private void OnTouched(BoardObjectView a, BoardObjectView b)
        {
            if (!a.Busy) a.PlayAnim(_frogStates.land);
            if (!b.Busy) b.PlayAnim(_frogStates.land);
        }

        private void LateUpdate()
        {
            UpdateDropMarker();
            if (_crowd == null) return;
            _standing.Clear();
            foreach (var id in _inPot)
                if (_onPot.TryGetValue(id, out var v)) _standing.Add(v);
            _crowd.Resolve(_standing);
        }

        /// <summary>Hai con hất nhau: khoe mặt một trong hai (con bị hất hốt hoảng, con thắng đắc ý / hầm hổ).</summary>
        private void OnBumped(BoardObjectView winner, BoardObjectView loser)
        {
            Sfx(SoundId.Bump);
            _avoid[loser.Id] = (winner.transform.position, Time.time + _bites.avoidTime); // choáng xong đi lối khác
            _claims.Remove(loser.Id);
            if (!winner.Busy) winner.PlayAnim(_frogStates.land);
            if (UnityEngine.Random.value < 0.6f) Feel(loser, FrogMood.Shock);
            else Feel(winner, UnityEngine.Random.value < 0.5f ? FrogMood.Smug : FrogMood.Angry);
        }

        public event Action GrindStarted
        {
            add => _pot.GrindStarted += value;
            remove => _pot.GrindStarted -= value;
        }

        public event Action GrindTick
        {
            add => _pot.GrindTick += value;
            remove => _pot.GrindTick -= value;
        }

        private void Awake()
        {
            if (_crowd != null) { _crowd.Bumped += OnBumped; _crowd.Touched += OnTouched; }
            _pot.SprayStarted += () => Sfx(SoundId.SeedSpray);
            _pot.GrindTick += () => Sfx(SoundId.Grind);
            _pot.GrindStarted += () => Sfx(SoundId.GrindCrunch);
            _pot.SeedLanded += () => Sfx(SoundId.SeedLand);
        }

        private IEnumerator Tracked(IEnumerator routine)
        {
            _running++;
            try { yield return routine; }
            finally { _running--; }
        }

        private IEnumerator PlayBatch(IReadOnlyList<IGameEvent> events)
        {
            // 1) Phần trên bàn: diễn ngay (vật rời bàn, hòm bật, giếng nhả).
            IEnumerator foodTrip = null;
            BoardObjectView food = null;
            foreach (var e in events)
            {
                switch (e)
                {
                    case TapRejected r:
                        var rv = _factory.Get(r.ObjectId);
                        if (rv != null && !rv.Busy) Shake(rv);
                        if (r.Reason == RejectReason.SeatsFull) Feel(rv, FrogMood.Angry);
                        Sfx(SoundId.Rejected);
                        break;

                    case ObjectExited x:
                        var v = _factory.Get(x.ObjectId);
                        _factory.Forget(x.ObjectId);
                        if (v == null) break;
                        v.gameObject.SetActive(true); // bị chạm đi trước khi thang máy kịp mở
                        StopShake(v); // đang lắc mà rời bàn: cú lắc không được kéo nó về chỗ cũ
                        v.transform.position = _layout.CellToWorld(x.Path[0]);
                        v.ReleaseVine();
                        v.Busy = true;
                        if (x.Kind == ObjectKind.Food) { food = v; foodTrip = FoodToGrinder(v, x.Path, UnitsOf(events)); Sfx(SoundId.FoodTap); _foodsWaiting++; }
                        else
                        {
                            // giữ chỗ TRƯỚC khi cho ếch bay: ếch đứng sẵn ở hàng cửa ra nhảy ngay trong lệnh gọi dưới đây,
                            // chưa có chỗ thì sẽ đáp nhầm vào chỗ chờ trong nồi dù cọc còn trống.
                            // Chỗ = cọc trống thật trên màn hình (không phải cọc Core vừa nhả trong sổ), hết thì chờ trong nồi.
                            TakeSeat(x.ObjectId);
                            _onPot[x.ObjectId] = v; Track(FrogLeavesBoard(v, x.Path)); Sfx(SoundId.FrogTap);
                        }
                        break;

                    case FrogAte ate:
                        // biết trước ếch còn mẻ nào sắp ăn → ăn xong mẻ này thì ở lại trong nồi chứ không về cọc
                        _pendingEats[ate.ObjectId] = PendingEats(ate.ObjectId) + 1;
                        // thanh no báo trước ngay lúc chạm: phần sắp được ăn; đủ phần thì đổi màu "xong"
                        if (_onPot.TryGetValue(ate.ObjectId, out var hv)) hv.SetHungerPreview(ate.Eaten / (float)ate.Appetite, ate.Eaten >= ate.Appetite);
                        break;

                    case FrogLeft done:
                        Sfx(SoundId.FrogFull);
                        _fullFrogs.Add(done.ObjectId);
                        if (_inPot.Contains(done.ObjectId)) LeaveSeat(done.ObjectId); // đang ở trong nồi rồi: cọc trống luôn
                        // đủ phần → chỗ của nó coi như trống (bộ đếm cộng lại); ếch nhún vui một cái nếu đang rảnh
                        if (_onPot.TryGetValue(done.ObjectId, out var dv) && !dv.Busy) dv.PlayAnim(_frogStates.land);
                        break;

                    case GameLost _:
                        // thua: một con trên nồi mếu máo
                        if (_onPot.Count > 0)
                        {
                            var sad = new List<BoardObjectView>(_onPot.Values);
                            Feel(sad[UnityEngine.Random.Range(0, sad.Count)], FrogMood.Cry, true);
                        }
                        break;

                    case ObjectRevealed rev:
                        Track(Reveal(rev.ObjectId));
                        break;

                    case ObjectSpawned sp:
                        Track(Spawn(sp));
                        break;

                    case ElevatorRose lift:
                        Track(ElevatorRise(lift));
                        break;

                    case FrogDropped drop:
                        Track(DropFrog(drop));
                        break;
                }
                Played?.Invoke(e);
            }
            RefreshSleep(false);
            RefreshSeatCounter();

            // 2) Phần nồi, theo đúng thứ tự Core: hạt đổ vào → ếch ăn → ếch no nhảy đi.
            if (foodTrip != null)
            {
                yield return foodTrip;
            }
            foreach (var e in events)
            {
                switch (e)
                {
                    case SeedsAdded s:
                        // phun chạy song song: ếch cùng màu bắt đầu chờ hạt ngay, ngoạm khi hạt đầu tiên chạm đáy (máy nghiền tự xếp hàng qua AcquireGrinder)
                        var seedPalette = _factory.SeedPalette;
                        Track(_pot.Spray(s.Color, seedPalette.Get(s.Color), s.Units, AimFor(s.Color),
                            food != null ? food.transform : null, seedPalette));
                        break;
                    case FrogAte a:
                        Track(FrogEats(a));
                        break;
                    case FrogLeft l:
                        Track(FrogLeaves(l.ObjectId));
                        break;
                }
            }
        }

        private static int UnitsOf(IReadOnlyList<IGameEvent> events)
        {
            foreach (var e in events) if (e is SeedsAdded s) return s.Units;
            return 0;
        }

        // ---------- khối thức ăn: nhún lấy đà → vọt ra khỏi bàn → trượt lên ống (nghiêng theo dốc) → chui vào máy nghiền
        private IEnumerator FoodToGrinder(BoardObjectView v, IReadOnlyList<GridPos> path, int units)
        {
            var t = v.transform;
            var s = t.localScale;
            yield return Tween.Scale(t, new Vector3(s.x * 1.12f, s.y * 0.8f, s.z * 1.12f), _timings.foodAnticipation, Tween.EaseOutQuad);
            Track(Tween.Scale(t, s, _timings.foodAnticipation * 1.5f, Tween.EaseOutBack));

            var pts = new List<Vector3>();
            foreach (var c in path) pts.Add(_layout.CellToWorld(c));
            pts.Add(_layout.ExitPoint(path[path.Count - 1]));
            yield return Tween.Path(t, pts, _timings.boardSpeed, false);
            v.SetGroundShadow(false); // rời bàn: bóng tiếp đất không còn chỗ đổ

            // lên băng chuyền: xếp hàng như bản gốc — đi tới chỗ của mình trong hàng, máy rảnh thì cả hàng nhích lên
            _pot.JoinQueue(t);
            var at = 0f;
            yield return _pot.WaitChuteEntry(_timings.chuteSpeed); // khối tới cùng lúc thì lên băng chuyền cách nhau, không trượt chồng
            yield return _pot.EnterChute(t, _timings.chuteSpeed);
            while (t)
            {
                var idx = _pot.QueueIndex(t);
                var slot = _pot.SlotDistance(idx);
                if (slot > at + 0.01f)
                {
                    yield return _pot.MoveOnChute(t, at, slot, _timings.chuteSpeed);
                    at = slot;
                }
                else if (idx == 0 && !_pot.GrinderBusy) break; // đứng đầu hàng trước máy, máy rảnh → chui thẳng vào cửa
                else yield return null;
            }
            if (!t) yield break;

            yield return _pot.AcquireGrinder(); // nhả ra ở PlayBatch sau khi phun xong
            _pot.LeaveQueue(t); // khối kế tiếp nhích lên chỗ đầu hàng
            _foodsWaiting--;    // vào máy nghiền rồi → không còn tính là đang chờ
            _pot.CountIn(units); // bộ đếm tăng ngay khi khối vào máy (như bản gốc)
            yield return _pot.EnterGrinder(t); // khối nằm trong cửa kính, bị ép trong lúc phun (PlayBatch → Spray)
        }

        // ---------- ếch: chạy tới hàng trên cùng → bật nhảy một cung lên cọc (không dừng ở mép bàn)
        private IEnumerator FrogLeavesBoard(BoardObjectView v, IReadOnlyList<GridPos> path)
        {
            v.CancelPendingAnim();
            if (path.Count > 1)
            {
                var pts = new List<Vector3>();
                foreach (var c in path) pts.Add(_layout.CellToWorld(c));
                v.PlayAnim(_frogStates.run);
                yield return Tween.Path(v.transform, pts, _timings.boardSpeed, true);
            }

            // có cọc thì lên cọc; chưa có thì nhảy thẳng vào lòng nồi (đứng mép nồi trông như lỗi)
            var toPot = !HasSeat(v.Id);
            yield return LeapTo(v, SeatPosition(v.Id), IdleRotation);
            if (toPot) _inPot.Add(v.Id);
            Sfx(SoundId.FrogLand);
            v.PlayAnim(_frogStates.land);
            v.SetHunger(0f, true);
            yield return new WaitForSeconds(0.15f);
            v.PlayAnim(_frogStates.idle);
            v.Busy = false;
            if (toPot && PendingEats(v.Id) == 0) Feel(v, FrogMood.Cry); // hết cọc, chưa có hạt: đứng mếu chờ
        }

        /// <summary>
        /// Nhảy một cung liền mạch tới <paramref name="to"/>: vừa nhảy vừa quay người theo hướng bay,
        /// gần đáp thì xoay dần sang <paramref name="landRotation"/> — không dừng lại quay người trước khi bật nhảy.
        /// </summary>
        private IEnumerator LeapTo(BoardObjectView v, Vector3 to, Quaternion landRotation)
        {
            var tr = v.transform;
            var from = tr.position;
            var startRot = tr.rotation;
            var travelRot = Look(to - from);
            var dist = Vector3.Distance(from, to);
            var duration = Mathf.Max(_timings.frogJumpTime, dist / _timings.frogLeapSpeed);
            var height = _timings.frogJumpHeight + dist * 0.12f;
            v.PlayAnim(_frogStates.jumpOff, 0.05f);
            var rolling = false;
            yield return Tween.Run(duration, k =>
            {
                if (!tr) return;
                var p = Vector3.Lerp(from, to, k);
                p.y += 4f * height * k * (1f - k);
                tr.position = p;
                // 0→25%: quay theo hướng bay; 70→100%: quay sang hướng đứng trên cọc
                var r = Quaternion.Slerp(startRot, travelRot, Mathf.Clamp01(k / 0.25f));
                tr.rotation = Quaternion.Slerp(r, landRotation, Mathf.Clamp01((k - 0.7f) / 0.3f));
                if (!rolling && k > 0.15f) { rolling = true; v.PlayAnim(_frogStates.leap, 0.1f); }
            }, t => t); // giữ đà chạy → nhảy liền mạch, không tăng tốc lại từ 0
        }

        /// <summary>
        /// Bật nhảy parabol tới đích NGAY, vừa nhảy vừa quay mặt theo hướng nhảy (không đứng quay người trước khi bật —
        /// để ếch/ếch phản ứng tức thì khi hạt vừa chạm sàn).
        /// </summary>
        private IEnumerator JumpTo(BoardObjectView v, Vector3 to, float height, float duration)
        {
            Sfx(SoundId.FrogJump);
            v.PlayAnim(_frogStates.jumpOff);
            var tr = v.transform;
            var from = tr.position;
            var r0 = tr.rotation;
            var r1 = Look(to - from);
            yield return Tween.Run(duration, k =>
            {
                if (!tr) return;
                var p = Vector3.Lerp(from, to, k);
                p.y += 4f * height * k * (1f - k);
                tr.position = p;
                tr.rotation = Quaternion.Slerp(r0, r1, Mathf.Clamp01(k * 3f));
            }, t => t);
        }

        private readonly Dictionary<int, int> _seatOf = new Dictionary<int, int>();

        // ---------- ếch ăn: nhảy vào nồi, hút hạt, thanh no tăng
        private IEnumerator FrogEats(FrogAte a)
        {
            BoardObjectView v;
            while (!_onPot.TryGetValue(a.ObjectId, out v)) yield return null;
            while (v.Busy || Dazed(v)) yield return null;
            v.Busy = true;

            // Hạt cùng màu đầu tiên chạm đáy → sau một nhịp ngắn ếch nhảy xuống ngoạm (không đợi máy nghiền xong)
            if (!_pot.HasLandedSeeds(a.Color))
            {
                while (!_pot.HasLandedSeeds(a.Color)) yield return null;
                yield return new WaitForSeconds(_timings.eatReactDelay);
            }

            // Nhảy xuống nồi, đáp cạnh hạt cùng màu gần nhất (ếch đã ở trong nồi thì bỏ qua bước này).
            // tính là "đã xuống nồi" ngay từ lúc bật nhảy: đủ phần giữa chừng thì FrogLeft vẫn nhả được cọc
            var jumpIn = _inPot.Add(a.ObjectId);
            if (_fullFrogs.Contains(a.ObjectId)) LeaveSeat(a.ObjectId); // đủ phần, không quay lại → nhường cọc ngay
            if (jumpIn)
            {
                var taken = Occupied(a.ObjectId);
                var first = _pot.DensestLanded(a.Color, v.transform.position, _bites.biteRadius, _bites.distancePenalty, out _, p => Free(p, taken));
                if (first == null) first = _pot.DensestLanded(a.Color, v.transform.position, _bites.biteRadius, _bites.distancePenalty, out _);
                var fp = first != null ? first.transform.position : _pot.Center;
                _claims[a.ObjectId] = fp;
                yield return JumpTo(v, StandNear(v, fp), _timings.frogJumpHeight * 0.6f, _timings.hopIntoPotTime);
                Feel(v, FrogMood.Yummy);
            }
            yield return BiteLoop(v, a);
            _claims.Remove(a.ObjectId);
            _pendingEats[a.ObjectId] = PendingEats(a.ObjectId) - 1;
            if (a.Eaten < a.Appetite)
            {
                if (PendingEats(a.ObjectId) > 0)
                {
                    // còn mẻ hạt cùng màu đang tới → đứng trong nồi ngó quanh chờ (không về cọc)
                    v.PlayAnim(_frogStates.lookAround);
                }
                else if (HasSeat(a.ObjectId))
                {
                    // hết hạt, chưa no → nhảy về cọc, quay mặt ra người chơi, chờ lượt sau
                    _inPot.Remove(a.ObjectId);
                    yield return JumpTo(v, SeatPosition(a.ObjectId), _timings.frogJumpHeight * 0.6f, _timings.hopIntoPotTime);
                    v.PlayAnim(_frogStates.land);
                    yield return Turn(v.transform, IdleRotation);
                    v.PlayAnim(_frogStates.idle);
                }
                else
                {
                    // chưa có cọc trống: ở lại trong nồi, quay ra người chơi chờ (có cọc thì MoveToSeat đưa lên)
                    yield return Turn(v.transform, IdleRotation);
                    v.PlayAnim(_frogStates.idle);
                }
            }
            v.Busy = false;
        }

        /// <summary>
        /// Ngoạm như bản gốc: tìm hạt cùng màu gần nhất → (xa quá thì nhảy một bước nhỏ tới) → quay mặt về đúng hạt đó →
        /// cúi ngoạm vài hạt quanh miệng → thỉnh thoảng ngẩng lên ngó ra ngoài → lặp lại tới khi ăn đủ phần Core đã tính.
        /// </summary>
        private IEnumerator BiteLoop(BoardObjectView v, FrogAte a)
        {
            var tr = v.transform;
            var ppu = _pot.PiecesPerUnit;
            var total = a.Units * ppu;
            var eaten = 0;
            var unitsCounted = 0;
            var bites = 0;
            var waited = 0f;
            var thinWait = 0f;
            var blocked = 0f;
            var startFill = (a.Eaten - a.Units) / (float)a.Appetite;
            v.SetHunger(startFill, true);
            while (eaten < total)
            {
                if (Dazed(v)) { yield return null; continue; } // vừa bị hất: đứng choáng, chưa ăn được
                int cluster;
                // ưu tiên cụm hạt chưa có ai đứng / nhắm
                var taken = Occupied(a.ObjectId);
                var target = _pot.DensestLanded(a.Color, tr.position, _bites.biteRadius, _bites.distancePenalty, out cluster, p => Free(p, taken));
                var fromHere = false;
                if (target == null)
                {
                    // chỉ còn cụm đã có con khác: gần thì đứng yên hút từ xa; xa thì đợi chút rồi mới nhảy qua
                    var any = _pot.DensestLanded(a.Color, tr.position, _bites.biteRadius, _bites.distancePenalty * 10f, out cluster);
                    if (any != null)
                    {
                        fromHere = _crowd != null && _crowd.FlatDistance(any.transform.position, tr.position) <= _bites.suckReach;
                        if (!fromHere && blocked < _bites.blockedWait)
                        {
                            blocked += Time.deltaTime;
                            yield return null;
                            continue;
                        }
                        target = any;
                    }
                }
                // dòng hạt còn đang rơi mà quanh đây mới lác đác vài hạt → đợi chút cho đủ một cụm rồi mới ngoạm
                if (target != null && cluster < _bites.seedsPerBiteMin && thinWait < _bites.waitForCluster && eaten + cluster < total)
                {
                    thinWait += Time.deltaTime;
                    yield return null;
                    continue;
                }
                thinWait = 0f;
                if (target == null)
                {
                    // hạt chưa rơi tới / đã hết: đứng chờ, quá lâu thì thôi
                    waited += Time.deltaTime;
                    if (waited > _bites.waitTimeout) break;
                    yield return null;
                    continue;
                }
                waited = 0f;
                blocked = 0f;
                var tp = target.transform.position;
                if (!fromHere) _claims[a.ObjectId] = tp;
                var flat = tp - tr.position;
                flat -= _pot.Up * Vector3.Dot(flat, _pot.Up);

                // hạt nằm ngoài tầm miệng → nhảy một bước nhỏ tới gần
                if (!fromHere && flat.magnitude > _bites.reach)
                {
                    var dest = StandNear(v, tp);
                    v.PlayAnim(_frogStates.jumpOff, 0.05f);
                    if (_bites.hopWindup > 0f) yield return new WaitForSeconds(_bites.hopWindup);
                    var hopTime = Mathf.Clamp(Vector3.Distance(tr.position, dest) / _bites.stepSpeed, _bites.hopTimeMin, _bites.hopTimeMax);
                    var r0 = tr.rotation;
                    var rDir = Look(dest - tr.position);
                    var p0 = tr.position;
                    // đường thẳng có con khác chắn → nhảy cao qua đầu nó, không húc vào
                    var arc = _crowd != null && _crowd.PathBlocked(p0, dest, Occupied(a.ObjectId)) ? _bites.hopOverHeight : _bites.stepHeight;
                    yield return Tween.Run(hopTime, k =>
                    {
                        if (!tr) return;
                        var p = Vector3.Lerp(p0, dest, k);
                        p += _pot.Up * (4f * arc * k * (1f - k));
                        tr.position = p;
                        tr.rotation = Quaternion.Slerp(r0, rDir, Mathf.Clamp01(k * 3f));
                    }, t => t);
                    v.PlayAnim(_frogStates.land, 0.05f);   // đáp xuống (ếch: nảy bẹp rồi bật lại)
                    if (!target || target.Taken) continue;
                    tp = target.transform.position;
                }

                // quay mặt về đúng hạt (lệch nhẹ ngẫu nhiên cho tự nhiên) rồi cúi ngoạm
                var face = Look(tp - tr.position) * Quaternion.Euler(0f, UnityEngine.Random.Range(-_bites.faceJitter, _bites.faceJitter), 0f);
                yield return Turn(tr, face);
                v.PlayAnim(_frogStates.eat, 0.05f);
                yield return new WaitForSeconds(_bites.headDownTime);
                // hút cả cụm quanh chỗ hạt dày đã nhắm (miệng đang chúi vào đó)
                var center = target ? target.transform.position : tr.position + tr.forward * _bites.mouthOffset;
                var want = UnityEngine.Random.Range(_bites.seedsPerBiteMin, _bites.seedsPerBiteMax + 1);
                var got = _pot.Bite(a.Color, center, _bites.gatherRadius, want, v.Mouth, total - eaten, v.HasMouthPoint, () => Sfx(SoundId.Bite));
                eaten += got;
                v.SetHunger(startFill + eaten / (float)(ppu * a.Appetite), true);
                while (unitsCounted < a.Units && (unitsCounted + 1) * ppu <= eaten) { unitsCounted++; _pot.CountEaten(1); }
                yield return new WaitForSeconds(_bites.biteTime - _bites.headDownTime);
                bites++;

                // thỉnh thoảng ngẩng lên ngó ra ngoài (quay nửa mặt về người chơi) rồi mới ngoạm tiếp
                if (eaten < total && bites % _bites.lookUpEvery == 0)
                {
                    var look = Quaternion.Slerp(tr.rotation, IdleRotation, 0.6f) * Quaternion.Euler(0f, UnityEngine.Random.Range(-_bites.lookYaw, _bites.lookYaw), 0f);
                    v.PlayAnim(_frogStates.idle, 0.1f);
                    yield return Turn(tr, look);
                    yield return new WaitForSeconds(_bites.lookTime);
                }
            }
            for (; unitsCounted < a.Units; unitsCounted++) _pot.CountEaten(1); // khớp đúng số Core đã tính
            v.SetHunger(a.Eaten / (float)a.Appetite, true);
        }

        /// <summary>Chỗ đứng cạnh hạt <paramref name="seed"/>, phía gần <paramref name="from"/>, cách một khoảng vừa tầm miệng.</summary>
        private Vector3 StandNear(BoardObjectView v, Vector3 seed)
        {
            var from = v.transform.position;
            // né chỗ con khác đang đứng
            if (_crowd != null) return _crowd.FreeStand(from, seed, _bites.standOff, _bites.standRadius, Occupied(v.Id));
            var away = from - seed;
            away -= _pot.Up * Vector3.Dot(away, _pot.Up);
            if (away.sqrMagnitude < 1e-4f) away = -_pot.Up;
            return _pot.OnFloor(seed + away.normalized * _bites.standOff, _bites.standRadius);
        }

        /// <summary>Điểm nhắm của dòng hạt: con ếch cùng màu (ưu tiên con đã ở trong nồi), không có thì gần tâm nồi.</summary>
        private Vector3 AimFor(int color)
        {
            BoardObjectView best = null;
            foreach (var kv in _onPot)
            {
                var b = kv.Value;
                if (b == null || b.ColorId != color) continue;
                if (best == null || (_inPot.Contains(kv.Key) && !_inPot.Contains(best.Id))) best = b;
            }
            if (best == null) return _pot.FreeSpot(color); // chưa có ếch cùng màu: đống riêng ở chỗ trống
            // ếch còn trên cọc: rơi vào phần nồi phía dưới cọc
            // rơi CẠNH ếch (lệch về phía lòng nồi), không rơi trùm lên người ếch — như bản gốc
            var bp = _pot.OnFloor(best.transform.position, 1.6f);
            var toCenter = _pot.Center - bp;
            return toCenter.sqrMagnitude < 1e-4f ? bp : bp + toCenter.normalized * Mathf.Min(_aimBesideFrog, toCenter.magnitude);
        }

        // ---------- ếch no: nhảy đi
        private IEnumerator FrogLeaves(int id)
        {
            BoardObjectView v;
            while (!_onPot.TryGetValue(id, out v)) yield return null;
            // chỉ nhảy đi khi đã ăn xong mọi mẻ (phun hạt giờ chạy song song nên phải chờ rõ ràng)
            while (v.Busy || Dazed(v) || PendingEats(id) > 0) yield return null;
            v.Busy = true;
            _departures++;
            _onPot.Remove(id);
            _inPot.Remove(id);
            LeaveSeat(id);   // phòng khi còn giữ chỗ (bình thường đã nhả lúc nhảy xuống nồi)
            v.SetHunger(1f, false);
            FrogFinished?.Invoke(v.transform.position); // App đếm combo, hiện chữ khen + âm feedback
            if (_celebration != null)
            {
                LastDepartedFrogColorId = v.ColorId;
                var crowned = v.Crowned;
                v.PlayAnim(_frogStates.idle);
                // chỉ con cuối cùng của màn thắng mới nhảy ra khoe lớn; các con khác ăn mừng ngay tại bàn cho khỏi che bàn chơi
                var grand = _session != null && _session.State == GameState.Won && _departures == _session.FrogsTotal;
                yield return _celebration.Perform(v, crowned, grand, CoinSurface, () => { _burst++; if (crowned) CrownCollected?.Invoke(); });
                if (v) Destroy(v.gameObject);
                yield break;
            }
            Feel(v, FrogMood.Wink);
            v.PlayAnim(_frogStates.leap);
            // nhảy về phía người xem (điểm đến đặt sát camera) → mặt hướng theo đường nhảy
            yield return Turn(v.transform, Look(_pot.LeavePoint - v.transform.position));
            Sfx(SoundId.FrogJump);
            yield return Tween.Jump(v.transform, _pot.LeavePoint, 2f, _timings.leaveTime);
            LastDepartedFrogColorId = v.ColorId;
            _burst++;
            Destroy(v.gameObject);
        }

        /// <summary>Màn ếch rơi: con thứ <c>index</c> trong hàng bắt đầu rơi (UI đổi hàng "sắp rơi").</summary>
        public event Action<int> DropStarted;

        /// <summary>Các con đang chờ đĩa trống, theo thứ tự trong hàng (con trước rơi trước).</summary>
        private readonly List<int> _dropWaiting = new List<int>();

        /// <summary>Đĩa trống thật: chưa ai giữ chỗ và không còn con nào đứng trên đó (con no đang nhảy đi chẳng hạn).</summary>
        private DropMarker _marker;
        private int _dropsStarted;
        /// <summary>Đĩa đã giữ cho từng con trong hàng (chờ hết nhịp bất ngờ rồi rơi).</summary>
        private readonly Dictionary<int, int> _dropSeat = new Dictionary<int, int>();

        /// <summary>
        /// Mũi tên trên ĐÚNG đĩa con kế tiếp sẽ rơi xuống. Đĩa được chọn một lần (đĩa trống, hoặc đĩa của con đã đủ
        /// phần) rồi giữ nguyên tới lúc ếch rơi — mũi tên không chạy qua lại. Chưa có đĩa nào sắp trống thì ẩn.
        /// </summary>
        private void UpdateDropMarker()
        {
            if (_dropMarker == null) return;
            var next = _dropsStarted;
            // ba con mở màn rơi ngay nên không cần báo trước
            if (_session == null || next < _pot.SeatCount || next >= _session.DropQueue.Count || _session.State == GameState.Lost)
            {
                if (_marker != null) _marker.Hide();
                return;
            }
            Fill(_seatOwners, _pot.SeatCount);
            if (!_dropSeat.TryGetValue(next, out var seat))
            {
                seat = _seatOwners.IndexOf(-1);
                for (var i = 0; seat < 0 && i < _seatOwners.Count; i++)
                    if (_fullFrogs.Contains(_seatOwners[i])) seat = i;
                if (seat < 0)
                {
                    if (_marker != null) _marker.Hide();
                    return;
                }
                _dropSeat[next] = seat; // chốt đĩa: con này sẽ rơi đúng vào đây
            }
            if (_marker == null) _marker = Instantiate(_dropMarker, transform);
            var cam = Camera.main;
            var up = cam != null ? cam.transform.up : Vector3.up;
            _marker.Show(_pot.SeatPoint(seat).position + up * _markerHeight, _factory.Palette.Get(_session.DropQueue[next]));
        }

        /// <summary>Số ếch no đã nổ xong (màn ếch rơi: con mới chỉ rơi sau khi con cũ nổ).</summary>
        private int _departures;
        private int _burst;

        private int FreeSeatForDrop()
        {
            Fill(_seatOwners, _pot.SeatCount);
            for (var i = 0; i < _seatOwners.Count; i++)
                if (SeatClear(i)) return i;
            return -1;
        }

        private bool SeatClear(int index)
        {
            Fill(_seatOwners, _pot.SeatCount);
            if (_seatOwners[index] != -1) return false;
            var seat = _pot.SeatPoint(index).position;
            foreach (var kv in _onPot)
            {
                var o = kv.Value;
                if (o == null || !o.gameObject.activeInHierarchy) continue;
                var d = o.transform.position - seat;
                d.y = 0f;
                if (d.magnitude < _dropClearance) return false;
            }
            return true;
        }

        // ---------- màn ếch rơi: một con mới rơi từ trên trời xuống đĩa chờ (hoặc lòng nồi nếu đĩa chưa trống)
        private IEnumerator DropFrog(FrogDropped d)
        {
            var spec = new ObjectSpec(ObjectKind.Frog, d.Color);
            var v = _factory.Create(d.ObjectId, spec, _pot.Center + Vector3.up * 50f, IdleRotation);
            _factory.Forget(d.ObjectId); // không thuộc bàn chơi
            v.gameObject.SetActive(false);
            v.Busy = true;
            _onPot[d.ObjectId] = v; // FrogEats / FrogLeaves chờ con này đáp xong (Busy)

            // chỉ rơi khi có một đĩa trống THẬT (con cũ đã ăn xong, nhảy đi khỏi đĩa), xếp lượt theo thứ tự trong hàng
            _dropWaiting.Add(d.Index);
            _dropWaiting.Sort();
            int seatIdx;
            while (true)
            {
                if (!v) { _dropWaiting.Remove(d.Index); yield break; }
                // con thứ i (sau 3 con đầu) chỉ rơi khi đã có đủ con cũ NỔ xong (không rơi ngay lúc thanh no đầy)
                var exploded = _burst >= d.Index - _pot.SeatCount + 1;
                seatIdx = -1;
                if (_dropWaiting[0] == d.Index && exploded)
                {
                    // đã có mũi tên thì rơi đúng đĩa đó
                    if (!_dropSeat.TryGetValue(d.Index, out var marked)) seatIdx = FreeSeatForDrop();
                    else if (SeatClear(marked)) seatIdx = marked;
                }
                if (seatIdx >= 0) break;
                yield return null;
            }
            _seatOwners[seatIdx] = d.ObjectId; // giữ đĩa ngay, con sau không tranh
            _seatOf[d.ObjectId] = seatIdx;
            _dropWaiting.Remove(d.Index);
            _dropSeat[d.Index] = seatIdx; // mũi tên lướt về đúng đĩa này
            // một nhịp ngẫu nhiên cho bất ngờ
            yield return new WaitForSeconds(UnityEngine.Random.Range(_dropDelay.x, _dropDelay.y));
            if (!v) yield break;

            var toPot = false;
            var to = SeatPosition(d.ObjectId);
            var from = to + Vector3.up * _dropHeight;
            _dropSeat.Remove(d.Index);
            _dropsStarted = Mathf.Max(_dropsStarted, d.Index + 1); // mũi tên chuyển sang con kế tiếp
            DropStarted?.Invoke(d.Index);
            Sfx(SoundId.DropWhoosh);

            var shadow = _dropShadow != null ? Instantiate(_dropShadow, to + Vector3.up * 0.03f, _dropShadow.transform.rotation, transform) : null;
            var shadowScale = shadow != null ? shadow.transform.localScale : Vector3.one;
            v.transform.SetPositionAndRotation(from, IdleRotation * Quaternion.Euler(0f, UnityEngine.Random.Range(-40f, 40f), 0f));
            v.gameObject.SetActive(true);
            v.PlayAnim(_frogStates.jumpOff, 0f);
            var spin = v.transform.rotation;
            yield return Tween.Run(_dropTime, k =>
            {
                if (!v) return;
                v.transform.position = Vector3.LerpUnclamped(from, to, k * k);
                v.transform.rotation = Quaternion.Slerp(spin, IdleRotation, k);
                if (shadow != null) shadow.transform.localScale = shadowScale * Mathf.Lerp(0.25f, 1f, k);
            }, t => t);
            if (shadow != null) Destroy(shadow);
            if (!v) yield break;

            v.transform.SetPositionAndRotation(to, IdleRotation);
            if (toPot) _inPot.Add(d.ObjectId);
            Sfx(SoundId.DropLand);
            if (_dropLand != null) Instantiate(_dropLand, to + Vector3.up * 0.1f, Quaternion.identity, transform);
            v.PlayAnim(_frogStates.land);
            v.SetHunger(0f, true);
            // mấy con đang ngồi gần giật mình nhún một cái
            foreach (var kv in _onPot)
            {
                var other = kv.Value;
                if (other == null || other == v || other.Busy) continue;
                if (Vector3.Distance(other.transform.position, to) < 3.2f) other.PlayAnim(_frogStates.land);
            }
            if (UnityEngine.Random.value < 0.3f) Feel(v, FrogMood.Shock);
            yield return new WaitForSeconds(0.2f);
            if (!v) yield break;
            v.PlayAnim(_frogStates.idle);
            v.Busy = false;
            if (toPot && PendingEats(d.ObjectId) == 0) Feel(v, FrogMood.Cry);
        }

        private IEnumerator Reveal(int id)
        {
            var v = _factory.Get(id);
            if (v == null) yield break;
            var s = v.transform.localScale;
            yield return Tween.Scale(v.transform, s * 1.15f, _timings.revealTime * 0.5f);
            Sfx(SoundId.Crack);
            v.SetHidden(false, null);
            RefreshSleep(false); // vừa lộ ra: chưa có đường thì dây leo mọc lên
            if (v.Kind == ObjectKind.Frog) v.PlayAnim(_frogStates.wake);
            yield return Tween.Scale(v.transform, s, _timings.revealTime * 0.5f, Tween.EaseOutBack);
            if (v.Kind == ObjectKind.Frog) { yield return new WaitForSeconds(0.6f); v.PlayAnim(_frogStates.idle); }
        }

        // ---------- thang máy (theo video): vật cuối rời sàn → cửa mở thành hố → cả lượt mới trồi lên → cửa khép, thang biến mất
        private IEnumerator ElevatorRise(ElevatorRose rose)
        {
            // dựng sẵn vật (đang giấu) để chạm / ngủ-thức tính được ngay, hiện khi cửa mở
            var items = new List<(BoardObjectView view, ObjectSpawned data)>();
            foreach (var o in rose.Objects)
            {
                var rot = o.Spec.Kind == ObjectKind.Frog ? _layout.Rotation * IdleRotation : _layout.Rotation;
                var v = _factory.Create(o.ObjectId, o.Spec, _layout.CellToWorld(o.Cell), rot);
                v.gameObject.SetActive(false);
                items.Add((v, o));
            }

            var view = _board.GetElevator(rose.ElevatorId);
            yield return new WaitForSeconds(_timings.elevatorDelay);
            if (view != null) { Sfx(SoundId.Elevator); yield return view.Open(); }

            Sfx(SoundId.Spawn);
            var down = -(_layout.Rotation * Vector3.up) * _timings.elevatorDepth;
            foreach (var (v, o) in items)
            {
                if (v == null) continue;
                v.gameObject.SetActive(true);
                if (v.Kind == ObjectKind.Frog) v.PlayAnim(o.Spec.Hidden ? _frogStates.sleep : _frogStates.idle, 0f);
            }
            yield return Tween.Run(_timings.elevatorRiseTime, k =>
            {
                foreach (var (v, o) in items)
                {
                    // đã bị chạm đi giữa chừng thì thôi kéo nó
                    if (v == null || _factory.Get(o.ObjectId) != v) continue;
                    v.transform.position = _layout.CellToWorld(o.Cell) + down * (1f - k);
                }
            }, Tween.EaseOutBack);
            RefreshSleep(false);
            if (view != null) yield return view.Close();
        }

        private IEnumerator Spawn(ObjectSpawned sp)
        {
            Sfx(SoundId.Spawn);
            var well = _board.GetWell(sp.WellId);
            var wellView = well != null ? well.GetComponent<WellView>() : null;
            if (wellView != null) wellView.Spit();
            var from = well != null ? well.transform.position : _layout.CellToWorld(sp.Cell);
            var rot = sp.Spec.Kind == ObjectKind.Frog ? _layout.Rotation * IdleRotation : _layout.Rotation;
            var v = _factory.Create(sp.ObjectId, sp.Spec, from, rot);
            if (v.Kind == ObjectKind.Frog) v.PlayAnim(sp.Spec.Hidden ? _frogStates.sleep : _frogStates.idle, 0f);
            var s = v.transform.localScale;
            v.transform.localScale = s * 0.3f;
            Track(Tween.Scale(v.transform, s, _timings.spawnSlideTime, Tween.EaseOutBack));
            var to = _layout.CellToWorld(sp.Cell);
            if (well != null) yield return Tween.Jump(v.transform, to, 0.55f, _timings.spawnSlideTime); // khạc ra theo cung
            else yield return Tween.Move(v.transform, to, _timings.spawnSlideTime, Tween.EaseOutQuad);
            RefreshSleep(false);
        }
    }
}
