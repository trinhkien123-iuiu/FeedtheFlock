using UnityEngine;

namespace WTF.Presentation.Util
{
    /// <summary>Luôn quay mặt về camera (thanh no trên đầu chim không xoay theo thân chim).</summary>
    public sealed class Billboard : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) transform.rotation = _camera.transform.rotation;
        }
    }
}
