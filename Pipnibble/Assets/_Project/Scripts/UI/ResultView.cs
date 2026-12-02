using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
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
        [Tooltip("Chữ lý do theo thứ tự LoseReason: NoMoves, PotFull, SeatsFull (dòng đầu là lý do, dòng sau là lời nhắc nhẹ)")]
        [SerializeField] private string[] _reasons =
        {
            "Hết nước đi rồi!\n<size=62%>Thử sắp xếp khác một chút nhé</size>",
            "Nồi đầy hạt rồi!\n<size=62%>Cho ếch ăn sớm hơn là được</size>",
            "Các cọc kín chỗ rồi!\n<size=62%>Ếch đang ngồi chưa ăn được hạt trong nồi</size>",
        };

        [Header("Panel thua: hai lựa chọn")]
        [Tooltip("Bỏ rơi (mất 1 tim) — để trống = panel dùng nút hành động đơn")]
        [SerializeField] private Button _giveUpButton;
        [Tooltip("Hồi sinh bằng xu")]
        [SerializeField] private Button _reviveButton;
        [SerializeField] private TMP_Text _reviveCostLabel;
        [SerializeField] private Color _reviveCostAffordable = Color.white;
        [SerializeField] private Color _reviveCostShort = new Color(1f, 0.45f, 0.4f);

        public event Action GiveUpClicked;
        public event Action ReviveClicked;

        private int _coins;
        private int _displayedCoins;
        private float _rewardElapsed;
        private Material _bannerMaterial;

        private static readonly int SourceHue = Shader.PropertyToID("_SourceHue");
        private static readonly int HueShift = Shader.PropertyToID("_HueShift");
        private static readonly int Brightness = Shader.PropertyToID("_Brightness");

        public event Action ActionClicked;

        public void SetCoinReward(int coins) => _coins = Mathf.Max(0, coins);

        /// <summary>
        /// Nền kính mờ của panel đọc ảnh cảnh đã vẽ (opaque texture). Copy màu cả màn hình mỗi khung hình rất tốn trên điện thoại,
        /// nên camera chỉ bật nó khi panel kết quả đang hiện.
        /// </summary>
        private static void SetBackdropTexture(bool on)
        {
            var cam = Camera.main;
            if (cam == null || !cam.TryGetComponent<UniversalAdditionalCameraData>(out var data)) return;
            data.requiresColorTexture = on;
        }

        public override void Hide(bool instant = false)
        {
            SetBackdropTexture(false);
            base.Hide(instant);
        }

        public override void Show()
        {
            SetBackdropTexture(true);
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

        private void Awake()
        {
            Bind(_actionButton, () => ActionClicked?.Invoke());
            Bind(_giveUpButton, () => GiveUpClicked?.Invoke());
            Bind(_reviveButton, () => ReviveClicked?.Invoke());
        }

        /// <summary>Panel thua: hiện hai nút Bỏ rơi / Hồi sinh (nếu panel có) thay cho nút hành động đơn.</summary>
        public void SetRevive(int cost, bool affordable)
        {
            var two = _giveUpButton != null && _reviveButton != null;
            if (_actionButton != null) _actionButton.gameObject.SetActive(!two);
            if (!two) return;
            _giveUpButton.gameObject.SetActive(true);
            _reviveButton.gameObject.SetActive(true);
            if (_reviveCostLabel != null)
            {
                _reviveCostLabel.text = cost.ToString();
                _reviveCostLabel.color = affordable ? _reviveCostAffordable : _reviveCostShort;
            }
        }

        /// <summary>Bấm Hồi sinh mà không đủ xu: nút rung nhẹ.</summary>
        public void ShakeRevive()
        {
            if (_reviveButton != null && isActiveAndEnabled) StartCoroutine(Shake(_reviveButton.transform as RectTransform));
        }

        private static System.Collections.IEnumerator Shake(RectTransform target)
        {
            var home = target.anchoredPosition;
            const float time = 0.35f;
            for (var t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                target.anchoredPosition = home + Vector2.right * (Mathf.Sin(t * 70f) * 16f * (1f - t / time));
                yield return null;
            }
            target.anchoredPosition = home;
        }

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
