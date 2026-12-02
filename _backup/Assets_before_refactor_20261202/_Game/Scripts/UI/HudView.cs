using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>HUD trong màn chơi: nhãn "LVL n" (nền đỏ ở màn đặc biệt) + nút cài đặt.</summary>
    public sealed class HudView : PanelView
    {
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _format = "LVL {0}";
        [SerializeField] private Button _settingsButton;
        [Tooltip("Nền nhãn level")]
        [SerializeField] private Image _levelBack;
        [Tooltip("Nền nhãn ở màn đặc biệt")]
        [SerializeField] private Sprite _specialBack;

        private Sprite _normalBack;

        public event Action SettingsClicked;

        private void Awake() => Bind(_settingsButton, () => SettingsClicked?.Invoke());

        public void SetLevel(int levelNumber, bool special = false)
        {
            if (_levelLabel != null) _levelLabel.text = string.Format(_format, levelNumber);
            if (_levelBack == null || _specialBack == null) return;
            if (_normalBack == null) _normalBack = _levelBack.sprite;
            _levelBack.sprite = special ? _specialBack : _normalBack;
        }
    }
}
