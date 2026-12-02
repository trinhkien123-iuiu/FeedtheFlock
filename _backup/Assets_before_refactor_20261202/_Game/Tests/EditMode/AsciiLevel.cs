using System.Collections.Generic;
using WTF.Core.Grid;
using WTF.Core.Level;

namespace WTF.Core.Tests
{
    /// <summary>
    /// Dựng level bằng chữ cho test dễ đọc. Dòng đầu = hàng trên cùng (hàng cửa ra).
    /// <list type="bullet">
    /// <item><c>#</c> tường · <c>.</c> trống</item>
    /// <item><c>0-9</c> khối thức ăn màu tương ứng · <c>a-j</c> ếch màu 0-9</item>
    /// <item><c>?</c> đứng NGAY TRƯỚC ký tự vật để cho vật nằm trong hòm (vd. <c>?a</c>), tính chung một ô</item>
    /// </list>
    /// </summary>
    public static class AsciiLevel
    {
        public static LevelModel Parse(params string[] rows) => Parse(null, rows);

        public static LevelModel Parse(IReadOnlyList<WellDefinition> wells, params string[] rows) => Parse(wells, null, rows);

        public static LevelModel Parse(IReadOnlyList<WellDefinition> wells, IReadOnlyList<ElevatorDefinition> elevators, params string[] rows)
        {
            var height = rows.Length;
            var cells = new List<List<string>>();
            foreach (var row in rows) cells.Add(Tokenize(row));
            var width = cells[0].Count;

            var blocked = new List<GridPos>();
            var objects = new List<ObjectPlacement>();
            for (var r = 0; r < height; r++)
            {
                var y = height - 1 - r;
                for (var x = 0; x < width; x++)
                {
                    var t = cells[r][x];
                    var pos = new GridPos(x, y);
                    var hidden = t.Length == 2;
                    var c = t[t.Length - 1];
                    if (c == '#') blocked.Add(pos);
                    else if (c >= '0' && c <= '9') objects.Add(new ObjectPlacement(ObjectSpec.Food(c - '0', hidden), pos));
                    else if (c >= 'a' && c <= 'j') objects.Add(new ObjectPlacement(ObjectSpec.Frog(c - 'a', hidden), pos));
                }
            }
            return new LevelModel("ascii", width, height, blocked, objects, wells, elevators);
        }

        private static List<string> Tokenize(string row)
        {
            var list = new List<string>();
            for (var i = 0; i < row.Length; i++)
            {
                if (row[i] == '?') { list.Add(row.Substring(i, 2)); i++; }
                else list.Add(row[i].ToString());
            }
            return list;
        }
    }
}
