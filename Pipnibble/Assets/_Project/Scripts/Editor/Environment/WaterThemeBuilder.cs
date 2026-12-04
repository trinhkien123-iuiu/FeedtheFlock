using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Boards;

namespace WTF.Editor
{
    /// <summary>
    /// BẢN THỬ mặt nước (asset ShipJam) đặt trên theme Ao sen: đáy nước mới lay động nhẹ, khối và ếch có vòng bọt,
    /// di chuyển thì rẽ nước. Menu WTF/Build/Water Theme (bật) và (tắt). Vệt nước dựng lại theo thông số prefab gốc
    /// Effect_ShipWaves (3 hệ hạt, sinh theo quãng đường). Asset / prefab đã có thì giữ nguyên số chỉnh tay.
    /// </summary>
    public static class WaterThemeBuilder
    {
        private const string Feature = "Environment/Water";
        private static readonly string PondGround = AssetPaths.Material("Environment/Pond", "PondGround");
        private const string GameScene = AssetPaths.GameScene;
        private static readonly string[] Floaters = { AssetPaths.FoodPrefab, AssetPaths.FrogPrefab };

        [MenuItem("WTF/Build/Water Theme (bật)")]
        public static void Enable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var water = Import(AssetPaths.Texture(Feature, "WaterBg"), false, TextureWrapMode.Mirror);
            var splash = Import(AssetPaths.Texture(Feature, "Splash3x3"), false, TextureWrapMode.Clamp);
            Import(AssetPaths.Sprite(Feature, "FoamRing"), true, TextureWrapMode.Clamp);

            var ground = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.Material(Feature, "WaterGround"));
            if (ground == null)
            {
                ground = new Material(AssetDatabase.LoadAssetAtPath<Material>(PondGround)) { name = "WaterGround" };
                ground.SetTexture("_BaseMap", water);
                ground.SetTextureScale("_BaseMap", new Vector2(1.57f, 1.47f)); // ô vân nước ≈ một ô bàn
                ground.SetTextureOffset("_BaseMap", new Vector2(-0.28f, 0f));
                AssetDatabase.CreateAsset(ground, AssetPaths.Material(Feature, "WaterGround"));
            }

            var wake = WakePrefab(splash);
            var ring = RingPrefab();
            foreach (var path in Floaters)
                Edit(path, root =>
                {
                    var source = root.GetComponent<WakeSource>();
                    var added = source == null;
                    if (added) source = root.AddComponent<WakeSource>();
                    var so = new SerializedObject(source);
                    if (added)
                    {
                        so.FindProperty("_wake").objectReferenceValue = wake.GetComponent<ParticleSystem>();
                        so.FindProperty("_ring").objectReferenceValue = path == AssetPaths.FoodPrefab ? null : ring;
                        so.FindProperty("_wakeScale").floatValue = 1.25f;
                        so.FindProperty("_zone").vector2Value = new Vector2(-3f, 13.45f); // z > 13.45 là dốc lên băng chuyền
                    }
                    var dust = so.FindProperty("_dryOnly");
                    if (dust.arraySize == 0)
                        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                        {
                            if (ps.name != "FoodDust") continue;
                            dust.arraySize = 1;
                            dust.GetArrayElementAtIndex(0).objectReferenceValue = ps;
                        }
                    so.ApplyModifiedPropertiesWithoutUndo();
                });
            SwapGround(PondGround, ground, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Bật bản thử mặt nước.");
        }

        [MenuItem("WTF/Build/Water Theme (tắt)")]
        public static void Disable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            foreach (var path in Floaters)
                Edit(path, root => { var s = root.GetComponent<WakeSource>(); if (s != null) Object.DestroyImmediate(s, true); });
            SwapGround(AssetPaths.Material(Feature, "WaterGround"), AssetDatabase.LoadAssetAtPath<Material>(PondGround), false);
            Debug.Log("[WTF] Tắt bản thử mặt nước (về theme Ao sen).");
        }

        private static void SwapGround(string fromPath, Material to, bool drift)
        {
            var from = AssetDatabase.LoadAssetAtPath<Material>(fromPath);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != GameScene) scene = EditorSceneManager.OpenScene(GameScene);
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (r.sharedMaterial != from && r.sharedMaterial != to) continue;
                r.sharedMaterial = to;
                var d = r.GetComponent<WaterDrift>();
                if (drift && d == null) r.gameObject.AddComponent<WaterDrift>();
                if (!drift && d != null) Object.DestroyImmediate(d);
                EditorUtility.SetDirty(r);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Texture2D Import(string path, bool sprite, TextureWrapMode wrap)
        {
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 128f;
                ti.alphaIsTransparency = true;
            }
            ti.wrapMode = wrap;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject RingPrefab()
        {
            var path = AssetPaths.Prefab(Feature, "FoamRing");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject("FoamRing", typeof(SpriteRenderer));
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = go.GetComponent<SpriteRenderer>();
            r.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetPaths.Sprite(Feature, "FoamRing"));
            r.color = new Color(1f, 1f, 1f, 0.55f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ vệt rẽ nước (thông số Effect_ShipWaves)
        private static GameObject WakePrefab(Texture2D splash)
        {
            var path = AssetPaths.Prefab(Feature, "WakeTrail");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var mat = new Material(Shader.Find("Mobile/Particles/Additive")) { name = "WakeSplash", mainTexture = splash };
            AssetDatabase.CreateAsset(mat, AssetPaths.Material(Feature, "WakeSplash"));

            var root = new GameObject("WakeTrail");
            Layer(root, mat, new Settings
            {
                Lifetime = new Vector2(0.7f, 1f), Speed = new Vector2(0.05f, 0.15f), Size = new Vector2(0.65f, 0.65f),
                PerUnit = 6f, Radius = 0.35f, Grow = 0.37f, PeakAt = 0.5f, Flat = true,
            });
            Layer(Child(root, "waves02"), mat, new Settings
            {
                Lifetime = new Vector2(0.7f, 1f), Speed = new Vector2(0.05f, 0.15f), Size = new Vector2(0.65f, 0.65f),
                PerUnit = 6f, Radius = 0.35f, Grow = 0.37f, PeakAt = 0.5f, Flat = true, ShapeYaw = 180f,
            });
            Layer(Child(root, "trail"), mat, new Settings
            {
                Lifetime = new Vector2(0.8f, 1f), Speed = new Vector2(0.4f, 0.5f), Size = new Vector2(0.35f, 0.5f),
                PerUnit = 4f, Radius = 0.33f, Grow = 0.05f, PeakAt = 0.11f, Flat = false, Order = 1,
            });
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private struct Settings
        {
            public Vector2 Lifetime, Speed, Size;
            public float PerUnit, Radius, Grow, PeakAt, ShapeYaw;
            public bool Flat;
            public int Order;
        }

        private static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static ParticleSystem Layer(GameObject go, Material mat, Settings s)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 2f;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.Lifetime.x, s.Lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(s.Speed.x, s.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(s.Size.x, s.Size.y);
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = 0f;                       // chỉ rẽ nước khi di chuyển
            emission.rateOverDistance = s.PerUnit;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = s.Radius;
            shape.rotation = new Vector3(90f, s.ShapeYaw, 0f); // vòng tròn nằm trên mặt nước

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, s.Grow, 1f, 1f));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, s.PeakAt), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 3;
            sheet.numTilesY = 3;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = s.Order;
            if (s.Flat) renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard; // sóng nằm trên mặt nước
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;                    // tia nước dựng theo hướng bắn
                renderer.alignment = ParticleSystemRenderSpace.Velocity;
            }
            return ps;
        }

        private static void Edit(string path, System.Action<GameObject> change)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
