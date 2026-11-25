using System;
using UnityEngine;
using UnityEngine.EventSystems;
using WTF.Core.Grid;
using WTF.Presentation.Boards;

namespace WTF.Presentation.Input
{
    /// <summary>Chạm / click lên bàn → ô lưới (giao tia camera với mặt phẳng bàn). Bỏ qua khi chạm trúng UI.</summary>
    public sealed class TapInput : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private BoardLayout _layout;
        [Tooltip("Độ cao mặt trên của vật so với nền bàn (bấm trúng nóc khối)")]
        [SerializeField] private float _hitHeight = 0.5f;

        public event Action<GridPos> Tapped;

        private void Update()
        {
            if (!UnityEngine.Input.GetMouseButtonDown(0)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var ray = _camera.ScreenPointToRay(UnityEngine.Input.mousePosition);
            var plane = new Plane(_layout.Origin.up, _layout.Origin.position + _layout.Origin.up * _hitHeight);
            if (plane.Raycast(ray, out var dist)) Tapped?.Invoke(_layout.WorldToCell(ray.GetPoint(dist)));
        }
    }
}
