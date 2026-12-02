using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>Tia sao "bốp" chỗ hai con ếch đụng nhau: các con là sao, bắn toả tròn, nhỏ dần rồi tự huỷ. Quay mặt về camera.</summary>
    public sealed class BurstStars : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float _time = 0.35f;
        [Tooltip("Sao bay ra xa nhất bao nhiêu")]
        [SerializeField] private float _spread = 0.75f;
        [Tooltip("Cỡ sao lúc to nhất")]
        [SerializeField] private float _size = 0.34f;
        [Tooltip("Cao hơn chỗ đụng (theo trục lên của camera)")]
        [SerializeField] private float _height = 0.7f;
        [Tooltip("Kéo sát về camera để không bị thân ếch che")]
        [SerializeField] private float _towardCamera = 1.5f;

        private float _t;

        private void Start()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var view = cam.transform;
                transform.SetPositionAndRotation(transform.position + view.up * _height - view.forward * _towardCamera, view.rotation);
            }
            Apply(0f);
        }

        private void LateUpdate()
        {
            _t += Time.deltaTime;
            if (_t >= _time) { Destroy(gameObject); return; }
            Apply(_t / _time);
        }

        private void Apply(float k)
        {
            var n = transform.childCount;
            var far = 1f - (1f - k) * (1f - k);
            var size = _size * Mathf.Sin(Mathf.Clamp01(k * 0.85f + 0.15f) * Mathf.PI);
            for (var i = 0; i < n; i++)
            {
                var a = (360f * i / n + 20f) * Mathf.Deg2Rad;
                var star = transform.GetChild(i);
                star.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.75f, 0f) * (_spread * far);
                star.localScale = Vector3.one * (size * (i % 2 == 0 ? 1f : 0.7f));
                star.localRotation = Quaternion.Euler(0f, 0f, k * 180f * (i % 2 == 0 ? 1f : -1f));
            }
        }
    }
}
