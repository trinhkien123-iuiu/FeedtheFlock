using UnityEngine;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.Core.Solver;
using WTF.Presentation.Boards;
using WTF.Presentation.Pot;
using WTF.UI;

namespace WTF.App
{
    /// <summary>
    /// Dạy chơi:
    /// - Màn thường đầu tiên: dắt tay từng bước (chạm ếch → chạm khối ×2); trong lúc dắt chỉ chạm được đúng vật đang chỉ.
    ///   Chơi tiếp tới khi bàn còn ít vật → vùng sáng tròn + vòng sóng dạy nhấn giữ nền đất để tăng tốc.
    /// - Màn đặc biệt (ếch tự rơi) đầu tiên: giải thích + chỉ khối cần chạm → khối vào nồi thì vùng sáng khoanh bộ đếm hàng chờ.
    /// - Các level đầu: ngồi yên lâu thì bàn tay chỉ một nước đi tốt (bộ giải).
    /// - Mẹo nồi đầy: nhắc một lần khi nồi gần đầy ở các màn đầu.
    /// </summary>
    public sealed class Onboarding : MonoBehaviour
    {
        [SerializeField] private GameBootstrap _game;
        [SerializeField] private GameUI _ui;
        [SerializeField] private BoardLayout _layout;
        [SerializeField] private Camera _camera;
        [SerializeField] private PotView _pot;

        [Header("Gợi ý khi ngồi yên")]
        [Tooltip("Chỉ gợi ý ở các level (số hiển thị) tới mức này")]
        [SerializeField, Min(0)] private int _hintUntilLevel = 10;
        [Tooltip("Không chạm ngần này giây thì hiện gợi ý")]
        [SerializeField, Min(1f)] private float _idleSeconds = 6f;
        [Tooltip("Giới hạn bộ giải khi tìm nước gợi ý (lớn = chính xác hơn nhưng dễ khựng)")]
        [SerializeField, Min(100)] private int _solverNodes = 4000;
        [Tooltip("Ngón tay trỏ cao hơn mặt ô ngần này (đơn vị thế giới) — chạm vào nóc vật")]
        [SerializeField] private float _pointHeight = 0.6f;

        [Header("Nối màn dạy chơi")]
        [Tooltip("Thắng màn thường đầu tiên (đang dạy) thì nối thẳng sang màn đặc biệt này để dạy cơ chế ếch tự rơi")]
        [SerializeField, Min(0)] private int _chainSpecial = 0;
        [Tooltip("Chờ pháo hoa ngần này giây rồi mây mới ụp vào")]
        [SerializeField, Min(0f)] private float _chainDelay = 1.2f;

        [Header("Debug")]
        [Tooltip("Trong Editor / bản build Development: bỏ qua dấu \"đã xem\" — mỗi lần chơi lại Lv1 là dạy lại từ đầu (bản phát hành không ảnh hưởng)")]
        [SerializeField] private bool _replayInDebug = true;

        [Header("Bảng hiệu (mỗi cơ chế một bảng, giữ nguyên suốt lúc dắt tay)")]
        [Tooltip("Cơ chế thường — màn dạy đầu tiên")]
        [SerializeField] private string _normalCaption = "Giải phóng ếch và khối đồ ăn cho chúng";
        [Tooltip("Cơ chế ếch tự rơi — màn đặc biệt đầu tiên")]
        [SerializeField] private string _specialCaption = "Cho tất cả ếch ăn no";
        [SerializeField, Min(0f)] private float _specialSignLift = 44f;
        [Tooltip("Màn đầu tiên có ống (giếng): nhắc để ý số hàng đợi trên nóc ống")]
        [SerializeField] private string _wellCaption = "Chú ý số lượng còn chờ trong ống";
        [Tooltip("Debug: màn (số hiển thị) hiện lại lời nhắc ống mỗi lần chơi")]
        [SerializeField, Min(1)] private int _wellTipLevel = 13;
        [Tooltip("Chờ bàn dựng xong ngần này giây rồi mới chỉ vào ống")]
        [SerializeField, Min(0f)] private float _wellTipDelay = 0.6f;
        // Lv1 (bàn còn ít vật): dạy nhấn giữ tăng tốc / Lv2 (màn đặc biệt, khối đầu vào nồi): nhắc hàng chờ.
        // Kiểu vùng sáng + chữ — chữ, cỡ lỗ, độ tối chỉnh trên prefab Onboarding (khối Spotlight)
        [Tooltip("Lv2: chạm khối đầu xong chờ ngần này giây (khối chạy vào nồi, bộ đếm lên 1) rồi mới khoanh bộ đếm")]
        [SerializeField, Min(0f)] private float _potTipDelay = 1.2f;
        [Tooltip("Lv2: khoanh bộ đếm ngần này giây rồi tự cất")]
        [SerializeField, Min(0.5f)] private float _potTipTime = 2.5f;
        [Tooltip("Lv1: hiện lời nhắc tăng tốc khi trên bàn chỉ còn ngần này vật (ếch + khối đồ ăn chưa giải phóng)")]
        [SerializeField, Min(0)] private int _speedTipAtCount = 2;
        [Tooltip("Lv1: đủ điều kiện rồi chờ thêm ngần này giây mới khoanh nền đất")]
        [SerializeField, Min(0f)] private float _speedTipDelay = 0.8f;
        [Tooltip("Lv1: thời gian giữ thêm sau khi kích hoạt tăng tốc để hoàn thành hướng dẫn")]
        [SerializeField, Min(0.1f)] private float _speedTipHoldTime = 0.75f;
        [Tooltip("Chỗ ưu tiên khoanh vùng sáng, theo tỉ lệ màn hình (0,0 = góc dưới trái; 1,1 = góc trên phải). " +
                 "Mặc định góc dưới phải — ngón cái tay phải với tới. Chọn ô đất giữ được (nhấn giữ thật sự tăng tốc) gần điểm này nhất")]
        [SerializeField] private Vector2 _speedScreenPoint = new Vector2(0.86f, 0.22f);
        [Tooltip("Hàng cao nhất còn giữ được để tua (khớp TapInput._holdTopRow)")]
        [SerializeField] private int _speedMaxRow = 12;
        [Tooltip("Dắt tay xong, bảng còn đứng thêm ngần này giây rồi mới cất")]
        [SerializeField, Min(0f)] private float _captionLinger = 3f;

        private const string SeenNormal = "wtf.onb.normal";
        private const string SeenSpecial = "wtf.onb.special";
        private const string SeenWell = "wtf.onb.well";
        private const string SeenSpeed = "wtf.onb.speed";

        private enum Step { None, Frog, Food1, Food2, Special, PotTip }

        private Step _step;
        private GridPos _target;
        private bool _shown;
        private int _guideColor = -1;
        private float _lastTap;
        private bool _idleShown;
        private float _sayUntil = -1f;
        private LevelSolver _solver;
        private bool _chain;
        private float _wellTipAt = -1f;   // > 0: sẽ chỉ vào ống lúc này
        private bool _wellTipShown;
        private float _stepAt = -1f;      // bước hẹn giờ (PotTip): hiện lúc này
        private float _stepUntil = -1f;   // … và tự xong lúc này
        private bool _speedPending;       // Lv1: chờ bàn còn ít vật để dạy tăng tốc
        private float _speedAt = -1f;     // > 0: hiện lúc này
        private bool _speedTipShown;
        private float _speedHoldSince = -1f;

        private bool ReplayAlways => _replayInDebug && (Application.isEditor || Debug.isDebugBuild);

        private bool Seen(string key) => !ReplayAlways && PlayerPrefs.GetInt(key, 0) != 0;

        private OnboardingView View => _ui != null ? _ui.Onboarding : null;
        private bool Guiding => _step != Step.None;
        /// <summary>Bước chỉ để nhắc, không có ô cần chạm (bàn khoá chạm tới khi xong).</summary>
        private bool TimedStep => _step == Step.PotTip;

        private void OnEnable()
        {
            if (_game == null) return;
            _game.LevelStarted += OnLevel;
            _game.PlayerTapped += OnTap;
            // The Special pointer suggests a move; the session checks which cubes can leave.
            _game.TapFilter = cell => !_speedTipShown && (!Guiding || _step == Step.Special || cell.Equals(_target));
            _game.WinChain = () => _chain;
            _game.WinChained += OnChained;
        }

        private void OnDisable()
        {
            if (_game == null) return;
            _game.LevelStarted -= OnLevel;
            _game.PlayerTapped -= OnTap;
            _game.TapFilter = null;
            _game.WinChain = null;
            _game.WinChained -= OnChained;
        }

        /// <summary>Xong màn dạy cơ chế thường: mây ụp vào, đổi sang màn dạy cơ chế ếch tự rơi, mây tách ra.</summary>
        private void OnChained()
        {
            _chain = false;
            StartCoroutine(ChainRoutine());
        }

        private System.Collections.IEnumerator ChainRoutine()
        {
            yield return new WaitForSecondsRealtime(_chainDelay);
            var curtain = _ui != null ? _ui.Curtain : null;
            var index = Mathf.Clamp(_chainSpecial, 0, Mathf.Max(0, _game.SpecialCount - 1));
            if (curtain == null) { _game.LoadSpecial(index); yield break; }
            curtain.Play(() => { View?.Clear(); _game.LoadSpecial(index); });
        }

        private void OnLevel()
        {
            _step = Step.None;
            _chain = false;
            _shown = false;
            _idleShown = false;
            _sayUntil = -1f;
            _lastTap = Time.unscaledTime;
            _wellTipAt = -1f;
            _wellTipShown = false;
            _stepAt = _stepUntil = -1f;
            _speedPending = false;
            _speedTipShown = false;
            _speedAt = _speedHoldSince = -1f;
            View?.Clear();
            // màn đầu tiên có ống: nhắc số hàng đợi (debug: chỉ ở màn đã định, kẻo màn có ống nào cũng hiện)
            if (_game.Session != null && _game.Session.Board.Wells.Count > 0 && !Seen(SeenWell)
                && (!ReplayAlways || _game.DisplayLevelNumber == _wellTipLevel))
                _wellTipAt = Time.unscaledTime + _wellTipDelay;
            if (_game.PlayingSpecial)
            {
                // debug: chỉ dạy lại ở đúng màn nối từ Lv1, kẻo màn đặc biệt nào cũng hiện
                if (!Seen(SeenSpecial) && (!ReplayAlways || _game.SpecialIndex == _chainSpecial)) _step = Step.Special;
            }
            else if (_game.DisplayLevelNumber == 1 && !Seen(SeenNormal))
            {
                _step = Step.Frog;
                _chain = _game.SpecialCount > 0 && !Seen(SeenSpecial);
            }
            // Lv1: dắt tay xong, chơi tới khi bàn còn ít vật thì dạy nhấn giữ tăng tốc
            if (!_game.PlayingSpecial && _game.DisplayLevelNumber == 1 && !Seen(SeenSpeed)) _speedPending = true;
        }

        private void OnTap(GridPos cell)
        {
            _lastTap = Time.unscaledTime;
            if (_idleShown) { _idleShown = false; View?.Clear(); }
            if (_wellTipShown || _wellTipAt > 0f)
            {
                // chạm rồi là đã đọc lời nhắc: cất bàn tay, bảng đứng thêm chút
                _wellTipAt = -1f;
                if (_wellTipShown) { _wellTipShown = false; Finish(SeenWell); Linger(); }
            }
            if (!Guiding) return;
            if (TimedStep) return;   // bước nhắc: chạm bị khoá, tự xong theo giờ
            _shown = false;   // bước kế tính lại ở Update (Core đã cập nhật xong)
            switch (_step)
            {
                case Step.Frog: _step = Step.Food1; break;
                case Step.Food1: _step = Step.Food2; break;
                case Step.Food2:
                    Finish(SeenNormal);
                    Linger();
                    break;
                case Step.Special:
                    PlayerPrefs.SetInt(SeenSpecial, 1);
                    PlayerPrefs.Save();
                    StartTimed(Step.PotTip, _potTipDelay);   // khối vào nồi → khoanh bộ đếm hàng chờ
                    break;
            }
        }

        /// <summary>Sang bước nhắc hẹn giờ: cất bàn tay, bảng giữ nguyên; sau <paramref name="delay"/> giây mới chỉ.</summary>
        private void StartTimed(Step step, float delay)
        {
            _step = step;
            _stepAt = Time.unscaledTime + delay;
            _stepUntil = -1f;
            View?.HideHand();
        }

        private void Finish(string key)
        {
            _step = Step.None;
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            View?.HideHand();
        }

        private void Update()
        {
            var view = View;
            var s = _game != null ? _game.Session : null;
            if (view == null || s == null) return;
            if (s.State != GameState.Playing)
            {
                if (Guiding || _idleShown || _speedTipShown) view.Clear();
                _idleShown = _speedTipShown = false;
                _speedHoldSince = -1f;
                return;
            }
            if (_ui.IsModalOpen)
            {
                view.Clear(); _shown = false; _idleShown = false; _lastTap = Time.unscaledTime;
                if (TimedStep && _stepUntil > 0f) _stepAt = Time.unscaledTime;   // đóng popup thì chỉ lại
                if (_speedTipShown)
                {
                    _speedTipShown = false;
                    _speedPending = true;
                    _speedAt = _speedHoldSince = -1f;
                }
                return;
            }

            if (Guiding)
            {
                if (TimedStep) UpdateTimed(s);
                else if (!_shown) ShowStep(s);
                return;
            }
            if (_sayUntil > 0f && Time.unscaledTime > _sayUntil) { _sayUntil = -1f; view.Clear(); }
            if (_wellTipAt > 0f && Time.unscaledTime >= _wellTipAt) { _wellTipAt = -1f; ShowWellTip(); }
            if (_wellTipShown) return;
            if (UpdateSpeedTip(s)) return;

            // ngồi yên lâu ở các level đầu → chỉ một nước đi tốt
            if (!_idleShown && _sayUntil < 0f && _game.DisplayLevelNumber <= _hintUntilLevel && Time.unscaledTime - _lastTap > _idleSeconds)
            {
                var hint = Hint(s);
                _lastTap = Time.unscaledTime;            // chưa tìm được thì đợi thêm một nhịp rồi thử lại
                if (hint.HasValue)
                {
                    _idleShown = true;
                    view.Point(ScreenOf(hint.Value), null);   // gợi ý khi ngồi yên: chỉ bàn tay
                }
            }
        }

        private void ShowStep(GameSession s)
        {
            GridPos? target = null;
            var special = _step == Step.Special;
            var caption = special ? _specialCaption : _normalCaption;
            switch (_step)
            {
                case Step.Frog:
                    target = GuideFrog(s);
                    break;
                case Step.Food1:
                case Step.Food2:
                    target = FoodFor(s, _guideColor);
                    break;
                case Step.Special:
                    target = Hint(s);
                    break;
            }
            if (!target.HasValue)
            {
                // không dắt tiếp được (bàn khác dự tính): thả cho chơi tự do, gợi ý khi ngồi yên vẫn còn
                _step = Step.None;
                View.Clear();
                return;
            }
            _target = target.Value;
            if (_step == Step.Frog) _guideColor = s.Board.GetAt(_target).Color;
            _shown = true;
            View.SetLowered(special, _specialSignLift);
            View.Point(ScreenOf(_target), caption);
        }

        /// <summary>Ếch chạm được, ưu tiên con có khối cùng màu chạm được ngay (để bước sau cho ăn luôn).</summary>
        private static GridPos? GuideFrog(GameSession s)
        {
            var legal = s.LegalTaps();
            GridPos? any = null;
            foreach (var c in legal)
            {
                var o = s.Board.GetAt(c);
                if (o.Kind != ObjectKind.Frog) continue;
                any ??= c;
                if (FoodFor(s, o.Color, legal).HasValue) return c;
            }
            return any;
        }

        private static GridPos? FoodFor(GameSession s, int color, System.Collections.Generic.List<GridPos> legal = null)
        {
            legal ??= s.LegalTaps();
            foreach (var c in legal)
            {
                var o = s.Board.GetAt(c);
                if (o.Kind == ObjectKind.Food && o.Color == color) return c;
            }
            return null;
        }

        /// <summary>Nước đi tốt: bộ giải (giới hạn nhỏ cho khỏi khựng); không ra thì dùng mẹo đơn giản.</summary>
        private GridPos? Hint(GameSession s)
        {
            _solver ??= new LevelSolver(_solverNodes);
            var h = _solver.Hint(s);
            if (h.HasValue) return h;
            var legal = s.LegalTaps();
            foreach (var f in s.Seats.Occupied())
            {
                var food = FoodFor(s, f.Color, legal);
                if (food.HasValue) return food;
            }
            var frog = GuideFrog(s);
            if (frog.HasValue) return frog;
            return legal.Count > 0 ? legal[0] : (GridPos?)null;
        }

        private void UpdateTimed(GameSession s)
        {
            var now = Time.unscaledTime;
            if (_stepAt > 0f)
            {
                if (now < _stepAt) return;
                _stepAt = -1f;
                if (!ShowTimed(s)) { NextAfterTimed(); return; }
                _stepUntil = now + _potTipTime;
                return;
            }
            if (_stepUntil > 0f && now >= _stepUntil) NextAfterTimed();
        }

        private bool ShowTimed(GameSession s)
        {
            var cam = _camera != null ? _camera : Camera.main;
            if (_step == Step.PotTip)
            {
                var pot = _pot != null ? _pot : FindObjectOfType<PotView>();
                if (pot == null || !pot.CounterScreenPoint(cam, out var screen)) return false;
                View.ShowSpot(OnboardingView.Spot.Pot, screen);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Lv1: bảng dắt tay đã tắt hẳn VÀ bàn còn ≤ <c>_speedTipAtCount</c> vật (ếch + khối trên bàn) → khoanh tròn nền đất + vòng sóng + chữ.
        /// Giữ nền đất đủ lâu để hoàn thành. Trả true khi đang hiện để tạm dừng gợi ý ngồi yên.
        /// </summary>
        private bool UpdateSpeedTip(GameSession s)
        {
            var now = Time.unscaledTime;
            if (_speedTipShown)
            {
                if (!_game.IsHoldingGround) _speedHoldSince = -1f;
                else if (_speedHoldSince < 0f) _speedHoldSince = now;
                else if (now - _speedHoldSince >= _speedTipHoldTime) EndSpeedTip();
                return _speedTipShown;
            }
            if (!_speedPending) return false;
            if (_speedAt < 0f)
            {
                // chờ bảng dắt tay tắt hẳn (cả lúc bảng còn đứng lại) và bàn còn ít vật — không chồng hai lời nhắc
                if (_sayUntil > 0f || s.Board.ObjectCount > _speedTipAtCount) return false;
                _speedAt = now + _speedTipDelay;
            }
            if (now < _speedAt) return false;
            _speedPending = false;
            _speedAt = -1f;
            var ground = GroundCell(s);
            if (!ground.HasValue) return false;
            var cam = _camera != null ? _camera : Camera.main;
            _idleShown = false;
            View.ShowSpot(OnboardingView.Spot.Ground, cam.WorldToScreenPoint(_layout.CellToWorld(ground.Value)));
            _speedTipShown = true;
            _speedHoldSince = _game.IsHoldingGround ? now : -1f;
            return true;
        }

        private void EndSpeedTip()
        {
            _speedTipShown = false;
            _speedHoldSince = -1f;
            _lastTap = Time.unscaledTime;
            PlayerPrefs.SetInt(SeenSpeed, 1);
            PlayerPrefs.Save();
            View?.Clear();
        }

        /// <summary>Xong bước nhắc hàng chờ (Lv2) → xong màn dạy.</summary>
        private void NextAfterTimed()
        {
            _stepAt = _stepUntil = -1f;
            _shown = false;
            Finish(SeenSpecial);
            View?.Clear();
        }

        /// <summary>Ô đất giữ được để tua (nền đất, hàng ≤ <c>_speedMaxRow</c>), nằm trong màn hình, gần <c>_speedScreenPoint</c> nhất.</summary>
        private GridPos? GroundCell(GameSession s)
        {
            var b = s.Board;
            var cam = _camera != null ? _camera : Camera.main;
            GridPos? best = null;
            var bestD = float.MaxValue;
            for (var y = -1; y <= Mathf.Min(b.Height, _speedMaxRow); y++)
                for (var x = -1; x <= b.Width; x++)
                {
                    var c = new GridPos(x, y);
                    if (!_game.CanHoldAt(c) || !OnScreen(c)) continue;
                    var v = (Vector2)cam.WorldToViewportPoint(_layout.CellToWorld(c));
                    var d = Vector2.Scale(v - _speedScreenPoint, new Vector2(cam.aspect, 1f)).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = c; }
                }
            return best;
        }

        private bool OnScreen(GridPos cell)
        {
            var cam = _camera != null ? _camera : Camera.main;
            var v = cam.WorldToViewportPoint(_layout.CellToWorld(cell));
            return v.z > 0f && v.x > 0.08f && v.x < 0.92f && v.y > 0.08f && v.y < 0.92f;
        }

        /// <summary>Chỉ vào biển số của ống còn nhiều vật nhất + bảng nhắc; chạm bất kỳ là cất.</summary>
        private void ShowWellTip()
        {
            WellView best = null;
            foreach (var w in FindObjectsOfType<WellView>())
                if (w.isActiveAndEnabled && w.Remaining > 0 && (best == null || w.Remaining > best.Remaining)) best = w;
            if (best == null) return;
            var cam = _camera != null ? _camera : Camera.main;
            _wellTipShown = true;
            _lastTap = Time.unscaledTime;
            View.SetLowered(true);   // bàn có ống thường kéo dài xuống thấp: hạ bảng cho khỏi che hàng ống dưới
            View.Point(cam.WorldToScreenPoint(best.BadgeWorldPoint), _wellCaption);
        }

        /// <summary>Dắt tay xong: cất bàn tay, bảng hiệu đứng thêm một lúc rồi mới cất.</summary>
        private void Linger()
        {
            _sayUntil = Time.unscaledTime + _captionLinger;
        }

        private Vector2 ScreenOf(GridPos cell)
        {
            var cam = _camera != null ? _camera : Camera.main;
            var world = _layout.CellToWorld(cell) + Vector3.up * _pointHeight;
            return cam.WorldToScreenPoint(world);
        }
    }
}
