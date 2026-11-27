using TMPro;
using UnityEngine;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Giếng: biển số vật còn trong hàng đợi; mỗi lần nhả thì thân giếng nén xuống rồi bật cao ("khạc"), bụi phụt ở miệng,
    /// số nảy to và giảm 1. Hết hàng đợi thì cất biển số.
    /// </summary>
    public sealed class WellView : MonoBehaviour
    {
        [Tooltip("Phần hình nén / giãn khi nhả (không gồm biển số)")]
        [SerializeField] private Transform _body;
        [SerializeField] private TMP_Text _counter;
        [Tooltip("Cả biển số (ẩn khi giếng đã hết)")]
        [SerializeField] private GameObject _badge;
        [Tooltip("Bụi phụt ra ở miệng giếng (để trống = không có)")]
        [SerializeField] private GameObject _spitPuff;
        [Tooltip("Miệng giếng so với gốc (theo hướng giếng quay: z = phía trước)")]
        [SerializeField] private Vector3 _mouth = new Vector3(0f, 0.2f, 0.5f);

        [Header("Nhịp khạc")]
        [SerializeField, Min(0.05f)] private float _time = 0.32f;
        [SerializeField, Range(0f, 0.6f)] private float _squash = 0.28f;

        private int _remaining;
        private float _since = -1f;
        private Vector3 _bodyScale = Vector3.one;
        private Vector3 _badgeScale = Vector3.one;
        private bool _saved;

        private void Save()
        {
            if (_saved) return;
            _saved = true;
            if (_body != null) _bodyScale = _body.localScale;
            if (_badge != null) _badgeScale = _badge.transform.localScale;
        }

        public void SetRemaining(int remaining)
        {
            Save();
            _remaining = Mathf.Max(0, remaining);
            if (_counter != null) _counter.text = _remaining.ToString();
            if (_badge != null) _badge.SetActive(_remaining > 0);
        }

        /// <summary>Vừa nhả một vật.</summary>
        public void Spit()
        {
            SetRemaining(_remaining - 1);
            _since = 0f;
            if (_spitPuff != null) Instantiate(_spitPuff, transform.TransformPoint(_mouth), Quaternion.identity, transform.parent);
        }

        private Camera _camera;

        private void LateUpdate()
        {
            // biển số luôn quay mặt về camera (giếng quay hướng nào cũng đọc được)
            if (_badge != null)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera != null) _badge.transform.rotation = _camera.transform.rotation;
            }
            if (_since < 0f) return;
            _since += Time.deltaTime;
            var k = Mathf.Clamp01(_since / _time);
            // nén nhanh → bật giãn → tắt dần
            var wave = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k);
            if (_body != null)
                _body.localScale = Vector3.Scale(_bodyScale, new Vector3(1f + _squash * 0.6f * wave, 1f - _squash * wave, 1f + _squash * 0.6f * wave));
            if (_badge != null) _badge.transform.localScale = _badgeScale * (1f + 0.45f * Mathf.Sin(k * Mathf.PI));
            if (k >= 1f) _since = -1f;
        }
    }
}
