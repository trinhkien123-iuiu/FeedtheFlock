using System.Collections;
using UnityEngine;

namespace WTF.Presentation.Pot
{
    /// <summary>
    /// Một hạt trong nồi. Lúc bay: đi đúng quỹ đạo ném xiên tính sẵn (không va chạm → dòng phun gọn như bản gốc).
    /// Chạm đáy: bật vật lý thật — nảy nhẹ, lăn, lan thành lớp, bị đống khác/thân ếch đẩy dạt.
    /// Trọng lực riêng theo trục của nồi (nồi gốc nghiêng 30°), nên tắt trọng lực mặc định.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SeedBody : MonoBehaviour
    {
        [Tooltip("Phần được nhuộm theo màu ếch (lõi hạt). Để trống = nhuộm mọi Renderer (hạt cũ)")]
        [SerializeField] private Renderer[] _tinted = new Renderer[0];
        [Tooltip("Chạm đáy thì dựng đứng theo trục nồi (vỏ lá hướng lên) và không lăn xoay nữa")]
        [SerializeField] private bool _uprightOnLand;
        [Tooltip("Thời gian dựng đứng sau khi chạm đáy (giây)")]
        [SerializeField, Min(0.01f)] private float _uprightTime = 0.18f;
        [Tooltip("Dựng đứng xong thì quay mặt trước (+Z của model) về phía camera — hạt có mặt (kẹo ếch)")]
        [SerializeField] private bool _faceCamera;
        [Tooltip("Lệch hướng ngẫu nhiên ± ngần này độ khi quay về camera, cho đống hạt đỡ đều tăm tắp")]
        [SerializeField, Range(0f, 180f)] private float _faceJitter = 35f;

        private Rigidbody _body;
        private Collider _collider;
        private Quaternion _uprightFrom, _uprightTo;
        private float _uprightT = -1f;

        /// <summary>Renderer cần nhuộm màu ếch.</summary>
        public Renderer[] TintRenderers => _tinted != null && _tinted.Length > 0 ? _tinted : GetComponentsInChildren<Renderer>();

        public Rigidbody Body => _body != null ? _body : _body = GetComponent<Rigidbody>();
        public Vector3 Gravity { get; set; }
        public int ColorId { get; set; }
        /// <summary>Đã chạm đáy nồi.</summary>
        public bool Landed { get; private set; }
        /// <summary>Đã bị ếch chọn để ăn.</summary>
        public bool Taken { get; private set; }

        /// <summary>Gọi một lần khi hạt chạm đáy (tiếng hạt rơi).</summary>
        public System.Action OnLanded { get; set; }

        private void Awake()
        {
            Body.useGravity = false;
            _collider = GetComponent<Collider>();
        }

        private void FixedUpdate()
        {
            if (!Body.isKinematic) Body.AddForce(Gravity, ForceMode.Acceleration);
            if (_uprightT >= 0f && !Taken)
            {
                _uprightT += Time.fixedDeltaTime / _uprightTime;
                var k = Mathf.Clamp01(_uprightT);
                Body.MoveRotation(Quaternion.Slerp(_uprightFrom, _uprightTo, 1f - (1f - k) * (1f - k)));
                if (k >= 1f) _uprightT = -1f;
            }
        }

        private void StandUp()
        {
            if (!_uprightOnLand || Gravity == Vector3.zero) return;
            var up = -Gravity.normalized;
            _uprightFrom = transform.rotation;
            _uprightTo = Quaternion.AngleAxis(Random.Range(0f, 360f), up) * Quaternion.FromToRotation(Vector3.up, up);
            var cam = _faceCamera ? Camera.main : null;
            if (cam != null)
            {
                var toCam = Vector3.ProjectOnPlane(cam.transform.position - transform.position, up);
                if (toCam.sqrMagnitude > 1e-6f)
                    _uprightTo = Quaternion.AngleAxis(Random.Range(-_faceJitter, _faceJitter), up) * Quaternion.LookRotation(toCam, up);
            }
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            _uprightT = 0f;
        }

        /// <summary>Bay theo quỹ đạo p(t) = start + v0·t + ½·g·t² trong <paramref name="duration"/> giây rồi thả cho vật lý.</summary>
        public IEnumerator Fly(Vector3 start, Vector3 v0, float duration, float landingKeep)
        {
            Body.isKinematic = true;
            if (_collider != null) _collider.enabled = false;
            var spin = Random.insideUnitSphere * 600f;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                if (Taken) yield break;
                transform.position = start + v0 * t + 0.5f * Gravity * t * t;
                transform.Rotate(spin * Time.deltaTime, Space.World);
                yield return null;
            }
            if (Taken) yield break;
            transform.position = start + v0 * duration + 0.5f * Gravity * duration * duration;
            if (_collider != null) _collider.enabled = true;
            Body.isKinematic = false;
            // giữ một phần vận tốc lúc chạm để hạt lăn/lan ra theo hướng bay
            Body.velocity = (v0 + Gravity * duration) * landingKeep;
            Landed = true;
            StandUp();
            OnLanded?.Invoke();
        }

        /// <summary>Thôi mô phỏng vật lý (để hút vào miệng ếch).</summary>
        public void Take()
        {
            Taken = true;
            Body.isKinematic = true;
            if (_collider != null) _collider.enabled = false;
        }
    }
}
