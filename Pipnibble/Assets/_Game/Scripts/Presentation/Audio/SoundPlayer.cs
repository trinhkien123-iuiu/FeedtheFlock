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
            [Tooltip("Không phát lại sớm hơn ngần này giây (vd. nhiều hạt rơi cùng lúc)")]
            [Min(0f)] public float minInterval;
            [NonSerialized] public float lastPlay = -100f;
        }

        [SerializeField] private Entry[] _sounds = Array.Empty<Entry>();
        [Header("Giọng đọc khen combo (Nice, Good, Great… theo bậc combo)")]
        [SerializeField] private AudioClip[] _praise = Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float _praiseVolume = 1f;

        [Tooltip("Số âm phát cùng lúc tối đa")]
        [SerializeField, Min(1)] private int _voices = 16;

        private readonly Dictionary<SoundId, Entry> _map = new Dictionary<SoundId, Entry>();
        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private bool _muted;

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

        /// <summary>Phát lặp trả về kênh để <see cref="Stop"/>. Null nếu tắt tiếng.</summary>
        public AudioSource PlayLoop(SoundId id)
        {
            var src = Prepare(id, true);
            if (src != null) src.Play();
            return src;
        }

        /// <summary>Giọng đọc khen cho bậc combo <paramref name="tier"/> (0 = Nice); vượt quá thì dùng giọng cuối.</summary>
        public void PlayPraise(int tier)
        {
            if (_muted || _praise.Length == 0) return;
            var clip = _praise[Mathf.Clamp(tier, 0, _praise.Length - 1)];
            if (clip == null) return;
            // giọng khen không bao giờ bị nuốt: lời khen cũ đang đọc thì cắt (lời mới thay), hết kênh thì
            // giành kênh của âm hiệu ứng sắp phát xong nhất (xu rơi, hạt rơi… đang ồn ào lúc nổ liên tiếp)
            AudioSource free = null, steal = null;
            var bestLeft = float.MaxValue;
            foreach (var s in _pool)
            {
                if (s.isPlaying && IsPraise(s.clip)) s.Stop();
                if (!s.isPlaying) { if (free == null) free = s; continue; }
                if (s.loop || s.clip == null) continue;
                var left = (s.clip.length - s.time) / Mathf.Max(0.01f, Mathf.Abs(s.pitch));
                if (left < bestLeft) { bestLeft = left; steal = s; }
            }
            var src = free != null ? free : steal;
            if (src == null) return;
            src.Stop();
            src.clip = clip;
            src.volume = _praiseVolume;
            src.pitch = 1f;
            src.loop = false;
            src.Play();
        }

        private bool IsPraise(AudioClip clip)
        {
            if (clip == null) return false;
            foreach (var p in _praise) if (p == clip) return true;
            return false;
        }

        public void Stop(AudioSource src)
        {
            if (src != null) src.Stop();
        }

        private AudioSource Prepare(SoundId id, bool loop)
        {
            if (_muted || !_map.TryGetValue(id, out var e)) return null;
            if (Time.unscaledTime - e.lastPlay < e.minInterval) return null;
            e.lastPlay = Time.unscaledTime;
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
