using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WTF.Data.Config;
using WTF.Data.Levels;

namespace WTF.Editor
{
    /// <summary>
    /// Nhập level gốc (JSON, chỉ đọc trong _Original) thành LevelAsset trong _Game/Data/Levels.
    /// Chạy lại bao nhiêu lần cũng được: asset đã có thì ghi đè dữ liệu, giữ nguyên GUID.
    /// </summary>
    public static class LevelImporter
    {
        public const string SourceFolder = "Assets/_Original/WhatTheFlock/Levels";
        public const string TargetFolder = "Assets/_Game/Data/Levels";
        public const string CatalogPath = "Assets/_Game/Data/LevelCatalog.asset";
        public const string ConfigPath = "Assets/_Game/Data/GameConfig.asset";

        /// <summary>Chỉ lấy Level_001..: các file Level_01..09 (2 chữ số) là khung rỗng của bản gốc.</summary>
        public static IEnumerable<string> SourceFiles() =>
            Directory.GetFiles(SourceFolder, "Level_*.json")
                .Where(p => LevelFileName.IsMatch(Path.GetFileName(p)))
                .OrderBy(p => p)
                .Select(p => p.Replace('\\', '/'));

        // Mẫu "???" của Windows khớp cả tên ngắn hơn, nên lọc lại bằng regex.
        private static readonly System.Text.RegularExpressions.Regex LevelFileName =
            new System.Text.RegularExpressions.Regex(@"^Level_\d{3}\.json$");

        [MenuItem("WTF/Levels/Import All")]
        public static void ImportAll()
        {
            Directory.CreateDirectory(TargetFolder);
            var assets = new List<LevelAsset>();
            foreach (var file in SourceFiles())
            {
                var json = JsonUtility.FromJson<LevelJson>(File.ReadAllText(file));
                var name = Path.GetFileNameWithoutExtension(file);
                var path = $"{TargetFolder}/{name}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelAsset>();
                    asset.SetData(json);
                    AssetDatabase.CreateAsset(asset, path);
                }
                else
                {
                    asset.SetData(json);
                    EditorUtility.SetDirty(asset);
                }
                assets.Add(asset);
            }

            var catalog = LoadOrCreate<LevelCatalog>(CatalogPath);
            catalog.SetLevels(assets);
            EditorUtility.SetDirty(catalog);
            LoadOrCreate<GameConfig>(ConfigPath);

            AssetDatabase.SaveAssets();
            Debug.Log($"[WTF] Đã nhập {assets.Count} level vào {TargetFolder}");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }
    }
}
