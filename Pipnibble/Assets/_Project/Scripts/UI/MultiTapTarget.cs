using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WTF.UI
{
    /// <summary>Chạm liên tiếp N lần (trong khoảng thời gian cho trước) vào phần tử UI này thì báo <see cref="Triggered"/>.</summary>
    public sealed class MultiTapTarget : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField, Min(2)] private int _taps = 3;
        [Tooltip("Hai lần chạm liên tiếp cách nhau tối đa ngần này giây")]
        [SerializeField, Min(0.1f)] private float _gap = 0.8f;

        private int _count;
        private float _last;

        public event Action Triggered;

        public void OnPointerClick(PointerEventData eventData)
        {
            var now = Time.unscaledTime;
            _count = now - _last > _gap ? 1 : _count + 1;
            _last = now;
            if (_count < _taps) return;
            _count = 0;
            Triggered?.Invoke();
        }
    }
}
