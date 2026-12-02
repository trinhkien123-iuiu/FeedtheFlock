using System;
using System.Collections;
using UnityEngine;
using WTF.Presentation.Audio;

namespace WTF.Presentation.Flow
{
    /// <summary>
    /// Dàn pháo hoa trên màn thắng: từng quả nổ theo lịch (giờ, chỗ trên màn hình, cỡ, màu, độ trầm bổng của tiếng
    /// đoàng), hết lịch thì bắn thêm vài quả lẻ nếu muốn (mặc định tắt). Prefab quả pháo màu trắng, màu được tô lúc bắn.
    /// </summary>
    public sealed class FireworkShow : MonoBehaviour
    {
        [Serializable]
        public struct Shell
        {
            [Tooltip("Giây tính từ lúc bảng thắng hiện")] public float time;
            [Tooltip("Chỗ nổ theo màn hình (0,0 = góc trái dưới)")] public Vector2 at;
            public float size;
            public Color color;
            [Tooltip("Cao độ tiếng đoàng (nhỏ = trầm)")] public float pitch;

            public Shell(float time, float x, float y, float size, Color color, float pitch)
            {
                this.time = time;
                at = new Vector2(x, y);
                this.size = size;
                this.color = color;
                this.pitch = pitch;
            }
        }

        private static readonly Color Gold = new Color(1f, 0.74f, 0.16f);
        private static readonly Color Pink = new Color(1f, 0.28f, 0.66f);
        private static readonly Color Cyan = new Color(0.2f, 0.8f, 1f);
        private static readonly Color Lime = new Color(0.45f, 1f, 0.3f);
        private static readonly Color Violet = new Color(0.68f, 0.4f, 1f);

        [SerializeField] private Camera _camera;
        [SerializeField] private SoundPlayer _sound;
        [SerializeField] private GameObject _shell;
        [Tooltip("Quả pháo cách camera ngần này")]
        [SerializeField, Min(1f)] private float _depth = 15f;

        [Header("Loạt mở màn")]
        [SerializeField] private Shell[] _shells =
        {
            new Shell(0.05f, 0.2f, 0.8f, 1f, Pink, 1f),
            new Shell(0.22f, 0.8f, 0.85f, 1.1f, Cyan, 0.86f),
            new Shell(0.45f, 0.52f, 0.9f, 1.35f, Gold, 0.74f),
            new Shell(0.68f, 0.12f, 0.66f, 0.85f, Lime, 1.15f),
            new Shell(0.82f, 0.88f, 0.7f, 0.9f, Violet, 1.06f),
            new Shell(1.1f, 0.5f, 0.82f, 1.3f, Pink, 0.8f),
        };

        [Header("Bắn lai rai sau loạt mở màn")]
        [SerializeField, Min(0)] private int _extraShells = 0;
        [SerializeField] private Vector2 _extraEvery = new Vector2(0.55f, 1.2f);
        [Tooltip("Vùng nổ nửa bên trái (bên phải lấy đối xứng): góc nhỏ nhất / lớn nhất")]
        [SerializeField] private Vector2 _extraMin = new Vector2(0.1f, 0.66f);
        [SerializeField] private Vector2 _extraMax = new Vector2(0.45f, 0.92f);
        [SerializeField] private Vector2 _extraSize = new Vector2(0.7f, 1f);

        public void Play()
        {
            Stop();
            if (_shell != null) StartCoroutine(Run());
        }

        /// <summary>Đổi màn: thôi bắn, dọn quả đang nổ.</summary>
        public void Stop()
        {
            StopAllCoroutines();
            for (var i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        }

        private IEnumerator Run()
        {
            var now = 0f;
            foreach (var shell in _shells)
            {
                if (shell.time > now) yield return new WaitForSeconds(shell.time - now);
                now = Mathf.Max(now, shell.time);
                Fire(shell);
            }
            for (var i = 0; i < _extraShells && _shells.Length > 0; i++)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(_extraEvery.x, _extraEvery.y));
                var x = UnityEngine.Random.Range(_extraMin.x, _extraMax.x);
                if (i % 2 == 1) x = 1f - x; // đổi bên cho cân
                Fire(new Shell(0f, x, UnityEngine.Random.Range(_extraMin.y, _extraMax.y),
                    UnityEngine.Random.Range(_extraSize.x, _extraSize.y), _shells[UnityEngine.Random.Range(0, _shells.Length)].color,
                    UnityEngine.Random.Range(0.8f, 1.2f)));
            }
        }

        private void Fire(Shell shell)
        {
            var cam = _camera != null ? _camera : Camera.main;
            var at = cam.ViewportToWorldPoint(new Vector3(shell.at.x, shell.at.y, _depth));
            var go = Instantiate(_shell, at, Quaternion.identity, transform);
            go.transform.localScale = Vector3.one * shell.size;
            Color.RGBToHSV(shell.color, out var hue, out var saturation, out var value);
            var second = Color.HSVToRGB(Mathf.Repeat(hue + 0.13f, 1f), saturation, value);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                // lõi một màu lệch sắc, đầu tia và lấp lánh pha trắng cho chói
                var color = ps.name == "Inner" ? second
                    : ps.name == "Tips" || ps.name == "Glitter" ? Color.Lerp(shell.color, Color.white, 0.55f)
                    : shell.color;
                color.a = ps.name == "Flash" ? 0.7f : 1f;
                main.startColor = color;
            }
            if (_sound != null) _sound.Play(SoundId.Firework, shell.pitch);
        }
    }
}
