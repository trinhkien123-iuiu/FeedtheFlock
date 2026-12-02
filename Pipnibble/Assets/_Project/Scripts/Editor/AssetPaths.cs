using System.IO;
using UnityEditor;
using UnityEngine;

namespace WTF.Editor
{
    /// <summary>
    /// Đường dẫn asset ở một chỗ duy nhất cho mọi công cụ editor. Dự án chia thư mục THEO LOẠI asset
    /// (Prefabs, Materials, Meshes, Textures, Sprites, Audio, Animations, …), bên trong chia tiếp theo tính năng
    /// (Board, Characters, Effects, Environment, Gameplay, Pot, UI…). Muốn dời thư mục thì chỉ sửa ở đây.
    /// </summary>
    internal static class AssetPaths
    {
        public const string Root = "Assets/_Project/";
        public const string Scenes = Root + "Scenes/";
        public const string Prefabs = Root + "Prefabs/";
        public const string Materials = Root + "Materials/";
        public const string Meshes = Root + "Meshes/";
        public const string Models = Root + "Models/";
        public const string Textures = Root + "Textures/";
        public const string Sprites = Root + "Sprites/";
        public const string Shaders = Root + "Shaders/";
        public const string Audio = Root + "Audio/";
        public const string Animations = Root + "Animations/";
        public const string Fonts = Root + "Fonts/";
        public const string Data = Root + "Data/";

        public const string GameScene = Scenes + "Game.unity";
        public const string HomeScene = Scenes + "Home.unity";
        public const string LoadingScene = Scenes + "Loading.unity";

        // prefab dùng chung
        public const string AudioPrefab = Prefabs + "System/Audio.prefab";
        public const string FrogPrefab = Prefabs + "Characters/Frog.prefab";
        public const string FoodPrefab = Prefabs + "Gameplay/Food.prefab";

        // dữ liệu
        public const string GameConfig = Data + "Config/GameConfig.asset";
        public const string LevelCatalog = Data + "Levels/LevelCatalog.asset";
        public const string NormalLevels = Data + "Levels/Normal";
        public const string SpecialLevels = Data + "Levels/Special";
        public const string LevelSource = Data + "Levels/Source";
        public const string EmoteSet = Data + "Emotes/EmoteSet.asset";

        // gom theo tính năng
        public const string UiSprites = Sprites + "UI/";
        public const string SpineAnimations = Animations + "Spine/";

        public static string Prefab(string feature, string name) => Make(Prefabs, feature, name, ".prefab");
        public static string Material(string feature, string name) => Make(Materials, feature, name, ".mat");
        public static string Mesh(string feature, string name) => Make(Meshes, feature, name, ".asset");
        public static string Texture(string feature, string name, string ext = ".png") => Make(Textures, feature, name, ext);
        public static string Sprite(string feature, string name, string ext = ".png") => Make(Sprites, feature, name, ext);
        public static string Clip(string feature, string name, string ext) => Make(Audio, feature, name, ext);

        /// <summary>Tìm clip âm thanh theo tên file (vd. "bgm-game.ogg") ở bất kỳ thư mục con nào của Assets/Audio.</summary>
        public static string FindAudio(string fileName)
        {
            var stem = Path.GetFileNameWithoutExtension(fileName);
            foreach (var guid in AssetDatabase.FindAssets(stem + " t:AudioClip", new[] { Audio.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileName(path), fileName, System.StringComparison.OrdinalIgnoreCase)) return path;
            }
            Debug.LogWarning("[WTF] Không thấy clip " + fileName + " trong " + Audio);
            return null;
        }

        /// <summary>Prefab giao diện nằm ở Prefabs/UI/{Screens, Popups, Widgets}; tên → thư mục con.</summary>
        public static string UiPrefab(string name)
        {
            string folder;
            switch (name)
            {
                case "FM_Home": case "FM_Loading": case "HudPanel": case "LoadingPanel": case "WinPanel": case "LosePanel":
                    folder = "UI/Screens"; break;
                case "FM_GameSettings": case "FM_Toast": case "SettingsPanel": case "FeaturePanel": case "TutorialPanel": case "HeartDialog":
                    folder = "UI/Popups"; break;
                default:
                    folder = "UI/Widgets"; break;
            }
            return Prefab(folder, name);
        }

        private static string Make(string type, string feature, string name, string ext)
        {
            var folder = type + feature;
            Ensure(folder);
            return folder + "/" + name + ext;
        }

        /// <summary>Tạo thư mục (và các cấp trên) nếu chưa có.</summary>
        public static string Ensure(string folder)
        {
            folder = folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return folder;
            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && parent != folder) Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            return folder;
        }
    }
}
