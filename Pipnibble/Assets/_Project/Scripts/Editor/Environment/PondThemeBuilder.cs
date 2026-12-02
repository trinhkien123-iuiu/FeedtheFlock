using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Boards;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Pond Theme: theme "Ao sen" cho màn chơi — tường cỏ xanh, đáy nước, nồi ngả xanh, lá sen + hoa sen trên tường.
    /// Material / prefab nằm ở Art/Theme/Pond (đã có thì giữ nguyên số chỉnh tay). Chỉ thay material GỐC trong scene Game,
    /// không đụng tới asset gốc.
    /// </summary>
    public static class PondThemeBuilder
    {
        private const string Feature = "Environment/Pond";
        private const string GameScene = AssetPaths.GameScene;

        private static readonly Color Grass = new Color(0.34f, 0.64f, 0.33f);

        [MenuItem("WTF/Build/Pond Theme")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước khi dựng theme."); return; }
            var water = Texture(AssetPaths.Texture(Feature, "PondWater"), false);
            Texture(AssetPaths.Sprite(Feature, "LilyPad"), true);
            Texture(AssetPaths.Sprite(Feature, "Lotus"), true);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != GameScene) scene = EditorSceneManager.OpenScene(GameScene);
            var builder = Object.FindObjectOfType<BoardBuilder>(true);

            Material walls = null;
            var swapped = 0;
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var source = r.sharedMaterial;
                if (source == null) continue;
                var themed = Themed(source, water);
                if (themed == null) continue;
                r.sharedMaterial = themed;
                EditorUtility.SetDirty(r);
                swapped++;
            }

            var so = new SerializedObject(builder);
            var wallProp = so.FindProperty("_wallMaterial");
            var current = wallProp.objectReferenceValue as Material;
            walls = current != null ? Themed(current, water) : null;
            if (walls != null) wallProp.objectReferenceValue = walls;

            var decorator = builder.GetComponent<BoardDecorator>();
            if (decorator == null)
            {
                decorator = builder.gameObject.AddComponent<BoardDecorator>();
                var d = new SerializedObject(decorator);
                d.FindProperty("_layout").objectReferenceValue = Object.FindObjectOfType<BoardLayout>(true);
                var list = d.FindProperty("_decos");
                list.arraySize = 2;
                SetDeco(list.GetArrayElementAtIndex(0), Sprite("LilyPad"), 2f, new Vector2(0.8f, 1.2f));
                SetDeco(list.GetArrayElementAtIndex(1), Sprite("Lotus"), 1f, new Vector2(0.5f, 0.65f));
                d.ApplyModifiedPropertiesWithoutUndo();
            }
            so.FindProperty("_decorator").objectReferenceValue = decorator;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WTF] Theme Ao sen: đổi {swapped} renderer trong scene Game.");
        }

        /// <summary>Bản "ao sen" của một material gốc; không thuộc nhóm đổi màu → null.</summary>
        private static Material Themed(Material source, Texture2D water)
        {
            switch (source.name)
            {
                case "Walls": return Copy("PondWalls", source, m => m.SetColor("_BaseColor", Grass));
                case "BirdSlot": return Copy("PondSeat", source, m => m.SetColor("_BaseColor", Grass * 0.8f));
                case "Toy": return Copy("PondPot", source, m => m.SetColor("_BaseColor", new Color(0.45f, 0.72f, 0.62f)));
                case "Ground":
                    return Copy("PondGround", source, m =>
                    {
                        m.SetColor("_BaseColor", Color.white);
                        m.SetTexture("_BaseMap", water);
                        m.SetTextureScale("_BaseMap", new Vector2(4f, 3.4f));
                    });
                default: return null;
            }
        }

        private static Material Copy(string name, Material source, System.Action<Material> change)
        {
            var path = AssetPaths.Material(Feature, name);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(source) { name = name };
            change(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Texture2D Texture(string path, bool sprite)
        {
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            var changed = false;
            if (sprite && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 256f; // ảnh 256 px = 1 đơn vị
                ti.alphaIsTransparency = true;
                changed = true;
            }
            if (!sprite && ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (changed) ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Prefab hoạ tiết: sprite nằm ngửa trên mặt bàn.</summary>
        private static GameObject Sprite(string name)
        {
            var path = AssetPaths.Prefab(Feature, name);
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetPaths.Sprite(Feature, name));
            go.GetComponent<SpriteRenderer>().sortingOrder = 1;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void SetDeco(SerializedProperty p, GameObject prefab, float weight, Vector2 size)
        {
            p.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            p.FindPropertyRelative("weight").floatValue = weight;
            p.FindPropertyRelative("size").vector2Value = size;
            p.FindPropertyRelative("randomYaw").boolValue = true;
        }
    }
}
