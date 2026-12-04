using System;
using UnityEngine;
using WTF.Data.Config;
using WTF.Presentation.Flow;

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
        [SerializeField] private SettingsView _settings;
        [SerializeField] private FeatureView _feature;
        [SerializeField] private TutorialView _tutorial;
        [Tooltip("Bàn tay + lời nhắc dạy chơi (App điều khiển)")]
        [SerializeField] private OnboardingView _onboarding;
        public OnboardingView Onboarding => _onboarding;
        [Tooltip("Mây chuyển cảnh (nằm trên cùng)")]
        [SerializeField] private CloudCurtainView _curtain;
        public CloudCurtainView Curtain => _curtain;
        [SerializeField] private ComboView _combo;
        [Tooltip("Bong bóng cảm xúc trên đầu ếch (nằm dưới các panel kết quả)")]
        [SerializeField] private EmoteLayer _emotes;
        [SerializeField] private ColorPalette _resultPalette;
        [Tooltip("Dòng nhắc ngắn (hết chỗ cho ếch…)")]
        [SerializeField] private ToastView _toast;
        [Tooltip("Nhiều chữ combo hiện cùng lúc: mỗi chữ sau thấp hơn ngần này (px canvas) — ếch ngồi sát mép trên nên xếp xuống")]
        [SerializeField] private float _comboStackLift = 130f;

        [Tooltip("Popup tim (bỏ màn / hết tim)")]
        [SerializeField] private DialogView _dialog;
        [SerializeField] private HeartLossView _heartLoss;
        [Tooltip("Panel Thất bại (sau khi bấm Bỏ rơi): trái tim nứt -1 + Thử lại")]
        [SerializeField] private DefeatView _defeat;
        [Tooltip("Nhãn tua nhanh khi giữ tay trên bàn")]
        [SerializeField] private SpeedView _speed;

        public DialogView Dialog => _dialog;
        public HeartLossView HeartLoss => _heartLoss;
        public void ShowSpeed(bool on, float speed) { if (_speed != null) _speed.Set(on, speed); }

        public event Action NextRequested;
        public event Action RetryRequested;
        /// <summary>Chạm 3 lần vào nhãn level: mở công cụ cheat (chỉ module Cheats nghe).</summary>
        public event Action CheatRequested;
        public event Action GiveUpRequested;
        public event Action ReviveRequested;
        public event Action DefeatClosed;
        public event Action RestartRequested;
        public event Action<bool> SoundChanged;
        public event Action<bool> VibrationChanged;
        /// <summary>Có popup che bàn chơi mở/đóng (Settings, Feature) — App dừng / chạy lại game.</summary>
        public event Action<bool> ModalChanged;
        public event Action<UiSound> SoundRequested;
        public event Action QuitRequested;
        public event Action<bool> MusicChanged;

        /// <summary>Đang có popup che bàn chơi: không nhận chạm xuống bàn.</summary>
        public bool IsModalOpen => (_settings != null && _settings.IsShown) || (_feature != null && _feature.IsShown)
            || (_dialog != null && _dialog.IsShown) || (_defeat != null && _defeat.IsShown);

        private void Awake()
        {
            foreach (var p in new PanelView[] { _hud, _win, _lose, _settings, _feature, _tutorial, _dialog, _defeat, _onboarding })
            {
                if (p == null) continue;
                p.ButtonClicked += () => SoundRequested?.Invoke(UiSound.Click);
                p.Appeared += () => SoundRequested?.Invoke(UiSound.Appear);
                if (p != _hud) p.Hide(true);
            }
            if (_win != null) _win.ActionClicked += () => NextRequested?.Invoke();
            if (_lose != null)
            {
                _lose.ActionClicked += () => RetryRequested?.Invoke();
                _lose.GiveUpClicked += () => GiveUpRequested?.Invoke();
                _lose.ReviveClicked += () => ReviveRequested?.Invoke();
            }
            if (_defeat != null)
            {
                _defeat.RetryClicked += () => RetryRequested?.Invoke();
                _defeat.CloseClicked += () => DefeatClosed?.Invoke();
            }
            if (_hud != null)
            {
                _hud.SettingsClicked += OpenSettings;
                _hud.LevelBadgeTripleTapped += () => CheatRequested?.Invoke();
            }
            if (_settings != null)
            {
                _settings.Closed += () => ModalChanged?.Invoke(false);
                _settings.RestartRequested += () => RestartRequested?.Invoke();
                _settings.SoundChanged += on => SoundChanged?.Invoke(on);
                _settings.VibrationChanged += on => VibrationChanged?.Invoke(on);
                _settings.MusicChanged += on => MusicChanged?.Invoke(on);
                _settings.QuitRequested += () => QuitRequested?.Invoke();
            }
            if (_feature != null) _feature.Claimed += () => ModalChanged?.Invoke(false);
        }

        /// <param name="special">màn đặc biệt: nhãn level đổi sang nền đỏ</param>
        public void ShowPlaying(int levelNumber, bool special = false)
        {
            if (_win != null) _win.Hide(true);
            if (_lose != null) _lose.Hide(true);
            if (_emotes != null) _emotes.Clear();
            if (_dialog != null) _dialog.Hide(true);
            if (_defeat != null) _defeat.Hide(true);
            if (_hud == null) return;
            _hud.SetLevel(levelNumber, special);
            _hud.Show();
        }

        public void ShowWin(int frogColorId = -1, int coins = 0)
        {
            if (_tutorial != null) _tutorial.End();
            if (_win == null) return;
            if (_hud != null) _hud.Show(); // tiết mục kết màn đã giấu HUD
            SetResultFace(_win, frogColorId, FrogMood.Smug);
            _win.SetCoinReward(coins);
            _win.Show();
        }

        /// <summary>Dẹp HUD và bong bóng cảm xúc cho tiết mục kết màn.</summary>
        public void ClearStage()
        {
            if (_tutorial != null) _tutorial.End();
            if (_emotes != null) _emotes.Clear();
            if (_hud != null) _hud.Hide();
        }

        /// <summary>Panel thua kèm lý do (thứ tự LoseReason của Core; âm = không ghi lý do).</summary>
        public void ShowLose(int reason = -1, int frogColorId = -1, int reviveCost = 0, bool canAffordRevive = true)
        {
            if (_tutorial != null) _tutorial.End();
            if (_lose == null) return;
            _lose.SetReason(reason);
            _lose.SetRevive(reviveCost, canAffordRevive);
            SetResultFace(_lose, frogColorId, FrogMood.Cry);
            _lose.Show();
        }

        /// <summary>Hồi sinh: gỡ panel thua, chơi tiếp.</summary>
        public void HideLose()
        {
            if (_lose != null) _lose.Hide(true);
        }

        public void ShakeRevive()
        {
            if (_lose != null) _lose.ShakeRevive();
        }

        /// <summary>Bỏ rơi: đóng panel thua, mở panel Thất bại.</summary>
        public void ShowDefeat(bool lostHeart, Action onBreak)
        {
            if (_lose != null) _lose.Hide(true);
            if (_defeat == null) return;
            _defeat.Open(lostHeart, onBreak);
        }

        private void SetResultFace(ResultView result, int colorId, FrogMood mood)
        {
            if (result.SetBannerFrogColor(_resultPalette, colorId)) return;
            const int fallbackBlue = 1;
            var face = _emotes?.GetFace(colorId, (int)mood) ?? _emotes?.GetFace(fallbackBlue, (int)mood);
            result.SetFrogIcon(face);
        }

        /// <summary>Xin hiện bong bóng cảm xúc trên đầu một con ếch (lớp bong bóng tự hạn chế số lượng).</summary>
        public void ShowEmote(Transform frog, int colorId, Color color, int mood, bool important)
        {
            if (_emotes != null) _emotes.Show(frog, colorId, color, mood, important);
        }

        /// <summary>Hết chỗ cho ếch mà vẫn chạm ếch.</summary>
        public void ShowSeatsFull()
        {
            if (_toast != null) _toast.ShowSeatsFull();
        }

        /// <summary>Trạng thái hiện trên nút Settings (đọc từ lưu trữ).</summary>
        public void SetSettingsState(bool soundOn, bool vibrationOn) => SetSettingsState(soundOn, true, vibrationOn);

        public void SetSettingsState(bool soundOn, bool musicOn, bool vibrationOn)
        {
            if (_settings != null) _settings.SetState(soundOn, musicOn, vibrationOn);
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
        /// Chữ khen combo tại điểm màn hình. Nhiều ếch no cùng lúc thì mỗi con một chữ riêng:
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
            free.Show(combo, screenPoint, busy * _comboStackLift); // chữ trước còn đang hiện → chữ mới xếp xuống dưới
        }

        public void BeginTutorial(int levelNumber) { if (_tutorial != null) _tutorial.Begin(levelNumber); }
        public void AdvanceTutorial() { if (_tutorial != null) _tutorial.Advance(); }

        private void OpenSettings()
        {
            if (_settings == null || _settings.IsShown) return;
            _settings.Show();
            ModalChanged?.Invoke(true);
        }
    }
}
