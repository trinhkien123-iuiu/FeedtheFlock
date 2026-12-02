using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Trang SETTINGS ở Home (FrogMatch): 3 nút tròn Sound / Music / Haptic (con "on"/"off" đổi theo trạng thái),
    /// Privacy / Language / Contact Us (chưa có nội dung → báo "Coming soon"), số phiên bản.
    /// </summary>
    public sealed class LobbySettingsView : MonoBehaviour
    {
        [Serializable]
        public sealed class Toggle
        {
            public Button button;
            public GameObject on;
            public GameObject off;
        }

        [SerializeField] private Toggle _sound = new Toggle();
        [SerializeField] private Toggle _music = new Toggle();
        [SerializeField] private Toggle _haptic = new Toggle();
        [SerializeField] private Button[] _comingSoon = Array.Empty<Button>();
        [SerializeField] private TMP_Text _version;

        public event Action<bool> SoundChanged;
        public event Action<bool> MusicChanged;
        public event Action<bool> HapticChanged;
        public event Action ComingSoon;
        public event Action ButtonClicked;

        private bool _soundOn = true, _musicOn = true, _hapticOn = true;

        private void Awake()
        {
            Hook(_sound, () => { _soundOn = !_soundOn; Refresh(); SoundChanged?.Invoke(_soundOn); });
            Hook(_music, () => { _musicOn = !_musicOn; Refresh(); MusicChanged?.Invoke(_musicOn); });
            Hook(_haptic, () => { _hapticOn = !_hapticOn; Refresh(); HapticChanged?.Invoke(_hapticOn); });
            foreach (var b in _comingSoon)
                if (b != null) b.onClick.AddListener(() => { ButtonClicked?.Invoke(); ComingSoon?.Invoke(); });
            if (_version != null) _version.text = "v" + Application.version;
        }

        private void Hook(Toggle t, Action a)
        {
            if (t.button != null) t.button.onClick.AddListener(() => { ButtonClicked?.Invoke(); a(); });
        }

        public void SetState(bool sound, bool music, bool haptic)
        {
            _soundOn = sound; _musicOn = music; _hapticOn = haptic;
            Refresh();
        }

        private void Refresh()
        {
            Set(_sound, _soundOn);
            Set(_music, _musicOn);
            Set(_haptic, _hapticOn);
        }

        private static void Set(Toggle t, bool isOn)
        {
            if (t.on != null) t.on.SetActive(isOn);
            if (t.off != null) t.off.SetActive(!isOn);
        }
    }
}
