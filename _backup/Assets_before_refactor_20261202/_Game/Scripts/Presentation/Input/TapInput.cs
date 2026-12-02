using System;
using UnityEngine;
using UnityEngine.EventSystems;
using WTF.Core.Grid;
using WTF.Presentation.Boards;

namespace WTF.Presentation.Input
{
    /// <summary>
    /// Chạm / click lên bàn → ô lưới (giao tia camera với mặt phẳng bàn). Bỏ qua khi chạm trúng UI.
    /// Chạm xuống là chọn ô NGAY. Giữ lâu hơn <c>_holdTime</c> trên vùng đất ngoài bàn chơi của level thì tua nhanh tới khi
    /// nhấc tay.
    /// </summary>
    public sealed class TapInput : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private BoardLayout _layout;
        [Tooltip("Độ cao mặt trên của vật so với nền bàn (bấm trúng nóc khối)")]
        [SerializeField] private float _hitHeight = 0.5f;

        [Header("Giữ để tua nhanh")]
        [Tooltip("Giữ lâu hơn ngần này giây thì tua nhanh")]
        [SerializeField, Min(0.1f)] private float _holdTime = 0.28f;
        [Tooltip("Hàng cao nhất còn tính là bàn chơi (nền cỏ); cao hơn là vùng nồi")]
        [SerializeField] private int _holdTopRow = 12;

        public event Action<GridPos> Tapped;
        /// <summary>Bắt đầu (true) / thôi (false) giữ tay trên vùng đất trống.</summary>
        public event Action<bool> HoldChanged;
        /// <summary>Ô này giữ được để tua không (App trả lời theo bàn của level: chỉ đất ngoài bàn chơi).</summary>
        public Func<GridPos, bool> CanHold { get; set; }

        private bool _pressed, _holding;
        private float _pressedAt;
        private GridPos _cell;

        private void Update()
        {
            if (UnityEngine.Input.GetMouseButtonDown(0)) Press();
            if (!_pressed) return;
            if (UnityEngine.Input.GetMouseButton(0))
            {
                if (_holding || Time.unscaledTime - _pressedAt < _holdTime) return;
                if (_cell.Y > _holdTopRow || CanHold == null || !CanHold(_cell)) return;
                _holding = true;
                HoldChanged?.Invoke(true);
                return;
            }
            Release();
        }

        private void Press()
        {
            Release();
            if (EventSystem.current != null)
            {
                // trên điện thoại phải hỏi theo ngón tay, không thì chạm trúng UI vẫn lọt xuống bàn
                var finger = UnityEngine.Input.touchCount > 0 ? UnityEngine.Input.GetTouch(0).fingerId : -1;
                if (EventSystem.current.IsPointerOverGameObject(finger)) return;
            }
            var ray = _camera.ScreenPointToRay(UnityEngine.Input.mousePosition);
            var plane = new Plane(_layout.Origin.up, _layout.Origin.position + _layout.Origin.up * _hitHeight);
            if (!plane.Raycast(ray, out var dist)) return;
            _cell = _layout.WorldToCell(ray.GetPoint(dist));
            _pressed = true;
            _pressedAt = Time.unscaledTime;
            Tapped?.Invoke(_cell);
        }

        private void Release()
        {
            _pressed = false;
            if (!_holding) return;
            _holding = false;
            HoldChanged?.Invoke(false);
        }

        // đổi app / tắt input giữa chừng: không kẹt ở tốc độ nhanh
        private void OnDisable() => Release();
        private void OnApplicationFocus(bool focus) { if (!focus) Release(); }
    }
}
