using System.Text;
using TMPro;
using UnityEngine;
using WTF.App;

namespace WTF.Cheats
{
    /// <summary>Số liệu hiệu năng góc màn hình (FPS, khung chậm nhất, bộ nhớ).</summary>
    public sealed class CheatPerfOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

#if UNITY_EDITOR || DEVELOPMENT_BUILD || WTF_CHEATS
        public bool Visible
        {
            get => _label != null && _label.gameObject.activeSelf;
            set { if (_label != null) _label.gameObject.SetActive(value); }
        }

        private float _acc, _fps, _worst, _worstWindow, _window;
        private int _frames, _slow, _slowWindow;
        private readonly StringBuilder _sb = new StringBuilder(128);
        private GameBootstrap _game;

        private void Update()
        {
            if (!Visible) return;
            var dt = Time.unscaledDeltaTime;
            _acc += dt; _frames++; _window += dt;
            if (dt > _worstWindow) _worstWindow = dt;
            if (dt > 0.0334f) _slowWindow++;
            if (_window >= 3f) { _worst = _worstWindow; _slow = _slowWindow; _worstWindow = 0f; _slowWindow = 0; _window = 0f; }
            if (_acc < 0.5f) return;
            _fps = _frames / _acc; _acc = 0f; _frames = 0;

            if (_game == null) _game = FindObjectOfType<GameBootstrap>();
            _sb.Length = 0;
            _sb.Append("FPS ").Append(_fps.ToString("0")).Append("   worst ").Append((_worst * 1000f).ToString("0")).Append(" ms   slow ").Append(_slow).Append('\n');
            _sb.Append("mem ").Append(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576L).Append(" MB");
            if (_game != null) _sb.Append("   Lv ").Append(_game.LevelIndex + 1);
            _label.text = _sb.ToString();
        }
#endif
    }
}
