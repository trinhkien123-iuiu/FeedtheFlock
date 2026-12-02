using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Audio;
using WTF.Presentation.Pot;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Grinder FX: vụn khối + bụi văng ra ở cửa máy nghiền, tiếng rắc khi khối bị cắn, tiếng máy xay
    /// trong lúc nghiền. Prefab có sẵn thì giữ số chỉnh tay; "(dựng lại)" thì dựng đè.
    /// </summary>
    public static class GrinderFxBuilder
    {
        private static readonly string Path = AssetPaths.Prefab("Effects/Celebration", "GrindCrumbs");

        [MenuItem("WTF/Build/Grinder FX")]
        public static void Build() => Build(false);

        [MenuItem("WTF/Build/Grinder FX (dựng lại)")]
        public static void Rebuild() => Build(true);

        private static void Build(bool force)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (prefab == null || force) prefab = Crumbs();

            CelebrationBuilder.AddSound(SoundId.GrindCrunch, AssetPaths.Audio + "SFX/Grinder/GrindCrunch.ogg", 0.75f, new Vector2(0.9f, 1.1f), 0.12f);
            SetGrind(AssetPaths.Audio + "SFX/Grinder/GrindLoop.ogg");

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != AssetPaths.GameScene) scene = EditorSceneManager.OpenScene(AssetPaths.GameScene);
            var pot = Object.FindObjectOfType<PotView>(true);
            var so = new SerializedObject(pot);
            so.FindProperty("_grindCrumbs").objectReferenceValue = prefab.GetComponent<ParticleSystem>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng hiệu ứng máy nghiền.");
        }

        /// <summary>Tiếng máy xay thay cho tiếng "grinddd" gốc (quá nhỏ, gần như không nghe thấy).</summary>
        private static void SetGrind(string clip)
        {
            const string audio = AssetPaths.AudioPrefab;
            var root = PrefabUtility.LoadPrefabContents(audio);
            try
            {
                var so = new SerializedObject(root.GetComponent<SoundPlayer>());
                var list = so.FindProperty("_sounds");
                for (var i = 0; i < list.arraySize; i++)
                {
                    var e = list.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("id").intValue != (int)SoundId.Grind) continue;
                    e.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clip);
                    e.FindPropertyRelative("volume").floatValue = 0.55f;
                    e.FindPropertyRelative("pitch").vector2Value = new Vector2(0.95f, 1.1f);
                    e.FindPropertyRelative("minInterval").floatValue = 0.4f;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, audio);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static GameObject Crumbs()
        {
            var paper = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.Material("Effects/Celebration", "ConfettiParticle"));
            var cloud = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.Materials + "Effects/Particles/cloud_2x2_default_AB.mat");
            var root = new GameObject("GrindCrumbs");
            var ps = root.AddComponent<ParticleSystem>();
            Setup(ps, paper, 38f, new Vector2(2.2f, 4.2f), new Vector2(0.07f, 0.15f), new Vector2(0.35f, 0.6f), 1.4f, true);
            root.GetComponent<ParticleSystemRenderer>().sortingOrder = 5;
            // tắt vụn màu: gốc chỉ còn giữ nhịp cho bụi + nước
            var rootEmission = ps.emission;
            rootEmission.enabled = false;
            root.GetComponent<ParticleSystemRenderer>().enabled = false;

            var dust = new GameObject("Dust").AddComponent<ParticleSystem>();
            dust.transform.SetParent(root.transform, false);
            Setup(dust, cloud, 9f, new Vector2(0.6f, 1.4f), new Vector2(0.35f, 0.6f), new Vector2(0.4f, 0.7f), -0.05f, false);
            var dm = dust.main;
            dm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.55f), new Color(0.95f, 0.92f, 0.85f, 0.45f));
            dust.GetComponent<ParticleSystemRenderer>().sortingOrder = 4;

            // tia nước bắn tung toé: giọt kéo dài theo hướng bay, rơi nhanh + lớp sương mịn
            var drop = WaterMaterial();
            var water = new GameObject("WaterJet").AddComponent<ParticleSystem>();
            water.transform.SetParent(root.transform, false);
            Setup(water, drop, 26f, new Vector2(3f, 5.5f), new Vector2(0.04f, 0.07f), new Vector2(0.3f, 0.5f), 2.2f, false);
            var wm = water.main;
            wm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.15f, 0.55f, 1f, 0.95f), new Color(0.35f, 0.75f, 1f, 0.95f));
            var ws = water.shape;
            ws.angle = 48f;
            var wr = water.GetComponent<ParticleSystemRenderer>();
            wr.renderMode = ParticleSystemRenderMode.Stretch;
            wr.velocityScale = 0.035f;
            wr.lengthScale = 1.1f;
            wr.sortingOrder = 6;
            // nhịp phun phụt phụt theo vòng quay con lăn
            var we = water.emission;
            we.rateOverTime = 22f;
            we.SetBursts(new[] { new ParticleSystem.Burst(0f, 5, 7, 0.2f) });

            var mist = new GameObject("WaterMist").AddComponent<ParticleSystem>();
            mist.transform.SetParent(root.transform, false);
            Setup(mist, drop, 16f, new Vector2(1.2f, 2.6f), new Vector2(0.03f, 0.06f), new Vector2(0.4f, 0.7f), 0.6f, false);
            var mm = mist.main;
            mm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.65f, 1f, 0.75f), new Color(0.5f, 0.8f, 1f, 0.65f));
            var msh = mist.shape;
            msh.angle = 70f;
            mist.GetComponent<ParticleSystemRenderer>().sortingOrder = 6;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Giọt nước: hình tròn mềm, trộn alpha (không cộng sáng để không bị chói trên nền xanh).</summary>
        private static Material WaterMaterial()
        {
            var path = AssetPaths.Material("Effects/Celebration", "WaterDrop");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var src = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.Materials + "Effects/Particles/DustSparkel.mat");
            m = new Material(Shader.Find("Mobile/Particles/Alpha Blended")) { name = "WaterDrop" };
            if (src != null) m.mainTexture = src.mainTexture;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void Setup(ParticleSystem ps, Material mat, float rate, Vector2 speed, Vector2 size, Vector2 life, float gravity, bool spin)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            main.maxParticles = 120;
            if (spin) main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.18f;
            if (spin)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, spin ? AnimationCurve.Linear(0f, 1f, 1f, 0.5f) : AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.3f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
        }
    }
}
