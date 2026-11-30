using UnityEngine;
using WTF.Presentation.Audio;
using WTF.UI;

namespace WTF.App
{
    /// <summary>Composition root của scene Home: nối 3 trang Shop / Home / Settings với dữ liệu lưu, âm thanh, chuyển scene.</summary>
    public sealed class HomeBootstrap : MonoBehaviour
    {
        [SerializeField] private HomeView _home;
        [SerializeField] private ShopView _shop;
        [SerializeField] private LobbySettingsView _settingsPage;
        [Tooltip("Dòng nhắc 'Coming soon'")]
        [SerializeField] private ToastView _toast;
        [SerializeField] private SoundPlayer _sound;
        [Tooltip("Nhạc nền Home")]
        [SerializeField] private MusicPlayer _music;
        [SerializeField] private string _comingSoonText = "Coming soon!";
        [Tooltip("Nhãn trên bảng gỗ khi màn kế tiếp là màn đặc biệt")]
        [SerializeField] private string _specialText = "Special!";

        private readonly ProgressStore _progress = new ProgressStore();
        private readonly SettingsStore _settings = new SettingsStore();
        private readonly Haptics _haptics = new Haptics();

        private void Awake()
        {
            _home.ButtonClicked += Click;
            _home.PlayClicked += () => SceneFlow.Go(SceneFlow.Game);
            _home.ComingSoon += ShowComingSoon;
            _shop.ButtonClicked += Click;
            // chưa có thanh toán: bấm mua là cộng xu (cheat để test)
            _shop.Purchased += coins =>
            {
                _home.SetCoins(_progress.AddCoins(coins));
                if (_sound != null) _sound.Play(SoundId.ShopBuy);
            };
            _settingsPage.ButtonClicked += Click;
            _settingsPage.ComingSoon += ShowComingSoon;
            _settingsPage.SoundChanged += on => { _settings.SoundOn = on; ApplySettings(); };
            _settingsPage.MusicChanged += on => { _settings.MusicOn = on; ApplySettings(); };
            _settingsPage.HapticChanged += on => { _settings.VibrationOn = on; ApplySettings(); };
        }

        private void Start()
        {
            Time.timeScale = 1f;
            ApplySettings();
            _home.Open(_progress.CurrentLevelIndex + 1, _progress.Coins);
            if (_progress.PendingSpecial >= 0) _home.SetLevelText(_specialText);
        }

        private void ApplySettings()
        {
            if (_sound != null) _sound.Muted = !_settings.SoundOn;
            if (_music != null) _music.Muted = !_settings.MusicOn;
            _haptics.Enabled = _settings.VibrationOn;
            _settingsPage.SetState(_settings.SoundOn, _settings.MusicOn, _settings.VibrationOn);
        }

        private void Click()
        {
            if (_sound != null) _sound.Play(SoundId.Click);
        }

        private void ShowComingSoon()
        {
            if (_toast != null) _toast.Show(_comingSoonText);
        }
    }
}
