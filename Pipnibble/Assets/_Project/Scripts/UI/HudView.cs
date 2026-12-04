using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>HUD trong màn chơi: nhãn "Lvn" + nút cài đặt (cả hai đổi sang nền đỏ ở màn đặc biệt).</summary>
    public sealed class HudView : PanelView
    {
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _format = "Lv {0}";
        [SerializeField] private Button _settingsButton;
        [Tooltip("Nền nhãn level")]
        [SerializeField] private Image _levelBack;
        [Tooltip("Nền nhãn ở màn đặc biệt")]
        [SerializeField] private Sprite _specialBack;
        [Tooltip("Nền nút cài đặt — đổi màu cùng nhãn level")]
        [SerializeField] private Image _settingsBack;
        [Tooltip("Nền nút cài đặt ở màn đặc biệt")]
        [SerializeField] private Sprite _specialSettingsBack;

        [Tooltip("Màu chữ level (nền thường / nền màn đặc biệt)")]
        [SerializeField] private Color _normalTextColor = Color.white;
        [SerializeField] private Color _specialTextColor = Color.white;

        private Sprite _normalBack, _normalSettingsBack;

        public event Action SettingsClicked;
        /// <summary>Chạm 3 lần vào nhãn level (mở công cụ cheat).</summary>
        public event Action LevelBadgeTripleTapped;

        private void Awake()
        {
            Bind(_settingsButton, () => SettingsClicked?.Invoke());
            var multi = _levelBack != null ? _levelBack.GetComponent<MultiTapTarget>() : null;
            if (multi != null) multi.Triggered += () => LevelBadgeTripleTapped?.Invoke();
        }

        public void SetLevel(int levelNumber, bool special = false)
        {
            if (_levelLabel != null)
            {
                _levelLabel.text = string.Format(_format, levelNumber);
                _levelLabel.color = special ? _specialTextColor : _normalTextColor;
            }
            Swap(_levelBack, _specialBack, ref _normalBack, special);
            Swap(_settingsBack, _specialSettingsBack, ref _normalSettingsBack, special);
        }

        /// <summary>Đổi nền sang bản màn đặc biệt (nhớ bản thường đặt trên prefab để đổi lại).</summary>
        private static void Swap(Image image, Sprite specialSprite, ref Sprite normalSprite, bool special)
        {
            if (image == null || specialSprite == null) return;
            if (normalSprite == null) normalSprite = image.sprite;
            image.sprite = special ? specialSprite : normalSprite;
        }
    }
}
