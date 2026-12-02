using System;
using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Trang SHOP (FrogMatch): tiêu đề "Frog Bundles" + các gói Bundle, tiêu đề "Coins" + các gói xu, trong một ScrollRect.
    /// Chưa nối thanh toán: bấm mua là cộng xu ngay (cheat để test). Danh sách gói chỉnh trong Inspector.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        [Serializable]
        public sealed class Bundle
        {
            public string name = "Starter Bundle";
            public int coins = 1000;
            public string price = "52.000 đ";
            [Tooltip("0 = không có nhãn giảm giá")] public int offPercent;
            [Tooltip("Mạng vô hạn kèm gói (vd. 1h); để trống = không có")] public string lives = "1h";
            [Tooltip("Số lượng 4 vật phẩm kèm gói (0 = ẩn ô)")] public int[] items = { 1, 1, 1, 1 };
        }

        [Serializable]
        public sealed class CoinPack
        {
            public int coins = 1000;
            public string price = "52.000 đ";
        }

        [SerializeField] private RectTransform _content;
        [SerializeField] private GameObject _bundleHeader;
        [SerializeField] private ShopItemView _bundleTemplate;
        [SerializeField] private GameObject _coinHeader;
        [SerializeField] private ShopItemView _coinTemplate;
        [SerializeField] private string _bundleHeaderText = "Frog Bundles";
        [SerializeField] private string _coinHeaderText = "Coins";
        [SerializeField] private Bundle[] _bundles =
        {
            new Bundle { name = "Starter Bundle", coins = 1000, price = "52.000 đ", offPercent = 80, lives = "1h", items = new[] { 1, 1, 1, 1 } },
            new Bundle { name = "Small Bundle", coins = 2000, price = "129.000 đ", lives = "3h", items = new[] { 1, 1, 1, 1 } },
            new Bundle { name = "Moderate Bundle", coins = 4000, price = "259.000 đ", lives = "6h", items = new[] { 2, 2, 2, 2 } },
            new Bundle { name = "Large Bundle", coins = 8000, price = "519.000 đ", lives = "12h", items = new[] { 4, 4, 4, 4 } },
            new Bundle { name = "Huge Bundle", coins = 20000, price = "1.300.000 đ", lives = "36h", items = new[] { 12, 12, 12, 12 } },
            new Bundle { name = "Massive Bundle", coins = 60000, price = "2.600.000 đ", lives = "72h", items = new[] { 25, 25, 25, 25 } },
        };
        [SerializeField] private CoinPack[] _coinPacks =
        {
            new CoinPack { coins = 1000, price = "52.000 đ" },
            new CoinPack { coins = 5000, price = "207.000 đ" },
            new CoinPack { coins = 10000, price = "389.000 đ" },
            new CoinPack { coins = 25000, price = "778.000 đ" },
            new CoinPack { coins = 50000, price = "1.450.000 đ" },
            new CoinPack { coins = 100000, price = "2.600.000 đ" },
        };

        /// <summary>Bấm mua một gói: số xu được cộng, thời gian tim vô hạn kèm theo ("1h", trống = không).</summary>
        public event Action<int, string> Purchased;
        /// <summary>Có nút được bấm (tiếng click).</summary>
        public event Action ButtonClicked;

        private bool _built;

        private void Awake() => Build();

        /// <summary>Dựng danh sách từ mẫu đặt sẵn (mẫu ẩn đi, mỗi gói nhân bản một ô).</summary>
        public void Build()
        {
            if (_built || _content == null) return;
            _built = true;
            if (_bundleHeader != null) { SetHeader(_bundleHeader, _bundleHeaderText); _bundleHeader.transform.SetAsLastSibling(); }
            foreach (var b in _bundles) Add(_bundleTemplate, b.name, b.coins, b.price, b.offPercent, b.lives, b.items);
            if (_coinHeader != null) { SetHeader(_coinHeader, _coinHeaderText); _coinHeader.transform.SetAsLastSibling(); }
            foreach (var c in _coinPacks) Add(_coinTemplate, string.Empty, c.coins, c.price, 0, null, null);
            if (_bundleTemplate != null) _bundleTemplate.gameObject.SetActive(false);
            if (_coinTemplate != null) _coinTemplate.gameObject.SetActive(false);
        }

        private static void SetHeader(GameObject header, string text)
        {
            var t = header.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.text = text;
        }

        private void Add(ShopItemView template, string name, int coins, string price, int off, string lives, int[] items)
        {
            if (template == null) return;
            var item = Instantiate(template, _content);
            item.gameObject.SetActive(true);
            item.transform.SetAsLastSibling();
            item.Set(name, coins, price, off, lives, items);
            if (item.BuyButton != null)
                item.BuyButton.onClick.AddListener(() => { ButtonClicked?.Invoke(); Purchased?.Invoke(coins, lives); });
        }
    }
}
