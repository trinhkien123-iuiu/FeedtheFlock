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
    /// <summary>
    /// Diễn lại danh sách sự kiện Core trả về sau mỗi lần chạm. Không tự quyết định luật —
    /// chỉ biến <see cref="IGameEvent"/> thành chuyển động / animation / âm thanh.
    /// Nhiều lần chạm có thể diễn song song; hành động của cùng một con chim xếp hàng qua cờ Busy,
    /// còn chim ăn thì chờ hạt cùng màu chạm đáy rồi mổ dần (PeckLoop).
    /// </summary>
    public sealed class EventPlayer : MonoBehaviour
    {
        [Serializable]
        public sealed class Timings
        {
            [Tooltip("Tốc độ đi trên bàn (ô/giây)")] public float boardSpeed = 12f;
            [Tooltip("Tốc độ khối thức ăn trên ống (đơn vị/giây)")] public float chuteSpeed = 11f;
            public float birdJumpTime = 0.45f;
            [Tooltip("Tốc độ bay từ bàn lên cọc (đơn vị/giây)")] public float birdFlySpeed = 14f;
            public float birdJumpHeight = 1.6f;
            public float hopIntoPotTime = 0.35f;
            public float flyAwayTime = 0.9f;
            public float spawnSlideTime = 0.25f;
            public float revealTime = 0.25f;
            public float rejectShake = 0.12f;
            [Tooltip("Khối nhún lấy đà trước khi vọt đi")] public float foodAnticipation = 0.07f;
            [Tooltip("Hạt cùng màu đầu tiên chạm đáy → sau ngần này giây chim nhảy xuống mổ")] public float eatReactDelay = 0.5f;
        }

        [Serializable]
        public sealed class BirdStates
        {
            public string idle = "Idle 01 (Base)";
            [Tooltip("Đứng trong nồi chờ mẻ hạt tiếp")] public string lookAround = "Idle 02";
            public string run = "Run";
            public string jumpOff = "JumpOff";
            public string land = "Land";
            public string eat = "Eat";
            public string fly = "FlyIdle";
            public string sleep = "SleepIdle";
            public string toSleep = "RevealToSleep";
            public string wake = "SleepToReveal";
        }

        [Serializable]
        public sealed class Facing
        {
            [Tooltip("Góc Y để chim quay mặt về camera khi đứng yên (model gốc nhìn theo +Z, camera ở phía −Z → 180)")]
            public float idleYaw = 180f;
            [Tooltip("Thời gian xoay người khi đổi hướng")]
            public float turnTime = 0.12f;
        }

        [Serializable]
        public sealed class PeckStyle
        {
            [Tooltip("Hạt xa hơn tầm này thì nhảy một bước tới")] public float reach = 0.6f;
            [Tooltip("Đứng cách hạt bao xa khi mổ")] public float standOff = 0.38f;
            [Tooltip("Mỏ cách gốc chim bao xa (theo hướng mặt)")] public float beakOffset = 0.35f;
            [Tooltip("Bán kính quanh mỏ lấy hạt mỗi lần mổ")] public float peckRadius = 0.45f;
            public int seedsPerPeckMin = 3;
            public int seedsPerPeckMax = 6;
            [Tooltip("Mỗi nhát hút hạt trong bán kính này quanh chỗ mổ (gần trước) — rộng hơn peckRadius để gom cả hạt lác đác")] public float gatherRadius = 1.1f;
            [Tooltip("Chọn chỗ mổ: mỗi đơn vị khoảng cách trừ ngần này 'hạt' khi so độ dày cụm")] public float distancePenalty = 4f;
            [Tooltip("Quanh chỗ mổ chưa đủ seedsPerPeckMin hạt thì đợi tối đa ngần này giây cho hạt rơi thêm")] public float waitForCluster = 0.35f;
            [Tooltip("Thời gian từ lúc bắt đầu cúi tới lúc hạt vào mỏ")] public float headDownTime = 0.16f;
            [Tooltip("Một nhịp mổ dài bao lâu")] public float peckTime = 0.42f;
            [Tooltip("Mặt lệch ngẫu nhiên tối đa so với hướng hạt (độ)")] public float faceJitter = 18f;
            [Tooltip("Mổ bao nhiêu nhịp thì ngẩng lên ngó một lần")] public int lookUpEvery = 3;
            public float lookTime = 0.3f;
            [Tooltip("Khi ngẩng lên, lệch ngẫu nhiên quanh hướng nhìn ra người chơi (độ)")] public float lookYaw = 35f;
            public float stepSpeed = 3.2f;
            public float stepHeight = 0.18f;
            [Tooltip("Không có hạt quá ngần này giây thì thôi")] public float waitTimeout = 3f;
        }

        [SerializeField] private BoardLayout _layout;
        [SerializeField] private BoardObjectFactory _factory;
        [SerializeField] private BoardBuilder _board;
        [SerializeField] private PotView _pot;
        [SerializeField] private Timings _timings = new Timings();
        [SerializeField] private BirdStates _birdStates = new BirdStates();
        [SerializeField] private Facing _facing = new Facing();
        [SerializeField] private PeckStyle _peck = new PeckStyle();
        [Tooltip("Âm thanh (để trống = im lặng)")]
        [SerializeField] private SoundPlayer _sound;
        [Tooltip("Dòng hạt rơi cách chim cùng màu bao xa (về phía lòng nồi)")]
        [SerializeField, Min(0f)] private float _aimBesideBird = 0.75f;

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
        /// <summary>Chim đã nhảy xuống nồi (ở lại tới khi no).</summary>
        private readonly HashSet<int> _inPot = new HashSet<int>();
        /// <summary>Số mẻ ăn Core đã báo mà chim chưa diễn xong.</summary>
        private readonly Dictionary<int, int> _pendingEats = new Dictionary<int, int>();
        private int PendingEats(int id) => _pendingEats.TryGetValue(id, out var n) ? n : 0;
        private IGameSessionReadOnly _session;
        private int _running;

        /// <summary>Không còn chuyển động nào đang diễn.</summary>
        public bool IsIdle => _running == 0;

        public event Action<IGameEvent> Played;

        public void ResetLevel(IGameSessionReadOnly session)
        {
            StopAllCoroutines();
            _running = 0;
            _onPot.Clear();
            _inPot.Clear();
            _pendingEats.Clear();
            _perchOf.Clear();
            _factory.ClearAll();
            _pot.ResetPot(session.Rules.PotCapacity);
            _session = session;
            foreach (var o in session.Board.Objects)
            {
                var rot = o.Kind == ObjectKind.Bird ? _layout.Rotation * IdleRotation : _layout.Rotation;
                var v = _factory.Create(o.Id, new ObjectSpec(o.Kind, o.Color, o.Hidden), _layout.CellToWorld(o.Position), rot);
                if (o.Kind == ObjectKind.Bird) v.PlayAnim(_birdStates.idle, 0f);
            }
            RefreshSleep(true);
        }

        /// <summary>
        /// Chim chưa có đường ra thì ngủ (mắt nhắm), có đường thì thức dậy — như bản gốc.
        /// Chỉ là hiển thị: hỏi Core xem ô của chim có đường tới cửa ra không.
        /// </summary>
        private void RefreshSleep(bool instant)
        {
            if (_session == null) return;
            foreach (var v in _factory.OnBoard)
            {
                if (v.Busy) continue;
                if (!_session.Board.TryGet(v.Id, out var o)) continue;
                var free = !o.Hidden && _session.HasExitPath(o.Position);
                if (v.Kind == ObjectKind.Food) { v.SetWobble(free); continue; } // khối chạm được thì nhún lắc nhẹ
                v.SetAsleep(!free, instant, _birdStates.sleep, _birdStates.toSleep, _birdStates.wake, _birdStates.idle);
            }
        }

        public void Play(IReadOnlyList<IGameEvent> events)
        {
            // Mỗi lần chạm = 1 chuỗi; trong chuỗi, vật rời bàn trước rồi mới tới nồi / chim ăn.
            Track(PlayBatch(events));
        }

        private void Track(IEnumerator routine) => StartCoroutine(Tracked(routine));

        /// <summary>Một con chim ăn no, bắt đầu bay đi (vị trí thế giới lúc đó).</summary>
        public event Action<Vector3> BirdFinished;

        private void Sfx(SoundId id) { if (_sound != null) _sound.Play(id); }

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
                        if (rv != null && !rv.Busy) Track(Tween.Shake(rv.transform, _timings.rejectShake, 0.3f));
                        Sfx(SoundId.Rejected);
                        break;

                    case ObjectExited x:
                        var v = _factory.Get(x.ObjectId);
                        _factory.Forget(x.ObjectId);
                        if (v == null) break;
                        v.Busy = true;
                        if (x.Kind == ObjectKind.Food) { food = v; foodTrip = FoodToGrinder(v, x.Path, UnitsOf(events)); Sfx(SoundId.FoodTap); }
                        else { _onPot[x.ObjectId] = v; Track(BirdLeavesBoard(v, x.Path)); Sfx(SoundId.Chirp); }
                        break;

                    case BirdSeated b:
                        _perchOf[b.ObjectId] = b.Perch;
                        break;

                    case BirdAte ate:
                        // biết trước chim còn mẻ nào sắp ăn → ăn xong mẻ này thì ở lại trong nồi chứ không về cọc
                        _pendingEats[ate.ObjectId] = PendingEats(ate.ObjectId) + 1;
                        break;

                    case ObjectRevealed rev:
                        Track(Reveal(rev.ObjectId));
                        break;

                    case ObjectSpawned sp:
                        Track(Spawn(sp));
                        break;
                }
                Played?.Invoke(e);
            }
            RefreshSleep(false);

            // 2) Phần nồi, theo đúng thứ tự Core: hạt đổ vào → chim ăn → chim no bay đi.
            if (foodTrip != null)
            {
                yield return foodTrip;
            }
            foreach (var e in events)
            {
                switch (e)
                {
                    case SeedsAdded s:
                        // phun chạy song song: chim cùng màu bắt đầu chờ hạt ngay, mổ khi hạt đầu tiên chạm đáy (máy nghiền tự xếp hàng qua AcquireGrinder)
                        Track(_pot.Spray(s.Color, _factory.Palette.Get(s.Color), s.Units, AimFor(s.Color), food != null ? food.transform : null));
                        break;
                    case BirdAte a:
                        Track(BirdEats(a));
                        break;
                    case BirdLeft l:
                        Track(BirdFliesAway(l.ObjectId));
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
            _pot.CountIn(units); // bộ đếm tăng ngay khi khối vào máy (như bản gốc)
            yield return _pot.EnterGrinder(t); // khối nằm trong cửa kính, bị ép trong lúc phun (PlayBatch → Spray)
        }

        // ---------- chim: chạy tới hàng trên cùng → cất cánh bay thẳng một cung lên cọc (không dừng ở mép bàn)
        private IEnumerator BirdLeavesBoard(BoardObjectView v, IReadOnlyList<GridPos> path)
        {
            v.CancelPendingAnim();
            if (path.Count > 1)
            {
                var pts = new List<Vector3>();
                foreach (var c in path) pts.Add(_layout.CellToWorld(c));
                v.PlayAnim(_birdStates.run);
                yield return Tween.Path(v.transform, pts, _timings.boardSpeed, true);
            }

            var target = _pot.Perch(PerchOf(v.Id));
            yield return FlyTo(v, target.position, IdleRotation);
            v.PlayAnim(_birdStates.land);
            v.SetHunger(0f, true);
            yield return new WaitForSeconds(0.15f);
            v.PlayAnim(_birdStates.idle);
            v.Busy = false;
        }

        /// <summary>
        /// Bay một cung liền mạch tới <paramref name="to"/>: vừa bay vừa quay người theo hướng bay,
        /// gần đáp thì xoay dần sang <paramref name="landRotation"/> — không dừng lại quay người trước khi cất cánh.
        /// </summary>
        private IEnumerator FlyTo(BoardObjectView v, Vector3 to, Quaternion landRotation)
        {
            var tr = v.transform;
            var from = tr.position;
            var startRot = tr.rotation;
            var travelRot = Look(to - from);
            var dist = Vector3.Distance(from, to);
            var duration = Mathf.Max(_timings.birdJumpTime, dist / _timings.birdFlySpeed);
            var height = _timings.birdJumpHeight + dist * 0.12f;
            v.PlayAnim(_birdStates.jumpOff, 0.05f);
            var flapping = false;
            var flapSound = _sound != null ? _sound.PlayFlap() : null;
            yield return Tween.Run(duration, k =>
            {
                if (!tr) return;
                var p = Vector3.Lerp(from, to, k);
                p.y += 4f * height * k * (1f - k);
                tr.position = p;
                // 0→25%: quay theo hướng bay; 70→100%: quay sang hướng đứng trên cọc
                var r = Quaternion.Slerp(startRot, travelRot, Mathf.Clamp01(k / 0.25f));
                tr.rotation = Quaternion.Slerp(r, landRotation, Mathf.Clamp01((k - 0.7f) / 0.3f));
                if (!flapping && k > 0.15f) { flapping = true; v.PlayAnim(_birdStates.fly, 0.1f); }
            }, t => t); // giữ đà chạy → bay liền mạch, không tăng tốc lại từ 0
            if (_sound != null) _sound.Stop(flapSound);
        }

        /// <summary>Quay mặt theo hướng nhảy rồi nhảy parabol tới đích.</summary>
        private IEnumerator JumpTo(BoardObjectView v, Vector3 to, float height, float duration)
        {
            v.PlayAnim(_birdStates.jumpOff);
            yield return Turn(v.transform, Look(to - v.transform.position));
            yield return Tween.Jump(v.transform, to, height, duration);
        }

        private readonly Dictionary<int, int> _perchOf = new Dictionary<int, int>();
        private int PerchOf(int birdId) => _perchOf.TryGetValue(birdId, out var p) ? p : 0;

        // ---------- chim ăn: nhảy vào nồi, hút hạt, thanh no tăng
        private IEnumerator BirdEats(BirdAte a)
        {
            BoardObjectView v;
            while (!_onPot.TryGetValue(a.ObjectId, out v)) yield return null;
            while (v.Busy) yield return null;
            v.Busy = true;

            // Hạt cùng màu đầu tiên chạm đáy → sau một nhịp ngắn chim nhảy xuống mổ (không đợi máy nghiền xong)
            if (!_pot.HasLandedSeeds(a.Color))
            {
                while (!_pot.HasLandedSeeds(a.Color)) yield return null;
                yield return new WaitForSeconds(_timings.eatReactDelay);
            }

            // Nhảy xuống nồi, đáp cạnh hạt cùng màu gần nhất (chim đã ở trong nồi thì bỏ qua bước này).
            if (!_inPot.Contains(a.ObjectId))
            {
                int firstCount; var first = _pot.DensestLanded(a.Color, v.transform.position, _peck.peckRadius, _peck.distancePenalty, out firstCount);
                var fp = first != null ? first.transform.position : _pot.Center;
                yield return JumpTo(v, StandNear(v.transform.position, fp), _timings.birdJumpHeight * 0.6f, _timings.hopIntoPotTime);
                _inPot.Add(a.ObjectId);
            }
            yield return PeckLoop(v, a);
            _pendingEats[a.ObjectId] = PendingEats(a.ObjectId) - 1;
            if (a.Eaten < a.Appetite)
            {
                if (PendingEats(a.ObjectId) > 0)
                {
                    // còn mẻ hạt cùng màu đang tới → đứng trong nồi ngó quanh chờ (không về cọc)
                    v.PlayAnim(_birdStates.lookAround);
                }
                else
                {
                    // hết hạt, chưa no → nhảy về cọc, quay mặt ra người chơi, chờ lượt sau
                    _inPot.Remove(a.ObjectId);
                    var perch = _pot.Perch(PerchOf(a.ObjectId));
                    yield return JumpTo(v, perch.position, _timings.birdJumpHeight * 0.6f, _timings.hopIntoPotTime);
                    v.PlayAnim(_birdStates.land);
                    yield return Turn(v.transform, IdleRotation);
                    v.PlayAnim(_birdStates.idle);
                }
            }
            v.Busy = false;
        }

        /// <summary>
        /// Mổ như bản gốc: tìm hạt cùng màu gần nhất → (xa quá thì nhảy một bước nhỏ tới) → quay mặt về đúng hạt đó →
        /// cúi mổ vài hạt quanh mỏ → thỉnh thoảng ngẩng lên ngó ra ngoài → lặp lại tới khi ăn đủ phần Core đã tính.
        /// </summary>
        private IEnumerator PeckLoop(BoardObjectView v, BirdAte a)
        {
            var tr = v.transform;
            var ppu = _pot.PiecesPerUnit;
            var total = a.Units * ppu;
            var eaten = 0;
            var unitsCounted = 0;
            var pecks = 0;
            var waited = 0f;
            var thinWait = 0f;
            var startFill = (a.Eaten - a.Units) / (float)a.Appetite;
            v.SetHunger(startFill, true);
            while (eaten < total)
            {
                int cluster;
                var target = _pot.DensestLanded(a.Color, tr.position, _peck.peckRadius, _peck.distancePenalty, out cluster);
                // dòng hạt còn đang rơi mà quanh đây mới lác đác vài hạt → đợi chút cho đủ một cụm rồi mới mổ
                if (target != null && cluster < _peck.seedsPerPeckMin && thinWait < _peck.waitForCluster && eaten + cluster < total)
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
                    if (waited > _peck.waitTimeout) break;
                    yield return null;
                    continue;
                }
                waited = 0f;
                var tp = target.transform.position;
                var flat = tp - tr.position;
                flat -= _pot.Up * Vector3.Dot(flat, _pot.Up);

                // hạt nằm ngoài tầm mỏ → nhảy một bước nhỏ tới gần
                if (flat.magnitude > _peck.reach)
                {
                    var dest = StandNear(tr.position, tp);
                    v.PlayAnim(_birdStates.jumpOff, 0.05f);
                    var hopTime = Mathf.Clamp(Vector3.Distance(tr.position, dest) / _peck.stepSpeed, 0.18f, 0.45f);
                    var r0 = tr.rotation;
                    var rDir = Look(dest - tr.position);
                    var p0 = tr.position;
                    yield return Tween.Run(hopTime, k =>
                    {
                        if (!tr) return;
                        var p = Vector3.Lerp(p0, dest, k);
                        p += _pot.Up * (4f * _peck.stepHeight * k * (1f - k));
                        tr.position = p;
                        tr.rotation = Quaternion.Slerp(r0, rDir, Mathf.Clamp01(k * 3f));
                    }, t => t);
                    if (!target || target.Taken) continue;
                    tp = target.transform.position;
                }

                // quay mặt về đúng hạt (lệch nhẹ ngẫu nhiên cho tự nhiên) rồi cúi mổ
                var face = Look(tp - tr.position) * Quaternion.Euler(0f, UnityEngine.Random.Range(-_peck.faceJitter, _peck.faceJitter), 0f);
                yield return Turn(tr, face);
                v.PlayAnim(_birdStates.eat, 0.05f);
                yield return new WaitForSeconds(_peck.headDownTime);
                // hút cả cụm quanh chỗ hạt dày đã nhắm (mỏ đang chúi vào đó)
                var center = target ? target.transform.position : tr.position + tr.forward * _peck.beakOffset;
                var want = UnityEngine.Random.Range(_peck.seedsPerPeckMin, _peck.seedsPerPeckMax + 1);
                var got = _pot.Peck(a.Color, center, _peck.gatherRadius, want, tr, total - eaten);
                eaten += got;
                if (got > 0) Sfx(SoundId.Peck);
                v.SetHunger(startFill + eaten / (float)(ppu * a.Appetite), true);
                while (unitsCounted < a.Units && (unitsCounted + 1) * ppu <= eaten) { unitsCounted++; _pot.CountEaten(1); }
                yield return new WaitForSeconds(_peck.peckTime - _peck.headDownTime);
                pecks++;

                // thỉnh thoảng ngẩng lên ngó ra ngoài (quay nửa mặt về người chơi) rồi mới mổ tiếp
                if (eaten < total && pecks % _peck.lookUpEvery == 0)
                {
                    var look = Quaternion.Slerp(tr.rotation, IdleRotation, 0.6f) * Quaternion.Euler(0f, UnityEngine.Random.Range(-_peck.lookYaw, _peck.lookYaw), 0f);
                    v.PlayAnim(_birdStates.idle, 0.1f);
                    yield return Turn(tr, look);
                    yield return new WaitForSeconds(_peck.lookTime);
                }
            }
            for (; unitsCounted < a.Units; unitsCounted++) _pot.CountEaten(1); // khớp đúng số Core đã tính
            v.SetHunger(a.Eaten / (float)a.Appetite, true);
        }

        /// <summary>Chỗ đứng cạnh hạt <paramref name="seed"/>, phía gần <paramref name="from"/>, cách một khoảng vừa tầm mỏ.</summary>
        private Vector3 StandNear(Vector3 from, Vector3 seed)
        {
            var away = from - seed;
            away -= _pot.Up * Vector3.Dot(away, _pot.Up);
            if (away.sqrMagnitude < 1e-4f) away = -_pot.Up;
            return _pot.OnFloor(seed + away.normalized * _peck.standOff, 2.1f);
        }

        /// <summary>Điểm nhắm của dòng hạt: con chim cùng màu (ưu tiên con đã ở trong nồi), không có thì gần tâm nồi.</summary>
        private Vector3 AimFor(int color)
        {
            BoardObjectView best = null;
            foreach (var kv in _onPot)
            {
                var b = kv.Value;
                if (b == null || b.ColorId != color) continue;
                if (best == null || (_inPot.Contains(kv.Key) && !_inPot.Contains(best.Id))) best = b;
            }
            if (best == null) return _pot.FreeSpot(color); // chưa có chim cùng màu: đống riêng ở chỗ trống
            // chim còn trên cọc: rơi vào phần nồi phía dưới cọc
            // rơi CẠNH chim (lệch về phía lòng nồi), không rơi trùm lên người chim — như bản gốc
            var bp = _pot.OnFloor(best.transform.position, 1.6f);
            var toCenter = _pot.Center - bp;
            return toCenter.sqrMagnitude < 1e-4f ? bp : bp + toCenter.normalized * Mathf.Min(_aimBesideBird, toCenter.magnitude);
        }

        // ---------- chim no: bay đi
        private IEnumerator BirdFliesAway(int id)
        {
            BoardObjectView v;
            while (!_onPot.TryGetValue(id, out v)) yield return null;
            // chỉ bay đi khi đã ăn xong mọi mẻ (phun hạt giờ chạy song song nên phải chờ rõ ràng)
            while (v.Busy || PendingEats(id) > 0) yield return null;
            v.Busy = true;
            _onPot.Remove(id);
            _inPot.Remove(id);
            v.SetHunger(1f, false);
            BirdFinished?.Invoke(v.transform.position); // App đếm combo, hiện chữ khen + âm feedback
            v.PlayAnim(_birdStates.fly);
            // bay về phía người xem (điểm bay đi đặt sát camera) → mặt hướng theo đường bay
            yield return Turn(v.transform, Look(_pot.FlyAwayPoint - v.transform.position));
            var flap = _sound != null ? _sound.PlayFlap() : null;
            yield return Tween.Jump(v.transform, _pot.FlyAwayPoint, 2f, _timings.flyAwayTime);
            if (_sound != null) _sound.Stop(flap);
            Destroy(v.gameObject);
        }

        private IEnumerator Reveal(int id)
        {
            var v = _factory.Get(id);
            if (v == null) yield break;
            var s = v.transform.localScale;
            yield return Tween.Scale(v.transform, s * 1.15f, _timings.revealTime * 0.5f);
            Sfx(SoundId.Crack);
            v.SetHidden(false, null);
            if (v.Kind == ObjectKind.Bird) v.PlayAnim(_birdStates.wake);
            yield return Tween.Scale(v.transform, s, _timings.revealTime * 0.5f, Tween.EaseOutBack);
            if (v.Kind == ObjectKind.Bird) { yield return new WaitForSeconds(0.6f); v.PlayAnim(_birdStates.idle); }
        }

        private IEnumerator Spawn(ObjectSpawned sp)
        {
            var well = _board.GetWell(sp.WellId);
            var from = well != null ? well.transform.position : _layout.CellToWorld(sp.Cell);
            var rot = sp.Spec.Kind == ObjectKind.Bird ? _layout.Rotation * IdleRotation : _layout.Rotation;
            var v = _factory.Create(sp.ObjectId, sp.Spec, from, rot);
            if (v.Kind == ObjectKind.Bird) v.PlayAnim(sp.Spec.Hidden ? _birdStates.sleep : _birdStates.idle, 0f);
            var s = v.transform.localScale;
            v.transform.localScale = s * 0.3f;
            Track(Tween.Scale(v.transform, s, _timings.spawnSlideTime, Tween.EaseOutBack));
            yield return Tween.Move(v.transform, _layout.CellToWorld(sp.Cell), _timings.spawnSlideTime, Tween.EaseOutQuad);
        }
    }
}
