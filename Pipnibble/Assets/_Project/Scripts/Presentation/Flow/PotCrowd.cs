using System;
using System.Collections.Generic;
using UnityEngine;
using WTF.Presentation.Objects;
using WTF.Presentation.Pot;

namespace WTF.Presentation.Flow
{
    /// <summary>
    /// Va chạm giữa các con ếch đứng trong nồi: không con nào đi xuyên con nào (đẩy tách nhau trên mặt đáy),
    /// đụng mạnh thì random một con "khỏe hơn" hất con kia lùi ra và làm nó chóng mặt (sao bay quanh đầu).
    /// Chỉ là hiển thị — không đụng luật chơi. Tự diễn bằng toạ độ vì ếch di chuyển bằng code, không dùng Rigidbody.
    /// </summary>
    public sealed class PotCrowd : MonoBehaviour
    {
        [SerializeField] private PotView _pot;

        [Header("Thân ếch")]
        [Tooltip("Bán kính thân (đơn vị thế giới) — hai con gần nhau hơn 2 lần số này là đẩy nhau")]
        [SerializeField, Min(0.1f)] private float _bodyRadius = 0.6f;
        [Tooltip("Ếch bị đẩy không ra xa tâm nồi quá mức này")]
        [SerializeField, Min(0.1f)] private float _floorRadius = 1.8f;
        [Tooltip("Cao hơn đáy quá ngần này = đang nhảy trên không, không tính va chạm")]
        [SerializeField, Min(0.05f)] private float _airHeight = 0.45f;

        [Header("Hất nhau")]
        [Tooltip("Hai con lấn vào nhau sâu hơn ngần này mới tính là đụng mạnh")]
        [SerializeField, Min(0.01f)] private float _bumpDepth = 0.08f;
        [Tooltip("Xác suất một cú đụng thành cú hất (còn lại chỉ chen nhẹ)")]
        [SerializeField, Range(0f, 1f)] private float _bumpChance = 0.4f;
        [Tooltip("Một cặp vừa đụng nhau thì nghỉ ngần này giây")]
        [SerializeField, Min(0f)] private float _pairCooldown = 5f;
        [Tooltip("Cả nồi: sau một cú hất, ngần này giây mới có cú hất khác (đỡ loạn)")]
        [SerializeField, Min(0f)] private float _bumpGap = 3.5f;
        [Tooltip("Con thua bị hất lùi bao xa / trong bao lâu")]
        [SerializeField, Min(0f)] private float _knockDistance = 0.75f;
        [SerializeField, Min(0.05f)] private float _knockTime = 0.25f;
        [Tooltip("Chóng mặt bao lâu (đứng lắc, tạm ngừng ăn)")]
        [SerializeField, Min(0f)] private float _dizzyTime = 1.1f;
        [Tooltip("Chùm sao quay trên đầu con bị chóng mặt (để trống = không hiện)")]
        [SerializeField] private GameObject _dizzyStars;

        private struct Knock { public Vector3 Dir; public float Time; }

        private readonly Dictionary<BoardObjectView, float> _dazed = new Dictionary<BoardObjectView, float>();
        private readonly Dictionary<BoardObjectView, Knock> _knocks = new Dictionary<BoardObjectView, Knock>();
        private readonly Dictionary<long, float> _pairNext = new Dictionary<long, float>();
        private readonly HashSet<long> _touching = new HashSet<long>();
        private readonly List<BoardObjectView> _ground = new List<BoardObjectView>();
        private readonly List<GameObject> _stars = new List<GameObject>();

        private float _nextBump;

        [Header("Chạm nhẹ (không hất)")]
        [Tooltip("Tia sao bắn ra chỗ hai con đụng nhau (để trống = không hiện)")]
        [SerializeField] private GameObject _hitPuff;
        [Tooltip("Một cặp cọ nhau liên tục thì ngần này giây mới bắn tia lần nữa")]
        [SerializeField, Min(0f)] private float _puffCooldown = 1.2f;

        private readonly Dictionary<long, float> _pairPuff = new Dictionary<long, float>();

        /// <summary>Khoảng cách tâm tối thiểu giữa hai con.</summary>
        public float Spacing => _bodyRadius * 2f;

        /// <summary>Hai con vừa đụng nhau (con a, con b) — kể cả cú không hất.</summary>
        public event Action<BoardObjectView, BoardObjectView> Touched;

        /// <summary>(con thắng, con bị hất).</summary>
        public event Action<BoardObjectView, BoardObjectView> Bumped;

        public bool IsDazed(BoardObjectView v) => v != null && _dazed.TryGetValue(v, out var until) && Time.time < until;

        public void Clear()
        {
            _dazed.Clear();
            _knocks.Clear();
            _pairNext.Clear();
            _pairPuff.Clear();
            _touching.Clear();
            _nextBump = 0f;
            foreach (var s in _stars) if (s != null) Destroy(s);
            _stars.Clear();
        }

        private Vector3 Flat(Vector3 v) => v - _pot.Up * Vector3.Dot(v, _pot.Up);

        private float Height(Vector3 p) => Vector3.Dot(p - _pot.Center, _pot.Up);

        /// <summary>Đưa về trong lòng nồi nhưng giữ nguyên độ cao.</summary>
        private Vector3 KeepInside(Vector3 p) => _pot.OnFloor(p, _floorRadius) + _pot.Up * Height(p);

        /// <summary>
        /// Chỗ đứng cách <paramref name="seed"/> một khoảng <paramref name="distance"/>, ưu tiên phía <paramref name="from"/>,
        /// xoay dần quanh hạt tới khi không đè lên chỗ nào trong <paramref name="occupied"/>.
        /// </summary>
        public Vector3 FreeStand(Vector3 from, Vector3 seed, float distance, float maxRadius, IReadOnlyList<Vector3> occupied)
        {
            var away = Flat(from - seed);
            if (away.sqrMagnitude < 1e-4f) away = -Flat(Vector3.forward);
            away.Normalize();
            var best = _pot.OnFloor(seed + away * distance, maxRadius);
            var bestGap = -1f;
            foreach (var angle in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                var p = _pot.OnFloor(seed + Quaternion.AngleAxis(angle, _pot.Up) * away * distance, maxRadius);
                var gap = float.MaxValue;
                foreach (var o in occupied) gap = Mathf.Min(gap, FlatDistance(o, p));
                if (gap >= _bodyRadius * 1.9f) return p;
                if (gap > bestGap) { bestGap = gap; best = p; }
            }
            return best;
        }

        /// <summary>Khoảng cách giữa hai điểm tính trên mặt đáy nồi.</summary>
        public float FlatDistance(Vector3 a, Vector3 b) => Flat(a - b).magnitude;

        /// <summary>Đường nhảy thẳng từ a tới b có quẹt qua chỗ ai đang đứng không.</summary>
        public bool PathBlocked(Vector3 a, Vector3 b, IReadOnlyList<Vector3> occupied)
        {
            var ab = Flat(b - a);
            foreach (var o in occupied)
            {
                var ao = Flat(o - a);
                var t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(ao, ab) / ab.sqrMagnitude) : 0f;
                if (t > 0.05f && (ao - ab * t).magnitude < Spacing * 0.85f) return true;
            }
            return false;
        }

        /// <summary>Gọi mỗi khung SAU khi các chuyển động đã đặt vị trí (LateUpdate): hất, rồi đẩy tách.</summary>
        public void Resolve(IReadOnlyList<BoardObjectView> inPot)
        {
            var dt = Time.deltaTime;
            if (dt <= 0f) return;
            _ground.Clear();
            foreach (var v in inPot)
                if (v != null && Height(v.transform.position) < _airHeight) _ground.Add(v);

            foreach (var v in _ground)
            {
                if (!_knocks.TryGetValue(v, out var k)) continue;
                // lùi nhanh lúc đầu rồi chậm dần (tổng đúng _knockDistance)
                var a = Mathf.Clamp01(k.Time / _knockTime);
                k.Time += dt;
                var b = Mathf.Clamp01(k.Time / _knockTime);
                var step = (1f - (1f - b) * (1f - b)) - (1f - (1f - a) * (1f - a));
                v.transform.position = KeepInside(v.transform.position + k.Dir * (_knockDistance * step));
                if (b >= 1f) _knocks.Remove(v); else _knocks[v] = k;
            }

            var min = _bodyRadius * 2f;
            for (var pass = 0; pass < 6; pass++)
            {
                for (var i = 0; i < _ground.Count; i++)
                {
                    for (var j = i + 1; j < _ground.Count; j++)
                    {
                        var a = _ground[i];
                        var b = _ground[j];
                        var delta = Flat(b.transform.position - a.transform.position);
                        var dist = delta.magnitude;
                        var pair = Pair(a, b);
                        if (dist >= min)
                        {
                            if (dist > min + 0.1f) _touching.Remove(pair);
                            continue;
                        }
                        var dir = dist > 1e-3f ? delta / dist : Flat(Vector3.right).normalized;
                        var depth = min - dist;
                        if (pass == 0 && depth >= _bumpDepth && _touching.Add(pair))
                        {
                            Puff(a, b, pair);
                            TryBump(a, b, dir, pair);
                        }
                        a.transform.position = KeepInside(a.transform.position - dir * (depth * 0.5f));
                        b.transform.position = KeepInside(b.transform.position + dir * (depth * 0.5f));
                        // sát thành nồi nên không lùi được: con còn lại nhường nốt
                        var left = min - Flat(b.transform.position - a.transform.position).magnitude;
                        if (left > 0.02f)
                        {
                            var inner = Flat(a.transform.position - _pot.Center).sqrMagnitude < Flat(b.transform.position - _pot.Center).sqrMagnitude ? a : b;
                            inner.transform.position = KeepInside(inner.transform.position + (inner == a ? -dir : dir) * left);
                        }
                    }
                }
            }
        }

        private static long Pair(BoardObjectView a, BoardObjectView b) =>
            ((long)Mathf.Min(a.Id, b.Id) << 32) | (uint)Mathf.Max(a.Id, b.Id);

        /// <summary>Đụng nhau là phải thấy: tia sao nhỏ ở giữa hai con.</summary>
        private void Puff(BoardObjectView a, BoardObjectView b, long pair)
        {
            if (_pairPuff.TryGetValue(pair, out var next) && Time.time < next) return;
            _pairPuff[pair] = Time.time + _puffCooldown;
            if (_hitPuff != null)
            {
                var fx = Instantiate(_hitPuff, (a.transform.position + b.transform.position) * 0.5f, Quaternion.identity);
                _stars.RemoveAll(s => s == null);
                _stars.Add(fx);
            }
            Touched?.Invoke(a, b);
        }

        private void TryBump(BoardObjectView a, BoardObjectView b, Vector3 aToB, long pair)
        {
            if (_pairNext.TryGetValue(pair, out var next) && Time.time < next) return;
            if (IsDazed(a) || IsDazed(b)) return;
            _pairNext[pair] = Time.time + _pairCooldown;
            if (Time.time < _nextBump || UnityEngine.Random.value > _bumpChance) return;
            _nextBump = Time.time + _bumpGap;

            var aWins = UnityEngine.Random.value < 0.5f; // random con nào mạnh hơn
            var winner = aWins ? a : b;
            var loser = aWins ? b : a;
            _knocks[loser] = new Knock { Dir = aWins ? aToB : -aToB };
            _dazed[loser] = Time.time + _dizzyTime;
            var motion = loser.GetComponent<FrogMotion>();
            if (motion != null) motion.Daze(_dizzyTime);
            if (_dizzyStars != null)
            {
                var stars = Instantiate(_dizzyStars, loser.transform.position, Quaternion.identity);
                var orbit = stars.GetComponent<OrbitStars>();
                if (orbit != null) orbit.Follow(loser.transform, _dizzyTime);
                else Destroy(stars, _dizzyTime);
                _stars.RemoveAll(s => s == null);
                _stars.Add(stars);
            }
            Bumped?.Invoke(winner, loser);
        }
    }
}
