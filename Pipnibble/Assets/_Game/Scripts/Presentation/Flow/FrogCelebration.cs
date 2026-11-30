using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WTF.Presentation.Audio;
using WTF.Presentation.Objects;
using WTF.Presentation.Pot;

namespace WTF.Presentation.Flow
{
    /// <summary>
    /// Tiết mục chia tay của ếch ăn no: bật vọt lên thật cao rồi lao chếch ra giữa bàn chơi, quay ra người chơi nháy một
    /// mắt, rồi nổ phép + pháo giấy và biến mất. Ếch đội vương miện thì nổ pháo hoa xu: xu bay tung rồi rơi lã chã xuống nước (bắn nước, chìm) và
    /// lên bãi cỏ (nảy keng keng).
    /// </summary>
    public sealed class FrogCelebration : MonoBehaviour
    {
        /// <summary>Dáng người đi kèm biểu cảm.</summary>
        public enum Move { Tilt, Bounce, Wiggle, Heartbeat, Swagger, Shake }

        [Serializable]
        public sealed class Look
        {
            public string name;
            public Move move;
            [Tooltip("Mảnh mặt đắp thêm (con của Model); mảnh tên Eye nảy theo dáng, Drop rơi xuống mặt")]
            public GameObject overlay;
            public bool closeLeft, closeRight, hideEyes, hideMouth;
            [Tooltip("Giấu nét mí nhắm sẵn của ếch (khi mảnh đắp tự vẽ mắt cười)")]
            public bool hideLidLines;
        }

        [SerializeField] private Camera _camera;
        [SerializeField] private SoundPlayer _sound;

        [Header("Biểu cảm (chọn ngẫu nhiên, không lặp liền nhau)")]
        [SerializeField] private Look[] _looks = Array.Empty<Look>();

        [Header("Cú nhảy")]
        [Tooltip("Chỗ dừng lại nổ, tính theo màn hình (0 = đáy, 1 = đỉnh)")]
        [SerializeField, Range(0.2f, 0.95f)] private float _apexHeight = 0.59f;
        [Tooltip("Kéo chỗ nổ về giữa màn hình theo chiều ngang (0 = giữ nguyên cột)")]
        [SerializeField, Range(0f, 1f)] private float _apexCentering = 0.8f;
        [Tooltip("Bay lại gần camera ngần này để nổi hẳn trước nồi")]
        [SerializeField, Min(0f)] private float _apexCloser = 9f;
        [Tooltip("Độ vồng của cú nhảy: vọt cao ngần này rồi mới lao xuống chỗ nổ")]
        [SerializeField, Min(0f)] private float _jumpArc = 4f;
        [SerializeField, Min(0.1f)] private float _jumpTime = 0.75f;
        [SerializeField, Min(1f)] private float _apexScale = 2.3f;
        [Tooltip("Đứng khoe biểu cảm trên không bao lâu trước khi nổ")]
        [SerializeField, Min(0f)] private float _poseTime = 0.85f;
        [Tooltip("Hướng quay mặt về người chơi (độ quanh trục đứng)")]
        [SerializeField] private float _faceYaw = 180f;

        [Header("Ếch chưa phải con cuối: ăn mừng ngay tại bàn")]
        [Tooltip("Nhảy lên cao ngần này (đo trên màn hình)")]
        [SerializeField, Min(0f)] private float _localHop = 1.2f;
        [SerializeField, Min(0.1f)] private float _localJumpTime = 0.34f;
        [SerializeField, Min(1f)] private float _localScale = 1.2f;
        [SerializeField, Min(0f)] private float _localPoseTime = 0.5f;
        [Tooltip("Thu nhỏ pháo hoa còn ngần này")]
        [SerializeField, Range(0.2f, 1f)] private float _localBurstScale = 0.45f;
        [Tooltip("Cỡ pháo xu của ếch vương miện nổ tại bàn")]
        [SerializeField, Range(0.2f, 1f)] private float _localCoinBurstScale = 0.7f;
        [SerializeField, Min(1)] private int _localCoinCount = 28;
        [Tooltip("Xu rơi quanh chỗ ếch trong bán kính này")]
        [SerializeField, Min(0.1f)] private float _localRainRadius = 3.4f;

        [Header("Xu văng khỏi bàn tròn")]
        [Tooltip("Viền trong của bàn tròn (để trống = xu nằm hết quanh chỗ ếch)")]
        [SerializeField] private PotShape _table;
        [Tooltip("Phần xu văng hẳn ra ngoài rồi rơi xuống nước / cỏ phía dưới")]
        [SerializeField, Range(0f, 1f)] private float _fallOffShare = 0.4f;
        [Tooltip("Vành bàn cao hơn mặt bàn ngần này (xu bay qua trên vành)")]
        [SerializeField] private float _rimHeight = 0.9f;
        [Tooltip("Điểm vượt vành nằm xa hơn viền trong ngần này lần")]
        [SerializeField, Min(1f)] private float _rimReach = 1.3f;
        [Tooltip("Xu rơi khỏi bàn đáp xuống dải này (z gần / z xa) và không vượt quá |x|")]
        [SerializeField] private Vector3 _fallZone = new Vector3(11.6f, 13.3f, 4.1f);
        [Tooltip("Thời gian rơi từ vành xuống đất")]
        [SerializeField] private Vector2 _dropTime = new Vector2(0.45f, 0.7f);

        [Header("Nổ")]
        [Tooltip("Các kiểu pháo của ếch thường (chọn ngẫu nhiên, không lặp liền nhau); trống = dùng _magicBurst")]
        [SerializeField] private GameObject[] _bursts = Array.Empty<GameObject>();
        [SerializeField] private GameObject _magicBurst;
        [SerializeField] private GameObject _coinBurst;
        [Tooltip("Tiếng nổ thứ hai của ếch vương miện trễ ngần này")]
        [SerializeField, Min(0.1f)] private float _echoDelay = 0.25f;

        [Header("Mưa xu")]
        [SerializeField] private Transform _coin;
        [SerializeField, Min(1)] private int _coinCount = 40;
        [Tooltip("Vùng xu rơi xuống (x, z nhỏ nhất / lớn nhất)")]
        [SerializeField] private Vector2 _rainMin = new Vector2(-4.4f, 0.2f);
        [SerializeField] private Vector2 _rainMax = new Vector2(4.4f, 12.4f);
        [SerializeField] private Vector2 _fallTime = new Vector2(0.65f, 1.35f);
        [Tooltip("Xu bắn vồng lên cao thêm ngần này trước khi rơi")]
        [SerializeField] private Vector2 _arc = new Vector2(1.5f, 6.5f);
        [Tooltip("Vòng nước bắn khi xu chạm nước (sprite nằm ngửa)")]
        [SerializeField] private SpriteRenderer _ripple;
        [SerializeField] private GameObject _splash;
        [SerializeField] private GameObject _sparkle;

        /// <summary>Mặt chỗ xu rơi: độ cao, và có phải nước không.</summary>
        public delegate float Surface(Vector3 position, out bool water);

        public IEnumerator Perform(BoardObjectView frog, bool crowned, bool grand, Surface surface, Action onBurst = null)
        {
            var t = frog.transform;
            var cam = _camera != null ? _camera : Camera.main;
            var from = t.position;
            var scale = t.localScale;
            var view = cam.WorldToViewportPoint(from);
            var apex = grand
                ? cam.ViewportToWorldPoint(new Vector3(Mathf.Lerp(view.x, 0.5f, _apexCentering), _apexHeight, view.z - _apexCloser))
                : from + cam.transform.up * _localHop - cam.transform.forward * 3f;
            var jumpTime = grand ? _jumpTime : _localJumpTime;
            var jumpArc = grand ? _jumpArc : _localHop * 0.35f;
            var bigger = grand ? _apexScale : _localScale;
            var poseTime = grand ? _poseTime : _localPoseTime;
            var facing = Quaternion.Euler(0f, _faceYaw, 0f);
            var startRotation = t.rotation;
            var motion = frog.GetComponent<FrogMotion>();
            Play(SoundId.FrogJump);
            var look = NextLook();
            Transform face = null;

            for (var e = 0f; e < jumpTime; e += Time.deltaTime)
            {
                if (!t) yield break;
                var k = e / jumpTime;
                var ease = Mathf.SmoothStep(0f, 1f, k);
                // đường vồng: vọt lên cao trước, rồi mới lao chếch ra phía bàn chơi
                t.position = Vector3.LerpUnclamped(from, apex, ease) + cam.transform.up * (Mathf.Sin(k * Mathf.PI) * jumpArc);
                // xoay một vòng trên đường bay rồi dừng đúng lúc quay mặt ra
                t.rotation = Quaternion.Slerp(startRotation, facing, ease) * Quaternion.Euler(0f, 360f * ease, 0f);
                t.localScale = scale * Mathf.Lerp(1f, bigger, ease);
                yield return null;
            }
            if (!t) yield break;

            if (look != null)
            {
                if (motion != null) motion.Face(look.closeLeft, look.closeRight, look.hideEyes, look.hideMouth, look.hideLidLines);
                var model = t.Find("Model");
                if (look.overlay != null) face = Instantiate(look.overlay, model != null ? model : t, false).transform;
            }
            Play(SoundId.Wink);
            for (var e = 0f; e < poseTime; e += Time.deltaTime)
            {
                if (!t) yield break;
                var k = e / poseTime;
                Pose(t, face, look != null ? look.move : Move.Tilt, e, k, apex, cam.transform.up, facing, scale * bigger);
                yield return null;
            }
            if (!t) yield break;

            var at = t.position + cam.transform.up * 0.5f;
            // con cuối giữ đúng một kiểu nổ phép to; các con khác đổi kiểu cho đỡ nhàm
            if (crowned) Spawn(_coinBurst, at, grand ? 1f : _localCoinBurstScale);
            else if (grand) Spawn(_magicBurst, at);
            else Spawn(NextBurst(), at, _localBurstScale);
            Play(crowned ? SoundId.CoinBurst : SoundId.MagicPop);
            if (!crowned) Play(SoundId.Confetti);
            else
            {
                // tiếng nổ đoàng của pháo hoa; thêm một phát trầm hơn đúng lúc các chùm pháo phụ nổ
                Play(SoundId.Firework);
                StartCoroutine(Echo(SoundId.Firework, _echoDelay, 0.82f));
            }
            onBurst?.Invoke();
            var full = t.localScale;
            for (var e = 0f; e < 0.14f; e += Time.deltaTime)
            {
                if (!t) break;
                var k = e / 0.14f;
                t.localScale = full * ((1f + 0.35f * Mathf.Sin(k * Mathf.PI)) * (1f - k * k));
                yield return null;
            }
            if (t) t.localScale = Vector3.zero;
            if (!crowned) yield return new WaitForSeconds(0.35f);
            else if (grand) yield return Rain(at, surface, null);
            else yield return Rain(at, surface, from); // xu rơi ngay trên bàn quanh chỗ ếch
        }

        private int _lastLook = -1;

        private Look NextLook()
        {
            if (_looks.Length == 0) return null;
            var again = _lastLook >= 0 && _looks.Length > 1;
            var i = UnityEngine.Random.Range(0, again ? _looks.Length - 1 : _looks.Length);
            if (again && i >= _lastLook) i++;
            _lastLook = i;
            return _looks[i];
        }

        /// <summary>Một khung của dáng khoe: <paramref name="time"/> giây từ đầu, <paramref name="k"/> = 0..1.</summary>
        private void Pose(Transform frog, Transform face, Move move, float time, float k, Vector3 apex, Vector3 up, Quaternion facing, Vector3 size)
        {
            var pop = 1f + 0.16f * Mathf.Exp(-9f * time) * Mathf.Sin(time * 34f) + 0.1f * Mathf.InverseLerp(0.8f, 1f, k);
            var lift = 0.1f * Mathf.Sin(k * Mathf.PI);
            var yaw = 0f;
            var roll = 0f;
            var pitch = 0f;
            var wide = 1f;
            var tall = 1f;
            var eye = Mathf.Clamp01(time / 0.14f);
            eye += 0.35f * Mathf.Sin(eye * Mathf.PI); // mảnh mắt nảy bật ra
            var eyeSpin = 0f;
            switch (move)
            {
                case Move.Tilt: // nghiêng đầu làm duyên
                    roll = 14f * Mathf.Sin(Mathf.Min(1f, k * 2.2f) * Mathf.PI * 0.5f);
                    break;
                case Move.Bounce: // nhún nhảy cười khoái chí
                {
                    var hop = Mathf.Abs(Mathf.Sin(time * Mathf.PI * 3.2f));
                    lift = 0.65f * hop;
                    tall = 0.9f + 0.18f * hop;
                    wide = 1.1f - 0.14f * hop;
                    break;
                }
                case Move.Wiggle: // lắc mình, sao quay
                    roll = 17f * Mathf.Sin(time * Mathf.PI * 4.4f);
                    eyeSpin = time * 260f;
                    eye *= 1f + 0.14f * Mathf.Sin(time * Mathf.PI * 8f);
                    break;
                case Move.Heartbeat: // tim đập thình thịch, người phập phồng
                {
                    var beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(time * Mathf.PI * 3f)), 4f);
                    eye *= 1f + 0.38f * beat;
                    wide = tall = 1f + 0.07f * beat;
                    roll = 6f * Mathf.Sin(time * Mathf.PI * 1.5f);
                    break;
                }
                case Move.Swagger: // kính rơi xuống đúng mặt rồi hất cằm
                {
                    var cocky = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.65f, k));
                    roll = -13f * cocky;
                    yaw = 18f * cocky;
                    pitch = -8f * Mathf.Sin(Mathf.InverseLerp(0.6f, 1f, k) * Mathf.PI);
                    break;
                }
                case Move.Shake: // lắc đầu lêu lêu
                    yaw = 28f * Mathf.Sin(time * Mathf.PI * 5f);
                    roll = 8f * Mathf.Sin(time * Mathf.PI * 2.5f);
                    break;
            }
            frog.position = apex + up * lift;
            frog.rotation = facing * Quaternion.Euler(pitch, yaw, roll);
            frog.localScale = Vector3.Scale(size, new Vector3(wide, tall, wide)) * pop;
            if (face == null) return;
            foreach (Transform part in face)
            {
                if (part.name == "Eye")
                {
                    part.localScale = Vector3.one * eye;
                    part.localRotation = Quaternion.Euler(0f, 0f, eyeSpin * Mathf.Sign(part.localPosition.x));
                }
                else if (part.name == "Drop")
                {
                    // mảnh rơi: x, y, z gốc trong prefab là chỗ nằm yên
                    var fall = Mathf.Clamp01(time / 0.3f);
                    var rest = RestOf(part);
                    var bounce = fall >= 1f ? 0.04f * Mathf.Exp(-12f * (time - 0.3f)) * Mathf.Abs(Mathf.Sin((time - 0.3f) * 28f)) : 0f;
                    part.localPosition = rest + new Vector3(0f, 0.7f * (1f - fall * fall) + bounce, 0.12f * (1f - fall));
                }
            }
        }

        private readonly Dictionary<Transform, Vector3> _rest = new Dictionary<Transform, Vector3>();

        private Vector3 RestOf(Transform part)
        {
            Vector3 at;
            if (!_rest.TryGetValue(part, out at)) _rest[part] = at = part.localPosition;
            return at;
        }

        private void Play(SoundId id) { if (_sound != null) _sound.Play(id); }

        private IEnumerator Echo(SoundId id, float delay, float pitch)
        {
            yield return new WaitForSeconds(delay);
            if (_sound != null) _sound.Play(id, pitch);
        }

        private int _lastBurst = -1;

        private GameObject NextBurst()
        {
            if (_bursts.Length == 0) return _magicBurst;
            var again = _lastBurst >= 0 && _bursts.Length > 1;
            var i = UnityEngine.Random.Range(0, again ? _bursts.Length - 1 : _bursts.Length);
            if (again && i >= _lastBurst) i++;
            _lastBurst = i;
            return _bursts[i];
        }

        private void Spawn(GameObject prefab, Vector3 at, float size = 1f)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, at, Quaternion.identity, transform);
            if (Mathf.Approximately(size, 1f)) return;
            // thu nhỏ cả cụm hạt (cỡ + tầm văng)
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            go.transform.localScale = Vector3.one * size;
        }

        private struct Drop
        {
            public Transform Coin;
            public Vector3 From, To, Spin;
            public float Delay, Time, Arc, Age, Rest;
            public bool Water, Landed;
            public bool Falls;        // văng khỏi bàn: bay tới Edge rồi mới rơi xuống To
            public Vector3 Edge;
            public float DropTime;
        }

        private readonly List<SpriteRenderer> _rings = new List<SpriteRenderer>();

        /// <summary><paramref name="around"/> = null: mưa khắp bàn chơi; có giá trị: rơi quanh điểm đó, nảy trên cùng độ cao.</summary>
        private IEnumerator Rain(Vector3 origin, Surface surface, Vector3? around)
        {
            if (_coin == null) yield break;
            var drops = new Drop[around.HasValue ? _localCoinCount : _coinCount];
            for (var i = 0; i < drops.Length; i++)
            {
                // rải đều theo ô lưới rồi xê dịch ngẫu nhiên: xu phủ khắp bàn chứ không dồn một chỗ
                var u = (i % 5 + UnityEngine.Random.value) / 5f;
                var v = (i / 5 + UnityEngine.Random.value) / Mathf.Ceil(drops.Length / 5f);
                var to = new Vector3(Mathf.Lerp(_rainMin.x, _rainMax.x, u), 0f, Mathf.Lerp(_rainMin.y, _rainMax.y, v));
                var water = false;
                var falls = false;
                var edge = Vector3.zero;
                if (around.HasValue)
                {
                    var spot = UnityEngine.Random.insideUnitCircle * _localRainRadius;
                    to = around.Value + new Vector3(spot.x, 0.05f, spot.y * 0.55f);
                    if (_table != null && _table.IsValid)
                    {
                        var floor = _table.transform.InverseTransformPoint(around.Value).y + 0.05f;
                        falls = i < Mathf.RoundToInt(drops.Length * _fallOffShare);
                        if (falls)
                        {
                            // vượt vành ở nửa trước / hai bên (không bay ra sau lưng bàn) rồi rơi xuống phía dưới
                            var angle = UnityEngine.Random.Range(-215f, 35f) * Mathf.Deg2Rad;
                            var rim = _table.Clamp(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 8f, 0f) * _rimReach;
                            edge = _table.transform.TransformPoint(new Vector3(rim.x, floor + _rimHeight, rim.y));
                            to = new Vector3(Mathf.Clamp(edge.x * UnityEngine.Random.Range(0.85f, 1.2f), -_fallZone.z, _fallZone.z), 0f,
                                UnityEngine.Random.Range(_fallZone.x, _fallZone.y));
                            to.y = surface != null ? surface(to, out water) : 0f;
                        }
                        else
                        {
                            // phần còn lại nằm gọn trên mặt bàn
                            var local = _table.transform.InverseTransformPoint(to);
                            var inside = _table.Clamp(new Vector2(local.x, local.z), 0.15f);
                            to = _table.transform.TransformPoint(new Vector3(inside.x, floor, inside.y));
                        }
                    }
                }
                else to.y = surface != null ? surface(to, out water) : 0f;
                var coin = Instantiate(_coin, origin, UnityEngine.Random.rotation, transform);
                coin.gameObject.SetActive(false);
                drops[i] = new Drop
                {
                    Coin = coin, From = origin + UnityEngine.Random.insideUnitSphere * 0.4f, To = to, Water = water,
                    Falls = falls, Edge = edge, DropTime = UnityEngine.Random.Range(_dropTime.x, _dropTime.y),
                    Delay = UnityEngine.Random.Range(0f, 0.22f), Time = UnityEngine.Random.Range(_fallTime.x, _fallTime.y),
                    Arc = UnityEngine.Random.Range(_arc.x, _arc.y) * (around.HasValue ? 0.6f : 1f),
                    Spin = new Vector3(UnityEngine.Random.Range(360f, 900f), UnityEngine.Random.Range(-300f, 300f), 0f),
                };
            }

            var base3 = _coin.localScale;
            var alive = drops.Length;
            while (alive > 0)
            {
                var dt = UnityEngine.Time.deltaTime;
                alive = 0;
                for (var i = 0; i < drops.Length; i++)
                {
                    var d = drops[i];
                    if (d.Coin == null) continue;
                    alive++;
                    d.Age += dt;
                    var a = d.Age - d.Delay;
                    if (a < 0f) { drops[i] = d; continue; }
                    if (!d.Coin.gameObject.activeSelf) d.Coin.gameObject.SetActive(true);
                    if (!d.Landed)
                    {
                        var k = Mathf.Clamp01(a / d.Time);
                        var fall = Mathf.Lerp(k, k * k, 0.55f);
                        d.Coin.position = Vector3.Lerp(d.From, d.Falls ? d.Edge : d.To, d.Falls ? k : fall) + Vector3.up * (d.Arc * 4f * k * (1f - k));
                        if (d.Falls && a > d.Time)
                        {
                            // qua khỏi vành: rơi nhanh dần xuống nước / cỏ, hơi vồng ra ngoài
                            k = Mathf.Clamp01((a - d.Time) / d.DropTime);
                            var down = Vector3.Lerp(d.Edge, d.To, k);
                            down.y = Mathf.Lerp(d.Edge.y, d.To.y, k * k) + 0.5f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                            d.Coin.position = down;
                        }
                        else if (d.Falls) k = 0f;
                        d.Coin.Rotate(d.Spin * dt, Space.Self);
                        d.Coin.localScale = base3 * Mathf.Min(1f, 0.4f + a * 6f);
                        if (k >= 1f)
                        {
                            d.Landed = true;
                            d.Rest = 0f;
                            Play(SoundId.CoinClink);
                            if (d.Water) { Spawn(_splash, d.To); StartCoroutine(Ripple(d.To)); }
                        }
                    }
                    else if (d.Water)
                    {
                        // chạm nước: chìm nghiêng và mất hút
                        d.Rest += dt;
                        var k = Mathf.Clamp01(d.Rest / 0.3f);
                        d.Coin.position = d.To + Vector3.down * (0.25f * k);
                        d.Coin.Rotate(d.Spin * (dt * (1f - k)), Space.Self);
                        d.Coin.localScale = base3 * (1f - k);
                        if (k >= 1f) { Destroy(d.Coin.gameObject); d.Coin = null; }
                    }
                    else
                    {
                        // rơi trên cỏ: nảy hai cái, nằm lấp lánh rồi biến
                        var before = d.Rest;
                        d.Rest += dt;
                        const float first = 0.26f, second = 0.16f;
                        var hop = d.Rest < first ? 0.55f * Mathf.Sin(d.Rest / first * Mathf.PI)
                            : d.Rest < first + second ? 0.2f * Mathf.Sin((d.Rest - first) / second * Mathf.PI) : 0f;
                        if (before < first && d.Rest >= first) Play(SoundId.CoinClink);
                        d.Coin.position = d.To + Vector3.up * (hop + 0.06f);
                        if (d.Rest < first + second) d.Coin.Rotate(d.Spin * dt, Space.Self);
                        else d.Coin.rotation = Quaternion.Slerp(d.Coin.rotation, Quaternion.Euler(70f, d.Spin.y, 0f), 1f - Mathf.Exp(-18f * dt));
                        var gone = Mathf.InverseLerp(0.95f, 1.15f, d.Rest);
                        d.Coin.localScale = base3 * ((1f + 0.35f * Mathf.Sin(gone * Mathf.PI)) * (1f - gone * gone));
                        if (gone >= 1f) { Spawn(_sparkle, d.To + Vector3.up * 0.2f); Destroy(d.Coin.gameObject); d.Coin = null; }
                    }
                    drops[i] = d;
                }
                yield return null;
            }
        }

        private IEnumerator Ripple(Vector3 at)
        {
            if (_ripple == null) yield break;
            var ring = Instantiate(_ripple, at + Vector3.up * 0.03f, _ripple.transform.rotation, transform);
            ring.gameObject.SetActive(true);
            _rings.Add(ring);
            var color = ring.color;
            for (var e = 0f; e < 0.5f; e += UnityEngine.Time.deltaTime)
            {
                if (ring == null) yield break;
                var k = e / 0.5f;
                ring.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1.1f, 1f - (1f - k) * (1f - k));
                var c = color;
                c.a *= 1f - k;
                ring.color = c;
                yield return null;
            }
            if (ring != null) Destroy(ring.gameObject);
        }

        /// <summary>Đổi màn: dọn xu, sóng, hiệu ứng còn đang bay.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            _rings.Clear();
            _rest.Clear();
            for (var i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        }
    }
}
