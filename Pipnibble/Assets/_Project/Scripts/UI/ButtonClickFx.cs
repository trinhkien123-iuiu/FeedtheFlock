using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>
    /// Phản hồi chạm cho MỌI nút UI trong scene (không phải gắn vào từng nút): ấn xuống thì nút lún nhẹ, thả ra thì nảy lại.
    /// Đặt prefab ButtonClickFx trong scene; độ lún / nảy / thời gian chỉnh trên Inspector.
    /// </summary>
    public sealed class ButtonClickFx : MonoBehaviour
    {
        [Tooltip("Tỉ lệ nút khi đang ấn giữ")]
        [SerializeField, Range(0.5f, 1f)] private float _pressScale = 0.92f;
        [Tooltip("Thời gian lún xuống (giây)")]
        [SerializeField, Min(0.01f)] private float _pressTime = 0.06f;
        [Tooltip("Thả tay: nảy quá lên ngần này rồi về 1")]
        [SerializeField, Range(1f, 1.3f)] private float _releaseOvershoot = 1.06f;
        [Tooltip("Thời gian nảy lại (giây)")]
        [SerializeField, Min(0.01f)] private float _releaseTime = 0.2f;

        private sealed class Squash
        {
            public Transform Target;
            public Vector3 Base;
            public float From, To, StartedAt, Duration;
            public bool Release;
        }

        private readonly List<Squash> _squashes = new List<Squash>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private Selectable _pressed;

        private void OnDisable()
        {
            // trả nút về đúng kích thước nếu đang nhún dở
            foreach (var s in _squashes) if (s.Target != null) s.Target.localScale = s.Base;
            _squashes.Clear();
            _pressed = null;
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _pressed = Pick(Input.mousePosition);
                if (_pressed != null) StartSquash(_pressed.transform, 1f, _pressScale, _pressTime, false);
            }
            if (Input.GetMouseButtonUp(0) && _pressed != null)
            {
                StartSquash(_pressed.transform, _pressScale, 1f, _releaseTime, true);
                _pressed = null;
            }
            Tick();
        }

        /// <summary>Nút (Button/Toggle) đang bật nằm trên cùng tại điểm chạm; null nếu chạm chỗ khác.</summary>
        private Selectable Pick(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return null;
            _hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, _hits);
            if (_hits.Count == 0) return null;
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(_hits[0].gameObject);
            if (handler == null || !handler.TryGetComponent<Selectable>(out var sel)) return null;
            if (!(sel is Button) && !(sel is Toggle)) return null;
            return sel.IsActive() && sel.IsInteractable() ? sel : null;
        }

        private void StartSquash(Transform target, float from, float to, float duration, bool release)
        {
            // nút có Animator tự lo scale → không giành quyền
            if (target.TryGetComponent<Animator>(out var anim) && anim.isActiveAndEnabled) return;
            var s = _squashes.Find(x => x.Target == target);
            if (s == null) { s = new Squash { Target = target, Base = target.localScale }; _squashes.Add(s); }
            s.From = from; s.To = to; s.Duration = duration; s.Release = release;
            s.StartedAt = Time.unscaledTime;
        }

        private void Tick()
        {
            for (var i = _squashes.Count - 1; i >= 0; i--)
            {
                var s = _squashes[i];
                if (s.Target == null) { _squashes.RemoveAt(i); continue; }
                var k = Mathf.Clamp01((Time.unscaledTime - s.StartedAt) / s.Duration);
                float f;
                if (s.Release)
                {
                    // lên quá _releaseOvershoot ở 45% rồi êm về đích
                    f = k < 0.45f
                        ? Mathf.Lerp(s.From, _releaseOvershoot, EaseOut(k / 0.45f))
                        : Mathf.Lerp(_releaseOvershoot, s.To, EaseInOut((k - 0.45f) / 0.55f));
                }
                else f = Mathf.Lerp(s.From, s.To, EaseOut(k));
                s.Target.localScale = s.Base * f;
                if (k >= 1f && s.Release) { s.Target.localScale = s.Base; _squashes.RemoveAt(i); }
            }
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
        private static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }
}
