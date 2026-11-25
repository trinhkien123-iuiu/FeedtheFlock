using System;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Panel Settings (bố cục + sprite gốc): Continue, Restart Level, bật/tắt âm thanh và rung.
    /// Biểu tượng "tắt" (SoundOff / VibrationOff) hiện đè lên đúng chỗ biểu tượng "bật"; nút vẫn bấm được để bật lại.
    /// </summary>
    public sealed class SettingsView : PanelView
    {
        [SerializeField] private Button _backdrop;
        [SerializeField] private Button _continue;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _sound;
        [SerializeField] private GameObject _soundOff;
        [SerializeField] private Button _vibration;
        [SerializeField] private GameObject _vibrationOff;

        public event Action Closed;
        public event Action RestartRequested;
        public event Action<bool> SoundChanged;
        public event Action<bool> VibrationChanged;

        private bool _soundOn = true;
        private bool _vibrationOn = true;

        private void Awake()
        {
            Bind(_backdrop, Close);
            Bind(_continue, Close);
            Bind(_restart, () => { Hide(); Closed?.Invoke(); RestartRequested?.Invoke(); });
            Bind(_sound, () => { _soundOn = !_soundOn; Refresh(); SoundChanged?.Invoke(_soundOn); });
            Bind(_vibration, () => { _vibrationOn = !_vibrationOn; Refresh(); VibrationChanged?.Invoke(_vibrationOn); });
        }

        public void SetState(bool soundOn, bool vibrationOn)
        {
            _soundOn = soundOn;
            _vibrationOn = vibrationOn;
            Refresh();
        }

        private void Close()
        {
            Hide();
            Closed?.Invoke();
        }

        private void Refresh()
        {
            SetIcon(_sound, _soundOff, _soundOn);
            SetIcon(_vibration, _vibrationOff, _vibrationOn);
        }

        private static void SetIcon(Button on, GameObject off, bool isOn)
        {
            // icon "bật" chỉ trong suốt (không tắt Image) để nút vẫn nhận chạm
            if (on != null && on.targetGraphic != null)
            {
                var c = on.targetGraphic.color;
                c.a = isOn ? 1f : 0f;
                on.targetGraphic.color = c;
            }
            if (off != null) off.SetActive(!isOn);
        }
    }
}
