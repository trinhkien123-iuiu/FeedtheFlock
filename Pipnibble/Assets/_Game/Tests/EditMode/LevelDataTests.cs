using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Core.Session;
using WTF.Core.Solver;
using WTF.Data.Levels;

namespace WTF.Core.Tests
{
    /// <summary>Kiểm tra dữ liệu 30 level gốc: đọc được, hợp lệ, cân bằng màu và GIẢI ĐƯỢC với luật hiện tại.</summary>
    public class LevelDataTests
    {
        private const string Folder = "Assets/_Original/WhatTheFlock/Levels";

        public static IEnumerable<string> LevelFiles() =>
            Directory.GetFiles(Folder, "Level_*.json")
                .Select(Path.GetFileName)
                .Where(n => System.Text.RegularExpressions.Regex.IsMatch(n, @"^Level_\d{3}\.json$"))
                .OrderBy(n => n);

        private static LevelJson Load(string file) =>
            JsonUtility.FromJson<LevelJson>(File.ReadAllText(Path.Combine(Folder, file)));

        [Test]
        public void ThereAreThirtyLevels() => Assert.AreEqual(30, LevelFiles().Count());

        [TestCaseSource(nameof(LevelFiles))]
        public void Level_ObjectsAreOnPlayableCells(string file)
        {
            var model = LevelMapper.ToModel(Load(file));
            var blocked = new HashSet<GridPos>(model.Blocked);
            foreach (var o in model.Objects)
            {
                Assert.IsTrue(o.Position.X >= 0 && o.Position.X < model.Width && o.Position.Y >= 0 && o.Position.Y < model.Height, $"{o.Position} ngoài lưới");
                Assert.IsFalse(blocked.Contains(o.Position), $"{o.Spec} nằm trên tường {o.Position}");
            }
            Assert.DoesNotThrow(() => new GameSession(model).Start());
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void Level_EachColorHasTwoFoodsPerFrog(string file)
        {
            var model = LevelMapper.ToModel(Load(file));
            var specs = model.Objects.Select(o => o.Spec).Concat(model.Wells.SelectMany(w => w.Queue))
                .Concat(model.Elevators.SelectMany(e => e.Wave).Select(o => o.Spec)).ToList();
            foreach (var color in specs.Select(s => s.Color).Distinct())
            {
                var frogs = specs.Count(s => s.Color == color && s.Kind == ObjectKind.Frog);
                var foods = specs.Count(s => s.Color == color && s.Kind == ObjectKind.Food);
                Assert.AreEqual(frogs * 2, foods, $"màu {color}");
            }
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void Level_IsSolvable(string file)
        {
            var session = new GameSession(LevelMapper.ToModel(Load(file)));
            var result = new LevelSolver(300_000).Solve(session);
            Assert.IsTrue(result.Solved, $"không giải được (duyệt {result.NodesVisited} nút, chạm trần: {result.HitLimit})");

            // Chạy lại lời giải trên ván thật để chắc chắn chuỗi chạm hợp lệ.
            session.Start();
            foreach (var tap in result.Taps)
                Assert.IsFalse(session.Tap(tap).OfType<TapRejected>().Any(), $"chạm {tap} bị từ chối");
            Assert.AreEqual(GameState.Won, session.State);
            TestContext.WriteLine($"{file}: {result.Taps.Count} chạm, {result.NodesVisited} nút");
        }
    }
}
