using UnityEngine;
using WTF.Core.Session;

namespace WTF.Data.Config
{
    /// <summary>Thông số luật chơi chỉnh trong Inspector. Code chỉ đọc qua <see cref="ToRules"/>.</summary>
    [CreateAssetMenu(menuName = "WTF/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Nồi")]
        [Tooltip("Sức chứa nồi (đơn vị hạt); HUD hiện theo khối = sức chứa / số đơn vị mỗi khối (12/2 → n/6)")]
        [SerializeField, Min(1)] private int _potCapacity = 12;
        [Tooltip("Một khối thức ăn đổ vào nồi được bao nhiêu đơn vị hạt")]
        [SerializeField, Min(1)] private int _unitsPerFood = 2;

        [Header("Ếch")]
        [Tooltip("Số đơn vị hạt một ếch ăn thì no và nhảy đi")]
        [SerializeField, Min(1)] private int _frogAppetite = 4;
        [Tooltip("Số cọc ngồi trên mép nồi")]
        [SerializeField, Min(1)] private int _seatCount = 3;

        [Header("Tim (mạng)")]
        [SerializeField, Min(1)] private int _maxLives = 5;
        [Tooltip("Bao nhiêu phút hồi một tim")]
        [SerializeField, Min(1)] private int _lifeRegenMinutes = 30;
        [Tooltip("Số xu mua đầy tim")]
        [SerializeField, Min(0)] private int _refillCost = 100;

        [Tooltip("Số xu để hồi sinh sau khi thua (dọn sạch nồi, chơi tiếp)")]
        [SerializeField, Min(0)] private int _reviveCost = 50;

        public int ReviveCost => _reviveCost;
        public int MaxLives => _maxLives;
        public int LifeRegenMinutes => _lifeRegenMinutes;
        public int RefillCost => _refillCost;

        public GameRules ToRules() => new GameRules(_potCapacity, _unitsPerFood, _frogAppetite, _seatCount);
    }
}
