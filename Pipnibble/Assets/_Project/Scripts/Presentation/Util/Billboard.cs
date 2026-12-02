using UnityEngine;

namespace WTF.Presentation.Util
{
    /// <summary>Luôn quay mặt về camera (thanh no trên đầu ếch không xoay theo thân ếch).</summary>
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
