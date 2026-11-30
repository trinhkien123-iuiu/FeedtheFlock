using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>HUD trong màn chơi: nhãn "LVL n" + nút cài đặt.</summary>
    public sealed class HudView : PanelView
    {
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private string _format = "LVL {0}";
        [SerializeField] private Button _settingsButton;

        public event Action SettingsClicked;

        private void Awake() => Bind(_settingsButton, () => SettingsClicked?.Invoke());

        public void SetLevel(int levelNumber)
        {
            if (_levelLabel != null) _levelLabel.text = string.Format(_format, levelNumber);
        }

        /// <summary>Nhãn tuỳ ý (vd. màn đặc biệt).</summary>
        public void SetText(string text)
        {
            if (_levelLabel != null) _levelLabel.text = text;
        }
    }
}
