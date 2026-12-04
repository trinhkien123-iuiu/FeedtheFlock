using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Popup tim: tim lớn kèm số, tiêu đề, lời nhắn, một nút chính (xanh), một nút phụ (đỏ, ẩn được) và nút X.
    /// Dùng cho cả "hết tim" lẫn "bỏ màn mất tim".
    /// </summary>
    public sealed class DialogView : PanelView
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Image _heart;
        [SerializeField] private Sprite _heartSprite;
        [SerializeField] private Sprite _heartUnlimitedSprite;
        [SerializeField] private TMP_Text _heartCount;
        [SerializeField] private Button _primary;
        [SerializeField] private TMP_Text _primaryLabel;
        [Tooltip("Icon xu trên nút chính (hiện khi nút là mua bằng xu)")]
        [SerializeField] private GameObject _primaryCoin;
        [SerializeField] private Button _secondary;
        [SerializeField] private TMP_Text _secondaryLabel;
        [SerializeField] private Button _close;
        [Tooltip("Khung popup (bật nảy khi mở)")]
        [SerializeField] private RectTransform _card;

        private Action _onPrimary, _onSecondary, _onClose;
        private float _opened;
        // cỡ đặt trên prefab (chỉnh tay) — anim nảy / đập nhân quanh cỡ này
        private Vector3 _cardBase = Vector3.one, _heartBase = Vector3.one;
        private bool _captured;

        public sealed class Request
        {
            public string Title, Message, Primary, Secondary;
            public int Hearts;
            public bool Unlimited, PrimaryCostsCoins;
            public Action OnPrimary, OnSecondary, OnClose;
        }

        private void Awake()
        {
            Capture();
            Bind(_primary, () => Finish(_onPrimary));
            Bind(_secondary, () => Finish(_onSecondary));
            Bind(_close, () => Finish(_onClose));
        }

        public void Open(Request request)
        {
            if (_title != null) _title.text = request.Title;
            SetMessage(request.Message);
            SetHearts(request.Hearts, request.Unlimited);
            if (_primaryLabel != null) _primaryLabel.text = request.Primary;
            if (_primaryCoin != null) _primaryCoin.SetActive(request.PrimaryCostsCoins);
            if (_secondary != null) _secondary.gameObject.SetActive(!string.IsNullOrEmpty(request.Secondary));
            if (_secondaryLabel != null) _secondaryLabel.text = request.Secondary;
            _onPrimary = request.OnPrimary;
            _onSecondary = request.OnSecondary;
            _onClose = request.OnClose;
            _opened = Time.unscaledTime;
            Show();
        }

        public void SetMessage(string text)
        {
            if (_message != null) _message.text = text;
        }

        public void SetHearts(int count, bool unlimited)
        {
            if (_heart != null) _heart.sprite = unlimited ? _heartUnlimitedSprite : _heartSprite;
            if (_heartCount != null) _heartCount.text = unlimited ? string.Empty : count.ToString();
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            if (_card != null) _cardBase = _card.localScale;
            if (_heart != null) _heartBase = _heart.rectTransform.localScale;
        }

        private void LateUpdate()
        {
            Capture();
            var t = Time.unscaledTime - _opened;
            if (_card != null) _card.localScale = _cardBase * (1f - 0.35f * Mathf.Exp(-14f * t) * Mathf.Cos(t * 18f));
            if (_heart != null) _heart.rectTransform.localScale = _heartBase * (1f + 0.05f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 3.2f)), 6f));
        }

        private void Finish(Action action)
        {
            Hide();
            action?.Invoke();
        }
    }
}
