using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.Core.Solver;
using WTF.Data.Config;
using WTF.Data.Levels;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Levels/Build Special Levels: dựng các màn đặc biệt "ếch rơi" — bàn là ma trận khối (kèm hòm, tường,
    /// giếng, thang máy theo độ khó tăng dần), ếch lần lượt rơi xuống 3 đĩa chờ. Cứ 3 level thường có một màn. Mỗi màn thử lần lượt các seed tới khi bộ giải giải được và bot "chơi bình thường" thắng trong
    /// khoảng tỉ lệ mong muốn (độ khó tăng dần). Kết quả ghi vào Docs/man-dac-biet.md.
    /// </summary>
    public static class SpecialLevelBuilder
    {
        private const string Dir = AssetPaths.SpecialLevels + "/";
        private const string CatalogPath = AssetPaths.LevelCatalog;

        private sealed class Design
        {
            public string Name;
            public int AfterLevel;
            public int Columns, Rows;   // ma trận khối, sát mép trên của bàn
            public int Colors;
            public bool FillBottomRow;
            public float MinWin, MaxWin; // tỉ lệ bot thường thắng
            public float MinCareful;     // bot biết mẹo phải thắng ít nhất ngần này
            public float Mix = -0.5f;    // 0 = khối xếp đúng thứ tự ếch rơi, ±1 = xáo hẳn, âm = ngược thứ tự
            public int Opening = 2;      // > 0: cửa ra là phễu hẹp ngần này cột ở giữa (phải đào dần)
            public int Corridor = 1;     // số hàng của phễu
            public int Walls;            // số cột đá chắn trong ma trận
            public float Chests;         // tỉ lệ khối nằm trong hòm (không tính hàng trên cùng)
            public int Wells;            // số giếng dưới đáy ma trận
            public int WellQueue = 3;    // số khối chờ trong mỗi giếng
            public bool Lift;            // thang máy 2×2 giữa phần dưới ma trận, chờ sẵn một lượt 4 khối

            private int Queued => Wells * WellQueue + (Lift ? 4 : 0);
            public int Foods => Columns * Rows - Walls + Queued;
        }

        // cơ chế chỉ xuất hiện sau khi level thường đã giới thiệu: hòm (4), giếng (10), thang máy (13)
        private static readonly Design[] Designs =
        {
            new Design { Name = "Special_01", AfterLevel = 1, Columns = 4, Rows = 4, Colors = 4, FillBottomRow = true, Mix = -0.3f, MinWin = 0.88f, MaxWin = 1f, MinCareful = 0.95f },
            new Design { Name = "Special_02", AfterLevel = 6, Columns = 5, Rows = 4, Colors = 5, Chests = 0.35f, MinWin = 0.8f, MaxWin = 0.97f, MinCareful = 0.92f },
            new Design { Name = "Special_03", AfterLevel = 9, Columns = 6, Rows = 4, Colors = 5, Walls = 2, Chests = 0.25f, MinWin = 0.72f, MaxWin = 0.95f, MinCareful = 0.9f },
            new Design { Name = "Special_04", AfterLevel = 12, Columns = 5, Rows = 4, Colors = 5, Wells = 1, WellQueue = 4, MinWin = 0.65f, MaxWin = 0.92f, MinCareful = 0.88f },
            new Design { Name = "Special_05", AfterLevel = 15, Columns = 6, Rows = 4, Colors = 5, Lift = true, MinWin = 0.62f, MaxWin = 0.9f, MinCareful = 0.88f },
            new Design { Name = "Special_06", AfterLevel = 18, Columns = 6, Rows = 4, Colors = 6, Wells = 2, Chests = 0.25f, MinWin = 0.55f, MaxWin = 0.85f, MinCareful = 0.85f },
            new Design { Name = "Special_07", AfterLevel = 21, Columns = 6, Rows = 4, Colors = 6, Walls = 2, Lift = true, MinWin = 0.52f, MaxWin = 0.82f, MinCareful = 0.82f },
            new Design { Name = "Special_08", AfterLevel = 24, Columns = 6, Rows = 5, Colors = 6, Lift = true, Chests = 0.35f, MinWin = 0.45f, MaxWin = 0.78f, MinCareful = 0.8f },
            new Design { Name = "Special_09", AfterLevel = 27, Columns = 6, Rows = 5, Colors = 6, Walls = 2, Wells = 2, Chests = 0.25f, MinWin = 0.4f, MaxWin = 0.72f, MinCareful = 0.78f },
            new Design { Name = "Special_10", AfterLevel = 30, Columns = 6, Rows = 5, Colors = 7, Walls = 2, Wells = 2, Lift = true, Chests = 0.3f, MinWin = 0.3f, MaxWin = 0.68f, MinCareful = 0.72f },
        };

        private const int Trials = 80;

        [MenuItem("WTF/Levels/Build Special Levels")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(AssetPaths.GameConfig);
            var rules = config != null ? config.ToRules() : GameRules.Default;
            var report = new StringBuilder();
            report.AppendLine("| Màn | Sau level | Khối | Ếch | Cơ chế | Seed | Bot thường thắng | Bot biết mẹo thắng | Bộ giải (bước) |");
            report.AppendLine("|---|---|---|---|---|---|---|---|---|");
            var specials = new List<LevelCatalog.Special>();
            foreach (var d in Designs)
            {
                LevelJson chosen = null;
                float win = 0f, careful = 0f, best = float.MaxValue;
                int steps = 0, seed = 0;
                var exact = false;
                for (var trySeed = 1; trySeed <= 600 && !exact; trySeed++)
                {
                    var json = Make(d, trySeed);
                    if (json == null) continue;
                    var model = LevelMapper.ToModel(json);
                    var solved = new LevelSolver(60000).Solve(new GameSession(model, rules));
                    if (!solved.Solved) continue;
                    var w = WinRate(model, rules, false, trySeed);
                    var miss = Mathf.Max(0f, d.MinWin - w) + Mathf.Max(0f, w - d.MaxWin);
                    if (miss >= best) continue;
                    var c = WinRate(model, rules, true, trySeed);
                    miss += Mathf.Max(0f, d.MinCareful - c);
                    if (miss >= best) continue;
                    // chưa đạt hẳn khoảng mong muốn thì vẫn giữ seed gần nhất
                    best = miss;
                    chosen = json; win = w; careful = c; steps = solved.Taps.Count; seed = trySeed;
                    exact = miss <= 0f;
                }
                if (chosen == null) { Debug.LogWarning($"[WTF] {d.Name}: không tìm được seed giải được"); continue; }
                if (!exact) Debug.LogWarning($"[WTF] {d.Name}: seed gần nhất lệch khoảng mong muốn {best:P0}");

                var path = Dir + d.Name + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (asset == null) { asset = ScriptableObject.CreateInstance<LevelAsset>(); AssetDatabase.CreateAsset(asset, path); }
                asset.SetData(chosen);
                EditorUtility.SetDirty(asset);
                specials.Add(new LevelCatalog.Special { afterLevel = d.AfterLevel, level = asset });
                report.AppendLine($"| {d.Name} | {d.AfterLevel} | {d.Columns}×{d.Rows} | {d.Foods / 2} ({d.Colors} màu) | {Mechanics(d)} | {seed} | {win:P0} | {careful:P0} | {steps} |");
                Debug.Log($"[WTF] {d.Name}: seed {seed}, bot thường {win:P0}, biết mẹo {careful:P0}");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            var so = new SerializedObject(catalog);
            var list = so.FindProperty("_specials");
            list.arraySize = specials.Count;
            for (var i = 0; i < specials.Count; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("afterLevel").intValue = specials[i].afterLevel;
                e.FindPropertyRelative("level").objectReferenceValue = specials[i].level;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            System.IO.File.WriteAllText("Docs/man-dac-biet-bang.md", report.ToString()); // dán vào Docs/man-dac-biet.md
            Debug.Log("[WTF] Màn đặc biệt:\n" + report);
        }

        private static string Mechanics(Design d)
        {
            var list = new List<string>();
            if (d.Chests > 0f) list.Add("hòm");
            if (d.Walls > 0) list.Add("tường");
            if (d.Wells > 0) list.Add($"{d.Wells} giếng");
            if (d.Lift) list.Add("thang máy");
            return list.Count > 0 ? string.Join(", ", list) : "—";
        }

        // ------------------------------------------------------------------ dựng bàn
        /// <summary>
        /// Bàn 15×13 như level thường, cửa ra ở hàng trên cùng, khối xếp sát mép trên. Dưới ma trận là một hàng trống,
        /// giếng (nếu có) đặt ở hàng đó và nhả khối lên.
        /// </summary>
        private static LevelJson Make(Design d, int seed)
        {
            if (d.Foods % 2 != 0) { Debug.LogError($"[WTF] {d.Name}: số khối phải chẵn ({d.Foods})"); return null; }
            var rng = new System.Random(seed * 7919 + d.Columns * 131 + d.Rows);
            const int width = 15, height = 13;
            var left = 7 - d.Columns / 2;
            var cols = Enumerable.Range(left, d.Columns).ToList();
            var json = new LevelJson
            {
                levelName = d.Name, levelIndex = 0, width = width, height = height,
                playableWidth = d.Columns, playableHeight = d.FillBottomRow ? d.Rows : d.Rows + 1,
                gridOffsetX = -1.5f + (d.Columns % 2 == 0 ? 0.5f : 0f),
            };
            var corridor = d.Opening > 0 ? d.Corridor : 0;
            var top = height - 1 - corridor;   // hàng trên cùng của ma trận
            var bottom = top - d.Rows;         // hàng trống dưới đáy
            var openLeft = 7 - d.Opening / 2 - (d.Columns % 2 == 0 && d.Opening % 2 == 1 ? 1 : 0);

            // thang máy: giữa, hai hàng thấp nhất của ma trận
            var lift = new HashSet<(int, int)>();
            var liftX = left + (d.Columns - 2) / 2;
            if (d.Lift)
                for (var x = 0; x < 2; x++)
                    for (var y = 0; y < 2; y++) lift.Add((liftX + x, bottom + 1 + y));

            // giếng ở hai cột ngoài cùng
            var wellColumns = d.Wells >= 2 ? new[] { cols[0], cols[cols.Count - 1] }
                : d.Wells == 1 ? new[] { cols[rng.Next(cols.Count)] } : new int[0];

            // cột đá: hàng giữa của ma trận, không chạm nhau, không đè thang máy / miệng giếng
            var walls = new List<(int x, int y)>();
            var spots = (from x in cols
                         from y in Enumerable.Range(bottom + 1, d.Rows - 1)
                         where !lift.Contains((x, y)) && !(y == bottom + 1 && wellColumns.Contains(x))
                         select (x, y)).OrderBy(_ => rng.Next()).ToList();
            foreach (var spot in spots)
            {
                if (walls.Count >= d.Walls) break;
                if (walls.Any(w => Mathf.Abs(w.x - spot.x) + Mathf.Abs(w.y - spot.y) <= 1)) continue;
                walls.Add(spot);
            }
            if (walls.Count < d.Walls) return null;

            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++)
                {
                    var inMatrix = cols.Contains(x) && y >= bottom && y <= top;
                    var inFunnel = y > top && x >= openLeft && x < openLeft + d.Opening && cols.Contains(x);
                    var open = d.Opening > 0 ? inMatrix || inFunnel : cols.Contains(x) && y >= bottom;
                    if (!open || (d.FillBottomRow && y == bottom) || walls.Contains((x, y)))
                        json.blockedCells.Add(new CellData(x, y));
                }

            var frogs = d.Foods / 2;
            var queue = new List<int>();
            for (var i = 0; i < frogs; i++) queue.Add(i % d.Colors);
            Shuffle(queue, rng);
            json.dropQueue = queue;

            // khối: 2 cho mỗi ếch. Xếp nhẹ theo thứ tự rơi rồi xáo, để vừa giải được vừa phải để ý con sắp rơi
            var foods = new List<(int color, double key)>();
            for (var i = 0; i < queue.Count; i++)
                for (var k = 0; k < 2; k++)
                {
                    // Mix < 0: khối của con rơi MUỘN nằm trên cùng (phải dự trữ khéo); > 0: con rơi sớm nằm trên
                    var order = d.Mix < 0 ? queue.Count - 1 - i : i;
                    var mix = Mathf.Abs(d.Mix);
                    foods.Add((queue[i], order * (1 - mix) + rng.NextDouble() * queue.Count * mix));
                }
            foods.Sort((a, b) => a.key.CompareTo(b.key));

            var next = 0;
            for (var y = top; y > bottom; y--)
                foreach (var x in cols.OrderBy(_ => rng.Next()))
                {
                    if (walls.Contains((x, y))) continue;
                    var food = new ObjectData { objectType = 1, colorId = foods[next++].color, gridPosition = new CellData(x, y) };
                    food.isHiddenInChest = y < top && rng.NextDouble() < d.Chests;
                    json.objects.Add(food);
                }

            foreach (var x in wellColumns)
            {
                var well = new WellData { gridPosition = new CellData(x, bottom), spawnDirection = new CellData(0, 1), capacity = d.WellQueue };
                for (var i = 0; i < d.WellQueue; i++) well.queuedObjects.Add(new ObjectData { objectType = 1, colorId = foods[next++].color });
                json.wells.Add(well);
            }
            if (d.Lift)
            {
                var elevator = new ElevatorData { gridPosition = new CellData(liftX, bottom + 1), size = 2 };
                for (var i = 0; i < 4; i++)
                    elevator.queuedObjects.Add(new ObjectData { objectType = 1, colorId = foods[next++].color, gridPosition = new CellData(i % 2, i / 2) });
                json.elevators.Add(elevator);
            }
            return json;
        }

        private static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ------------------------------------------------------------------ bot đo độ khó
        /// <summary>
        /// Bot thường: có khối cho ếch đang ngồi thì bấm, không thì bấm bừa khối chạm được.
        /// Bot biết mẹo: như trên, nhưng khi phải bấm khối "dự trữ" thì chọn màu của con sắp rơi gần nhất.
        /// </summary>
        private static float WinRate(WTF.Core.Level.LevelModel model, GameRules rules, bool careful, int seed)
        {
            var rng = new System.Random(seed * 31 + (careful ? 1 : 0));
            var wins = 0;
            for (var t = 0; t < Trials; t++)
            {
                var s = new GameSession(model, rules);
                s.Start();
                var guard = 0;
                while (s.State == GameState.Playing && guard++ < 200)
                {
                    var taps = s.LegalTaps();
                    if (taps.Count == 0) break;
                    var want = new HashSet<int>();
                    foreach (var f in s.Seats.Occupied()) if (f.Hunger > s.Pot.UnitsOf(f.Color)) want.Add(f.Color);
                    var good = taps.Where(c => want.Contains(s.Board.GetAt(c).Color)).ToList();
                    if (good.Count == 0 && careful)
                    {
                        for (var i = s.Dropped; i < s.DropQueue.Count && good.Count == 0; i++)
                        {
                            var color = s.DropQueue[i];
                            var stored = s.Pot.UnitsOf(color);
                            if (stored >= rules.FrogAppetite) continue;
                            good = taps.Where(c => s.Board.GetAt(c).Color == color).ToList();
                        }
                    }
                    var pool = good.Count > 0 && rng.NextDouble() > 0.12 ? good : taps;
                    s.Tap(pool[rng.Next(pool.Count)]);
                }
                if (s.State == GameState.Won) wins++;
            }
            return wins / (float)Trials;
        }
    }
}
