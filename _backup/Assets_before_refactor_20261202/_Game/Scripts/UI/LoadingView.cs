using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>Màn LOADING (FrogMatch: nền nốt nhạc + ếch đánh đàn + "Loading...") ở scene Loading.</summary>
    public sealed class LoadingView : PanelView
    {
        [Tooltip("Chữ 'Loading' có dấu chấm chạy (để trống = không có)")]
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _text = "Loading";
        [SerializeField, Min(0.05f)] private float _dotTime = 0.35f;

        private void Update()
        {
            if (_label == null) return;
            var dots = 1 + (int)(Time.unscaledTime / _dotTime) % 3;
            _label.text = _text + new string('.', dots);
        }
    }
}
