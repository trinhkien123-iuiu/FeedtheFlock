using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Dây leo quấn trên khối CHƯA có đường ra: mọc từ dưới nước, trườn lên mặt trước, uốn trên nóc khối, ngọn là lá
    /// sen. Khi khối được giải phóng, dây rút ngược theo đúng đường nó bò — ngọn nhấc nhẹ, uốn lượn rồi chui xuống nước,
    /// lá trượt theo và thu lại. Toạ độ đường đi tính theo gốc khối (nóc khối ~ y 0.51, mặt trước ~ z -0.46).
    /// </summary>
    public sealed class VineBind : MonoBehaviour
    {
        [Serializable]
        public struct Node
        {
            public Vector3 point;
            [Tooltip("Pháp tuyến bề mặt tại đó (nóc = lên, mặt trước = -z)")]
            public Vector3 normal;
        }

        [Serializable]
        public sealed class Leaf
        {
            public Transform transform;
            [Tooltip("Vị trí trên dây, tính từ NGỌN xuống (đơn vị dài)")]
            [Min(0f)] public float fromTip;
            [Tooltip("Xoè sang bên bao nhiêu độ so với hướng dây")]
            public float yaw;
        }

        [SerializeField] private Node[] _path = new Node[0];
        [SerializeField] private MeshFilter _stem;
        [SerializeField] private Leaf[] _leaves = new Leaf[0];
        [SerializeField] private MeshRenderer[] _lilyPadParts = Array.Empty<MeshRenderer>();

        [Header("Giọt sương")]
        [Tooltip("Các giọt đặt sẵn trên lá; mỗi dây bật ngẫu nhiên")]
        [SerializeField] private GameObject[] _dews = new GameObject[0];
        [Tooltip("Tỉ lệ dây có sương")]
        [SerializeField, Range(0f, 1f)] private float _dewVines = 0.55f;
        [Tooltip("Ở dây có sương: mỗi giọt hiện với tỉ lệ này (luôn hiện ít nhất một)")]
        [SerializeField, Range(0f, 1f)] private float _dewEach = 0.3f;

        [Header("Thân dây")]
        [SerializeField] private float _rootRadius = 0.05f;
        [SerializeField] private float _tipRadius = 0.024f;

        [Header("Rút xuống / mọc lên")]
        [SerializeField, Min(0.1f)] private float _retractTime = 1.45f;
        [SerializeField, Min(0.1f)] private float _growTime = 1.1f;
        [Tooltip("Mỗi dây bắt đầu lệch nhau ngẫu nhiên trong khoảng này (giây)")]
        [SerializeField, Min(0f)] private float _stagger = 0.18f;
        [Tooltip("Biên độ uốn lượn lúc đang rút")]
        [SerializeField] private float _writhe = 0.062f;
        [Tooltip("Ngọn nhấc lên một nhịp trước khi chui xuống")]
        [SerializeField] private float _tipLift = 0.11f;
        [SerializeField] private float _swayDegrees = 6f;
        [Tooltip("Vòng nước khi dây chui hết xuống")]
        [SerializeField] private SpriteRenderer _ripple;

        private const int Samples = 56;
        private const int Sides = 7;

        private readonly Vector3[] _points = new Vector3[Samples];
        private readonly Vector3[] _normals = new Vector3[Samples];
        private float _length;
        private Mesh _mesh;
        private Vector3[] _leafScale;
        private float _progress;       // 0 = quấn kín, 1 = đã rút hết
        private float _target;
        private float _wait;
        private float _phase;
        private float _mirror = 1f;
        private bool _ready;
        private bool _destroyWhenGone;
        private bool _useWaterEffects = true;

        public void SetTipDecoration(bool onWater, GameObject flowerPrefab)
        {
            _useWaterEffects = onWater;
            if (_leaves.Length == 0 || _leaves[0]?.transform == null) return;
            var tip = _leaves[0].transform;
            foreach (var part in _lilyPadParts)
                if (part != null) part.enabled = onWater;

            if (onWater)
            {
                tip.localScale *= 0.65f;
                return;
            }
            if (flowerPrefab == null) return;

            // The tip leaf already follows the vine and folds away as it retracts.
            var flower = Instantiate(flowerPrefab, tip, false).transform;
            flower.localPosition = new Vector3(0.025f, 0.044f, 0.04f);
            flower.localScale *= 0.36f;
        }

        private void Prepare()
        {
            if (_ready || _path.Length < 2) return;
            _ready = true;
            _phase = UnityEngine.Random.value * 10f;
            _mirror = UnityEngine.Random.value < 0.5f ? -1f : 1f; // lật ngẫu nhiên cho các khối khỏi giống hệt nhau
            Dew();
            Sample();
            _mesh = new Mesh { name = "VineStem" };
            _mesh.MarkDynamic();
            if (_stem != null) _stem.sharedMesh = _mesh;
            _leafScale = new Vector3[_leaves.Length];
            for (var i = 0; i < _leaves.Length; i++)
                if (_leaves[i].transform != null) _leafScale[i] = _leaves[i].transform.localScale;
        }

        private void Dew()
        {
            if (_dews.Length == 0) return;
            var wet = UnityEngine.Random.value < _dewVines;
            var sure = UnityEngine.Random.Range(0, _dews.Length);
            for (var i = 0; i < _dews.Length; i++)
            {
                if (_dews[i] == null) continue;
                _dews[i].SetActive(wet && (i == sure || UnityEngine.Random.value < _dewEach));
                _dews[i].transform.localRotation *= Quaternion.Euler(0f, UnityEngine.Random.Range(-35f, 35f), 0f);
            }
        }

        /// <summary>Catmull-Rom qua các mốc rồi chia đều theo độ dài.</summary>
        private void Sample()
        {
            const int dense = 160;
            var p = new Vector3[dense];
            var n = new Vector3[dense];
            var length = new float[dense];
            for (var i = 0; i < dense; i++)
            {
                var t = i / (dense - 1f) * (_path.Length - 1);
                var s = Mathf.Min((int)t, _path.Length - 2);
                var u = t - s;
                Vector3 a = _path[Mathf.Max(0, s - 1)].point, b = _path[s].point, c = _path[s + 1].point,
                    d = _path[Mathf.Min(_path.Length - 1, s + 2)].point;
                p[i] = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
                n[i] = Vector3.Slerp(_path[s].normal.normalized, _path[s + 1].normal.normalized, u);
                p[i].x *= _mirror;
                n[i].x *= _mirror;
                if (i > 0) length[i] = length[i - 1] + Vector3.Distance(p[i], p[i - 1]);
            }
            _length = length[dense - 1];
            var j = 0;
            for (var i = 0; i < Samples; i++)
            {
                var at = _length * i / (Samples - 1f);
                while (j < dense - 2 && length[j + 1] < at) j++;
                var k = Mathf.InverseLerp(length[j], length[j + 1], at);
                _points[i] = Vector3.Lerp(p[j], p[j + 1], k);
                _normals[i] = Vector3.Slerp(n[j], n[j + 1], k);
            }
        }

        /// <summary>Quấn khối (true) hay rút xuống nước (false). <paramref name="instant"/>: đặt thẳng, không diễn.</summary>
        public void SetBound(bool bound, bool instant)
        {
            Prepare();
            var target = bound ? 0f : 1f;
            if (instant)
            {
                _target = _progress = target;
                _wait = 0f;
                Apply(0f);
                return;
            }
            if (Mathf.Approximately(target, _target)) return;
            _target = target;
            _wait = UnityEngine.Random.Range(0f, _stagger);
        }

        /// <summary>Vừa tạo khi khối bị chặn giữa ván: bắt đầu từ dưới nước rồi mọc lên.</summary>
        public void GrowFromWater()
        {
            Prepare();
            _progress = _target = 1f;
            Apply(0f);
            SetBound(true, false);
        }

        /// <summary>Khối rời đi: dây ở lại, rút nốt xuống nước rồi tự huỷ.</summary>
        public void ReleaseAndDestroy()
        {
            Prepare();
            _destroyWhenGone = true;
            SetBound(false, false);
            _wait = 0f;
            if (_progress >= 1f) Destroy(gameObject);
        }

        private void Update()
        {
            if (!_ready) return;
            if (Mathf.Approximately(_progress, _target))
            {
                if (_progress < 1f) Sway();
                return;
            }
            if (_wait > 0f) { _wait -= Time.deltaTime; Sway(); return; }
            var duration = _target > _progress ? _retractTime : _growTime;
            _progress = Mathf.MoveTowards(_progress, _target, Time.deltaTime / duration);
            Apply(Mathf.Sin(_progress * Mathf.PI));
            if (_progress < 1f) return;
            if (_useWaterEffects && _ripple != null) StartCoroutine(Splash());
            else if (_destroyWhenGone) Destroy(gameObject);
        }

        /// <summary>Đã rút bao xa dọc theo dây: nhấc nhẹ lúc đầu, trườn nhanh dần ở giữa, êm lại khi chui hết.</summary>
        private float Pulled
        {
            get
            {
                var k = Mathf.InverseLerp(0.12f, 1f, _progress);
                k = Mathf.Lerp(k, k * k * (3f - 2f * k), 0.75f); // trườn đều, chỉ êm ở hai đầu
                return k * (_length + 0.2f);
            }
        }

        private void At(float s, out Vector3 point, out Vector3 normal, out Vector3 tangent)
        {
            var f = Mathf.Clamp01(s / _length) * (Samples - 1);
            var i = Mathf.Min((int)f, Samples - 2);
            var k = f - i;
            point = Vector3.Lerp(_points[i], _points[i + 1], k);
            normal = Vector3.Slerp(_normals[i], _normals[i + 1], k);
            tangent = (_points[i + 1] - _points[i]).normalized;
        }

        /// <summary>Điểm trên dây ở độ dài <paramref name="s"/> khi ngọn đang ở <paramref name="tip"/>, kèm uốn lượn.</summary>
        private Vector3 Shaped(float s, float tip, float motion, out Vector3 normal, out Vector3 tangent)
        {
            Vector3 point;
            At(s, out point, out normal, out tangent);
            var near = Mathf.Clamp01(1f - (tip - s) / 0.55f); // gần ngọn uốn mạnh hơn
            var free = Mathf.Clamp01((s - 0.12f) / 0.3f);      // gốc dưới nước đứng yên
            var side = Vector3.Cross(normal, tangent).normalized;
            point += side * (_writhe * motion * free * Mathf.Sin(s * 11f - Time.time * 7.5f + _phase));
            var lift = Mathf.Sin(Mathf.Clamp01(_progress / 0.4f) * Mathf.PI);
            point += normal * (_tipLift * lift * near * near * free);
            return point;
        }

        private void Apply(float motion)
        {
            var tip = _length - Pulled;
            var visible = tip > 0.01f && _progress < 1f;
            if (_stem != null) _stem.gameObject.SetActive(visible);
            if (visible) BuildStem(tip, motion);
            PlaceLeaves(tip, motion);
        }

        private void BuildStem(float tip, float motion)
        {
            var rings = Mathf.Max(3, Mathf.CeilToInt(Samples * tip / _length));
            var verts = new Vector3[rings * Sides];
            var normals = new Vector3[rings * Sides];
            var tris = new int[(rings - 1) * Sides * 6];
            Vector3 n, t;
            for (var r = 0; r < rings; r++)
            {
                var s = tip * r / (rings - 1f);
                var center = Shaped(s, tip, motion, out n, out t);
                var side = Vector3.Cross(n, t).normalized;
                var up = Vector3.Cross(t, side).normalized;
                // thon dần về ngọn (tính từ ngọn để khi rút phần còn lại vẫn có ngọn thon)
                var radius = Mathf.Lerp(_tipRadius, _rootRadius, Mathf.Clamp01((tip - s) / _length));
                if (r == rings - 1) radius *= 0.35f;
                for (var i = 0; i < Sides; i++)
                {
                    var a = i * Mathf.PI * 2f / Sides;
                    var dir = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    verts[r * Sides + i] = center + dir * radius;
                    normals[r * Sides + i] = dir;
                }
            }
            var k = 0;
            for (var r = 0; r < rings - 1; r++)
                for (var i = 0; i < Sides; i++)
                {
                    int a = r * Sides + i, b = r * Sides + (i + 1) % Sides, c = a + Sides, d = b + Sides;
                    tris[k++] = a; tris[k++] = b; tris[k++] = c;
                    tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }
            _mesh.Clear();
            _mesh.vertices = verts;
            _mesh.normals = normals;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();
        }

        private void PlaceLeaves(float tip, float motion)
        {
            for (var i = 0; i < _leaves.Length; i++)
            {
                var leaf = _leaves[i];
                if (leaf.transform == null) continue;
                var s = tip - leaf.fromTip;
                var on = s > 0.02f && _progress < 1f;
                if (leaf.transform.gameObject.activeSelf != on) leaf.transform.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 n, t;
                var point = Shaped(s, tip, motion, out n, out t);
                // lên dốc mặt trước thì lá vẫn ngửa ra phía camera
                var forward = Vector3.ProjectOnPlane(t, n);
                if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(Vector3.forward, n);
                var sway = _swayDegrees * Mathf.Sin(Time.time * 1.8f + _phase + i * 2.1f);
                var flutter = 18f * motion * Mathf.Sin(Time.time * 8f + i * 1.7f);
                leaf.transform.localPosition = point + n * (_tipRadius + 0.006f);
                leaf.transform.localRotation = Quaternion.LookRotation(forward.normalized, n)
                                               * Quaternion.Euler(0f, leaf.yaw * _mirror + sway + flutter, flutter * 0.6f);
                // thu lá lại khi sắp chui xuống nước; lúc mọc thì nở ra theo ngọn
                var open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.42f, s));
                leaf.transform.localScale = _leafScale[i] * Mathf.Lerp(0.15f, 1f, open);
            }
        }

        private void Sway() => PlaceLeaves(_length - Pulled, 0f);

        private IEnumerator Splash()
        {
            Vector3 n, t, root;
            At(_length * 0.14f, out root, out n, out t);
            var ring = Instantiate(_ripple, transform.parent);
            ring.transform.position = transform.TransformPoint(new Vector3(root.x, 0.03f, root.z - 0.04f));
            var color = ring.color;
            for (var e = 0f; e < 0.45f; e += Time.deltaTime)
            {
                if (ring == null) yield break;
                var k = e / 0.45f;
                ring.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.75f, 1f - (1f - k) * (1f - k));
                var c = color;
                c.a *= 1f - k;
                ring.color = c;
                yield return null;
            }
            if (ring != null) Destroy(ring.gameObject);
            if (_destroyWhenGone) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
