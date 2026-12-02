using System;
using System.Collections.Generic;
using UnityEngine;
using WTF.App;

namespace WTF.Cheats
{
    /// <summary>Danh sách cheat: nhóm Level · Resources · Speed.</summary>
    public static class CheatRegistry
    {
        public const string GroupLevel = "Level";
        public const string GroupResources = "Resources";
        public const string GroupSpeed = "Speed";
        public static readonly string[] Groups = { GroupLevel, GroupResources, GroupSpeed };

#if UNITY_EDITOR || DEVELOPMENT_BUILD || WTF_CHEATS
        private static bool _paused, _confirmReset;
        private static float _speedBeforePause = 1f;

        public static List<CheatItem> Build(GameBootstrap game, CheatPerfOverlay overlay, CheatHost host)
        {
            var list = new List<CheatItem>();
            void Add(CheatItem i) => list.Add(i);
            CheatItem Btn(string g, string label, Action a) => new CheatItem { group = g, label = label, kind = CheatKind.Button, onClick = a };
            CheatItem Tgl(string g, string label, Func<bool> get, Action<bool> set) => new CheatItem { group = g, label = label, kind = CheatKind.Toggle, get = get, set = set };

            var progress = new ProgressStore();
            var lives = new LivesStore(game.Config);

            Add(new CheatItem
            {
                group = GroupLevel, label = "Go to level", kind = CheatKind.Stepper,
                initial = () => game.LevelIndex + 1, min = 1, max = Mathf.Max(1, game.LevelCount),
                go = n => game.LoadLevel(n - 1),
            });
            if (game.SpecialCount > 0)
                Add(new CheatItem
                {
                    group = GroupLevel, label = "Play special level", kind = CheatKind.Stepper,
                    initial = () => Mathf.Max(0, game.SpecialIndex) + 1, min = 1, max = game.SpecialCount,
                    go = n => game.LoadSpecial(n - 1),
                });
            Add(Btn(GroupLevel, "Restart level", () => { if (game.PlayingSpecial) game.LoadSpecial(game.SpecialIndex); else game.LoadLevel(game.LevelIndex); }));
            Add(Btn(GroupLevel, "Previous level", () => game.LoadLevel(Mathf.Max(0, game.LevelIndex - 1))));
            Add(Btn(GroupLevel, "Next level", () => game.LoadLevel(Mathf.Min(game.LevelCount - 1, game.LevelIndex + 1))));
            Add(Btn(GroupLevel, "WIN now", () => game.CheatEnd(true)));
            Add(Btn(GroupLevel, "LOSE now (revive / give up)", () => game.CheatEnd(false)));

            Add(Btn(GroupResources, "+1000 coins", () => progress.AddCoins(1000)));
            Add(Btn(GroupResources, "Coins = 0", () => progress.AddCoins(-progress.Coins)));
            Add(Btn(GroupResources, "Refill hearts", () => lives.Refill()));
            Add(Btn(GroupResources, "Unlimited hearts (1 hour)", () => lives.AddUnlimitedHours(1)));
            Add(new CheatItem
            {
                group = GroupResources, kind = CheatKind.Button,
                dynamicLabel = () => _confirmReset ? "TAP AGAIN: wipe save (level 1, coins reset)" : "Reset save data",
                onClick = () =>
                {
                    if (!_confirmReset) { _confirmReset = true; return; }
                    _confirmReset = false;
                    PlayerPrefs.DeleteAll();
                    PlayerPrefs.Save();
                    game.CheatSpeed = 1f;
                    SceneFlow.Go(SceneFlow.Game);
                },
            });

            foreach (var s in new[] { 0.5f, 1f, 2f, 4f })
            {
                var speed = s;
                Add(Btn(GroupSpeed, "Game speed x" + speed, () => game.CheatSpeed = speed));
            }
            Add(Tgl(GroupSpeed, "Pause", () => _paused, v =>
            {
                _paused = v;
                if (v) { _speedBeforePause = game.CheatSpeed > 0f ? game.CheatSpeed : 1f; game.CheatSpeed = 0f; }
                else game.CheatSpeed = _speedBeforePause;
            }));
            Add(Tgl(GroupSpeed, "Auto-play", () => host.AutoPlay, v => host.AutoPlay = v));
            Add(Tgl(GroupSpeed, "FPS overlay", () => overlay != null && overlay.Visible, v => { if (overlay != null) overlay.Visible = v; }));
            return list;
        }
#endif
    }
}
