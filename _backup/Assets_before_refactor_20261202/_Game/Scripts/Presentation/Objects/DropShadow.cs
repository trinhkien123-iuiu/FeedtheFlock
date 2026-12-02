using UnityEngine;

namespace WTF.Presentation.Objects
{
    /// <summary>
    /// Bóng đổ của vật trên bàn: tấm mờ nằm ngang, lệch một đoạn cố định theo THẾ GIỚI về phía khuất sáng (vật quay mặt
    /// hướng nào bóng cũng đổ cùng một phía).
    /// </summary>
    public sealed class DropShadow : MonoBehaviour
    {
        [Tooltip("Lệch so với chân vật (toạ độ thế giới; x dương = sang phải, z âm = xuống phía dưới màn hình)")]
        [SerializeField] private Vector3 _offset = new Vector3(0.2f, 0.09f, -0.3f);

        private void OnEnable() => Place();

        private void LateUpdate() => Place();

        private void Place()
        {
            if (transform.parent == null) return;
            transform.SetPositionAndRotation(transform.parent.position + _offset, Quaternion.identity);
        }
    }
}
