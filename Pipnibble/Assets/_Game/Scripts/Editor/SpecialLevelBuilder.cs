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
    /// Menu WTF/Levels/Build Special Levels: dựng các màn đặc biệt "ếch rơi" — bàn chỉ có ma trận khối, ếch lần lượt rơi
    /// xuống 3 đĩa chờ. Mỗi màn thử lần lượt các seed tới khi bộ giải giải được và bot "chơi bình thường" thắng trong
    /// khoảng tỉ lệ mong muốn (độ khó tăng dần). Kết quả ghi vào Docs/man-dac-biet.md.
    /// </summary>
    public static class SpecialLevelBuilder
    {
        private const string Dir = "Assets/_Game/Data/Levels/";
        private const string CatalogPath = "Assets/_Game/Data/LevelCatalog.asset";

        private sealed class Design
        {
            public string Name;
            public int AfterLevel;
            public int Columns, Rows;   // ma trận khối, sát mép trên của bàn
            public int[] Frogs;         // số ếch mỗi màu (chỉ số = id màu)
            public float MinWin, MaxWin; // tỉ lệ bot thường thắng
            public float MinCareful;     // bot biết mẹo phải thắng ít nhất ngần này
            public float Mix = 1f;       // 0 = khối xếp đúng thứ tự ếch rơi, ±1 = xáo hẳn, âm = ngược thứ tự
            public int Opening;          // > 0: cửa ra là phễu hẹp ngần này cột ở giữa (phải đào dần)
            public int Corridor = 1;     // số hàng của phễu
        }

        private static readonly Design[] Designs =
        {
            // làm quen: 5 màu, khối hơi ngược thứ tự rơi
            new Design { Name = "Special_01", AfterLevel = 5, Columns = 5, Rows = 4, Opening = 2, Mix = -0.5f,
                Frogs = new[] { 2, 2, 2, 2, 2 }, MinWin = 0.85f, MaxWin = 0.98f, MinCareful = 0.95f },
            // 6 màu, bàn rộng hơn
            new Design { Name = "Special_02", AfterLevel = 12, Columns = 6, Rows = 4, Opening = 2, Mix = -0.5f,
                Frogs = new[] { 2, 2, 2, 2, 2, 2 }, MinWin = 0.7f, MaxWin = 0.9f, MinCareful = 0.95f },
            // 7 màu, 5 hàng: phải nhìn trước con sắp rơi mới qua được
            new Design { Name = "Special_03", AfterLevel = 20, Columns = 6, Rows = 5, Opening = 2, Mix = -0.5f,
                Frogs = new[] { 3, 2, 2, 2, 2, 2, 2 }, MinWin = 0.45f, MaxWin = 0.75f, MinCareful = 0.85f },
        };

        private const int Trials = 80;

        [MenuItem("WTF/Levels/Build Special Levels")]
        public static void Build()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset");
            var rules = config != null ? config.ToRules() : GameRules.Default;
            var report = new StringBuilder();
            report.AppendLine("| Màn | Sau level | Khối | Ếch | Seed | Bot thường thắng | Bot biết mẹo thắng | Bộ giải (bước) |");
            report.AppendLine("|---|---|---|---|---|---|---|---|");
            var specials = new List<LevelCatalog.Special>();
            foreach (var d in Designs)
            {
                LevelJson chosen = null;
                float win = 0f, careful = 0f;
                int steps = 0, seed = 0;
                for (seed = 1; seed <= 400; seed++)
                {
                    var json = Make(d, seed);
                    var model = LevelMapper.ToModel(json);
                    var session = new GameSession(model, rules);
                    var solved = new LevelSolver(200000).Solve(session);
                    if (!solved.Solved) continue;
                    win = WinRate(model, rules, false, seed);
                    if (win < d.MinWin || win > d.MaxWin) continue;
                    careful = WinRate(model, rules, true, seed);
                    if (careful < d.MinCareful) continue;
                    chosen = json;
                    steps = solved.Taps.Count;
                    break;
                }
                if (chosen == null) { Debug.LogWarning($"[WTF] {d.Name}: không tìm được seed đạt yêu cầu"); continue; }

                var path = Dir + d.Name + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (asset == null) { asset = ScriptableObject.CreateInstance<LevelAsset>(); AssetDatabase.CreateAsset(asset, path); }
                asset.SetData(chosen);
                EditorUtility.SetDirty(asset);
                specials.Add(new LevelCatalog.Special { afterLevel = d.AfterLevel, level = asset });
                report.AppendLine($"| {d.Name} | {d.AfterLevel} | {d.Columns}×{d.Rows} | {d.Frogs.Sum()} ({d.Frogs.Length} màu) | {seed} | {win:P0} | {careful:P0} | {steps} |");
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

        // ------------------------------------------------------------------ dựng bàn
        /// <summary>Bàn 15×13 như level thường (cột 4..10 chơi được, cửa ra ở hàng trên cùng), khối xếp sát mép trên.</summary>
        private static LevelJson Make(Design d, int seed)
        {
            var rng = new System.Random(seed * 7919 + d.Columns * 131 + d.Rows);
            const int width = 15, height = 13;
            var left = 7 - d.Columns / 2;
            var cols = Enumerable.Range(left, d.Columns).ToList();
            var json = new LevelJson
            {
                levelName = d.Name, levelIndex = 0, width = width, height = height,
                playableWidth = d.Columns, playableHeight = d.Rows + 1,
                gridOffsetX = -1.5f + (d.Columns % 2 == 0 ? 0.5f : 0f),
            };
            // phễu hẹp ở cửa ra (nếu có), ma trận khối ngay dưới; chừa một hàng trống dưới đáy cho bàn khỏi chật
            var corridor = d.Opening > 0 ? d.Corridor : 0;
            var top = height - 1 - corridor;   // hàng trên cùng của ma trận
            var bottom = top - d.Rows;         // hàng trống dưới đáy
            var openLeft = 7 - d.Opening / 2 - (d.Columns % 2 == 0 && d.Opening % 2 == 1 ? 1 : 0);
            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++)
                {
                    var inMatrix = cols.Contains(x) && y >= bottom && y <= top;
                    var inFunnel = y > top && x >= openLeft && x < openLeft + d.Opening && cols.Contains(x);
                    var open = d.Opening > 0 ? inMatrix || inFunnel : cols.Contains(x) && y >= bottom;
                    if (!open) json.blockedCells.Add(new CellData(x, y));
                }

            var queue = new List<int>();
            for (var c = 0; c < d.Frogs.Length; c++) for (var i = 0; i < d.Frogs[c]; i++) queue.Add(c);
            Shuffle(queue, rng);
            json.dropQueue = queue;

            // khối: 2 cho mỗi ếch. Xếp nhẹ theo thứ tự rơi (con rơi sớm thì khối nằm cao hơn một chút) rồi xáo,
            // để vừa giải được vừa phải để ý con sắp rơi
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
            var cells = new List<CellData>();
            for (var y = top; y > top - d.Rows; y--)
                foreach (var x in cols.OrderBy(_ => rng.Next())) cells.Add(new CellData(x, y));
            for (var i = 0; i < foods.Count && i < cells.Count; i++)
                json.objects.Add(new ObjectData { objectType = 1, colorId = foods[i].color, gridPosition = cells[i] });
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
