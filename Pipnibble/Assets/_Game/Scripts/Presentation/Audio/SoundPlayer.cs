using System;
using System.Collections.Generic;
using UnityEngine;

namespace WTF.Presentation.Audio
{
    /// <summary>
    /// Phát âm thanh theo <see cref="SoundId"/>. Bảng clip / âm lượng / khoảng cao độ nằm trên Inspector
    /// (giá trị mặc định lấy từ <c>AudioManager</c> của bản gốc). Dùng một nhóm AudioSource dựng sẵn.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public SoundId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Cao độ ngẫu nhiên trong khoảng (min, max)")] public Vector2 pitch = Vector2.one;
            public bool loop;
        }

        [SerializeField] private Entry[] _sounds = Array.Empty<Entry>();
        [Tooltip("Số âm phát cùng lúc tối đa")]
        [SerializeField, Min(1)] private int _voices = 16;

        private readonly Dictionary<SoundId, Entry> _map = new Dictionary<SoundId, Entry>();
        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private bool _muted;
        private int _nextFlap;

        /// <summary>Tắt tiếng (Settings). Tắt thì dừng luôn các âm đang lặp.</summary>
        public bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                if (value) foreach (var s in _pool) s.Stop();
            }
        }

        private void Awake()
        {
            foreach (var e in _sounds) if (e != null && e.clip != null) _map[e.id] = e;
            for (var i = 0; i < _voices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _pool.Add(src);
            }
        }

        /// <summary>Phát một lần.</summary>
        public void Play(SoundId id) => Play(id, 1f);

        /// <summary>Phát một lần, nhân thêm cao độ (vd. combo càng cao âm càng cao).</summary>
        public void Play(SoundId id, float pitchScale)
        {
            var src = Prepare(id, false);
            if (src == null) return;
            src.pitch *= pitchScale;
            src.Play();
        }

        /// <summary>Phát lặp (vd. tiếng vỗ cánh khi bay); trả về kênh để <see cref="Stop"/>. Null nếu tắt tiếng.</summary>
        public AudioSource PlayLoop(SoundId id)
        {
            var src = Prepare(id, true);
            if (src != null) src.Play();
            return src;
        }

        /// <summary>Tiếng vỗ cánh: xoay vòng 3 kênh Flap1..3 như bản gốc.</summary>
        public AudioSource PlayFlap()
        {
            var id = (SoundId)((int)SoundId.Flap1 + _nextFlap);
            _nextFlap = (_nextFlap + 1) % 3;
            return PlayLoop(id);
        }

        public void Stop(AudioSource src)
        {
            if (src != null) src.Stop();
        }

        private AudioSource Prepare(SoundId id, bool loop)
        {
            if (_muted || !_map.TryGetValue(id, out var e)) return null;
            AudioSource free = null;
            foreach (var s in _pool) if (!s.isPlaying) { free = s; break; }
            if (free == null) return null;
            free.clip = e.clip;
            free.volume = e.volume;
            free.pitch = UnityEngine.Random.Range(e.pitch.x, e.pitch.y);
            free.loop = loop && e.loop;
            return free;
        }
    }
}
