using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WTF.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Thay hình HUD trong màn chơi (nhãn level + nút Settings) bằng sprite lấy từ Block Jam 3D:
    /// nhãn kem (màn thường), nhãn đỏ (màn đặc biệt), nút tròn trắng + bánh răng. Chạy lại được.
    /// </summary>
    internal static class HudSkinBuilder
    {
        private const string HudPath = AssetPaths.Prefabs + "UI/Screens/HudPanel.prefab";
        private const string Dir = AssetPaths.Sprites + "UI/Hud/";

        [MenuItem("WTF/UI/Skin HUD (Block Jam)")]
        public static void Build()
        {
            Import("BJ_label_level", new Vector4(44f, 40f, 44f, 36f));
            Import("BJ_label_level_special", Vector4.zero);
            Import("BJ_settings_bg", Vector4.zero);
            Import("BJ_icon_gear", Vector4.zero);

            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var level = root.transform.Find("LvlIndexBG");
                var back = level.GetComponent<Image>();
                back.sprite = Load("BJ_label_level");
                back.type = Image.Type.Sliced;
                back.color = Color.white;
                var rect = (RectTransform)level;
                rect.sizeDelta = new Vector2(170f, 88f);
                rect.anchoredPosition = new Vector2(112f, -104f);

                var text = level.Find("LevelIndexText").GetComponent<TMP_Text>();
                text.fontSharedMaterial = NoOutlineMaterial(text.fontSharedMaterial);
                text.color = new Color(0.2f, 0.14f, 0.38f);
                text.fontSize = 40f;
                text.alignment = TextAlignmentOptions.Center;
                ((RectTransform)text.transform).anchoredPosition = new Vector2(0f, 4f);

                var settings = root.transform.Find("SettingsButtonBG");
                var settingsBack = settings.GetComponent<Image>();
                settingsBack.sprite = Load("BJ_settings_bg");
                settingsBack.type = Image.Type.Simple;
                settingsBack.preserveAspect = true;
                settingsBack.color = Color.white;
                var srect = (RectTransform)settings;
                srect.sizeDelta = new Vector2(92f, 94f);
                srect.anchoredPosition = new Vector2(-66f, -104f);
                var icon = settings.Find("SettingsIcon").GetComponent<Image>();
                icon.sprite = Load("BJ_icon_gear");
                icon.preserveAspect = true;
                ((RectTransform)icon.transform).sizeDelta = new Vector2(54f, 54f);

                var so = new SerializedObject(root.GetComponent<HudView>());
                so.FindProperty("_specialBack").objectReferenceValue = Load("BJ_label_level_special");
                so.FindProperty("_normalTextColor").colorValue = new Color(0.2f, 0.14f, 0.38f);
                so.FindProperty("_specialTextColor").colorValue = Color.white;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] HudSkinBuilder: xong");
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");

        private static void Import(string name, Vector4 border)
        {
            var path = Dir + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.spritePixelsPerUnit = 100f;
            imp.spriteBorder = border;
            imp.SaveAndReimport();
        }

        /// <summary>Chữ level trên nền kem: bỏ viền để chữ tối đọc rõ (vật liệu riêng, lưu thành asset).</summary>
        private static Material NoOutlineMaterial(Material source)
        {
            const string dir = AssetPaths.Materials + "UI";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(AssetPaths.Materials.TrimEnd('/'), "UI");
            var path = dir + "/HudLevelText.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(source);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.shader != source.shader) mat.shader = source.shader;
            mat.CopyPropertiesFromMaterial(source);
            mat.SetFloat("_OutlineWidth", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
