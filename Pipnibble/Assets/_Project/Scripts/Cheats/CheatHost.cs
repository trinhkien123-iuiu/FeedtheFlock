using System.Collections.Generic;
using UnityEngine;
using WTF.App;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.UI;

namespace WTF.Cheats
{
    /// <summary>
    /// Cổng vào công cụ cheat. Chạm 3 lần vào nhãn level (HUD) mở / đóng panel; trong Editor bấm F1.
    /// Đặt trong scene Game (prefab CheatPanel). Bản build không bật cheat (không Development, không WTF_CHEATS) tự huỷ.
    /// </summary>
    public sealed class CheatHost : MonoBehaviour
    {
        [SerializeField] private CheatPanelView _panel;
        [SerializeField] private CheatPerfOverlay _overlay;
        [Tooltip("Auto-play: giây giữa hai lần chạm")]
        [SerializeField, Min(0.05f)] private float _autoPlayInterval = 0.35f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD || WTF_CHEATS
        private GameBootstrap _game;
        private GameUI _ui;
        private float _nextAuto, _lastToggle;
        private readonly List<GridPos> _taps = new List<GridPos>();

        public bool AutoPlay { get; set; }

        private void Start()
        {
            _game = FindObjectOfType<GameBootstrap>();
            _ui = FindObjectOfType<GameUI>();
            if (_game == null || _ui == null || _panel == null) { enabled = false; return; }
            _panel.SetItems(CheatRegistry.Build(_game, _overlay, this));
            _ui.CheatRequested += Toggle;
        }

        private void OnDestroy()
        {
            if (_ui != null) _ui.CheatRequested -= Toggle;
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.F1)) Toggle();
            if (AutoPlay) TickAutoPlay();
        }

        private void Toggle()
        {
            if (Time.unscaledTime - _lastToggle < 0.3f) return;
            _lastToggle = Time.unscaledTime;
            _panel.Toggle();
        }

        /// <summary>Chạm một nước hợp lệ (ưu tiên ếch) cho tới khi hết ván — chỉ để test, không đảm bảo thắng.</summary>
        private void TickAutoPlay()
        {
            if (Time.unscaledTime < _nextAuto || _panel.IsOpen) return;
            _nextAuto = Time.unscaledTime + _autoPlayInterval;
            var session = _game.Session;
            if (session == null || session.State != GameState.Playing) return;
            session.LegalTaps(_taps);
            if (_taps.Count == 0) return;
            var pick = _taps[Random.Range(0, _taps.Count)];
            foreach (var cell in _taps)
            {
                var o = session.Board.GetAt(cell);
                if (o != null && o.Kind == ObjectKind.Frog) { pick = cell; break; }
            }
            _game.Tap(pick);
        }
#else
        public bool AutoPlay { get; set; }
        private void Awake() => Destroy(gameObject);
#endif
    }
}
