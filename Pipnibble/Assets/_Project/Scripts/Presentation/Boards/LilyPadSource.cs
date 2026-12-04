using UnityEngine;
using WTF.Presentation.Objects;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Gắn trên ếch: khi ếch đứng yên trên mặt nước của bàn chơi thì có lá sen đỡ bên dưới; ếch rời đi (hoặc nhảy lên)
    /// thì lá ngụp xuống. Mỗi con ếch chỉ có một lá; xoá ếch (đổi màn) thì lá biến mất lặng lẽ.
    /// Ếch đang nằm trong hòm thì chưa có lá; hòm vỡ lá mới nổi lên.
    /// </summary>
    public sealed class LilyPadSource : MonoBehaviour
    {
        [SerializeField] private LilyPadView _pad;
        [SerializeField] private float _waterHeight;
        [Tooltip("Chỉ coi là đứng trên nước khi độ cao lệch mặt nước không quá ngần này")]
        [SerializeField] private float _maxLift = 0.12f;
        [Tooltip("Vùng bàn chơi theo trục z (ngoài vùng — nồi, ghế — không có lá)")]
        [SerializeField] private Vector2 _zone = new Vector2(-3f, 13.45f);
        [Tooltip("Đứng yên ngần này giây thì lá hiện")]
        [SerializeField, Min(0f)] private float _settleTime = 0.12f;
        [Tooltip("Rời tâm lá quá ngần này (ngang) thì lá chìm")]
        [SerializeField, Min(0.05f)] private float _leaveDistance = 0.4f;

        private LilyPadView _live;
        private BoardObjectView _view;
        private Vector3 _last;
        private float _still;
        private bool _used;
        internal bool UseWaterEffects { private get; set; } = true;

        private void OnEnable()
        {
            _view = GetComponent<BoardObjectView>();
            _last = transform.position;
            _still = 0f;
            _used = false;
        }

        private void LateUpdate()
        {
            var p = transform.position;
            if (_view != null && _view.Hidden) // ếch còn trong hòm: có lá là lộ ngay bên trong có ếch
            {
                if (_live != null) { Destroy(_live.gameObject); _live = null; _used = false; }
                _still = 0f;
                _last = p;
                return;
            }
            if (_live != null)
            {
                var away = p - _live.transform.position;
                if (new Vector2(away.x, away.z).magnitude > _leaveDistance || away.y > _leaveDistance)
                {
                    _live.Sink(away, UseWaterEffects);
                    _live = null;
                }
            }
            else if (!_used && _pad != null)
            {
                var onWater = Mathf.Abs(p.y - _waterHeight) <= _maxLift && p.z > _zone.x && p.z < _zone.y
                              && transform.lossyScale.x > 0.5f;
                _still = onWater && (p - _last).sqrMagnitude < 1e-5f ? _still + Time.deltaTime : 0f;
                if (onWater && _still >= _settleTime)
                {
                    // ếch đứng sát nhau theo cột: lệch cao một chút để hai mép lá không nhấp nháy
                    var height = _waterHeight + Mathf.Repeat(p.z * 0.37f + p.x * 0.11f, 1f) * 0.006f;
                    _live = Instantiate(_pad, new Vector3(p.x, height, p.z), Quaternion.identity);
                    _used = true;
                }
            }
            _last = p;
        }

        private void OnDisable()
        {
            if (_live != null) Destroy(_live.gameObject);
            _live = null;
        }
    }
}
