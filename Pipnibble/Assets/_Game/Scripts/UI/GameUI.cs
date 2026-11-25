using System;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>Âm thanh giao diện mà UI yêu cầu (App quyết định phát clip nào).</summary>
    public enum UiSound
    {
        Click,
        Appear,
    }

    /// <summary>Điều phối các panel (không chứa logic hiển thị riêng của panel nào).</summary>
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] private HudView _hud;
        [SerializeField] private ResultView _win;
        [SerializeField] private ResultView _lose;
        [SerializeField] private LoadingView _loading;
        [SerializeField] private SettingsView _settings;
        [SerializeField] private FeatureView _feature;
        [SerializeField] private TutorialView _tutorial;
        [SerializeField] private ComboView _combo;
        [Tooltip("Nhiều chữ combo hiện cùng lúc: mỗi chữ sau cao hơn ngần này (px canvas)")]
        [SerializeField] private float _comboStackLift = 130f;

        public event Action NextRequested;
        public event Action RetryRequested;
        public event Action RestartRequested;
        public event Action<bool> SoundChanged;
        public event Action<bool> VibrationChanged;
        /// <summary>Có popup che bàn chơi mở/đóng (Settings, Feature) — App dừng / chạy lại game.</summary>
        public event Action<bool> ModalChanged;
        public event Action<UiSound> SoundRequested;

        /// <summary>Đang có popup che bàn chơi: không nhận chạm xuống bàn.</summary>
        public bool IsModalOpen => (_settings != null && _settings.IsShown) || (_feature != null && _feature.IsShown);

        private void Awake()
        {
            foreach (var p in new PanelView[] { _hud, _win, _lose, _loading, _settings, _feature, _tutorial })
            {
                if (p == null) continue;
                p.ButtonClicked += () => SoundRequested?.Invoke(UiSound.Click);
                p.Appeared += () => SoundRequested?.Invoke(UiSound.Appear);
                if (p != _hud) p.Hide(true);
            }
            if (_win != null) _win.ActionClicked += () => NextRequested?.Invoke();
            if (_lose != null) _lose.ActionClicked += () => RetryRequested?.Invoke();
            if (_hud != null) _hud.SettingsClicked += OpenSettings;
            if (_settings != null)
            {
                _settings.Closed += () => ModalChanged?.Invoke(false);
                _settings.RestartRequested += () => RestartRequested?.Invoke();
                _settings.SoundChanged += on => SoundChanged?.Invoke(on);
                _settings.VibrationChanged += on => VibrationChanged?.Invoke(on);
            }
            if (_feature != null) _feature.Claimed += () => ModalChanged?.Invoke(false);
        }

        public void ShowPlaying(int levelNumber)
        {
            if (_win != null) _win.Hide(true);
            if (_lose != null) _lose.Hide(true);
            if (_hud == null) return;
            _hud.SetLevel(levelNumber);
            _hud.Show();
        }

        public void ShowWin()
        {
            if (_tutorial != null) _tutorial.End();
            if (_win != null) _win.Show();
        }

        public void ShowLose()
        {
            if (_tutorial != null) _tutorial.End();
            if (_lose != null) _lose.Show();
        }

        /// <summary>Trạng thái hiện trên nút Settings (đọc từ lưu trữ).</summary>
        public void SetSettingsState(bool soundOn, bool vibrationOn)
        {
            if (_settings != null) _settings.SetState(soundOn, vibrationOn);
        }

        /// <summary>Mở panel giới thiệu tính năng nếu level này có; trả về true nếu đã mở.</summary>
        public bool TryShowFeature(int levelNumber)
        {
            if (_feature == null) return false;
            var f = _feature.FeatureAt(levelNumber);
            if (f < 0) return false;
            _feature.ShowFeature(f);
            ModalChanged?.Invoke(true);
            return true;
        }

        private readonly System.Collections.Generic.List<ComboView> _combos = new System.Collections.Generic.List<ComboView>();

        /// <summary>
        /// Chữ khen combo tại điểm màn hình. Nhiều chim no cùng lúc thì mỗi con một chữ riêng:
        /// popup đặt sẵn trong scene là mẫu, cần thêm thì nhân bản nó (cùng cha, cùng thứ tự vẽ).
        /// </summary>
        public void ShowCombo(int combo, Vector2 screenPoint)
        {
            if (_combo == null) return;
            if (_combos.Count == 0) _combos.Add(_combo);
            ComboView free = null;
            var busy = 0;
            foreach (var c in _combos) { if (c.Busy) busy++; else if (free == null) free = c; }
            if (free == null)
            {
                free = Instantiate(_combo, _combo.transform.parent);
                free.transform.SetSiblingIndex(_combo.transform.GetSiblingIndex() + 1);
                _combos.Add(free);
            }
            free.Show(combo, screenPoint, busy * _comboStackLift); // chữ trước còn đang hiện → chữ mới lên cao hơn
        }

        public void BeginTutorial(int levelNumber) { if (_tutorial != null) _tutorial.Begin(levelNumber); }
        public void AdvanceTutorial() { if (_tutorial != null) _tutorial.Advance(); }

        /// <summary>Chuyển cảnh qua màn loading; không có loading thì chạy ngay.</summary>
        public void Transition(Action whileCovered)
        {
            if (_loading == null) { whileCovered?.Invoke(); return; }
            StartCoroutine(_loading.Cover(whileCovered));
        }

        private void OpenSettings()
        {
            if (_settings == null || _settings.IsShown) return;
            _settings.Show();
            ModalChanged?.Invoke(true);
        }
    }
}
