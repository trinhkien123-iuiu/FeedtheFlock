using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>HUD trong màn chơi: nhãn "Lvn" (nền đỏ ở màn đặc biệt) + nút cài đặt.</summary>
    public sealed class HudView : PanelView
    {
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _format = "Lv{0}";
        [SerializeField] private Button _settingsButton;
        [Tooltip("Nền nhãn level")]
        [SerializeField] private Image _levelBack;
        [Tooltip("Nền nhãn ở màn đặc biệt")]
        [SerializeField] private Sprite _specialBack;

        [Tooltip("Màu chữ level (nền thường / nền màn đặc biệt)")]
        [SerializeField] private Color _normalTextColor = Color.white;
        [SerializeField] private Color _specialTextColor = Color.white;

        private Sprite _normalBack;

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
            if (_levelBack == null || _specialBack == null) return;
            if (_normalBack == null) _normalBack = _levelBack.sprite;
            _levelBack.sprite = special ? _specialBack : _normalBack;
        }
    }
}
