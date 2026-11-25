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
        [Tooltip("Camera đổi vị trí chim → điểm màn hình cho chữ combo")]
        [SerializeField] private Camera _camera;

        [Header("Combo chim ăn no liên tiếp")]
        [Tooltip("Con sau bay đi trong vòng ngần này giây thì combo tăng")]
        [SerializeField, Min(0.1f)] private float _comboWindow = 2.5f;
        [Tooltip("Mỗi bậc combo âm feedback cao thêm (tỉ lệ), tối đa _comboPitchMax")]
        [SerializeField] private float _comboPitchStep = 0.08f;
        [SerializeField] private float _comboPitchMax = 1.5f;

        [Header("Rung khi chạm (ms, cường độ 1..255)")]
        [SerializeField] private int _tapPulseMs = 15;
        [SerializeField] private int _tapPulseAmp = 60;
        [SerializeField] private int _rejectPulseMs = 40;
        [SerializeField] private int _rejectPulseAmp = 140;

        private readonly ProgressStore _progress = new ProgressStore();
        private readonly SettingsStore _settings = new SettingsStore();
        private readonly Haptics _haptics = new Haptics();
        private ComboCounter _combo;
        private GameSession _session;
        private int _levelIndex;
        private bool _resultShown;

        public GameSession Session => _session;
        public int LevelIndex => _levelIndex;

        private void Awake()
        {
            _input.Tapped += Tap;
            _ui.NextRequested += () => _ui.Transition(() => LoadLevel(_levelIndex + 1));
            _ui.RetryRequested += () => LoadLevel(_levelIndex);
            _combo = new ComboCounter(_comboWindow);
            _player.BirdFinished += OnBirdFinished;
            _ui.RestartRequested += () => _ui.Transition(() => LoadLevel(_levelIndex));
            _ui.ModalChanged += open => Time.timeScale = open ? 0f : 1f; // popup mở: dừng game
            _ui.SoundRequested += s => PlaySound(s == UiSound.Click ? SoundId.Click : SoundId.PanelAppear);
            _ui.SoundChanged += on => { _settings.SoundOn = on; ApplySettings(); };
            _ui.VibrationChanged += on => { _settings.VibrationOn = on; ApplySettings(); };
            ApplySettings();
        }

        private void ApplySettings()
        {
            if (_sound != null) _sound.Muted = !_settings.SoundOn;
            _haptics.Enabled = _settings.VibrationOn;
            _ui.SetSettingsState(_settings.SoundOn, _settings.VibrationOn);
        }

        private void PlaySound(SoundId id) { if (_sound != null) _sound.Play(id); }

        /// <summary>Chim ăn no bay đi: đếm combo → chữ khen tại chỗ con chim + âm feedback cao dần theo combo.</summary>
        private void OnBirdFinished(Vector3 worldPos)
        {
            _combo.Window = _comboWindow;
            var combo = _combo.Register(Time.time);
            var cam = _camera != null ? _camera : Camera.main;
            if (cam != null) _ui.ShowCombo(combo, cam.WorldToScreenPoint(worldPos));
            if (_sound != null) _sound.Play(SoundId.Pop, Mathf.Min(_comboPitchMax, 1f + _comboPitchStep * (combo - 1)));
        }

        private void Start() =>
            _ui.Transition(() => LoadLevel(_forceLevelIndex >= 0 ? _forceLevelIndex : _progress.CurrentLevelIndex));

        public void LoadLevel(int index)
        {
            _levelIndex = Mathf.Max(0, index);
            _progress.CurrentLevelIndex = _levelIndex;
            var asset = _levels.Get(_levelIndex);
            _layout.SetLevelOffset(asset.Data.gridOffsetX);
            _session = new GameSession(asset.ToModel(), _config.ToRules());
            _board.Build(_session.Board);
            _player.ResetLevel(_session);
            _resultShown = false;
            Time.timeScale = 1f;
            _combo.Reset();
            _ui.ShowPlaying(_levelIndex + 1);
            _ui.BeginTutorial(_levelIndex + 1);
            var number = _levelIndex + 1;
            if (!_settings.FeatureSeen(number) && _ui.TryShowFeature(number)) _settings.MarkFeatureSeen(number);
            _player.Play(_session.Start());
        }

        /// <summary>Chạm một ô (từ input người chơi hoặc bot/test).</summary>
        public void Tap(GridPos cell)
        {
            if (_session == null || _session.State != GameState.Playing || _ui.IsModalOpen) return;
            if (_session.Board.GetAt(cell) == null) return; // chạm ô trống: bỏ qua, không rung
            var events = _session.Tap(cell);
            var rejected = false;
            foreach (var e in events) if (e is TapRejected) { rejected = true; break; }
            if (rejected) _haptics.Pulse(_rejectPulseMs, _rejectPulseAmp);
            else { _haptics.Pulse(_tapPulseMs, _tapPulseAmp); _ui.AdvanceTutorial(); }
            _player.Play(events);
            if (_session.State != GameState.Playing && !_resultShown) StartCoroutine(ShowResultWhenIdle());
        }

        private IEnumerator ShowResultWhenIdle()
        {
            _resultShown = true;
            yield return null;
            while (!_player.IsIdle) yield return null;
            yield return new WaitForSeconds(0.3f);
            if (_session.State == GameState.Won) { _ui.ShowWin(); PlaySound(SoundId.Finish); PlaySound(SoundId.Firework); }
            else _ui.ShowLose();
        }
    }
}
