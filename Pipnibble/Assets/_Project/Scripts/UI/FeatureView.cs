using System;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Panel "New Feature" (bố cục + sprite gốc): giới thiệu cơ chế mới ở level nó xuất hiện lần đầu.
    /// Level nào mở tính năng nào nằm ở bảng <see cref="_unlocks"/> trên Inspector.
    /// </summary>
    public sealed class FeatureView : PanelView
    {
        [Serializable]
        public sealed class Unlock
        {
            [Min(1)] public int levelNumber = 1;
            [Tooltip("Chỉ số trong _features (0 = Feature1)")] public int feature;
        }

        [SerializeField] private GameObject[] _features = Array.Empty<GameObject>();
        [SerializeField] private Unlock[] _unlocks = Array.Empty<Unlock>();
        [SerializeField] private Button _claim;
        [Tooltip("Vầng sáng sau biểu tượng: quay chậm")]
        [SerializeField] private RectTransform _glow;
        [SerializeField] private float _glowSpin = 25f;

        public event Action Claimed;

        private void Awake() => Bind(_claim, () => { Hide(); Claimed?.Invoke(); });

        private void Update()
        {
            if (_glow != null) _glow.Rotate(0f, 0f, -_glowSpin * Time.unscaledDeltaTime);
        }

        /// <summary>Chỉ số tính năng mở ở level này, -1 nếu không có.</summary>
        public int FeatureAt(int levelNumber)
        {
            foreach (var u in _unlocks) if (u != null && u.levelNumber == levelNumber) return u.feature;
            return -1;
        }

        public void ShowFeature(int feature)
        {
            for (var i = 0; i < _features.Length; i++) if (_features[i] != null) _features[i].SetActive(i == feature);
            Show();
        }
    }
}
