using UnityEngine;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Mảnh vỡ văng ra (hòm vỡ): mỗi con trực tiếp là một mảnh, bắn từ tâm ra ngoài và lên trên, rơi theo trọng lực,
    /// xoay lung tung, chạm nền thì nảy nhẹ, cuối cùng teo nhỏ rồi tự huỷ.
    /// </summary>
    public sealed class FlyingPieces : MonoBehaviour
    {
        [Tooltip("Bụi bung ra giữa vụ vỡ (để trống = không có)")]
        [SerializeField] private GameObject _puff;
        [Tooltip("Tâm vụ vỡ so với gốc object")]
        [SerializeField] private Vector3 _center = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float _outSpeed = 3.2f;
        [SerializeField] private float _upSpeed = 4.2f;
        [SerializeField] private float _gravity = 18f;
        [Tooltip("Tốc độ xoay tối đa (độ/giây)")]
        [SerializeField] private float _spin = 540f;
        [SerializeField, Min(0.1f)] private float _life = 0.75f;
        [Tooltip("Phần cuối đời dùng để teo nhỏ (0..1)")]
        [SerializeField, Range(0.05f, 1f)] private float _shrink = 0.35f;

        private Transform[] _pieces;
        private Vector3[] _velocity, _axis, _scale, _middle;
        private float[] _rate;
        private float _time;

        private void Start()
        {
            var n = transform.childCount;
            _pieces = new Transform[n];
            _velocity = new Vector3[n];
            _axis = new Vector3[n];
            _scale = new Vector3[n];
            _middle = new Vector3[n];
            _rate = new float[n];
            var center = transform.TransformPoint(_center);
            if (_puff != null) Instantiate(_puff, transform.position, Quaternion.identity, transform.parent);
            for (var i = 0; i < n; i++)
            {
                var p = _pieces[i] = transform.GetChild(i);
                // tâm hình của mảnh (mảnh gốc chung tâm xoay ở giữa hòm → xoay quanh tâm hình mới tự nhiên)
                var r = p.GetComponentInChildren<Renderer>();
                var middle = r != null ? r.bounds.center : p.position;
                _middle[i] = p.InverseTransformPoint(middle);
                var away = middle - center;
                away.y = 0f;
                if (away.sqrMagnitude < 1e-3f) away = Random.insideUnitSphere;
                away.y = 0f;
                _velocity[i] = away.normalized * (_outSpeed * Random.Range(0.6f, 1.2f))
                               + Vector3.up * (_upSpeed * Random.Range(0.5f, 1.15f));
                _axis[i] = Random.onUnitSphere;
                _rate[i] = _spin * Random.Range(0.35f, 1f);
                _scale[i] = p.localScale;
            }
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            _time += dt;
            if (_time >= _life) { Destroy(gameObject); return; }
            var k = Mathf.Clamp01((_life - _time) / (_life * _shrink));
            var floor = transform.position.y;
            for (var i = 0; i < _pieces.Length; i++)
            {
                var p = _pieces[i];
                var middle = p.TransformPoint(_middle[i]);
                _velocity[i] += Vector3.down * (_gravity * dt);
                var next = middle + _velocity[i] * dt;
                if (next.y < floor + 0.08f && _velocity[i].y < 0f)
                {
                    next.y = floor + 0.08f;
                    _velocity[i] = new Vector3(_velocity[i].x * 0.5f, -_velocity[i].y * 0.3f, _velocity[i].z * 0.5f);
                    _rate[i] *= 0.5f;
                }
                p.rotation = Quaternion.AngleAxis(_rate[i] * dt, _axis[i]) * p.rotation;
                p.localScale = _scale[i] * k;
                p.position += next - p.TransformPoint(_middle[i]);
            }
        }
    }
}
