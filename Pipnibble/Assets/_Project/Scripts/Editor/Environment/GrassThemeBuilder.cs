using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Boards;

namespace WTF.Editor
{
    /// <summary>
    /// Bãi cỏ kiểu Block Jam 3D (bản thử): bờ bàn dùng shader cỏ loang, trang trí bằng hoa trắng và bụi cỏ lấy từ
    /// mesh gốc (dữ liệu ở Tools/blockjam-grass) thay cho lá sen. Menu WTF/Build/Grass Theme (bật) và (tắt).
    /// Material / mesh / prefab đã có thì giữ nguyên số chỉnh tay.
    /// </summary>
    public static class GrassThemeBuilder
    {
        private const string Feature = "Environment/Grass";
        private const string PondFeature = "Environment/Pond";
        private const string GameScene = AssetPaths.GameScene;

        [System.Serializable]
        private sealed class MeshData
        {
            public float[] v, n, c;
            public int[] tris;
        }

        [MenuItem("WTF/Build/Grass Theme (bật)")]
        public static void Enable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var bank = Bank();
            var flower = Plant("FlowerWhite", "SM_flower_white", Material("Flower", "WTF/Vertex Tint Unlit", m => { }), Quaternion.identity);
            var tuftMat = Material("GrassTuft", "WTF/Grass Tuft", m => { });
            var facing = Quaternion.Euler(0f, 180f, 0f); // như prefab grass_A gốc
            var tufts = new[] { Plant("GrassA", "SM_grass_A", tuftMat, facing), Plant("GrassB", "SM_grass_B", tuftMat, facing), Plant("GrassD", "SM_grass_D", tuftMat, facing) };

            var builder = Swap(Load(AssetPaths.Material(PondFeature, "PondWalls")), bank);
            var decorator = builder.GetComponent<BoardDecorator>();
            var so = new SerializedObject(decorator);
            var list = so.FindProperty("_decos");
            list.arraySize = 4;
            Set(list.GetArrayElementAtIndex(0), flower, 4f, new Vector2(0.5f, 0.75f), true);
            for (var i = 0; i < tufts.Length; i++) Set(list.GetArrayElementAtIndex(i + 1), tufts[i], 1.1f, new Vector2(0.65f, 0.9f), false);
            so.FindProperty("_maxCount").intValue = 30;
            so.FindProperty("_spacing").floatValue = 1.15f;
            so.FindProperty("_clearance").floatValue = 0.9f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(builder);
            Debug.Log("[WTF] Bật bãi cỏ Block Jam.");
        }

        [MenuItem("WTF/Build/Grass Theme (tắt)")]
        public static void Disable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var builder = Swap(Load(AssetPaths.Material(Feature, "GrassBank")), Load(AssetPaths.Material(PondFeature, "PondWalls")));
            var so = new SerializedObject(builder.GetComponent<BoardDecorator>());
            var list = so.FindProperty("_decos");
            list.arraySize = 2;
            Set(list.GetArrayElementAtIndex(0), AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.Prefab(PondFeature, "LilyPad")), 2f, new Vector2(0.8f, 1.2f), true);
            Set(list.GetArrayElementAtIndex(1), AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.Prefab(PondFeature, "Lotus")), 1f, new Vector2(0.5f, 0.65f), true);
            so.FindProperty("_maxCount").intValue = 26;
            so.FindProperty("_spacing").floatValue = 1.35f;
            so.FindProperty("_clearance").floatValue = 1.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(builder);
            Debug.Log("[WTF] Tắt bãi cỏ Block Jam (về lá sen).");
        }

        private static Material Load(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        private static BoardBuilder Swap(Material from, Material to)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != GameScene) EditorSceneManager.OpenScene(GameScene);
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r.sharedMaterial != from) continue;
                r.sharedMaterial = to;
                EditorUtility.SetDirty(r);
            }
            var builder = Object.FindObjectOfType<BoardBuilder>(true);
            var so = new SerializedObject(builder);
            var wall = so.FindProperty("_wallMaterial");
            if (wall.objectReferenceValue == from) wall.objectReferenceValue = to;
            so.ApplyModifiedPropertiesWithoutUndo();
            return builder;
        }

        private static void Save(BoardBuilder builder)
        {
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            EditorSceneManager.SaveScene(builder.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static Material Bank()
        {
            var texPath = AssetPaths.Texture("Environment/Grass", "GrassOverlay");
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (ti.sRGBTexture || ti.wrapMode != TextureWrapMode.Repeat)
            {
                ti.sRGBTexture = false; // dùng như mặt nạ xám
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.SaveAndReimport();
            }
            var path = AssetPaths.Material(Feature, "GrassBank");
            var m = Load(path);
            if (m != null) return m;
            m = new Material(Shader.Find("WTF/Grass Bank")) { name = "GrassBank" };
            m.SetTexture("_OverlayTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material Material(string name, string shader, System.Action<Material> setup)
        {
            var path = AssetPaths.Material(Feature, name);
            var m = Load(path);
            if (m != null) return m;
            m = new Material(Shader.Find(shader)) { name = name };
            setup(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static GameObject Plant(string name, string source, Material material, Quaternion rotation)
        {
            var path = AssetPaths.Prefab(Feature, name);
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.rotation = rotation;
            go.GetComponent<MeshFilter>().sharedMesh = Mesh(name, source);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Mesh Mesh(string name, string source)
        {
            var path = AssetPaths.Mesh(Feature, name);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            var file = Path.Combine(Application.dataPath, "../Tools/blockjam-grass/" + source + ".flat.json");
            var d = JsonUtility.FromJson<MeshData>(File.ReadAllText(file));
            var count = d.v.Length / 3;
            var verts = new Vector3[count];
            var colors = new Color32[count];
            for (var i = 0; i < count; i++)
            {
                verts[i] = new Vector3(d.v[i * 3], d.v[i * 3 + 1], d.v[i * 3 + 2]);
                colors[i] = new Color32((byte)d.c[i * 4], (byte)d.c[i * 4 + 1], (byte)d.c[i * 4 + 2], 255);
            }
            var mesh = new Mesh { name = name, vertices = verts, colors32 = colors, triangles = d.tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void Set(SerializedProperty p, GameObject prefab, float weight, Vector2 size, bool yaw)
        {
            p.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            p.FindPropertyRelative("weight").floatValue = weight;
            p.FindPropertyRelative("size").vector2Value = size;
            p.FindPropertyRelative("randomYaw").boolValue = yaw;
        }
    }
}
