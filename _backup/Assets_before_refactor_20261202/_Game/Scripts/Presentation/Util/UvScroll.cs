using UnityEngine;

namespace WTF.Presentation.Util
{
    /// <summary>Trượt UV của texture lặp (mây trôi trên nền trời, như SimpleUVShift của bản gốc).</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class UvScroll : MonoBehaviour
    {
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("Tốc độ trượt (đơn vị UV / giây). x âm = trôi sang trái trên màn hình (tuỳ hướng mặt phẳng)")]
        [SerializeField] private Vector2 _speed = new Vector2(0.012f, 0f);

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector4 _st;
        private Vector2 _offset;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
            var m = _renderer.sharedMaterial;
            _st = m != null && m.HasProperty(BaseMapSt) ? m.GetVector(BaseMapSt) : new Vector4(1, 1, 0, 0);
        }

        private void Update()
        {
            _offset += _speed * Time.deltaTime;
            _offset.x -= Mathf.Floor(_offset.x);
            _offset.y -= Mathf.Floor(_offset.y);
            _mpb ??= new MaterialPropertyBlock();   // nạp lại script giữa lúc Play (Editor) làm mất field không serialize
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetVector(BaseMapSt, new Vector4(_st.x, _st.y, _st.z + _offset.x, _st.w + _offset.y));
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
