using System.Collections;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.Data.Config;
using WTF.Data.Levels;
using WTF.Presentation.Audio;
using WTF.Presentation.Boards;
using WTF.Presentation.Flow;
using WTF.Presentation.Input;
using WTF.UI;

namespace WTF.App
{
    /// <summary>
    /// Composition root: nối dữ liệu (config, level) ↔ luật (GameSession) ↔ hiển thị (board, player, UI).
    /// Nơi duy nhất biết các lớp cụ thể; mọi tham chiếu kéo trong Inspector.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Dữ liệu")]
        [SerializeField] private GameConfig _config;
        [SerializeField] private LevelCatalog _levels;
        [Tooltip("≥ 0: luôn chơi level này (để test), -1: theo tiến trình đã lưu")]
        [SerializeField] private int _forceLevelIndex = -1;

        [Header("Hiển thị")]
        [SerializeField] private BoardLayout _layout;
        [SerializeField] private BoardBuilder _board;
        [SerializeField] private EventPlayer _player;
        [SerializeField] private TapInput _input;
        [SerializeField] private GameUI _ui;
        [SerializeField] private SoundPlayer _sound;
        [Tooltip("Nhạc nền màn chơi")]
        [SerializeField] private MusicPlayer _music;
        [Tooltip("Camera đổi vị trí ếch → điểm màn hình cho chữ combo")]
        [SerializeField] private Camera _camera;

        [Header("Combo ếch ăn no liên tiếp")]
        [Tooltip("Con sau nhảy đi trong vòng ngần này giây thì combo tăng")]
        [SerializeField, Min(0.1f)] private float _comboWindow = 2.5f;
        [Tooltip("Mỗi bậc combo âm feedback cao thêm (tỉ lệ), tối đa _comboPitchMax")]
        [SerializeField] private float _comboPitchStep = 0.08f;
        [SerializeField] private float _comboPitchMax = 1.5f;

        [Header("Âm pháo trên panel Win (giây tính từ lúc panel hiện, khớp anim WellDoneScale)")]
        [Tooltip("Pháo giấy bung (anim bật ở 0,5 s)")]
        [SerializeField, Min(0f)] private float _confettiTime = 0.5f;
        [Tooltip("Từng tiếng pháo hoa (chùm pháo bật ở ~1,97 s)")]
        [SerializeField] private float[] _fireworkTimes = { 1.97f, 2.35f, 2.8f };

        [Header("Xu")]
        [Tooltip("Xu thưởng mỗi lần thắng level")]
        [SerializeField, Min(0)] private int _winCoins = 20;

        [Tooltip("Băng chuyền chỉ chứa ngần này khối chờ (không tính khối đang nghiền); đầy thì không chạm được khối thức ăn")]
        [SerializeField, Min(1)] private int _maxWaitingFood = 3;

        [Header("Rung khi chạm (ms, cường độ 1..255)")]
        [SerializeField] private int _tapPulseMs = 15;
        [SerializeField] private int _tapPulseAmp = 60;
        [SerializeField] private int _rejectPulseMs = 40;
        [SerializeField] private int _rejectPulseAmp = 140;

        [Header("Màn đặc biệt (ếch rơi)")]
        [Tooltip("Nhãn HUD thay cho LVL n")]
        [SerializeField] private string _specialLabel = "SPECIAL";
        [Tooltip("Xu thưởng thêm khi thắng màn đặc biệt")]
        [SerializeField, Min(0)] private int _specialBonus = 30;

        private int _special = -1;
        public bool PlayingSpecial => _special >= 0;

        [Header("Ếch đội vương miện")]
        [SerializeField] private CrownRule _crowns = new CrownRule();

        private int _crownBonus;

        private readonly ProgressStore _progress = new ProgressStore();
        private readonly SettingsStore _settings = new SettingsStore();
        private readonly Haptics _haptics = new Haptics();
        private ComboCounter _combo;
        private GameSession _session;
        private int _levelIndex;
        private bool _resultShown;

        public GameSession Session => _session;
        public int LevelIndex => _levelIndex;
        public int LevelCount => _levels != null ? _levels.Count : 0;

        private void Awake()
        {
            _input.Tapped += Tap;
            // thắng: về Home; chơi lại level: đi qua scene Loading rồi vào lại scene Game (level lưu trong ProgressStore)
            _ui.NextRequested += LeaveAfterWin;
            _ui.RetryRequested += () => { if (_special >= 0) LoadSpecial(_special); else LoadLevel(_levelIndex); };
            _combo = new ComboCounter(_comboWindow);
            _player.FrogFinished += OnFrogFinished;
            _player.CrownCollected += () => _crownBonus += _crowns.coins;
            _player.Mood += (frog, mood, important) => _ui.ShowEmote(frog.transform, frog.ColorId, frog.Tint, (int)mood, important);
            _ui.RestartRequested += () => ReloadThroughLoading(_levelIndex);
            _ui.ModalChanged += open => Time.timeScale = open ? 0f : 1f; // popup mở: dừng game
            _ui.SoundRequested += s => PlaySound(s == UiSound.Click ? SoundId.Click : SoundId.PanelAppear);
            _ui.SoundChanged += on => { _settings.SoundOn = on; ApplySettings(); };
            _ui.VibrationChanged += on => { _settings.VibrationOn = on; ApplySettings(); };
            _ui.MusicChanged += on => { _settings.MusicOn = on; ApplySettings(); };
            _ui.QuitRequested += () => SceneFlow.Go(SceneFlow.Home); // Quit trong Settings → Loading → Home
            ApplySettings();
        }

        private void ApplySettings()
        {
            if (_sound != null) _sound.Muted = !_settings.SoundOn;
            if (_music != null) _music.Muted = !_settings.MusicOn;
            _haptics.Enabled = _settings.VibrationOn;
            _ui.SetSettingsState(_settings.SoundOn, _settings.MusicOn, _settings.VibrationOn);
        }

        private void PlaySound(SoundId id) { if (_sound != null) _sound.Play(id); }

        /// <summary>Ếch ăn no nhảy đi: đếm combo → chữ khen tại chỗ con ếch + âm feedback cao dần theo combo.</summary>
        private void OnFrogFinished(Vector3 worldPos)
        {
            _combo.Window = _comboWindow;
            var combo = _combo.Register(Time.time);
            var cam = _camera != null ? _camera : Camera.main;
            if (cam != null) _ui.ShowCombo(combo, cam.WorldToScreenPoint(worldPos));
            if (_sound == null) return;
            _sound.Play(SoundId.Pop, Mathf.Min(_comboPitchMax, 1f + _comboPitchStep * (combo - 1)));
            _sound.PlayPraise(combo - 1); // giọng đọc khớp chữ: Nice, Good, Great…
        }

        private int CurrentLevel() => _forceLevelIndex >= 0 ? _forceLevelIndex : _progress.CurrentLevelIndex;

        /// <summary>Vào scene (sau scene Loading): nạp level đang tới.</summary>
        private void Start()
        {
            var pending = _progress.PendingSpecial;
            if (_forceLevelIndex < 0 && pending >= 0 && _levels.GetSpecial(pending) != null) LoadSpecial(pending);
            else LoadLevel(CurrentLevel());
        }

        /// <summary>Bấm Next ở panel thắng: về Home, bấm Play ở đó mới vào level mới.</summary>
        private void LeaveAfterWin()
        {
            if (_forceLevelIndex >= 0) { LoadLevel(_levelIndex + 1); return; } // đang ép level để test: nạp thẳng
            if (_special < 0) _progress.CurrentLevelIndex = _levelIndex + 1;
            SceneFlow.Go(SceneFlow.Home);
        }

        private void ReloadThroughLoading(int index)
        {
            if (_forceLevelIndex >= 0) { LoadLevel(index); return; } // đang ép level để test: nạp thẳng
            if (_special < 0) _progress.CurrentLevelIndex = index; // màn đặc biệt: PendingSpecial vẫn giữ → vào lại đúng màn
            SceneFlow.Go(SceneFlow.Game);
        }

        public void LoadLevel(int index)
        {
            _special = -1;
            _levelIndex = Mathf.Max(0, index);
            _progress.CurrentLevelIndex = _levelIndex;
            Begin(_levels.Get(_levelIndex));
        }

        /// <summary>Nạp màn đặc biệt thứ <paramref name="index"/> (không đổi level đang tới).</summary>
        public void LoadSpecial(int index)
        {
            _special = index;
            _levelIndex = _progress.CurrentLevelIndex;
            Begin(_levels.GetSpecial(index));
        }

        private void Begin(LevelAsset asset)
        {
            _layout.SetLevelOffset(asset.Data.gridOffsetX);
            _session = new GameSession(asset.ToModel(), _config.ToRules());
            _board.Build(_session.Board);
            _player.ResetLevel(_session);
            _crownBonus = 0;
            _player.Crown(_crowns.Pick(_session.Board, _levelIndex + 1));
            _resultShown = false;
            _loseReason = -1;
            // nạp ván khác khi ván cũ còn đang chờ hiện bảng kết quả: huỷ, kẻo bảng thua đè lên ván mới
            if (_result != null) { StopCoroutine(_result); _result = null; }
            Time.timeScale = 1f;
            _combo.Reset();
            if (_fireworks != null) { StopCoroutine(_fireworks); _fireworks = null; } // bấm Next sớm: thôi bắn pháo
            if (_music != null) _music.Hold(false);
            if (_special >= 0)
            {
                _ui.ShowPlaying(_levelIndex + 1, _specialLabel);
            }
            else
            {
                _ui.ShowPlaying(_levelIndex + 1);
                _ui.BeginTutorial(_levelIndex + 1);
                var number = _levelIndex + 1;
                if (!_settings.FeatureSeen(number) && _ui.TryShowFeature(number)) _settings.MarkFeatureSeen(number);
            }
            _player.Play(_session.Start());
        }

        /// <summary>Chạm một ô (từ input người chơi hoặc bot/test).</summary>
        public void Tap(GridPos cell)
        {
            if (_session == null || _session.State != GameState.Playing || _ui.IsModalOpen) return;
            var target = _session.Board.GetAt(cell);
            if (target == null) return; // chạm ô trống: bỏ qua, không rung
            if (target.Kind == ObjectKind.Food && !target.Hidden && _player.FoodsWaiting >= _maxWaitingFood)
            {
                // băng chuyền đã đủ khối chờ: đợi bớt một khối vào máy nghiền mới cho chạm tiếp
                _player.RejectTap(target.Id);
                _haptics.Pulse(_rejectPulseMs, _rejectPulseAmp);
                return;
            }
            var events = _session.Tap(cell);
            var rejected = false;
            foreach (var e in events)
            {
                if (!(e is TapRejected r)) continue;
                rejected = true;
                if (r.Reason == RejectReason.SeatsFull)
                {
                    // hết chỗ cho ếch: bộ đếm chỗ nháy đỏ + dòng nhắc "cho ếch ăn no trước"
                    _player.FlashSeatsFull();
                    _ui.ShowSeatsFull();
                }
                break;
            }
            if (rejected) _haptics.Pulse(_rejectPulseMs, _rejectPulseAmp);
            else { _haptics.Pulse(_tapPulseMs, _tapPulseAmp); _ui.AdvanceTutorial(); }
            foreach (var e in events) if (e is GameLost lost) _loseReason = (int)lost.Reason;
            _player.Play(events);
            if (_session.State != GameState.Playing && !_resultShown) _result = StartCoroutine(ShowResultWhenIdle());
        }

        private int _loseReason = -1;
        private Coroutine _fireworks;
        private Coroutine _result;

        /// <summary>Tiếng pháo khớp từng lúc hiệu ứng trên panel Win bật lên.</summary>
        private IEnumerator WinFireworks()
        {
            yield return new WaitForSeconds(_confettiTime);
            PlaySound(SoundId.Confetti);
            var at = _confettiTime;
            foreach (var time in _fireworkTimes)
            {
                yield return new WaitForSeconds(Mathf.Max(0f, time - at));
                at = Mathf.Max(at, time);
                PlaySound(SoundId.Firework);
            }
        }

        private IEnumerator ShowResultWhenIdle()
        {
            _resultShown = true;
            yield return null;
            while (!_player.IsIdle) yield return null;
            yield return new WaitForSeconds(0.3f);
            if (_music != null) _music.Hold(true); // nhường chỗ cho nhạc thắng / thua
            if (_session.State == GameState.Won)
            {
                var reward = _winCoins + _crownBonus;
                if (_special >= 0)
                {
                    reward += _specialBonus;
                    _progress.MarkSpecialDone(_special);
                    _progress.PendingSpecial = -1;
                }
                else
                {
                    _progress.CurrentLevelIndex = _levelIndex + 1;
                    // thắng level có màn đặc biệt đi kèm (chưa chơi qua): lần sau bấm Play là vào màn đặc biệt
                    var next = _levels.SpecialAfter(_levelIndex + 1);
                    if (_forceLevelIndex < 0 && next >= 0 && !_progress.SpecialDone(next)) _progress.PendingSpecial = next;
                }
                _progress.AddCoins(reward);
                _ui.ShowWin(_player.LastDepartedFrogColorId, reward);
                PlaySound(SoundId.Finish);
                _fireworks = StartCoroutine(WinFireworks());
            }
            else { _ui.ShowLose(_loseReason, _player.LastDepartedFrogColorId); PlaySound(SoundId.Lose); }
        }
    }
}
