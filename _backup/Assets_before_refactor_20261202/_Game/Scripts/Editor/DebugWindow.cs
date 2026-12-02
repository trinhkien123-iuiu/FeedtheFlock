using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.App;
using WTF.Core.Grid;
using WTF.Core.Pot;
using WTF.Core.Session;
using WTF.Core.Solver;
using WTF.Presentation.Flow;
using WTF.Presentation.Objects;

namespace WTF.Editor
{
    /// <summary>
    /// Công cụ debug lúc Play (menu WTF/Debug, Ctrl+Shift+D): ếch nào giữ chỗ nào và vì sao đang ngồi đó, nồi có hạt gì,
    /// bàn chơi (bấm ô để chạm), nhảy level, tua chậm / nhanh, gợi ý nước đi, nhật ký sự kiện Core, copy báo cáo.
    /// Chỉ đọc trạng thái và gọi đúng các thao tác người chơi, không sửa luật.
    /// </summary>
    public sealed class DebugWindow : EditorWindow
    {
        private const string GameScene = "Assets/_Game/Scenes/" + SceneFlow.Game + ".unity";
        private const float WrongSpotDistance = 0.35f;
        private const int LogLimit = 80;
        private static readonly string[] SeatNames = { "A (trái)", "B (giữa)", "C (phải)" };
        private static readonly string[] ColorNames = { "đỏ", "xanh dương", "vàng", "xanh lá", "tím", "cam", "hồng", "lục lam", "nâu" };

        private GameBootstrap _boot;
        private EventPlayer _player;
        private BoardObjectFactory _factory;
        private EventPlayer _subscribed;
        private GameSession _logSession;
        private readonly List<string> _log = new List<string>();
        private readonly List<EventPlayer.PotFrog> _frogs = new List<EventPlayer.PotFrog>();
        private GridPos? _hint;
        private GameSession _hintSession;
        private int _hintTaps = -1;
        private string _hintText = "";
        private int _levelNumber = 1;
        private Vector2 _scroll;
        private double _nextRepaint;

        [MenuItem("WTF/Debug %#d")]
        private static void Open() => GetWindow<DebugWindow>("WTF Debug").minSize = new Vector2(360f, 420f);

        private void OnEnable() => EditorApplication.update += Tick;

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            Subscribe(null);
        }

        private void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            Find();
            if (EditorApplication.timeSinceStartup < _nextRepaint) return;
            _nextRepaint = EditorApplication.timeSinceStartup + 0.15;
            Repaint();
        }

        private void Find()
        {
            if (_boot == null) _boot = FindObjectOfType<GameBootstrap>();
            if (_player == null) _player = FindObjectOfType<EventPlayer>();
            if (_factory == null) _factory = FindObjectOfType<BoardObjectFactory>();
            Subscribe(_player);
            if (_boot != null && _boot.Session != _logSession)
            {
                _logSession = _boot.Session;
                _levelNumber = _boot.LevelIndex + 1;
                if (_logSession != null) Log($"──── Level {_levelNumber} ────");
            }
        }

        private void Subscribe(EventPlayer player)
        {
            if (_subscribed == player) return;
            if (_subscribed != null) _subscribed.Played -= OnPlayed;
            _subscribed = player;
            if (player != null) player.Played += OnPlayed;
        }

        private void OnPlayed(IGameEvent e) => Log(Describe(e));

        private void Log(string line)
        {
            _log.Add($"{Time.time,7:0.00}  {line}");
            if (_log.Count > LogLimit) _log.RemoveAt(0);
        }

        private static string Describe(IGameEvent e)
        {
            switch (e)
            {
                case TapRejected r: return $"Từ chối ô {r.Cell}: {Reason(r.Reason)}";
                case ObjectExited x: return $"{(x.Kind == ObjectKind.Frog ? "Ếch" : "Khối")} #{x.ObjectId} {ColorName(x.Color)} rời bàn";
                case FrogSeated s: return $"Ếch #{s.ObjectId} {ColorName(s.Color)} giữ cọc {SeatName(s.Seat)} (theo luật)";
                case SeedsAdded s: return $"+{s.Units} hạt {ColorName(s.Color)} → nồi {s.PotTotal}";
                case FrogAte a: return $"Ếch #{a.ObjectId} được chia {a.Units} hạt → {a.Eaten}/{a.Appetite}";
                case FrogLeft l: return $"Ếch #{l.ObjectId} no, nhả cọc {SeatName(l.Seat)}, còn {l.FrogsRemaining} con";
                case ObjectRevealed r: return $"Lộ màu #{r.ObjectId}";
                case ObjectSpawned s: return $"Giếng {s.WellId} nhả #{s.ObjectId} ở {s.Cell}";
                case GameWon _: return "THẮNG";
                case GameLost l: return $"THUA: {l.Reason}";
                default: return e.GetType().Name;
            }
        }

        private static string Reason(RejectReason r)
        {
            switch (r)
            {
                case RejectReason.NoPath: return "không có đường ra";
                case RejectReason.PotFull: return "nồi đầy";
                case RejectReason.SeatsFull: return "hết cọc";
                case RejectReason.Hidden: return "còn trong hòm";
                case RejectReason.GameOver: return "ván đã kết thúc";
                case RejectReason.EmptyCell: return "ô trống";
                default: return r.ToString();
            }
        }

        private static string ColorName(int c) => c >= 0 && c < ColorNames.Length ? ColorNames[c] : "màu " + c;
        private static string SeatName(int i) => i >= 0 && i < SeatNames.Length ? SeatNames[i] : i.ToString();

        private Color Tint(int color) => _factory != null ? _factory.Palette.Get(color) : Color.gray;

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying) { DrawNotPlaying(); return; }
            Find();
            if (_boot == null || _boot.Session == null || _player == null)
            {
                EditorGUILayout.HelpBox("Đang không ở scene Game (hoặc chưa nạp level).", MessageType.Info);
                if (GUILayout.Button("Vào scene Game")) SceneFlow.Go(SceneFlow.Game);
                return;
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawLevel();
            var session = _boot.Session; // lấy sau DrawLevel: vừa bấm nạp level thì đã là ván mới
            DrawState(session);
            DrawSeats(session);
            DrawBoard(session);
            DrawLog();
            EditorGUILayout.EndScrollView();
        }

        private void DrawNotPlaying()
        {
            var progress = new ProgressStore();
            EditorGUILayout.HelpBox("Bấm Play để xem trạng thái ván.", MessageType.Info);
            _levelNumber = Mathf.Max(1, EditorGUILayout.IntField("Level", _levelNumber));
            if (GUILayout.Button($"Play từ level {_levelNumber} (scene Game)") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                progress.CurrentLevelIndex = _levelNumber - 1;
                EditorSceneManager.OpenScene(GameScene);
                EditorApplication.isPlaying = true;
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Đã lưu: level {progress.CurrentLevelIndex + 1}, {progress.Coins} xu");
            DrawCheats();
        }

        private static void DrawCheats()
        {
            if (GUILayout.Button("+100 xu")) new ProgressStore().AddCoins(100);
        }

        private void DrawLevel()
        {
            Header("Level");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("◀", GUILayout.Width(28f))) _boot.LoadLevel(_boot.LevelIndex - 1);
                _levelNumber = Mathf.Max(1, EditorGUILayout.IntField(_levelNumber, GUILayout.Width(48f)));
                GUILayout.Label($"/ {_boot.LevelCount}", GUILayout.Width(40f));
                if (GUILayout.Button("Nạp")) _boot.LoadLevel(_levelNumber - 1);
                if (GUILayout.Button("Chơi lại")) _boot.LoadLevel(_boot.LevelIndex);
                if (GUILayout.Button("▶", GUILayout.Width(28f))) _boot.LoadLevel(_boot.LevelIndex + 1);
            }
            EditorGUI.BeginChangeCheck();
            var speed = EditorGUILayout.Slider("Tốc độ game", Time.timeScale, 0f, 3f);
            if (EditorGUI.EndChangeCheck()) Time.timeScale = speed;
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var s in new[] { 0.1f, 0.3f, 1f, 2f })
                    if (GUILayout.Button("×" + s)) Time.timeScale = s;
                if (GUILayout.Button(EditorApplication.isPaused ? "Tiếp tục" : "Dừng hình")) EditorApplication.isPaused = !EditorApplication.isPaused;
                if (GUILayout.Button("1 khung")) EditorApplication.Step();
            }
            DrawCheats();
        }

        private void DrawState(GameSession s)
        {
            Header("Ván");
            EditorGUILayout.LabelField($"Level {_boot.LevelIndex + 1} · {s.State} · còn {s.FrogsRemaining}/{s.FrogsTotal} ếch · {s.TapCount} lượt chạm");
            EditorGUILayout.LabelField($"Khối chờ trên băng chuyền: {_player.FoodsWaiting} · Diễn hoạt: {(_player.IsIdle ? "rảnh" : "đang chạy")}");
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"Hạt còn trong nồi (luật) {s.Pot.Total}/{s.Pot.Capacity}:", GUILayout.Width(200f));
                foreach (var kv in s.Pot.Contents) Chip($"{kv.Value}", Tint(kv.Key), 34f);
                if (s.Pot.Total == 0) GUILayout.Label("trống");
                GUILayout.FlexibleSpace();
            }
        }

        private void DrawSeats(GameSession s)
        {
            Header("Ếch trên nồi");
            _player.GetPotFrogs(_frogs);

            // cọc: sổ của luật (Core) và chỗ đang hiện trên màn hình
            var freeSeatOnScreen = false;
            for (var i = 0; i < s.Seats.Count; i++)
            {
                var core = s.Seats[i];
                var shown = _frogs.FindIndex(b => b.Seat == i);
                freeSeatOnScreen |= shown < 0;
                EditorGUILayout.LabelField($"Cọc {SeatName(i)}",
                    $"luật: {(core == null ? "trống" : "#" + core.ObjectId)}   ·   màn hình: {(shown < 0 ? "trống" : "#" + _frogs[shown].Id)}");
            }
            if (_frogs.Count == 0) { EditorGUILayout.LabelField("Chưa có ếch nào trên nồi."); return; }

            var occupied = s.Seats.Occupied();
            foreach (var b in _frogs)
            {
                if (b.View == null) continue;
                var core = occupied.Find(c => c.ObjectId == b.Id);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Chip("#" + b.Id, Tint(b.View.ColorId), 44f);
                        var seat = b.Seat >= 0 ? "cọc " + SeatName(b.Seat)
                            : b.WaitSpot >= 0 ? "chờ trong nồi, chỗ " + (b.WaitSpot + 1) : "KHÔNG giữ chỗ";
                        GUILayout.Label($"{ColorName(b.View.ColorId)} · {seat} · ăn {(core == null ? "đủ phần" : core.Eaten + "/" + core.Appetite)}");
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("Chọn", GUILayout.Width(48f)))
                        {
                            Selection.activeGameObject = b.View.gameObject;
                            EditorGUIUtility.PingObject(b.View.gameObject);
                        }
                    }
                    EditorGUILayout.LabelField("Vì sao ở đây: " + Why(b, core), EditorStyles.wordWrappedMiniLabel);
                    foreach (var warning in Warnings(b, freeSeatOnScreen)) EditorGUILayout.HelpBox(warning, MessageType.Warning);
                }
            }
        }

        private static string Why(EventPlayer.PotFrog b, SeatedFrog core)
        {
            if (b.View.Busy) return "đang di chuyển / đang ăn";
            if (b.InPot && b.PendingEats > 0) return "đứng trong nồi chờ mẻ hạt cùng màu đang tới";
            if (b.InPot) return "chưa có cọc trống: đứng chờ trong nồi, cọc trống là nhảy lên";
            if (core == null) return "đã được chia đủ hạt, chờ hạt rơi xuống để ăn nốt rồi nhảy đi";
            if (b.PendingEats > 0) return "có hạt cùng màu đang tới, chờ hạt chạm đáy rồi nhảy xuống";
            if (b.Seat < 0) return "cọc trên màn hình đang kín (ếch đủ phần chưa nhảy đi), chờ cọc trống rồi nhảy lên";
            return $"chờ hạt {ColorName(b.View.ColorId)}: trong nồi chưa có, còn thiếu {core.Hunger}";
        }

        private static IEnumerable<string> Warnings(EventPlayer.PotFrog b, bool freeSeatOnScreen)
        {
            if (!b.Spot.HasValue) yield return "LỖI: ếch trên nồi nhưng không giữ cọc hay chỗ chờ nào.";
            if (b.WaitSpot >= 0 && freeSeatOnScreen) yield return "LỖI: đứng chờ trong nồi trong khi còn cọc trống.";
            if (!b.Spot.HasValue || b.View.Busy || b.InPot) yield break;
            var d = Vector3.Distance(b.View.transform.position, b.Spot.Value);
            if (d > WrongSpotDistance) yield return $"LỖI: đứng lệch chỗ đang giữ ({d:0.00} đơn vị).";
        }

        private void DrawBoard(GameSession s)
        {
            Header("Bàn chơi (bấm ô để chạm · E = ếch, K = khối, ô tối = chưa chạm được)");
            if (_hintSession != s || _hintTaps != s.TapCount) { _hint = null; _hintText = ""; }
            var board = s.Board;
            var area = UsedArea(board);
            // ô co theo bề ngang cửa sổ để bàn rộng không tràn
            var size = Mathf.Clamp((position.width - 40f) / (area.xMax - area.xMin + 1) - 4f, 16f, 32f);
            for (var y = area.yMax; y >= area.yMin; y--) // hàng cửa ra ở trên cùng, như màn hình
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    for (var x = area.xMin; x <= area.xMax; x++) DrawCell(s, new GridPos(x, y), size);
                    GUILayout.FlexibleSpace();
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Gợi ý nước đi")) FindHint(s);
                using (new EditorGUI.DisabledScope(!_hint.HasValue))
                    if (GUILayout.Button("Đi nước gợi ý") && _hint.HasValue) _boot.Tap(_hint.Value);
            }
            if (_hintText.Length > 0) EditorGUILayout.LabelField(_hintText, EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>Khung bao các ô không phải tường (bỏ viền toàn tường cho gọn).</summary>
        private static (int xMin, int xMax, int yMin, int yMax) UsedArea(Board board)
        {
            int xMin = board.Width - 1, xMax = 0, yMin = board.Height - 1, yMax = 0;
            for (var y = 0; y < board.Height; y++)
                for (var x = 0; x < board.Width; x++)
                {
                    var p = new GridPos(x, y);
                    if (board.IsBlocked(p) && !board.HasWell(p)) continue;
                    xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x);
                    yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
                }
            return xMin > xMax ? (0, board.Width - 1, 0, board.Height - 1) : (xMin, xMax, yMin, yMax);
        }

        private void DrawCell(GameSession s, GridPos p, float size)
        {
            var o = s.Board.GetAt(p);
            var text = "";
            var tip = p.ToString();
            var color = new Color(0.6f, 0.6f, 0.6f);
            if (s.Board.HasWell(p)) { text = "G"; tip += " giếng"; }
            else if (s.Board.IsBlocked(p)) color = new Color(0.15f, 0.15f, 0.15f);
            else if (o != null)
            {
                var free = s.CanTap(p, out var reason);
                text = (o.Kind == ObjectKind.Frog ? "E" : "K") + (o.Hidden ? "?" : "");
                color = o.Hidden ? Color.white : Tint(o.Color);
                if (!free) color = Color.Lerp(color, Color.black, 0.45f);
                tip = $"{p} #{o.Id} {(o.Hidden ? "hòm" : ColorName(o.Color))}: {(free ? "chạm được" : Reason(reason))}";
            }
            if (_hint.HasValue && _hint.Value.Equals(p)) { text = "★" + text; tip += " (gợi ý)"; }

            var old = GUI.backgroundColor;
            GUI.backgroundColor = color;
            if (GUILayout.Button(new GUIContent(text, tip), GUILayout.Width(size), GUILayout.Height(size)) && o != null) _boot.Tap(p);
            GUI.backgroundColor = old;
        }

        private void FindHint(GameSession s)
        {
            var result = new LevelSolver(60_000).Solve(s);
            _hintSession = s;
            _hintTaps = s.TapCount;
            _hint = result.Solved && result.Taps.Count > 0 ? result.Taps[0] : (GridPos?)null;
            _hintText = _hint.HasValue ? $"Còn {result.Taps.Count} nước để thắng, nước kế: ô {_hint.Value}"
                : result.HitLimit ? "Chưa tìm ra trong giới hạn tìm kiếm." : "Từ thế này không còn cách thắng.";
        }

        private void DrawLog()
        {
            Header("Nhật ký (mới nhất trên cùng)");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Copy báo cáo")) EditorGUIUtility.systemCopyBuffer = Report();
                if (GUILayout.Button("Xoá nhật ký")) _log.Clear();
            }
            for (var i = _log.Count - 1; i >= 0; i--) EditorGUILayout.LabelField(_log[i], EditorStyles.miniLabel);
        }

        /// <summary>Ảnh chụp trạng thái dạng chữ để dán kèm khi báo lỗi.</summary>
        private string Report()
        {
            var s = _boot.Session;
            var sb = new StringBuilder();
            sb.AppendLine($"Level {_boot.LevelIndex + 1} · {s.State} · ếch {s.FrogsRemaining}/{s.FrogsTotal} · nồi {s.Pot.Total}/{s.Pot.Capacity} · chạm {s.TapCount}");
            _player.GetPotFrogs(_frogs);
            var occupied = s.Seats.Occupied();
            foreach (var b in _frogs)
            {
                if (b.View == null) continue;
                var core = occupied.Find(c => c.ObjectId == b.Id);
                sb.AppendLine($"#{b.Id} {ColorName(b.View.ColorId)} cọc={b.Seat} chờ={b.WaitSpot} trongNồi={b.InPot} bận={b.View.Busy} mẻChờ={b.PendingEats} " +
                              $"ăn={(core == null ? "đủ" : core.Eaten + "/" + core.Appetite)} vịTrí={b.View.transform.position}");
            }
            foreach (var line in _log) sb.AppendLine(line);
            return sb.ToString();
        }

        private static void Header(string text)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        private static void Chip(string text, Color color, float width)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = color;
            GUILayout.Box(text, GUILayout.Width(width));
            GUI.backgroundColor = old;
        }
    }
}
