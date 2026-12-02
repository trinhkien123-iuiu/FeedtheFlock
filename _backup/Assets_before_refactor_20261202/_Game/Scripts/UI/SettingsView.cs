using System;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Popup Settings trong gameplay (bố cục FrogMatch): nút X đóng, Sound / Music / Haptic, Restart, Quit (về Home).
    /// Icon bật/tắt: nếu có con "on" thì bật con on / con off theo trạng thái; không có thì làm mờ icon bật (bố cục cũ).
    /// </summary>
    public sealed class SettingsView : PanelView
    {
        [SerializeField] private Button _backdrop;
        [SerializeField] private Button _continue;
        [SerializeField] private Button _close;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _sound;
        [SerializeField] private GameObject _soundOff;
        [SerializeField] private Button _vibration;
        [SerializeField] private GameObject _vibrationOff;
        [SerializeField] private GameObject _soundOnIcon;
        [SerializeField] private GameObject _vibrationOnIcon;
        [SerializeField] private Button _music;
        [SerializeField] private GameObject _musicOnIcon;
        [SerializeField] private GameObject _musicOff;
        [Tooltip("Về màn Home")]
        [SerializeField] private Button _quit;
        [SerializeField] private TMPro.TMP_Text _version;

        public event Action Closed;
        public event Action RestartRequested;
        public event Action<bool> SoundChanged;
        public event Action<bool> VibrationChanged;
        public event Action<bool> MusicChanged;
        public event Action QuitRequested;

        private bool _soundOn = true;
        private bool _vibrationOn = true;
        private bool _musicOn = true;

        private void Awake()
        {
            Bind(_backdrop, Close);
            Bind(_continue, Close);
            Bind(_close, Close);
            Bind(_restart, () => { Hide(); Closed?.Invoke(); RestartRequested?.Invoke(); });
            Bind(_sound, () => { _soundOn = !_soundOn; Refresh(); SoundChanged?.Invoke(_soundOn); });
            Bind(_vibration, () => { _vibrationOn = !_vibrationOn; Refresh(); VibrationChanged?.Invoke(_vibrationOn); });
            Bind(_music, () => { _musicOn = !_musicOn; Refresh(); MusicChanged?.Invoke(_musicOn); });
            Bind(_quit, () => { Hide(); Closed?.Invoke(); QuitRequested?.Invoke(); });
            if (_version != null) _version.text = "v" + Application.version;
        }

        public void SetState(bool soundOn, bool vibrationOn) => SetState(soundOn, _musicOn, vibrationOn);

        public void SetState(bool soundOn, bool musicOn, bool vibrationOn)
        {
            _soundOn = soundOn;
            _musicOn = musicOn;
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
            SetIcon(_sound, _soundOnIcon, _soundOff, _soundOn);
            SetIcon(_vibration, _vibrationOnIcon, _vibrationOff, _vibrationOn);
            SetIcon(_music, _musicOnIcon, _musicOff, _musicOn);
        }

        private static void SetIcon(Button on, GameObject onIcon, GameObject off, bool isOn)
        {
            if (onIcon != null)
            {
                onIcon.SetActive(isOn);
                if (off != null) off.SetActive(!isOn);
                return;
            }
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
