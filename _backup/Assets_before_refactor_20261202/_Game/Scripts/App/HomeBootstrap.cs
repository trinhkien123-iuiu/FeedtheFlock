using UnityEngine;
using WTF.Data.Config;
using WTF.Data.Levels;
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
        [Tooltip("Để đánh số level giống trong màn chơi")]
        [SerializeField] private LevelCatalog _levels;

        [Header("Tim / xu")]
        [SerializeField] private GameConfig _config;
        [SerializeField] private DialogView _dialog;
        [SerializeField] private HeartLossView _heartLoss;
        [SerializeField] private RewardFlyView _fly;
        [SerializeField] private Sprite _coinSprite;
        [SerializeField] private Sprite _heartSprite;
        [Tooltip("Số xu bay mỗi đợt thưởng")]
        [SerializeField, Min(1)] private int _flyingCoins = 12;

        private LivesStore _lives;
        private float _nextRefresh;
        private bool _waitingHeart;

        private readonly ProgressStore _progress = new ProgressStore();
        private readonly SettingsStore _settings = new SettingsStore();
        private readonly Haptics _haptics = new Haptics();

        private void Awake()
        {
            _home.ButtonClicked += Click;
            _home.PlayClicked += () =>
            {
                if (_lives.CanPlay) SceneFlow.Go(SceneFlow.Game);
                else OpenHearts();
            };
            _home.ComingSoon += ShowComingSoon;
            _home.HeartsClicked += OpenHearts;
            _shop.ButtonClicked += Click;
            // chưa có thanh toán: bấm mua là cộng xu (cheat để test)
            _shop.Purchased += (coins, unlimited) =>
            {
                var before = _progress.Coins;
                var after = _progress.AddCoins(coins);
                Play(SoundId.ShopBuy);
                FlyCoins(before, after, null);
                var hours = Hours(unlimited);
                if (hours <= 0) return;
                _lives.AddUnlimitedHours(hours);
                FlyHearts();
            };
            _dialog.ButtonClicked += Click;
            _dialog.Hide(true);
            if (_heartLoss != null) _heartLoss.gameObject.SetActive(false);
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
            _lives = new LivesStore(_config);
            var shown = Mathf.Min(_progress.ShownCoins, _progress.Coins);
            var next = _progress.CurrentLevelIndex + 1;
            var special = _progress.PendingSpecial;
            var isSpecial = _levels != null && _levels.GetSpecial(special) != null;
            var number = _levels == null ? next : isSpecial ? _levels.SpecialDisplayNumber(special, next) : _levels.DisplayNumber(next);
            _home.Open(number, shown);
            _home.SetSpecial(isSpecial);
            // tắt app khi đang dở màn: tính mất tim
            if (_progress.MatchOpen)
            {
                _progress.MatchOpen = false;
                if (_lives.TryLose() && _heartLoss != null) _heartLoss.Play(_lives.Count, () => Play(SoundId.HeartBreak));
            }
            RefreshHearts();
            if (shown < _progress.Coins) FlyCoins(shown, _progress.Coins, _home.PlayButton);
            else _progress.ShownCoins = _progress.Coins;
        }

        private void Update()
        {
            if (_lives == null || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            RefreshHearts();
            if (!_waitingHeart || !_dialog.IsShown) return;
            _dialog.SetHearts(_lives.Count, _lives.Unlimited);
            _dialog.SetMessage(HeartMessage());
        }

        private void RefreshHearts() => _home.SetHearts(_lives.Count, _lives.StateText(), _lives.Unlimited);

        private string HeartMessage()
        {
            if (_lives.Unlimited) return "Unlimited hearts\n" + _lives.StateText();
            if (_lives.IsFull) return "Your hearts are full!";
            return "Next heart in " + _lives.StateText();
        }

        private void OpenHearts()
        {
            var canBuy = !_lives.IsFull && !_lives.Unlimited;
            _waitingHeart = true;
            _dialog.Open(new DialogView.Request
            {
                Title = _lives.CanPlay ? "Hearts" : "Out of hearts",
                Message = HeartMessage(),
                Hearts = _lives.Count,
                Unlimited = _lives.Unlimited,
                Primary = canBuy ? "Refill  " + _config.RefillCost : "OK",
                PrimaryCostsCoins = canBuy,
                OnPrimary = canBuy ? (System.Action)BuyHearts : null,
            });
        }

        private void BuyHearts()
        {
            if (_progress.Coins < _config.RefillCost)
            {
                if (_toast != null) _toast.Show("Not enough coins");
                Play(SoundId.Rejected);
                _home.ShowShop();
                return;
            }
            _home.SetCoins(_progress.AddCoins(-_config.RefillCost));
            _progress.ShownCoins = _progress.Coins;
            _lives.Refill();
            Play(SoundId.ShopBuy);
            FlyHearts();
        }

        private void FlyHearts()
        {
            if (_fly == null) { RefreshHearts(); return; }
            _fly.Play(_heartSprite, null, _home.HeartTarget, 5, (done, total) =>
            {
                Play(SoundId.HeartGain);
                if (done == total) RefreshHearts();
            });
        }

        /// <summary>Xu bay từ <paramref name="from"/> (trống = giữa màn) vào ô xu, số trên ô tăng dần.</summary>
        private void FlyCoins(int before, int after, RectTransform from)
        {
            _progress.ShownCoins = after;
            if (_fly == null) { _home.SetCoins(after); return; }
            _fly.Play(_coinSprite, from, _home.CoinTarget, _flyingCoins, (done, total) =>
            {
                Play(SoundId.CoinClink);
                _home.SetCoins(Mathf.RoundToInt(Mathf.Lerp(before, after, done / (float)total)));
            });
        }

        /// <summary>"3h" → 3.</summary>
        private static int Hours(string text) =>
            !string.IsNullOrEmpty(text) && int.TryParse(text.TrimEnd('h', 'H'), out var h) ? h : 0;

        private void Play(SoundId id) { if (_sound != null) _sound.Play(id); }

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
