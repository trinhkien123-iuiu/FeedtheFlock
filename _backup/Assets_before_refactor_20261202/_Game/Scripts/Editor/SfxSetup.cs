using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.App;
using WTF.Presentation.Audio;

namespace WTF.Editor
{
    /// <summary>
    /// Bảng âm thanh theme ếch: gán clip cho SoundPlayer (prefab Audio) và nhạc nền cho scene Home / Game.
    /// Clip lấy từ bản rip FrogMatch (ếch, UI, nhạc) và Feed The Flock (khối, máy nghiền, hạt).
    /// Chạy lại sẽ ghi đè bảng clip; chỉ muốn đổi một âm thì sửa thẳng trên prefab Audio trong Inspector.
    /// </summary>
    public static class SfxSetup
    {
        private const string Frog = "Assets/_Original/FrogMatch/RipResources/sound/";
        private const string Flock = "Assets/_Original/FeedTheFlock/AudioClip/";
        private const string Wtf = "Assets/_Original/WhatTheFlock/AudioClip/";
        private const string AudioPrefab = "Assets/_Game/Prefabs/Audio.prefab";
        private const string SceneDir = "Assets/_Game/Scenes/";

        private struct Row
        {
            public SoundId Id;
            public string Path;
            public float Volume, PitchMin, PitchMax, MinInterval;
        }

        private static Row R(SoundId id, string path, float volume = 1f, float pitchMin = 1f, float pitchMax = 1f, float minInterval = 0f) =>
            new Row { Id = id, Path = path, Volume = volume, PitchMin = pitchMin, PitchMax = pitchMax, MinInterval = minInterval };

        private static Row[] Table() => new[]
        {
            // ếch
            R(SoundId.FrogTap, Frog + "sound-canmove.wav", 0.9f, 0.95f, 1.08f),
            R(SoundId.FrogLand, Frog + "sound-onpark.wav", 0.45f, 0.95f, 1.1f, 0.12f),
            R(SoundId.FrogJump, Flock + "Houpp2.ogg", 0.8f, 0.9f, 1.15f, 0.08f),
            R(SoundId.Bite, Flock + "SFX_Pop_Mouth_Med_1.ogg", 0.85f, 0.85f, 1.15f, 0.06f),
            R(SoundId.FrogFull, Frog + "sound-elimination.wav", 0.7f),
            // khối thức ăn, máy nghiền, hạt
            R(SoundId.FoodTap, Flock + "SFX_Player_Collect_Boxy_1.ogg", 0.9f, 0.95f, 1.08f),
            R(SoundId.Grind, Flock + "grinddd.ogg", 0.55f, 0.85f, 1.15f),
            R(SoundId.SeedSpray, Flock + "SFX_Rattle_Plastic_Soft_1.ogg", 0.5f, 0.95f, 1.1f, 0.2f),
            R(SoundId.SeedLand, Flock + "drop.ogg", 0.35f, 0.85f, 1.3f, 0.05f),
            R(SoundId.Spawn, Flock + "bagDrop.ogg", 0.8f, 0.9f, 1.1f),
            R(SoundId.Crack, Wtf + "SFX_Match_Boxy_3.ogg", 0.85f, 0.95f, 1.05f, 0.06f),
            R(SoundId.Bump, Flock + "SFX_Pop_Mouth_Low_1.ogg", 0.9f, 0.85f, 1.15f, 0.15f),
            R(SoundId.Elevator, Flock + "PadlockOpensound.ogg", 0.7f, 0.95f, 1.05f, 0.1f),
            R(SoundId.PadSink, "Assets/_Game/Art/Theme/Water/PadSink.wav", 0.6f, 1f, 1f, 0.08f),
            R(SoundId.MagicPop, "Assets/_Game/Audio/Celebrate/MagicPop.wav", 0.85f, 0.95f, 1.1f, 0.1f),
            R(SoundId.CoinBurst, "Assets/_Game/Audio/Celebrate/CoinBurst.wav", 0.8f, 0.97f, 1.05f, 0.2f),
            R(SoundId.CoinClink, "Assets/_Game/Audio/Celebrate/CoinClink.ogg", 0.55f, 0.85f, 1.3f, 0.045f),
            R(SoundId.Wink, "Assets/_Game/Audio/Celebrate/Wink.wav", 0.7f, 1f, 1.1f, 0.1f),
            // UI, kết quả
            R(SoundId.Click, Frog + "sound-uibutton.wav"),
            R(SoundId.Rejected, Frog + "sound-cannotmove.wav", 0.9f, 0.95f, 1.05f, 0.1f),
            R(SoundId.Pop, Wtf + "SFX_Player_Collect_Pop_1.ogg"),
            R(SoundId.PanelAppear, Wtf + "SFX_UI_Appear_2.ogg", 0.8f),
            R(SoundId.Finish, Frog + "bgm-success.ogg", 0.65f),
            R(SoundId.Confetti, Flock + "SFX_Confetti_Explosion_1.ogg", 1f),
            R(SoundId.Firework, Wtf + "Firework.ogg", 1f, 0.9f, 1.15f, 0.1f),
            R(SoundId.Lose, Frog + "bgm-faild.ogg", 0.8f),
            R(SoundId.ShopBuy, Frog + "sound-shopbuy.wav", 0.8f),
        };

        [MenuItem("WTF/Build/Assign SFX")]
        public static void Assign()
        {
            var root = PrefabUtility.LoadPrefabContents(AudioPrefab);
            try
            {
                var so = new SerializedObject(root.GetComponent<SoundPlayer>());
                var list = so.FindProperty("_sounds");
                var rows = Table();
                list.arraySize = rows.Length;
                for (var i = 0; i < rows.Length; i++)
                {
                    var row = rows[i];
                    var clip = Load(row.Path);
                    var e = list.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("id").intValue = (int)row.Id;
                    e.FindPropertyRelative("clip").objectReferenceValue = clip;
                    e.FindPropertyRelative("volume").floatValue = row.Volume;
                    e.FindPropertyRelative("pitch").vector2Value = new Vector2(row.PitchMin, row.PitchMax);
                    e.FindPropertyRelative("loop").boolValue = false;
                    e.FindPropertyRelative("minInterval").floatValue = row.MinInterval;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, AudioPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            EditorSceneManager.SaveOpenScenes();
            Music<HomeBootstrap>(SceneFlow.Home, Stream(Frog + "bgm-lobby.ogg"));
            Music<GameBootstrap>(SceneFlow.Game, Stream(Frog + "bgm-game.ogg"));
            Debug.Log("[WTF] Đã gán âm thanh theme ếch và nhạc nền.");
        }

        private static AudioClip Load(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning("[WTF] Thiếu clip " + path);
            return clip;
        }

        /// <summary>Nhạc nền dài: nạp kiểu streaming cho nhẹ bộ nhớ.</summary>
        private static AudioClip Stream(string path)
        {
            if (AssetImporter.GetAtPath(path) is AudioImporter imp)
            {
                var s = imp.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.Streaming)
                {
                    s.loadType = AudioClipLoadType.Streaming;
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
            return Load(path);
        }

        private static void Music<T>(string sceneName, AudioClip clip) where T : MonoBehaviour
        {
            var scene = EditorSceneManager.OpenScene(SceneDir + sceneName + ".unity");
            var go = GameObject.Find("Music");
            if (go == null) go = new GameObject("Music", typeof(AudioSource), typeof(MusicPlayer));
            var music = new SerializedObject(go.GetComponent<MusicPlayer>());
            music.FindProperty("_clip").objectReferenceValue = clip;
            music.ApplyModifiedPropertiesWithoutUndo();
            var boot = new SerializedObject(Object.FindObjectOfType<T>());
            boot.FindProperty("_music").objectReferenceValue = go.GetComponent<MusicPlayer>();
            boot.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
