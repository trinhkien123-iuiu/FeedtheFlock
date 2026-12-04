using UnityEngine;

namespace WTF.Presentation.Objects
{
    public sealed class DragonflyMarker : MonoBehaviour
    {
        [SerializeField] private Transform[] _wings;
        [SerializeField, Min(0.1f)] private float _flightTime = 0.48f;

        private bool _flying;
        private float _elapsed;
        private Vector3 _origin;
        private Vector3 _heading;
        private Vector3 _restScale;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Transform _perch;

        private void Awake()
        {
            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
            _restScale = transform.localScale;
        }

        public void FlyTo(Transform perch)
        {
            _perch = perch;
            _flying = true;
            _elapsed = 0f;
            _origin = transform.position;
            transform.SetParent(perch, true);
        }

        public void FlyAway()
        {
            _perch = null;
            _flying = true;
            _elapsed = 0f;
            _origin = transform.position;
            _heading = transform.right;
        }

        private void Update()
        {
            if (!_flying) return;
            _elapsed += Time.deltaTime;
            var progress = Mathf.Clamp01(_elapsed / _flightTime);
            var flap = 36f * Mathf.Sin(_elapsed * 85f);
            for (var i = 0; i < _wings.Length; i++)
                _wings[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * flap);

            if (_perch)
            {
                var end = _perch.TransformPoint(_restPosition);
                var eased = Mathf.SmoothStep(0f, 1f, progress);
                transform.position = Vector3.Lerp(_origin, end, eased)
                    + Vector3.up * (0.52f * Mathf.Sin(progress * Mathf.PI));
                if (progress < 1f) return;
                transform.localPosition = _restPosition;
                transform.localRotation = _restRotation;
                transform.localScale = _restScale;
                foreach (var wing in _wings) wing.localRotation = Quaternion.identity;
                _flying = false;
                return;
            }

            transform.position = _origin + _heading * (1.35f * progress)
                + Vector3.up * (1.45f * Mathf.Sin(progress * Mathf.PI * 0.5f));
            transform.localScale = _restScale * (1f - Mathf.InverseLerp(0.65f, 1f, progress));
            if (progress >= 1f) Destroy(gameObject);
        }
    }
}
