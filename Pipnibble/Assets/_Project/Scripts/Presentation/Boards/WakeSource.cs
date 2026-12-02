using UnityEngine;
using WTF.Presentation.Objects;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Vật nổi trên mặt nước (khối, ếch): đứng trên nước thì có vòng bọt quanh chân, di chuyển thì kéo theo vệt rẽ nước.
    /// Vệt và vòng bọt là object riêng bám theo ở mặt nước (không ăn theo xoay / co giãn của vật); rời mặt nước
    /// (nhảy lên cao, lên băng chuyền, vào nồi) thì tắt, vệt cũ tan dần.
    /// </summary>
    public sealed class WakeSource : MonoBehaviour
    {
        [Tooltip("Hệ hạt vệt rẽ nước (sinh hạt theo quãng đường)")]
        [SerializeField] private ParticleSystem _wake;
        [Tooltip("Vòng bọt quanh vật khi đứng trên nước (để trống = không có)")]
        [SerializeField] private GameObject _ring;
        [SerializeField, Min(0.1f)] private float _wakeScale = 1f;
        [Tooltip("Hạt chỉ phát khi ở trên cạn (bụi kéo theo khối) — dưới nước thì tắt để không che vệt nước")]
        [SerializeField] private ParticleSystem[] _dryOnly = System.Array.Empty<ParticleSystem>();
        [Tooltip("Mặt nước (độ cao thế giới)")]
        [SerializeField] private float _waterHeight = 0.04f;
        [Tooltip("Cao hơn mặt nước quá ngần này = không còn chạm nước")]
        [SerializeField] private float _maxLift = 0.35f;
        [Tooltip("Vùng nước theo trục z (bàn chơi); ngoài vùng (nồi, ống) không có hiệu ứng")]
        [SerializeField] private Vector2 _zone = new Vector2(-3f, 13.45f);
        [SerializeField] private float _ringSize = 1.25f;

        private ParticleSystem _live;
        private Transform _liveRing;
        private bool _emitting;
        private bool _dry = true;
        private BoardObjectView _view;

        private bool OnWater(Vector3 p) => p.y > _waterHeight - 1f && p.y < _waterHeight + _maxLift && p.z > _zone.x && p.z < _zone.y;

        private void Awake() => _view = GetComponent<BoardObjectView>();

        private void LateUpdate()
        {
            var p = transform.position;
            var at = new Vector3(p.x, _waterHeight, p.z);
            // vật trong hòm: không vòng bọt, không vệt nước (kẻo hòm giấu khối và hòm giấu ếch trông khác nhau)
            var wet = OnWater(p) && transform.lossyScale.x > 0.05f && (_view == null || !_view.Hidden);
            if (_dry == wet) SetDry(!wet);
            if (_live == null && _wake != null && wet)
            {
                _live = Instantiate(_wake, at, _wake.transform.rotation);
                _live.transform.localScale = _wake.transform.localScale * _wakeScale;
                _emitting = false;
                SetEmission(false);
            }
            if (_live != null)
            {
                // luôn bám vị trí (kể cả lúc tắt) để bật lại không vẽ vệt nối từ chỗ cũ
                _live.transform.position = at;
                if (wet != _emitting) { _emitting = wet; SetEmission(wet); }
            }
            if (_ring == null) return;
            if (_liveRing == null && wet)
            {
                var go = Instantiate(_ring, at, _ring.transform.rotation);
                _liveRing = go.transform;
            }
            if (_liveRing == null) return;
            if (_liveRing.gameObject.activeSelf != wet) _liveRing.gameObject.SetActive(wet);
            if (!wet) return;
            _liveRing.position = at;
            var pulse = 1f + 0.05f * Mathf.Sin(Time.time * 2.4f + p.x * 1.7f + p.z);
            _liveRing.localScale = _ring.transform.localScale * (_ringSize * pulse);
        }

        private void SetEmission(bool on)
        {
            foreach (var ps in _live.GetComponentsInChildren<ParticleSystem>())
            {
                var e = ps.emission;
                e.enabled = on;
            }
        }

        private void SetDry(bool dry)
        {
            _dry = dry;
            foreach (var ps in _dryOnly)
            {
                if (ps == null) continue;
                var e = ps.emission;
                e.enabled = dry;
            }
        }

        private void OnDisable()
        {
            Release();
            SetDry(true);
        }

        private void Release()
        {
            if (_live != null)
            {
                SetEmission(false);
                Destroy(_live.gameObject, 1.2f); // cho vệt cũ tan hết rồi mới huỷ
                _live = null;
            }
            if (_liveRing != null) Destroy(_liveRing.gameObject);
            _liveRing = null;
        }
    }
}
