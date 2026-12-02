using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WTF.Data.Config;

namespace WTF.UI
{
    /// <summary>Panel kết quả (Well Done / Thua): một nút hành động (Next / Try Again).</summary>
    public sealed class ResultView : PanelView
    {
        [SerializeField] private Button _actionButton;
        [Tooltip("Tốc độ anim bật bảng")]
        [SerializeField, Min(0.1f)] private float _animationSpeed = 1f;
        [SerializeField] private Image _frogIcon;
        [SerializeField] private Image _banner;
        [SerializeField] private int _bannerFrogColorId = -1;
        [SerializeField] private Sprite[] _bannerSpritesByColor = Array.Empty<Sprite>();
        [SerializeField] private RectTransform _heading;
        [SerializeField] private RectTransform _headingParent;
        [SerializeField] private RectTransform _reward;
        [SerializeField] private TMP_Text _rewardCount;
        [SerializeField] private Image _rewardCoin;
        [SerializeField] private Image[] _flyingCoins = Array.Empty<Image>();
        [Tooltip("Dòng lý do (chỉ panel thua) — để trống nếu panel không cần")]
        [SerializeField] private TMP_Text _reasonLabel;
        [Tooltip("Chữ lý do theo thứ tự LoseReason: NoMoves, PotFull, SeatsFull")]
        [SerializeField] private string[] _reasons = { "No moves left!", "The pot is full!", "No seats left for frogs!" };

        private int _coins;
        private int _displayedCoins;
        private float _rewardElapsed;
        private Material _bannerMaterial;

        private static readonly int SourceHue = Shader.PropertyToID("_SourceHue");
        private static readonly int HueShift = Shader.PropertyToID("_HueShift");
        private static readonly int Brightness = Shader.PropertyToID("_Brightness");

        public event Action ActionClicked;

        public void SetCoinReward(int coins) => _coins = Mathf.Max(0, coins);

        public override void Show()
        {
            if (_reasonLabel != null) _reasonLabel.alpha = 0f;
            if (_reward != null) _reward.gameObject.SetActive(false);
            _displayedCoins = -1;
            _rewardElapsed = 0f;
            base.Show();
            foreach (var animator in GetComponentsInChildren<Animator>(true)) animator.speed = _animationSpeed;
        }

        private void LateUpdate()
        {
            var headingScale = _heading != null ? _heading.localScale.x : 1f;
            if (_headingParent != null && _heading != null)
            {
                // Fit the inherited animation's travel into the glass card.
                var position = _headingParent.anchoredPosition;
                var travel = _heading.anchoredPosition.y;
                position.y = -17f + travel * (0.12f - _headingParent.localScale.y);
                _headingParent.anchoredPosition = position;
            }

            if (_reasonLabel != null && _reasonLabel.isActiveAndEnabled)
                _reasonLabel.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .86f, headingScale));

            if (_coins > 0 && _reward != null && (_rewardElapsed > 0f || headingScale >= .84f))
                AnimateCoins();
        }

        private void AnimateCoins()
        {
            const float duration = .8f;
            if (_rewardElapsed >= duration) return;
            _rewardElapsed = Mathf.Min(duration, _rewardElapsed + Time.unscaledDeltaTime);
            var t = _rewardElapsed / duration;
            _reward.gameObject.SetActive(true);
            var count = t >= 1f ? _coins : Mathf.FloorToInt(_coins * t);
            if (_displayedCoins != count)
            {
                _displayedCoins = count;
                _rewardCount.SetText("+{0:0}", (float)count);
            }
            _rewardCoin.rectTransform.localScale = Vector3.one * (1f + .18f * Mathf.Sin(Mathf.PI * t));
            for (int i = 0; i < _flyingCoins.Length; i++)
            {
                var fly = _flyingCoins[i];
                var fraction = Mathf.Clamp01((t - i * .09f) / .57f);
                fly.enabled = fraction > 0f && fraction < 1f;
                var angle = (i + .7f) * Mathf.PI / _flyingCoins.Length;
                var start = _rewardCoin.rectTransform.anchoredPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 126f;
                var ease = fraction * fraction;
                fly.rectTransform.anchoredPosition = Vector2.Lerp(start, _rewardCoin.rectTransform.anchoredPosition, ease);
                fly.rectTransform.localEulerAngles = new Vector3(0f, 0f, 200f * ease);
                fly.rectTransform.localScale = Vector3.one * Mathf.Lerp(.9f, .45f, ease);
            }
        }

        public void SetFrogIcon(Sprite face)
        {
            if (_frogIcon == null) return;
            _frogIcon.sprite = face;
            _frogIcon.enabled = face != null;
        }

        public bool SetBannerFrogColor(ColorPalette palette, int colorId)
        {
            if (_banner == null || _banner.sprite == null) return false;
            SetFrogIcon(null);

            if (_bannerSpritesByColor.Length > 0)
            {
                var sprite = colorId >= 0 && colorId < _bannerSpritesByColor.Length
                    ? _bannerSpritesByColor[colorId]
                    : null;
                if (sprite == null && _bannerFrogColorId >= 0 && _bannerFrogColorId < _bannerSpritesByColor.Length)
                    sprite = _bannerSpritesByColor[_bannerFrogColorId];
                if (sprite != null) _banner.sprite = sprite;
                return true;
            }

            if (_bannerMaterial == null && _banner.material.HasProperty(SourceHue))
            {
                _bannerMaterial = new Material(_banner.material);
                _banner.material = _bannerMaterial;
            }
            if (_bannerMaterial == null) return true;

            var shift = 0f;
            var brightness = 1f;
            if (palette != null && colorId >= 0 && colorId != _bannerFrogColorId)
            {
                Color.RGBToHSV(palette.Get(colorId), out var hue, out _, out var value);
                shift = hue - _bannerMaterial.GetFloat(SourceHue);
                brightness = Mathf.Lerp(.62f, 1f, value);
            }
            _bannerMaterial.SetFloat(HueShift, shift);
            _bannerMaterial.SetFloat(Brightness, brightness);
            return true;
        }

        private void OnDestroy()
        {
            if (_bannerMaterial != null) Destroy(_bannerMaterial);
        }

        private void Awake() => Bind(_actionButton, () => ActionClicked?.Invoke());

        /// <summary>Hiện lý do thứ <paramref name="index"/> (âm = ẩn dòng lý do).</summary>
        public void SetReason(int index)
        {
            if (_reasonLabel == null) return;
            var ok = index >= 0 && index < _reasons.Length;
            _reasonLabel.gameObject.SetActive(ok);
            if (ok) _reasonLabel.text = _reasons[index];
        }
    }
}
