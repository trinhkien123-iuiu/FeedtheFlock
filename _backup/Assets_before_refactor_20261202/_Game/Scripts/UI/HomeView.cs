using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Màn HOME (bố cục + sprite FrogMatch): 3 trang Shop / Home / Settings trượt ngang, chuyển bằng thanh tab dưới.
    /// Trang Home có nút PLAY + nhãn level; thanh trên có tim + xu. Tab đang chọn: ô nền nổi lên + chữ tên tab.
    /// </summary>
    public sealed class HomeView : PanelView
    {
        [Serializable]
        public sealed class Tab
        {
            public Button button;
            [Tooltip("Trang của tab (con của khung trang, rộng bằng màn hình)")]
            public RectTransform page;
            [Tooltip("Chữ tên tab — chỉ hiện khi tab đang chọn")]
            public GameObject label;
            [Tooltip("Icon tab — to lên khi đang chọn")]
            public RectTransform icon;
        }

        [SerializeField] private Tab[] _tabs = Array.Empty<Tab>();
        [SerializeField, Min(0)] private int _homeTab = 1;
        [Tooltip("Ô nền nổi của tab đang chọn (trượt tới dưới tab đó)")]
        [SerializeField] private RectTransform _tabHighlight;
        [SerializeField, Min(0.01f)] private float _slideTime = 0.25f;
        [Tooltip("Nút tab đang chọn nhô lên tới y này (bố cục gốc 73), các nút khác ở y thường (16)")]
        [SerializeField] private float _selectedY = 73f;
        [SerializeField] private float _normalY = 16f;
        [SerializeField] private float _iconScaleSelected = 1f;
        [SerializeField] private float _iconScaleNormal = 1f;
        [Tooltip("Nút '+' cạnh xu / tim: chuyển sang tab Shop")]
        [SerializeField] private Button[] _toShop = Array.Empty<Button>();
        [SerializeField, Min(0)] private int _shopTab;

        [Header("Trang Home")]
        [SerializeField] private Button _play;
        [Tooltip("Nút PLAY đổi sang hình này khi màn kế tiếp là màn đặc biệt")]
        [SerializeField] private Sprite _specialPlaySprite;
        private Sprite _playSprite;
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _levelFormat = "Level {0}";

        [Header("Tim / xu (mọi trang)")]
        [SerializeField] private TMP_Text[] _coinLabels = Array.Empty<TMP_Text>();
        [SerializeField] private TMP_Text[] _heartLabels = Array.Empty<TMP_Text>();
        [SerializeField] private TMP_Text[] _heartStateLabels = Array.Empty<TMP_Text>();
        [SerializeField] private Image[] _heartIcons = Array.Empty<Image>();
        [SerializeField] private Sprite _heartSprite;
        [SerializeField] private Sprite _heartUnlimitedSprite;
        [Tooltip("Chạm ô tim: mở popup mua tim")]
        [SerializeField] private Button[] _heartButtons = Array.Empty<Button>();
        [Tooltip("Đích xu bay vào: trang Home / trang Shop")]
        [SerializeField] private RectTransform _coinTargetHome;
        [SerializeField] private RectTransform _coinTargetShop;

        [Tooltip("Nút chưa có tính năng (vd. nhiệm vụ): bấm thì báo 'Coming soon'")]
        [SerializeField] private Button[] _comingSoon = Array.Empty<Button>();

        public event Action PlayClicked;
        public event Action ComingSoon;
        public event Action HeartsClicked;

        public RectTransform CoinTarget => _current == _shopTab && _coinTargetShop != null ? _coinTargetShop : _coinTargetHome;
        public RectTransform HeartTarget => _heartIcons.Length > 0 && _heartIcons[0] != null ? _heartIcons[0].rectTransform : null;
        public RectTransform PlayButton => _play != null ? (RectTransform)_play.transform : null;

        public void ShowShop() => SelectTab(_shopTab, false);

        public void SetHearts(int count, string state, bool unlimited)
        {
            foreach (var l in _heartLabels) if (l != null) l.text = unlimited ? string.Empty : count.ToString();
            foreach (var l in _heartStateLabels) if (l != null) l.text = state;
            foreach (var i in _heartIcons) if (i != null) i.sprite = unlimited ? _heartUnlimitedSprite : _heartSprite;
        }

        private int _current = -1;
        private Coroutine _slide;

        private void Awake()
        {
            Bind(_play, () => PlayClicked?.Invoke());
            foreach (var b in _comingSoon) Bind(b, () => ComingSoon?.Invoke());
            for (var i = 0; i < _tabs.Length; i++)
            {
                var index = i;
                Bind(_tabs[i].button, () => SelectTab(index, false));
            }
            foreach (var b in _toShop) Bind(b, () => SelectTab(_shopTab, false));
            foreach (var b in _heartButtons) Bind(b, () => HeartsClicked?.Invoke());
        }

        /// <summary>Mở Home ở trang Home với level và số xu hiện tại.</summary>
        public void Open(int levelNumber, int coins)
        {
            if (_levelLabel != null) _levelLabel.text = string.Format(_levelFormat, levelNumber);
            SetCoins(coins);
            Show();
            SelectTab(_homeTab, true);
        }

        public void SetSpecial(bool special)
        {
            var image = _play != null ? _play.targetGraphic as Image : null;
            if (image == null || _specialPlaySprite == null) return;
            if (_playSprite == null) _playSprite = image.sprite;
            image.sprite = special ? _specialPlaySprite : _playSprite;
        }

        public void SetCoins(int coins)
        {
            foreach (var l in _coinLabels) if (l != null) l.text = coins.ToString();
        }

        public void SelectTab(int index, bool instant)
        {
            if (index < 0 || index >= _tabs.Length) return;
            if (index == _current && !instant) return;
            _current = index;
            if (_slide != null) StopCoroutine(_slide);
            if (instant || !gameObject.activeInHierarchy) Apply(1f, index, index);
            else _slide = StartCoroutine(Slide(index));
        }

        private float _width;

        // khung đổi cỡ (canvas co theo màn sau khi đã mở, xoay / gập máy): đặt lại các trang theo bề ngang mới
        private void LateUpdate()
        {
            if (_current < 0 || _slide != null) return;
            var w = PageWidth();
            if (Mathf.Approximately(w, _width)) return;
            _width = w;
            Apply(1f, _current, _current);
        }

        private float PageWidth()
        {
            var parent = _tabs.Length > 0 && _tabs[0].page != null ? _tabs[0].page.parent as RectTransform : null;
            return parent != null ? parent.rect.width : 1080f;
        }

        private readonly float[] _from = new float[8];
        private float _hlFrom;

        private IEnumerator Slide(int to)
        {
            for (var i = 0; i < _tabs.Length && i < _from.Length; i++)
                if (_tabs[i].page != null) _from[i] = _tabs[i].page.anchoredPosition.x;
            if (_tabHighlight != null) _hlFrom = _tabHighlight.anchoredPosition.x;
            for (var t = 0f; t < _slideTime; t += Time.unscaledDeltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, t / _slideTime);
                Apply(k, to, -1);
                yield return null;
            }
            Apply(1f, to, -1);
            _slide = null;
        }

        /// <summary>k = tiến độ trượt (0..1); instantFrom ≥ 0: đặt thẳng không nội suy.</summary>
        private void Apply(float k, int to, int instantFrom)
        {
            var w = PageWidth();
            for (var i = 0; i < _tabs.Length; i++)
            {
                var tab = _tabs[i];
                var target = (i - to) * w;
                if (tab.page != null)
                {
                    var p = tab.page.anchoredPosition;
                    var from = instantFrom >= 0 || i >= _from.Length ? target : _from[i];
                    p.x = Mathf.Lerp(from, target, k);
                    tab.page.anchoredPosition = p;
                    tab.page.gameObject.SetActive(Mathf.Abs(p.x) < w * 1.01f);
                }
                if (tab.label != null) tab.label.SetActive(i == to);
                if (tab.icon != null) tab.icon.localScale = Vector3.one * (i == to ? _iconScaleSelected : _iconScaleNormal);
                if (tab.button != null)
                {
                    var br = (RectTransform)tab.button.transform;
                    var bp = br.anchoredPosition;
                    var ty = i == to ? _selectedY : _normalY;
                    bp.y = instantFrom >= 0 ? ty : Mathf.Lerp(bp.y, ty, k);
                    br.anchoredPosition = bp;
                }
            }
            if (_tabHighlight != null && to < _tabs.Length && _tabs[to].button != null)
            {
                var hp = _tabHighlight.anchoredPosition;
                var target = ((RectTransform)_tabs[to].button.transform).anchoredPosition.x;
                hp.x = instantFrom >= 0 ? target : Mathf.Lerp(_hlFrom, target, k);
                _tabHighlight.anchoredPosition = hp;
            }
        }
    }
}
