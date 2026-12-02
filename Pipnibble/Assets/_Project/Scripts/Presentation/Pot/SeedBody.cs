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
        private Rigidbody _body;
        private Collider _collider;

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
