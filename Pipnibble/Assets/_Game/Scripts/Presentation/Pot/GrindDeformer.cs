using System;
using UnityEngine;

namespace WTF.Presentation.Pot
{
    /// <summary>
    /// Biến dạng mesh của khối thức ăn khi bị nghiền — dựng theo từng khung video game gốc (Progress 0 → 1):
    ///   0.00–0.30  khối bị con lăn ép: dẹt xuống + bè ngang ra gần hết bề rộng cửa, đầu đi vào máy vuốt nhọn,
    ///              đầu kia tròn, mép trên thẳng (hình hạt đậu);
    ///   0.30–0.85  lát giữ bề rộng, mỏng dần quanh TÂM khối (tâm khối đặt đúng khe giữa 2 con lăn); gợn nhẹ theo răng con lăn;
    ///   0.85–1.00  lát mảnh mỏng về 0 rồi mất.
    /// Trục: <c>across</c> = chiều ngang cửa (đầu nhọn về phía máy), <c>up</c> = chiều đứng cửa, phần còn lại = chiều sâu.
    /// Giữ normal gốc của khối bo tròn nên bóng đổ mịn. Chỉ đụng mesh của chính khối (bản sao).
    /// </summary>
    public sealed class GrindDeformer : MonoBehaviour
    {
        [Serializable]
        public sealed class Style
        {
            [Tooltip("Mốc (tiến độ) khối đã thành lát hạt đậu")]
            public float slabAt = 0.3f;
            [Tooltip("Mốc (tiến độ) lát bắt đầu mỏng về 0 rồi mất")]
            public float vanishFrom = 0.85f;
            [Tooltip("Bề ngang lát so với khối (bè ra gần hết bề rộng cửa)")]
            public float spread = 1.45f;
            [Tooltip("Độ dày lát ở mốc slabAt (tỉ lệ chiều cao khối)")]
            public float slabHeight = 0.6f;
            [Tooltip("Độ dày lát ở mốc vanishFrom (tỉ lệ)")]
            public float endHeight = 0.12f;
            [Tooltip("Lát mỏng theo chiều sâu còn ngần này (tỉ lệ) — nằm gọn giữa khung cửa và con lăn")]
            public float depth = 0.6f;
            [Tooltip("Đầu đi vào máy vuốt nhọn (0 = đều, 1 = nhọn hẳn)")]
            public float tipTaper = 0.55f;
            [Tooltip("Độ cong hạt đậu: nhỏ = đáy bằng, lớn = đáy cong")]
            public float lensPower = 0.35f;
            [Tooltip("Lúc mới ép, lát nằm thấp hơn khe ngần này (tỉ lệ chiều cao khối) rồi dâng dần vào giữa khe")]
            public float sink = 0.3f;
            [Tooltip("Gợn đáy theo răng con lăn: số gợn / biên độ (tỉ lệ độ dày) / tốc độ")]
            public float waves = 3f;
            public float waveAmp = 0.08f;
            public float waveSpeed = 3f;
        }

        private Mesh _mesh;
        private Vector3[] _base;
        private Vector3[] _work;
        private Vector3 _across, _up, _depth;
        private Vector3 _center;
        private float _halfLen, _halfH, _mid;
        private Style _style;
        private float _time;

        /// <summary>0 = vừa vào máy, 1 = đã nghiền hết.</summary>
        public float Progress { get; set; }

        /// <summary>Gắn lên object có MeshFilter của khối; hướng truyền vào là hướng thế giới (across = ngang cửa, đầu nhọn).</summary>
        public static GrindDeformer Attach(MeshFilter mf, Vector3 acrossWorld, Vector3 upWorld, Style style)
        {
            var d = mf.gameObject.AddComponent<GrindDeformer>();
            d.Init(mf, acrossWorld, upWorld, style);
            return d;
        }

        private void Init(MeshFilter mf, Vector3 acrossWorld, Vector3 upWorld, Style style)
        {
            _style = style ?? new Style();
            _mesh = Instantiate(mf.sharedMesh);
            _mesh.name = mf.sharedMesh.name + " (grind)";
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;
            _base = _mesh.vertices;
            _work = new Vector3[_base.Length];

            var tr = mf.transform;
            _up = tr.InverseTransformDirection(upWorld).normalized;
            _across = tr.InverseTransformDirection(acrossWorld);
            _across = (_across - _up * Vector3.Dot(_across, _up)).normalized;
            _depth = Vector3.Cross(_across, _up).normalized;

            float aMin = float.MaxValue, aMax = float.MinValue, hMin = float.MaxValue, hMax = float.MinValue;
            foreach (var v in _base)
            {
                var a = Vector3.Dot(v, _across);
                var h = Vector3.Dot(v, _up);
                aMin = Mathf.Min(aMin, a); aMax = Mathf.Max(aMax, a);
                hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h);
            }
            _center = _across * ((aMin + aMax) * 0.5f);
            _halfLen = Mathf.Max(1e-4f, (aMax - aMin) * 0.5f);
            _halfH = Mathf.Max(1e-4f, (hMax - hMin) * 0.5f);
            _mid = (hMin + hMax) * 0.5f;
            Apply();
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            Apply();
        }

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        private void Apply()
        {
            if (_mesh == null) return;
            var s = _style;
            var p = Mathf.Clamp01(Progress);
            var toSlab = Smooth(p / Mathf.Max(1e-4f, s.slabAt));
            var thinning = Smooth((p - s.slabAt) / Mathf.Max(1e-4f, s.vanishFrom - s.slabAt));
            var vanish = Smooth((p - s.vanishFrom) / Mathf.Max(1e-4f, 1f - s.vanishFrom));
            // độ dày theo mốc: 1 → slabHeight → endHeight → 0
            var heightK = Mathf.Lerp(1f, s.slabHeight, toSlab);
            heightK = Mathf.Lerp(heightK, s.endHeight, thinning);
            heightK = Mathf.Lerp(heightK, 0f, vanish);
            var widthK = Mathf.Lerp(1f, s.spread, toSlab);
            var depthK = Mathf.Lerp(1f, s.depth, toSlab);
            var drop = s.sink * 2f * _halfH * toSlab * (1f - p);
            var biting = Mathf.Sin(p * Mathf.PI);
            for (var i = 0; i < _base.Length; i++)
            {
                var v = _base[i];
                var a = Vector3.Dot(v, _across);
                var h = Vector3.Dot(v, _up);
                var z = Vector3.Dot(v, _depth);
                var xn = Mathf.Clamp((a - Vector3.Dot(_center, _across)) / _halfLen, -1f, 1f);   // -1 đuôi … 1 đầu nhọn
                // hình hạt đậu: dày giữa, đầu nhọn vuốt mạnh hơn đầu tròn
                var lens = Mathf.Pow(Mathf.Max(0f, 1f - xn * xn), s.lensPower) * (1f - s.tipTaper * Mathf.Max(0f, xn));
                var shape = Mathf.Lerp(1f, Mathf.Max(0.05f, lens), toSlab);
                var wave = 1f + s.waveAmp * biting * Mathf.Sin((xn * s.waves - _time * s.waveSpeed) * Mathf.PI);
                // ép đều từ hai phía về tâm khối (khe giữa 2 con lăn); nửa trên phẳng hơn, nửa dưới theo hình hạt đậu
                var half = h - _mid;
                var nh = _mid + half * heightK * (half > 0f ? Mathf.Lerp(1f, 0.7f, toSlab) : shape * wave) - drop;
                var na = Vector3.Dot(_center, _across) + (a - Vector3.Dot(_center, _across)) * widthK;
                _work[i] = _across * na + _up * nh + _depth * (z * depthK);
            }
            _mesh.vertices = _work;   // giữ normal gốc (khối bo tròn) → bóng đổ mượt
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
