using System;
using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;

namespace WTF.App
{
    /// <summary>
    /// Ếch đội vương miện: cứ mỗi <c>every</c> level có một đợt, số con tăng dần 1 → <c>max</c> rồi lặp lại
    /// (mặc định level 3, 6, 9, 12 có 1, 2, 3, 4 con). Chọn những con khó tới nhất mà người chơi
    /// vẫn thấy vương miện ngay từ đầu: ưu tiên ếch đang lộ, xa cửa ra; hết ếch lộ mới tới ếch trong hòm.
    /// </summary>
    [Serializable]
    public sealed class CrownRule
    {
        [Tooltip("Cứ mỗi ngần này level thì có một đợt ếch vương miện (0 = tắt)")]
        [Min(0)] public int every = 3;
        [Tooltip("Số ếch nhiều nhất trong một đợt")]
        [Min(1)] public int max = 4;
        [Tooltip("Xu thưởng thêm cho mỗi ếch vương miện được ăn no (cộng khi thắng màn)")]
        [Min(0)] public int coins = 15;

        public int CountFor(int levelNumber) =>
            every <= 0 || levelNumber % every != 0 ? 0 : (levelNumber / every - 1) % max + 1;

        public List<int> Pick(Board board, int levelNumber)
        {
            var result = new List<int>();
            var count = CountFor(levelNumber);
            if (count == 0) return result;
            var frogs = new List<BoardObject>();
            foreach (var o in board.Objects)
                if (o.Kind == ObjectKind.Frog) frogs.Add(o);
            // cửa ra ở hàng trên cùng: y càng nhỏ càng xa
            frogs.Sort((a, b) => a.Hidden != b.Hidden ? (a.Hidden ? 1 : -1)
                : a.Position.Y != b.Position.Y ? a.Position.Y.CompareTo(b.Position.Y) : a.Id.CompareTo(b.Id));
            for (var i = 0; i < frogs.Count && i < count; i++) result.Add(frogs[i].Id);
            return result;
        }
    }
}
