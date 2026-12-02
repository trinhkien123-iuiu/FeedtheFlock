using UnityEngine;

namespace WTF.Presentation.Audio
{
    /// <summary>Nhạc nền lặp của một scene (Home / Game). Bật/tắt theo nút Music trong Settings.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.35f;
        [Tooltip("Nhỏ dần / to dần (giây) khi tạm ngưng cho nhạc thắng thua")]
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.4f;

        private AudioSource _source;
        private bool _muted;
        private bool _held;

        /// <summary>Tắt nhạc theo cài đặt.</summary>
        public bool Muted
        {
            get => _muted;
            set { _muted = value; Apply(true); }
        }

        /// <summary>Tạm ngưng (đang phát nhạc thắng / thua), nhả ra thì phát lại.</summary>
        public void Hold(bool held)
        {
            _held = held;
            Apply(false);
        }

        private AudioSource Source
        {
            get
            {
                if (_source != null) return _source;
                _source = GetComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.loop = true;
                _source.clip = _clip;
                _source.volume = 0f;
                return _source;
            }
        }

        private float TargetVolume => _muted || _held ? 0f : _volume;

        private void Apply(bool instant)
        {
            if (_clip == null) return;
            if (!_muted && !Source.isPlaying) Source.Play();
            if (instant) Source.volume = TargetVolume;
            if (_muted) Source.Stop();
        }

        private void Update()
        {
            if (_source == null) return;
            _source.volume = Mathf.MoveTowards(_source.volume, TargetVolume, Time.unscaledDeltaTime * _volume / _fadeTime);
        }
    }
}
