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
        [SerializeField] private MeshRenderer _boardGround;
        [SerializeField] private Material _specialGround;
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

        [Header("Pháo trên panel Win")]
        [Tooltip("Tiếng pháo giấy bung, giây tính từ lúc panel hiện (anim WellDoneScale bật ở 0,5 s)")]
        [SerializeField, Min(0f)] private float _confettiTime = 0.35f;
        [Tooltip("Dàn pháo hoa nổ đùng đoàng quanh bảng thắng")]
        [SerializeField] private FireworkShow _fireworkShow;
        [Tooltip("Chuyển nền tối của tiết mục kết màn sang lớp tối của bảng thắng (bằng thời gian bảng hiện dần)")]
        [SerializeField, Min(0f)] private float _stageFadeTime = 0.2f;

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

        [Header("Rung máy nghiền")]
        [SerializeField, Min(1)] private int _grindContactMs = 28;
        [SerializeField, Range(1, 255)] private int _grindContactAmp = 158;
        [SerializeField, Min(1)] private int _grindTickMs = 14;
        [SerializeField, Range(1, 255)] private int _grindTickAmp = 86;
        private float _nextGrindHapticAt;

        [Header("Màn đặc biệt (ếch rơi)")]
        [Tooltip("Xu thưởng thêm khi thắng màn đặc biệt")]
        [SerializeField, Min(0)] private int _specialBonus = 30;

        [Header("Giữ tay trên bàn để tua nhanh")]
        [SerializeField, Min(1f)] private float _fastScale = 1.6f;

        [Header("Chờ trước khi hiện bảng kết quả (giây)")]
        [SerializeField, Min(0f)] private float _winDelay = 0.05f;
        [SerializeField, Min(0f)] private float _loseDelay = 0.3f;

        private LivesStore _lives;
        private bool _modal, _holding, _finale, _panelUp;

        private int _special = -1;
        private Material _normalGround;
        private WaterDrift _groundDrift;
        private bool _normalGroundDrifts;
        private Texture2D _specialGroundEdges;
        private MaterialPropertyBlock _specialGroundProperties;
        private static readonly int BoardEdgesId = Shader.PropertyToID("_BoardEdges");
        private static readonly int GridXId = Shader.PropertyToID("_GridX");
        private static readonly int GridYId = Shader.PropertyToID("_GridY");
        private static readonly int GridSizeId = Shader.PropertyToID("_GridSize");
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

        // ---- cho hướng dẫn (Onboarding)
        /// <summary>Vừa nạp xong một ván (thường hoặc đặc biệt).</summary>
        public event System.Action LevelStarted;
        /// <summary>Thắng màn thường: trả true để bỏ bảng thắng (dạy chơi nối thẳng sang màn kế) — xong thì phát <see cref="WinChained"/>.</summary>
        public System.Func<bool> WinChain;
        public event System.Action WinChained;
        /// <summary>Người chơi chạm hợp lệ một ô (đã vào luật).</summary>
        public event System.Action<GridPos> PlayerTapped;
        /// <summary>Lọc chạm (đang dắt tay thì chỉ cho chạm đúng ô); null = không lọc.</summary>
        public System.Func<GridPos, bool> TapFilter { get; set; }
        /// <summary>Người chơi bắt đầu (true) / thôi (false) giữ tay trên nền đất để tua nhanh.</summary>
        public event System.Action<bool> HoldChanged;
        public bool IsHoldingGround => _holding;
        /// <summary>Ô này giữ được để tua không (nền đất ngoài bàn chơi).</summary>
        public bool CanHoldAt(GridPos cell) => _session != null && _session.Board.IsBlocked(cell);
        /// <summary>Số level hiển thị của ván đang chơi.</summary>
        public int DisplayLevelNumber => _levels == null ? _levelIndex + 1
            : _special >= 0 ? SpecialNumber() : _levels.DisplayNumber(_levelIndex + 1);

        private int SpecialNumber() => _levels.SpecialDisplayNumber(_special, _levelIndex + 1);

        /// <summary>Số màn (thường + đặc biệt) theo số Lv hiển thị — cho module Cheats.</summary>
        public int DisplayCount => _levels != null ? _levels.DisplayCount : 0;

        /// <summary>Nạp màn theo số Lv người chơi thấy (thường hoặc đặc biệt) — cho module Cheats.</summary>
        public void LoadDisplay(int display)
        {
            if (_levels == null || !_levels.ResolveDisplay(display, out var levelIndex, out var special)) return;
            if (special < 0) { LoadLevel(levelIndex); return; }
            _progress.CurrentLevelIndex = levelIndex; // thắng màn đặc biệt xong là tới đúng level thường kế tiếp
            LoadSpecial(special);
        }

        // ---- cho module Cheats (WTF.Cheats)
        public GameConfig Config => _config;
        public int SpecialIndex => _special;
        public int SpecialCount => _levels != null ? _levels.Specials.Count : 0;

        private float _cheatSpeed = 1f;
        /// <summary>Hệ số tốc độ game do cheat đặt (0 = dừng). Nhân vào tốc độ thường / tua nhanh.</summary>
        public float CheatSpeed
        {
            get => _cheatSpeed;
            set { _cheatSpeed = Mathf.Max(0f, value); ApplyTimeScale(); }
        }

        /// <summary>Kết thúc ván ngay (cheat): thắng hoặc thua, rồi hiện bảng kết quả như thường.</summary>
        public void CheatEnd(bool win)
        {
            if (_session == null || _session.State != GameState.Playing) return;
            var events = _session.ForceEnd(win);
            foreach (var e in events) if (e is GameLost lost) _loseReason = (int)lost.Reason;
            _player.Play(events);
            if (!_resultShown) _result = StartCoroutine(ShowResultWhenIdle());
        }

        private void Awake()
        {
            if (_boardGround != null)
            {
                _normalGround = _boardGround.sharedMaterial;
                _groundDrift = _boardGround.GetComponent<WaterDrift>();
                _normalGroundDrifts = _groundDrift != null && _groundDrift.enabled;
            }
            _lives = new LivesStore(_config);
            _input.Tapped += Tap;
            // chỉ đất thừa ngoài bàn chơi (ô bị chặn / ngoài lưới, tuỳ level) mới giữ để tua; ô trong bàn thì không
            _input.CanHold = cell => _session != null && _session.Board.IsBlocked(cell);
            _input.HoldChanged += on => { _holding = on; ApplyTimeScale(); HoldChanged?.Invoke(on); };
            // thắng: về Home; chơi lại level: đi qua scene Loading rồi vào lại scene Game (level lưu trong ProgressStore)
            _ui.NextRequested += LeaveAfterWin;
            _ui.RetryRequested += Retry;
            _ui.GiveUpRequested += GiveUp;
            _ui.ReviveRequested += Revive;
            _ui.DefeatClosed += () => SceneFlow.Go(SceneFlow.Home);
            _combo = new ComboCounter(_comboWindow);
            _player.FrogFinished += OnFrogFinished;
            _player.GrindStarted += OnGrindStarted;
            _player.GrindTick += OnGrindTick;
            _player.CrownCollected += () => _crownBonus += _crowns.coins;
            if (_player.Celebration != null) _player.Celebration.FinaleStarted += () => { _finale = true; ApplyTimeScale(); _ui.ClearStage(); };
            _player.Mood += (frog, mood, important) => _ui.ShowEmote(frog.transform, frog.ColorId, frog.Tint, (int)mood, important);
            _ui.RestartRequested += () => ConfirmLeave("Restart level?", "Restart", () =>
            {
                if (_lives.CanPlay) ReloadThroughLoading(_levelIndex);
                else OutOfHearts();
            });
            _ui.ModalChanged += SetModal; // popup mở: dừng game
            _ui.SoundRequested += s => PlaySound(s == UiSound.Click ? SoundId.Click : SoundId.PanelAppear);
            _ui.SoundChanged += on => { _settings.SoundOn = on; ApplySettings(); };
            _ui.VibrationChanged += on => { _settings.VibrationOn = on; ApplySettings(); };
            _ui.MusicChanged += on => { _settings.MusicOn = on; ApplySettings(); };
            _ui.QuitRequested += () => ConfirmLeave("Quit level?", "Quit", () => SceneFlow.Go(SceneFlow.Home));
            ApplySettings();
        }

        private void OnDestroy()
        {
            if (_specialGroundEdges != null) Destroy(_specialGroundEdges);
            if (_player == null) return;
            _player.GrindStarted -= OnGrindStarted;
            _player.GrindTick -= OnGrindTick;
        }

        private void OnGrindStarted()
        {
            if (!isActiveAndEnabled) return;
            _haptics.Pulse(_grindContactMs, _grindContactAmp);
            // The first grind tick can arrive in the same frame as contact.
            _nextGrindHapticAt = Time.unscaledTime + Mathf.Max(0.06f, _grindContactMs / 1000f);
        }

        private void OnGrindTick()
        {
            if (!isActiveAndEnabled || Time.unscaledTime < _nextGrindHapticAt) return;
            _haptics.Pulse(_grindTickMs, _grindTickAmp);
            // Keep individual pulses distinct when hold-to-speed-up is active.
            _nextGrindHapticAt = Time.unscaledTime + Mathf.Max(0.06f, _grindTickMs / 1000f);
        }

        private void ApplySettings()
        {
            if (_sound != null) _sound.Muted = !_settings.SoundOn;
            if (_music != null) _music.Muted = !_settings.MusicOn;
            _haptics.Enabled = _settings.VibrationOn;
            _ui.SetSettingsState(_settings.SoundOn, _settings.MusicOn, _settings.VibrationOn);
        }

        private void PlaySound(SoundId id) { if (_sound != null) _sound.Play(id); }

        private void SetModal(bool open)
        {
            _modal = open;
            ApplyTimeScale();
        }

        /// <summary>Popup mở thì dừng; đang giữ tay (và chưa tới đoạn kết màn / bảng kết quả) thì tua nhanh.</summary>
        private static float _baseFixedDelta;

        private void ApplyTimeScale()
        {
            var fast = _holding && !_modal && !_finale && !_panelUp;
            Time.timeScale = _modal ? 0f : (fast ? _fastScale : 1f) * _cheatSpeed;
            // tua nhanh: giãn bước vật lý theo tốc độ → số bước vật lý mỗi khung hình không tăng (hạt trong nồi là Rigidbody)
            if (_baseFixedDelta <= 0f) _baseFixedDelta = Time.fixedDeltaTime;
            Time.fixedDeltaTime = _baseFixedDelta * Mathf.Max(1f, Time.timeScale);
            _ui.ShowSpeed(fast, _fastScale);
        }

        // ------------------------------------------------------------------ tim
        /// <summary>Rời màn đang dở (Quit / Restart): hỏi lại, đồng ý thì mất một tim rồi mới đi.</summary>
        private void ConfirmLeave(string title, string action, System.Action leave)
        {
            var open = _progress.MatchOpen && _session != null && _session.State == GameState.Playing;
            if (!open || _lives.Unlimited || _ui.Dialog == null)
            {
                _progress.MatchOpen = false;
                leave();
                return;
            }
            SetModal(true);
            _ui.Dialog.Open(new DialogView.Request
            {
                Title = title,
                Message = "You will lose one heart",
                Hearts = _lives.Count,
                Primary = "Keep playing",
                Secondary = action,
                OnPrimary = () => SetModal(false),
                OnClose = () => SetModal(false),
                OnSecondary = () =>
                {
                    _progress.MatchOpen = false;
                    _lives.TryLose();
                    StartCoroutine(LoseHeartThen(leave));
                },
            });
        }

        private IEnumerator LoseHeartThen(System.Action then)
        {
            // game vẫn dừng trong lúc tim vỡ
            ShowHeartLoss();
            yield return new WaitForSecondsRealtime(_ui.HeartLoss != null ? _ui.HeartLoss.Duration : 0f);
            SetModal(false);
            then();
        }

        private void ShowHeartLoss()
        {
            if (_ui.HeartLoss != null) _ui.HeartLoss.Play(_lives.Count, () => { PlaySound(SoundId.HeartBreak); _haptics.Pulse(_rejectPulseMs, _rejectPulseAmp); });
        }

        /// <summary>Panel thua → Bỏ rơi: mất một tim, mở panel Thất bại (Thử lại / X).</summary>
        private void GiveUp()
        {
            _progress.MatchOpen = false;
            var lost = _lives.TryLose();
            _ui.ShowDefeat(lost,() => { PlaySound(SoundId.HeartBreak); _haptics.Pulse(_rejectPulseMs, _rejectPulseAmp); });
        }

        /// <summary>Panel thua → Hồi sinh: trả xu, đổ sạch nồi, chơi tiếp ván đó (không mất tim).</summary>
        private void Revive()
        {
            var cost = _config.ReviveCost;
            if (_session == null || _session.State != GameState.Lost) return;
            if (_progress.Coins < cost) { _ui.ShakeRevive(); PlaySound(SoundId.Rejected); return; }
            _progress.AddCoins(-cost);
            _progress.ShownCoins = _progress.Coins;
            PlaySound(SoundId.ShopBuy);
            _ui.HideLose();
            _panelUp = false;
            _resultShown = false;
            _loseReason = -1;
            ApplyTimeScale();
            if (_music != null) _music.Hold(false);
            var events = _session.Revive();
            _player.ReviveFx();
            foreach (var e in events) if (e is GameLost lost) _loseReason = (int)lost.Reason;
            _player.Play(events);
            if (_session.State != GameState.Playing) { _resultShown = true; _result = StartCoroutine(ShowResultWhenIdle()); }
        }

        private void Retry()
        {
            if (!_lives.CanPlay) { OutOfHearts(); return; }
            if (_special >= 0) LoadSpecial(_special);
            else LoadLevel(_levelIndex);
        }

        private void OutOfHearts()
        {
            var cost = _config.RefillCost;
            if (_ui.Dialog == null) { SceneFlow.Go(SceneFlow.Home); return; }
            SetModal(true);
            _ui.Dialog.Open(new DialogView.Request
            {
                Title = "Out of hearts",
                Message = "Next heart in " + _lives.StateText(),
                Hearts = 0,
                Primary = "Refill  " + cost,
                PrimaryCostsCoins = true,
                Secondary = "Home",
                OnPrimary = () =>
                {
                    SetModal(false);
                    if (_progress.Coins < cost) { SceneFlow.Go(SceneFlow.Home); return; } // không đủ xu: về Home mua ở Shop
                    _progress.AddCoins(-cost);
                    _progress.ShownCoins = _progress.Coins;
                    _lives.Refill();
                    PlaySound(SoundId.ShopBuy);
                    ReloadThroughLoading(_levelIndex);
                },
                OnSecondary = () => SceneFlow.Go(SceneFlow.Home),
                OnClose = () => SceneFlow.Go(SceneFlow.Home),
            });
        }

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
            // vào màn mà màn trước còn dở (app bị tắt ngang): tính mất tim
            if (_progress.MatchOpen)
            {
                _progress.MatchOpen = false;
                if (_lives.TryLose()) ShowHeartLoss();
            }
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
            var dryGround = PlayingSpecial && _boardGround != null && _specialGround != null;
            if (_boardGround != null) _boardGround.sharedMaterial = dryGround ? _specialGround : _normalGround;
            if (_groundDrift != null) _groundDrift.enabled = !dryGround && _normalGroundDrifts;
            _layout.SetLevelOffset(asset.Data.gridOffsetX);
            _session = new GameSession(asset.ToModel(), _config.ToRules());
            if (dryGround) ApplySpecialGroundGrid(_session.Board);
            _board.Build(_session.Board);
            _player.ResetLevel(_session, !dryGround);
            _crownBonus = 0;
            _player.Crown(_crowns.Pick(_session.Board, _levelIndex + 1));
            _resultShown = false;
            _loseReason = -1;
            // nạp ván khác khi ván cũ còn đang chờ hiện bảng kết quả: huỷ, kẻo bảng thua đè lên ván mới
            if (_result != null) { StopCoroutine(_result); _result = null; }
            _modal = _finale = _panelUp = false;
            ApplyTimeScale();
            _progress.MatchOpen = false; // nạp ván mới bằng code (đã xử lý tim ở nơi gọi)
            _combo.Reset();
            if (_confetti != null) { StopCoroutine(_confetti); _confetti = null; } // bấm Next sớm: thôi bắn pháo
            if (_fireworkShow != null) _fireworkShow.Stop();
            if (_music != null) _music.Hold(false);
            if (_special >= 0)
            {
                _ui.ShowPlaying(SpecialNumber(), true);
            }
            else
            {
                _ui.ShowPlaying(_levels.DisplayNumber(_levelIndex + 1));
                var number = _levelIndex + 1;
                if (!_settings.FeatureSeen(number) && _ui.TryShowFeature(number)) _settings.MarkFeatureSeen(number);
            }
            _player.Play(_session.Start());
            LevelStarted?.Invoke();
        }

        private void ApplySpecialGroundGrid(Board board)
        {
            var width = board.Width;
            var height = board.Height;
            if (_specialGroundEdges == null || _specialGroundEdges.width != width || _specialGroundEdges.height != height)
            {
                if (_specialGroundEdges != null) Destroy(_specialGroundEdges);
                _specialGroundEdges = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
                {
                    name = "Special ground bank edges",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            var edges = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (board.IsBlocked(new GridPos(x, y))) continue;
                edges[y * width + x] = new Color32(
                    BankAt(x - 1, y), BankAt(x + 1, y),
                    BankAt(x, y - 1), BankAt(x, y + 1));
            }
            _specialGroundEdges.SetPixels32(edges);
            _specialGroundEdges.Apply(false);

            var origin = _layout.Origin.worldToLocalMatrix;
            var cellZero = _layout.Origin.InverseTransformPoint(_layout.CellToWorld(new GridPos(0, 0)));
            var gridX = origin.GetRow(0) / _layout.CellSize;
            var gridY = origin.GetRow(2) / _layout.CellSize;
            gridX.w += 0.5f - cellZero.x / _layout.CellSize;
            gridY.w += 0.5f - cellZero.z / _layout.CellSize;

            _specialGroundProperties ??= new MaterialPropertyBlock();
            _boardGround.GetPropertyBlock(_specialGroundProperties);
            _specialGroundProperties.SetTexture(BoardEdgesId, _specialGroundEdges);
            _specialGroundProperties.SetVector(GridXId, gridX);
            _specialGroundProperties.SetVector(GridYId, gridY);
            _specialGroundProperties.SetVector(GridSizeId, new Vector4(width, height, 1f / width, 1f / height));
            _boardGround.SetPropertyBlock(_specialGroundProperties);

            byte BankAt(int x, int y)
            {
                var cell = new GridPos(x, y);
                return board.IsInside(cell) && board.IsBlocked(cell) ? (byte)255 : (byte)0;
            }
        }

        /// <summary>Chạm một ô (từ input người chơi hoặc bot/test).</summary>
        public void Tap(GridPos cell)
        {
            if (_session == null || _session.State != GameState.Playing || _ui.IsModalOpen) return;
            var target = _session.Board.GetAt(cell);
            if (target == null) return; // chạm ô trống: bỏ qua, không rung
            if (TapFilter != null && !TapFilter(cell)) { _player.RejectTap(target.Id); return; } // đang dắt tay: chỉ chạm đúng vật được chỉ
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
            else
            {
                _haptics.Pulse(_tapPulseMs, _tapPulseAmp);
                if (!_progress.MatchOpen) _progress.MatchOpen = true;
            }
            foreach (var e in events) if (e is GameLost lost) _loseReason = (int)lost.Reason;
            // thắng là xong màn ngay (khỏi chờ diễn kết màn): tắt app lúc pháo hoa không bị tính bỏ dở → không mất tim
            if (_session.State == GameState.Won) _progress.MatchOpen = false;
            _player.Play(events);
            if (!rejected) PlayerTapped?.Invoke(cell);
            if (_session.State != GameState.Playing && !_resultShown) _result = StartCoroutine(ShowResultWhenIdle());
        }

        private int _loseReason = -1;
        private Coroutine _confetti;
        private Coroutine _result;

        /// <summary>Tiếng pháo giấy khớp lúc hiệu ứng trên panel Win bật lên.</summary>
        private IEnumerator WinConfetti()
        {
            yield return new WaitForSeconds(_confettiTime);
            PlaySound(SoundId.Confetti);
        }

        private IEnumerator ShowResultWhenIdle()
        {
            _resultShown = true;
            yield return null;
            while (!_player.IsIdle) yield return null;
            yield return new WaitForSeconds(_session.State == GameState.Won ? _winDelay : _loseDelay);
            if (_session.State == GameState.Won) _progress.MatchOpen = false; // thua: ván còn mở tới khi Bỏ rơi / Thử lại
            _panelUp = true;
            ApplyTimeScale();
            if (_music != null) _music.Hold(true); // nhường chỗ cho nhạc thắng / thua
            if (_session.State == GameState.Won)
            {
                var reward = _winCoins + _crownBonus;
                if (_special < 0 && WinChain != null && WinChain())
                {
                    // dạy chơi nối màn: không hiện bảng thắng, App chuyển thẳng sang màn kế (mây chuyển cảnh)
                    _progress.CurrentLevelIndex = _levelIndex + 1;
                    _progress.AddCoins(reward);
                    PlaySound(SoundId.Finish);
                    if (_fireworkShow != null) _fireworkShow.Play();
                    if (_player.Celebration != null) _player.Celebration.EndFinale(_stageFadeTime);
                    WinChained?.Invoke();
                    yield break;
                }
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
                _confetti = StartCoroutine(WinConfetti());
                if (_fireworkShow != null) _fireworkShow.Play();
                if (_player.Celebration != null) _player.Celebration.EndFinale(_stageFadeTime);
            }
            else
            {
                _ui.ShowLose(_loseReason, _player.LastDepartedFrogColorId, _config.ReviveCost, _progress.Coins >= _config.ReviveCost);
                PlaySound(SoundId.Lose);
            }
        }
    }
}
