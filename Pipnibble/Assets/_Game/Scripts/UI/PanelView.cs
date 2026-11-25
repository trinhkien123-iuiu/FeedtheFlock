using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>Lớp nền cho panel: bật/tắt bằng CanvasGroup có fade. Mỗi panel = 1 prefab + 1 View con của lớp này.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class PanelView : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _fadeTime = 0.2f;
        [Tooltip("Phát tiếng 'hiện panel' khi mở (popup); HUD thì tắt")]
        [SerializeField] private bool _appearSound;

        private CanvasGroup _group;
        private Coroutine _fade;

        /// <summary>Một nút trong panel được bấm (để phát tiếng click).</summary>
        public event Action ButtonClicked;
        /// <summary>Panel vừa mở (chỉ khi bật _appearSound).</summary>
        public event Action Appeared;

        protected CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        /// <summary>Panel có chặn chạm xuống bàn chơi không (tutorial thì không).</summary>
        protected virtual bool BlocksInput => true;

        public bool IsShown => gameObject.activeSelf && Group.alpha > 0.01f;

        public virtual void Show()
        {
            var wasHidden = !gameObject.activeSelf;
            gameObject.SetActive(true);
            Fade(1f);
            if (wasHidden && _appearSound) Appeared?.Invoke();
        }

        public virtual void Hide(bool instant = false)
        {
            if (instant || !gameObject.activeInHierarchy)
            {
                Group.alpha = 0f;
                Group.blocksRaycasts = false;
                gameObject.SetActive(false);
                return;
            }
            Fade(0f);
        }

        /// <summary>Gắn hành động cho nút, kèm báo <see cref="ButtonClicked"/>.</summary>
        protected void Bind(Button button, Action onClick)
        {
            if (button == null) return;
            button.onClick.AddListener(() =>
            {
                ButtonClicked?.Invoke();
                onClick?.Invoke();
            });
        }

        private void Fade(float to)
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeRoutine(to));
        }

        private IEnumerator FadeRoutine(float to)
        {
            var from = Group.alpha;
            Group.blocksRaycasts = to > 0.5f && BlocksInput;
            Group.interactable = to > 0.5f;
            for (var t = 0f; t < _fadeTime; t += Time.unscaledDeltaTime)
            {
                Group.alpha = Mathf.Lerp(from, to, t / _fadeTime);
                yield return null;
            }
            Group.alpha = to;
            if (to <= 0f) gameObject.SetActive(false);
        }
    }
}
