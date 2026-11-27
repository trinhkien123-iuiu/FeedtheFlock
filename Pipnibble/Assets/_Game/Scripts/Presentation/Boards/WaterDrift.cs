using UnityEngine;

namespace WTF.Presentation.Boards
{
    /// <summary>Mặt nước lay động nhẹ: trôi UV qua lại theo hai nhịp lệch nhau (không đổi material gốc).</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class WaterDrift : MonoBehaviour
    {
        private static readonly int MainSt = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("Biên độ trôi (theo UV)")]
        [SerializeField] private Vector2 _amplitude = new Vector2(0.012f, 0.008f);
        [Tooltip("Nhịp (chu kỳ mỗi giây)")]
        [SerializeField] private Vector2 _speed = new Vector2(0.11f, 0.17f);

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private Vector4 _base;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            var m = _renderer.sharedMaterial;
            var scale = m.GetTextureScale("_BaseMap");
            var offset = m.GetTextureOffset("_BaseMap");
            _base = new Vector4(scale.x, scale.y, offset.x, offset.y);
        }

        private void Update()
        {
            var t = Time.time * Mathf.PI * 2f;
            var st = _base;
            st.z += Mathf.Sin(t * _speed.x) * _amplitude.x;
            st.w += Mathf.Sin(t * _speed.y + 1.3f) * _amplitude.y;
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(MainSt, st);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
