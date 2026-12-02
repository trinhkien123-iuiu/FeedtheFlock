using System;
using TMPro;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>Đồng hồ "hh:mm:ss" đếm tới nửa đêm (nút nhiệm vụ hằng ngày trên Home).</summary>
    public sealed class DayCountdown : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        private int _last = -1;

        private void OnEnable() => _last = -1;

        private void Update()
        {
            if (_label == null) return;
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            var s = (int)left.TotalSeconds;
            if (s == _last) return;
            _last = s;
            _label.text = $"{left.Hours:00}:{left.Minutes:00}:{left.Seconds:00}";
        }
    }
}
