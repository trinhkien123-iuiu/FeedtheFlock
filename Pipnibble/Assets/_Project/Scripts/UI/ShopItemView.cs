using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>Một ô hàng trong Shop (gói Frog Bundle hoặc gói Coins, bố cục FrogMatch). Dữ liệu do ShopView đổ vào.</summary>
    public sealed class ShopItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _coins;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private Button _buy;
        [Header("Chỉ gói Bundle")]
        [SerializeField] private GameObject _offPanel;
        [SerializeField] private TMP_Text _offText;
        [SerializeField] private GameObject _livesReward;
        [SerializeField] private TMP_Text _livesText;
        [Tooltip("Ô vật phẩm kèm gói (Item1…4) và chữ số lượng tương ứng")]
        [SerializeField] private GameObject[] _items = Array.Empty<GameObject>();
        [SerializeField] private TMP_Text[] _itemCounts = Array.Empty<TMP_Text>();

        public Button BuyButton => _buy;

        public void Set(string productName, int coins, string price, int offPercent, string lives, int[] itemCounts)
        {
            if (_name != null) _name.text = productName;
            if (_coins != null) _coins.text = coins.ToString();
            if (_price != null) _price.text = price;
            if (_offPanel != null) _offPanel.SetActive(offPercent > 0);
            if (_offText != null) _offText.text = offPercent + "%";
            if (_livesReward != null) _livesReward.SetActive(!string.IsNullOrEmpty(lives));
            if (_livesText != null) _livesText.text = lives;
            for (var i = 0; i < _items.Length; i++)
            {
                var n = itemCounts != null && i < itemCounts.Length ? itemCounts[i] : 0;
                if (_items[i] != null) _items[i].SetActive(n > 0);
                if (i < _itemCounts.Length && _itemCounts[i] != null) _itemCounts[i].text = "x" + n;
            }
        }
    }
}
