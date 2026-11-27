using System.Collections.Generic;
using UnityEngine;
using WTF.Data.Config;

namespace WTF.UI
{
    /// <summary>
    /// Lớp bong bóng cảm xúc trên màn chơi. Có nhiều lời "xin hiện" nhưng cố tình cho rất ít bong bóng ra để màn không rối:
    /// giới hạn số hiện cùng lúc, nghỉ giữa hai lần, mỗi con ếch nghỉ riêng, mỗi cảm xúc một xác suất.
    /// </summary>
    public sealed class EmoteLayer : MonoBehaviour
    {
        [SerializeField] private EmoteSet _set;
        [SerializeField] private EmoteBubbleView _prefab;
        [SerializeField] private Camera _worldCamera;

        [Header("Chống rối màn")]
        [Tooltip("Số bong bóng tối đa cùng lúc")]
        [SerializeField, Min(1)] private int _maxVisible = 1;
        [Tooltip("Sau một bong bóng, ít nhất ngần này giây mới có cái mới")]
        [SerializeField, Min(0f)] private float _gap = 3f;
        [Tooltip("Một con ếch đã hiện thì ngần này giây sau mới hiện lại")]
        [SerializeField, Min(0f)] private float _sameFrogGap = 8f;
        [Tooltip("Xác suất hiện theo cảm xúc: đắc ý, hốt hoảng, giận, khóc, nháy mắt, thèm ăn")]
        [SerializeField] private float[] _chance = { 0.8f, 0.9f, 0.85f, 0.7f, 0.35f, 0.3f };

        private readonly List<EmoteBubbleView> _bubbles = new List<EmoteBubbleView>();
        private readonly Dictionary<Transform, float> _frogNext = new Dictionary<Transform, float>();
        private float _next;

        /// <summary>
        /// Xin hiện cảm xúc <paramref name="mood"/> trên đầu <paramref name="frog"/>.
        /// <paramref name="important"/>: bỏ qua nghỉ / xác suất (vd. lúc thua) và thay bong bóng đang hiện. Trả về true nếu đã hiện.
        /// </summary>
        public bool Show(Transform frog, int colorId, Color color, int mood, bool important = false)
        {
            if (_set == null || _prefab == null || frog == null) return false;
            var face = _set.Get(colorId, mood);
            if (face == null) return false;
            var now = Time.unscaledTime;
            if (!important)
            {
                if (now < _next) return false;
                if (_frogNext.TryGetValue(frog, out var t) && now < t) return false;
                if (mood < _chance.Length && Random.value > _chance[mood]) return false;
            }

            EmoteBubbleView free = null;
            var busy = 0;
            foreach (var b in _bubbles)
            {
                if (!b.Busy) { free = b; continue; }
                if (important) { b.Hide(); free = b; continue; }
                if (b.Target == frog) return false;
                busy++;
            }
            if (busy >= _maxVisible) return false;
            if (free == null)
            {
                free = Instantiate(_prefab, transform);
                _bubbles.Add(free);
            }
            free.Show(frog, _worldCamera != null ? _worldCamera : Camera.main, face, color);
            _next = now + _gap;
            _frogNext[frog] = now + _sameFrogGap;
            return true;
        }

        public Sprite GetFace(int colorId, int mood) => _set != null ? _set.Get(colorId, mood) : null;

        public void Clear()
        {
            foreach (var b in _bubbles) if (b.Busy) b.Hide();
            _frogNext.Clear();
            _next = 0f;
        }
    }
}
