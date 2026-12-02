using UnityEngine;

namespace WTF.App
{
    /// <summary>Lưu cài đặt người chơi (âm thanh, rung) và các panel tính năng đã xem, bằng PlayerPrefs.</summary>
    public sealed class SettingsStore
    {
        private const string SoundKey = "wtf.sound";
        private const string VibrationKey = "wtf.vibration";
        private const string MusicKey = "wtf.music";

        public bool MusicOn
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        private const string FeatureSeenKey = "wtf.featureSeen.";

        public bool SoundOn
        {
            get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
            set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public bool VibrationOn
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
            set { PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Panel "New Feature" của level này đã hiện chưa (chơi lại thì không hiện nữa).</summary>
        public bool FeatureSeen(int levelNumber) => PlayerPrefs.GetInt(FeatureSeenKey + levelNumber, 0) == 1;

        public void MarkFeatureSeen(int levelNumber)
        {
            PlayerPrefs.SetInt(FeatureSeenKey + levelNumber, 1);
            PlayerPrefs.Save();
        }
    }
}
