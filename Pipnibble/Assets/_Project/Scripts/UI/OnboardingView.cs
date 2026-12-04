using System;
using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Lớp hướng dẫn: bàn tay (anim gốc) trỏ đúng vào một vật trên bàn + bảng hiệu gỗ cắm cọc ghi lời nhắc ngắn.
    /// Bảng đứng yên ở chỗ đặt sẵn trên prefab (chỉnh tay), chỉ nảy lên khi đổi chữ. Không chặn chạm —
    /// việc chỉ cho chạm đúng vật do App lo. Vị trí truyền vào là toạ độ màn hình.
    /// </summary>
    public sealed class OnboardingView : PanelView
    {
        [Tooltip("Bàn tay — pivot đặt ở đầu ngón trỏ")]
        [SerializeField] private RectTransform _hand;
        [Tooltip("Bảng hiệu (bảng + cọc) — vị trí chỉnh tay trên prefab")]
        [SerializeField] private RectTransform _sign;
        [SerializeField] private TMP_Text _caption;
        [Tooltip("Thời gian nảy khi bảng hiện / đổi chữ (giây)")]
        [SerializeField] private float _popTime = 0.35f;
        [Tooltip("Màn bàn to (ếch tự rơi): bảng hạ thấp xuống ngần này (đơn vị canvas) cho khỏi che bàn")]
        [SerializeField] private float _lowerBy = 220f;

        /// <summary>Một vùng sáng dựng sẵn trên prefab: khối gốc (code đặt vào điểm đích) chứa Hole + Label.</summary>
        [Serializable]
        public struct SpotSetup
        {
            [Tooltip("Khối gốc — code chỉ dời nó tới điểm đích (bộ đếm nồi / ô đất)")]
            public RectTransform root;
            [Tooltip("Khung lỗ sáng — kéo kích thước / lệch tâm tay trên prefab")]
            public RectTransform hole;
        }

        [Header("Vùng sáng (màn tối khoét lỗ + chữ, không bảng hiệu, không bàn tay)")]
        [Tooltip("Nhóm vùng sáng (CanvasGroup để hiện dần)")]
        [SerializeField] private CanvasGroup _spotGroup;
        [Tooltip("Màn tối — màu / độ tối chỉnh trên Graphic")]
        [SerializeField] private OnboardingSpotlight _dim;
        [Tooltip("Lv1: quanh bộ đếm nồi n/6")]
        [SerializeField] private SpotSetup _potSpot;
        [Tooltip("Lv2: quanh bãi đất giữ để tăng tốc")]
        [SerializeField] private SpotSetup _groundSpot;
        [Tooltip("Thời gian vùng sáng hiện dần (giây)")]
        [SerializeField, Min(0f)] private float _spotFadeTime = 0.3f;

        public enum Spot { Pot, Ground }

        private float _popAt = -1f;
        private Vector3 _signBase = Vector3.one;
        private Vector2 _signPos;
        private bool _captured;
        private RectTransform _spotHole;
        private float _spotAt = -1f;

        /// <summary>Hạ bảng xuống (vị trí gốc trên prefab trừ <c>_lowerBy</c>) hoặc trả về chỗ cũ.</summary>
        public void SetLowered(bool lowered, float lift = 0f)
        {
            if (_sign == null) return;
            Capture();
            _sign.anchoredPosition = _signPos + Vector2.down * (lowered ? Mathf.Max(0f, _lowerBy - lift) : 0f);
        }

        /// <summary>Nhớ vị trí / scale gốc của bảng (panel tắt sẵn nên Awake có thể chạy sau lần gọi đầu).</summary>
        private void Capture()
        {
            if (_captured || _sign == null) return;
            _captured = true;
            _signBase = _sign.localScale;
            _signPos = _sign.anchoredPosition;
        }

        protected override bool BlocksInput => false;

        private RectTransform Area => (RectTransform)transform;

        private Camera UiCamera
        {
            get
            {
                var canvas = GetComponentInParent<Canvas>();
                return canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            }
        }

        /// <summary>Bàn tay trỏ vào điểm màn hình <paramref name="screen"/>, kèm lời nhắc trên bảng (rỗng = giấu bảng).</summary>
        public void Point(Vector2 screen, string caption)
        {
            Show();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, screen, UiCamera, out var local);
            _hand.gameObject.SetActive(true);
            _hand.anchoredPosition = local;
            HideSpot();
            SetSign(caption);
        }

        /// <summary>Chỉ bảng hiệu, không bàn tay.</summary>
        public void Say(string caption)
        {
            Show();
            _hand.gameObject.SetActive(false);
            HideSpot();
            SetSign(caption);
        }

        /// <summary>
        /// Màn tối khoét lỗ sáng ở điểm màn hình <paramref name="screen"/> + dòng chữ đặt sẵn trong khối;
        /// cất bàn tay và bảng hiệu. Không chặn chạm.
        /// </summary>
        public void ShowSpot(Spot which, Vector2 screen)
        {
            Show();
            _hand.gameObject.SetActive(false);
            if (_sign != null) _sign.gameObject.SetActive(false);
            _popAt = -1f;
            var setup = which == Spot.Pot ? _potSpot : _groundSpot;
            var other = which == Spot.Pot ? _groundSpot : _potSpot;
            if (setup.root == null || _dim == null) return;
            if (other.root != null) other.root.gameObject.SetActive(false);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)setup.root.parent, screen, UiCamera, out var local);
            setup.root.anchoredPosition = local;
            setup.root.gameObject.SetActive(true);
            _spotHole = setup.hole;
            if (_spotGroup != null && !_spotGroup.gameObject.activeSelf)
            {
                _spotGroup.gameObject.SetActive(true);
                _spotGroup.alpha = 0f;
                _spotAt = Time.unscaledTime;
            }
            FitHole();
        }

        /// <summary>Lỗ sáng khớp khung Hole (đọc mỗi khung hình — chỉnh tay lúc đang chạy cũng thấy ngay).</summary>
        private void FitHole()
        {
            if (_dim == null || _spotHole == null) return;
            var r = _spotHole.rect;
            var dimRt = _dim.rectTransform;
            var center = (Vector2)dimRt.InverseTransformPoint(_spotHole.TransformPoint(r.center));
            var corner = (Vector2)dimRt.InverseTransformPoint(_spotHole.TransformPoint(r.max));
            var radius = new Vector2(Mathf.Abs(corner.x - center.x), Mathf.Abs(corner.y - center.y));
            _dim.Focus(center, radius);
        }

        private void HideSpot()
        {
            if (_spotGroup != null) _spotGroup.gameObject.SetActive(false);
            _spotHole = null;
            _spotAt = -1f;
        }

        public void HideHand()
        {
            _hand.gameObject.SetActive(false);
        }

        public void Clear()
        {
            HideHand();
            HideSpot();
            _sign.gameObject.SetActive(false);
            _popAt = -1f;
            Hide();
        }

        private void SetSign(string caption)
        {
            Capture();   // trước khi nảy đổi scale
            var on = !string.IsNullOrEmpty(caption);
            var changed = !_sign.gameObject.activeSelf || _caption.text != caption;
            _sign.gameObject.SetActive(on);
            if (!on) return;
            _caption.text = caption;
            if (changed) _popAt = Time.unscaledTime;
        }

        private void Awake()
        {
            Capture();
        }

        private void LateUpdate()
        {
            if (_spotHole != null)
            {
                FitHole();
                if (_spotAt >= 0f && _spotGroup != null)
                {
                    var f = _spotFadeTime <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - _spotAt) / _spotFadeTime);
                    _spotGroup.alpha = f;
                    if (f >= 1f) _spotAt = -1f;
                }
            }
            if (_sign == null || _popAt < 0f) return;
            var t = Time.unscaledTime - _popAt;
            var k = Mathf.Clamp01(t / _popTime);
            // nảy kiểu bảng cắm xuống đất: dẹt rồi bật lên
            var grow = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t / (_popTime * 0.35f)));
            var wob = 0.12f * Mathf.Sin(k * Mathf.PI * 2f) * (1f - k);
            _sign.localScale = new Vector3(_signBase.x * grow * (1f + wob), _signBase.y * grow * (1f - wob), _signBase.z);
            if (k >= 1f) { _sign.localScale = _signBase; _popAt = -1f; }
        }
    }
}
