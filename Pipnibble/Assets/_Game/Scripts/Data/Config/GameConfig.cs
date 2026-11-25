using UnityEngine;
using WTF.Core.Session;

namespace WTF.Data.Config
{
    /// <summary>Thông số luật chơi chỉnh trong Inspector. Code chỉ đọc qua <see cref="ToRules"/>.</summary>
    [CreateAssetMenu(menuName = "WTF/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Nồi")]
        [Tooltip("Sức chứa nồi (đơn vị hạt), HUD hiện n/12")]
        [SerializeField, Min(1)] private int _potCapacity = 12;
        [Tooltip("Một khối thức ăn đổ vào nồi được bao nhiêu đơn vị hạt")]
        [SerializeField, Min(1)] private int _unitsPerFood = 2;

        [Header("Chim")]
        [Tooltip("Số đơn vị hạt một chim ăn thì no và bay đi")]
        [SerializeField, Min(1)] private int _birdAppetite = 4;
        [Tooltip("Số cọc đậu trên mép nồi")]
        [SerializeField, Min(1)] private int _perchCount = 3;

        public GameRules ToRules() => new GameRules(_potCapacity, _unitsPerFood, _birdAppetite, _perchCount);
    }
}
