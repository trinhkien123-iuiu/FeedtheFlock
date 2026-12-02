using UnityEngine;

namespace WTF.Presentation.Util
{
    /// <summary>
    /// Giữ bàn chơi không bị cắt trên mọi cỡ màn: màn hẹp (21:9) thì lùi camera cho đủ bề ngang, màn rộng (máy tính
    /// bảng) giữ nguyên chiều cao.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        [Tooltip("Cỡ camera (orthographic size) đã căn bố cục")]
        [SerializeField, Min(0.1f)] private float _size = 9f;
        [Tooltip("Bề ngang tối thiểu phải thấy (đơn vị thế giới)")]
        [SerializeField, Min(0f)] private float _minWidth = 8.5f;

        private Camera _camera;
        private float _aspect;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _aspect = 0f;
            Fit();
        }

        private void LateUpdate() => Fit();

        private void Fit()
        {
            if (Mathf.Approximately(_aspect, _camera.aspect)) return;
            _aspect = _camera.aspect;
            _camera.orthographicSize = Mathf.Max(_size, _minWidth * 0.5f / Mathf.Max(0.01f, _aspect));
        }
    }
}
