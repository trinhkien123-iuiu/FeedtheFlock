using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Audio;
using WTF.Presentation.Flow;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Celebration: vương miện, đồng xu, hiệu ứng nổ phép / pháo hoa xu, âm thanh và object
    /// FrogCelebration trong scene Game. Asset ở Art/Celebrate (đã có thì giữ nguyên số chỉnh tay).
    /// </summary>
    public static class CelebrationBuilder
    {
        private const string Dir = "Assets/_Game/Art/Celebrate/";
        private const string AudioPath = "Assets/_Game/Prefabs/Audio.prefab";
        private const string SoundDir = "Assets/_Game/Audio/Celebrate/";
        private const string GameScene = "Assets/_Game/Scenes/Game.unity";
        private const string Rip = "Assets/_Original/WhatTheFlock/Material/";
        private const int Order = 10; // trên bàn chơi, dưới bảng kết quả (15)

        private static bool _rebuildFx;

        /// <summary>Dựng đè các cụm hạt theo số trong code (mất phần chỉnh tay trên prefab hạt).</summary>
        [MenuItem("WTF/Build/Celebration (dựng lại hiệu ứng)")]
        public static void RebuildEffects()
        {
            _rebuildFx = true;
            try { Build(); }
            finally { _rebuildFx = false; }
        }

        [MenuItem("WTF/Build/Celebration")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Celebrate")) AssetDatabase.CreateFolder("Assets/_Game/Art", "Celebrate");

            var crown = Crown();
            var coin = Coin();
            var square = Square();
            var star = ParticleMaterial("StarParticle", "Mobile/Particles/Alpha Blended",
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/IconMeme/Sliced/star.png"));
            var confetti = ParticleMaterial("ConfettiParticle", "Mobile/Particles/Alpha Blended", square);
            var ringMat = ParticleMaterial("RingParticle", "Mobile/Particles/Additive",
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Theme/Water/FoamRing.png"));
            var dot = ParticleMaterial("DotParticle", "Mobile/Particles/Additive",
                AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Rip + "glow1_ADD.mat");
            if (glow == null) glow = dot;

            var magic = Prefab("MagicBurst", root =>
            {
                Flash(root, "Flash", glow, new Color(0.85f, 0.55f, 1f, 1f), 11f, 0.5f);
                Flash(root, "Ring", ringMat, new Color(0.75f, 0.95f, 1f, 1f), 12f, 0.6f, true);
                Burst(root, "Stars", star, 34, new Vector2(10f, 20f), new Vector2(0.55f, 1.15f), new Vector2(0.8f, 1.35f), 0.25f,
                    Colors(new Color(1f, 0.88f, 0.25f), new Color(1f, 0.5f, 0.85f), new Color(0.45f, 0.9f, 1f)), true);
                Burst(root, "Sparkles", dot, 90, new Vector2(6f, 22f), new Vector2(0.18f, 0.55f), new Vector2(0.55f, 1.1f), 0.1f,
                    Colors(Color.white, new Color(0.9f, 0.7f, 1f), new Color(0.6f, 0.95f, 1f)), false);
                Confetti(root, confetti, 190);
                Satellites(root, dot, new[] { new Color(1f, 0.45f, 0.85f), new Color(0.4f, 0.9f, 1f), new Color(0.7f, 1f, 0.45f), new Color(1f, 0.85f, 0.3f) });
            });
            var coinBurst = Prefab("CoinBurst", root =>
            {
                Flash(root, "Flash", glow, new Color(1f, 0.85f, 0.3f, 1f), 12f, 0.55f);
                Flash(root, "Ring", ringMat, new Color(1f, 0.8f, 0.25f, 1f), 13f, 0.6f, true);
                Burst(root, "Stars", star, 28, new Vector2(10f, 19f), new Vector2(0.5f, 1f), new Vector2(0.8f, 1.35f), 0.35f,
                    Colors(new Color(1f, 0.86f, 0.2f), new Color(1f, 0.95f, 0.6f), new Color(1f, 0.65f, 0.1f)), true);
                var rays = Burst(root, "Fireworks", dot, 90, new Vector2(15f, 26f), new Vector2(0.18f, 0.34f), new Vector2(0.55f, 1.05f), 0.5f,
                    Colors(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.95f, 0.55f), new Color(1f, 0.55f, 0.1f)), false);
                var r = rays.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 2.5f;
                r.velocityScale = 0.06f;
                Burst(root, "Sparkles", dot, 60, new Vector2(3f, 14f), new Vector2(0.15f, 0.45f), new Vector2(0.7f, 1.5f), 0.2f,
                    Colors(Color.white, new Color(1f, 0.9f, 0.45f), new Color(1f, 0.75f, 0.2f)), false);
                Satellites(root, dot, new[] { new Color(1f, 0.82f, 0.2f), new Color(1f, 0.55f, 0.15f), new Color(1f, 0.95f, 0.6f), new Color(1f, 0.7f, 0.1f) });
            });
            var splash = Prefab("CoinSplash", root =>
                Burst(root, "Drops", dot, 7, new Vector2(0.8f, 1.8f), new Vector2(0.1f, 0.2f), new Vector2(0.25f, 0.45f), 0.8f,
                    Colors(Color.white, new Color(0.75f, 0.95f, 1f), Color.white), false, true));
            var sparkle = Prefab("CoinSparkle", root =>
                Burst(root, "Glint", star, 4, new Vector2(0.5f, 1.4f), new Vector2(0.12f, 0.24f), new Vector2(0.25f, 0.4f), 0f,
                    Colors(new Color(1f, 0.92f, 0.45f), Color.white, new Color(1f, 0.8f, 0.2f)), true));
            var ripple = Ripple();

            AddSound(SoundId.MagicPop, "MagicPop.wav", 0.85f, new Vector2(0.95f, 1.1f), 0.1f);
            AddSound(SoundId.CoinBurst, "CoinBurst.wav", 0.8f, new Vector2(0.97f, 1.05f), 0.2f);
            AddSound(SoundId.CoinClink, "CoinClink.ogg", 0.55f, new Vector2(0.85f, 1.3f), 0.045f);
            AddSound(SoundId.Wink, "Wink.wav", 0.7f, new Vector2(1f, 1.1f), 0.1f);

            Wire(crown, coin, magic, coinBurst, splash, sparkle, ripple);
            WireLooks(CelebrationFaces.Build());
            WireBursts(new[] { magic }.Concat(CelebrationBursts.Build(Prefab, star, confetti, dot, ringMat, glow)).ToArray());
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng tiết mục ếch no và ếch vương miện.");
        }

        private static void Wire(GameObject crown, GameObject coin, GameObject magic, GameObject coinBurst, GameObject splash, GameObject sparkle, GameObject ripple)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != GameScene) EditorSceneManager.OpenScene(GameScene);
            var player = Object.FindObjectOfType<EventPlayer>(true);
            var celebration = Object.FindObjectOfType<FrogCelebration>(true);
            if (celebration == null)
            {
                var go = new GameObject("FrogCelebration");
                go.transform.SetParent(player.transform.parent, false);
                celebration = go.AddComponent<FrogCelebration>();
            }
            var so = new SerializedObject(celebration);
            Assign(so, "_camera", Camera.main);
            Assign(so, "_sound", Object.FindObjectOfType<SoundPlayer>(true));
            Assign(so, "_magicBurst", magic);
            Assign(so, "_coinBurst", coinBurst);
            Assign(so, "_coin", coin.transform);
            Assign(so, "_ripple", ripple.GetComponent<SpriteRenderer>());
            Assign(so, "_splash", splash);
            Assign(so, "_sparkle", sparkle);
            so.ApplyModifiedPropertiesWithoutUndo();

            var po = new SerializedObject(player);
            Assign(po, "_celebration", celebration);
            Assign(po, "_crownPrefab", crown);
            po.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
        }

        private static void WireLooks(FrogCelebration.Look[] looks)
        {
            var celebration = Object.FindObjectOfType<FrogCelebration>(true);
            var so = new SerializedObject(celebration);
            var list = so.FindProperty("_looks");
            if (list.arraySize > 0) return; // đã chỉnh tay thì giữ
            list.arraySize = looks.Length;
            for (var i = 0; i < looks.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = looks[i].name;
                e.FindPropertyRelative("move").intValue = (int)looks[i].move;
                e.FindPropertyRelative("overlay").objectReferenceValue = looks[i].overlay;
                e.FindPropertyRelative("closeLeft").boolValue = looks[i].closeLeft;
                e.FindPropertyRelative("closeRight").boolValue = looks[i].closeRight;
                e.FindPropertyRelative("hideEyes").boolValue = looks[i].hideEyes;
                e.FindPropertyRelative("hideMouth").boolValue = looks[i].hideMouth;
                e.FindPropertyRelative("hideLidLines").boolValue = looks[i].hideLidLines;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Update();
            var pose = so.FindProperty("_poseTime");
            pose.floatValue = 0.85f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(celebration.gameObject.scene);
            EditorSceneManager.SaveScene(celebration.gameObject.scene);
        }

        private static void WireBursts(GameObject[] bursts)
        {
            var celebration = Object.FindObjectOfType<FrogCelebration>(true);
            var so = new SerializedObject(celebration);
            var list = so.FindProperty("_bursts");
            if (list.arraySize > 0) return; // đã chỉnh tay thì giữ
            list.arraySize = bursts.Length;
            for (var i = 0; i < bursts.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = bursts[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(celebration.gameObject.scene);
            EditorSceneManager.SaveScene(celebration.gameObject.scene);
        }

        private static void Assign(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        internal static void AddSound(SoundId id, string clip, float volume, Vector2 pitch, float minInterval)
        {
            var root = PrefabUtility.LoadPrefabContents(AudioPath);
            try
            {
                var so = new SerializedObject(root.GetComponent<SoundPlayer>());
                var list = so.FindProperty("_sounds");
                for (var i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == (int)id) return;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("id").intValue = (int)id;
                e.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clip.StartsWith("Assets/") ? clip : SoundDir + clip);
                e.FindPropertyRelative("volume").floatValue = volume;
                e.FindPropertyRelative("pitch").vector2Value = pitch;
                e.FindPropertyRelative("loop").boolValue = false;
                e.FindPropertyRelative("minInterval").floatValue = minInterval;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, AudioPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------------ hạt
        internal static GameObject Prefab(string name, System.Action<Transform> build)
        {
            var path = Dir + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !_rebuildFx) return existing;
            var root = new GameObject(name);
            var life = root.AddComponent<ParticleSystem>(); // gốc giữ nhịp: hết đời thì huỷ cả cụm
            var main = life.main;
            main.duration = 3f;
            main.loop = false;
            main.startLifetime = 0.1f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = life.emission;
            emission.enabled = false;
            root.GetComponent<ParticleSystemRenderer>().enabled = false;
            build(root.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal static ParticleSystem Base(Transform parent, string name, Material material, int count)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = Order;
            return ps;
        }

        internal static void Flash(Transform parent, string name, Material material, Color color, float size, float time, bool grow = false)
        {
            var ps = Base(parent, name, material, 1);
            var main = ps.main;
            main.startLifetime = time;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            var shape = ps.shape;
            shape.enabled = false;
            var over = ps.sizeOverLifetime;
            over.enabled = true;
            over.size = new ParticleSystem.MinMaxCurve(1f, grow ? AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f) : AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.15f));
            Fade(ps, grow ? 0.2f : 0.35f);
        }

        internal static ParticleSystem Burst(Transform parent, string name, Material material, int count, Vector2 speed, Vector2 size,
            Vector2 life, float gravity, ParticleSystem.MinMaxGradient color, bool spin, bool upward = false)
        {
            var ps = Base(parent, name, material, count);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.gravityModifier = gravity;
            if (spin) main.startRotation = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var shape = ps.shape;
            shape.shapeType = upward ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.radius = upward ? 0.12f : 0.25f;
            if (upward) { shape.angle = 35f; shape.rotation = new Vector3(-90f, 0f, 0f); }
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = !upward;
            limit.dampen = 0.12f;
            limit.limit = speed.x * 0.4f;
            if (spin)
            {
                var rotate = ps.rotationOverLifetime;
                rotate.enabled = true;
                rotate.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            }
            var over = ps.sizeOverLifetime;
            over.enabled = true;
            over.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.1f)));
            Fade(ps, 0.7f);
            return ps;
        }

        /// <summary>Bốn chùm pháo hoa nhỏ nổ trễ quanh tâm, cho vụ nổ lan rộng khắp màn.</summary>
        private static void Satellites(Transform parent, Material material, Color[] colors)
        {
            var offsets = new[] { new Vector3(-2.9f, 1.6f, 0f), new Vector3(2.8f, 2.4f, 0f), new Vector3(-2.2f, -2.4f, 0f), new Vector3(2.5f, -1.7f, 0f) };
            var camera = Quaternion.Euler(60f, 0f, 0f); // trải theo mặt phẳng màn hình
            for (var i = 0; i < offsets.Length; i++)
            {
                var c = colors[i % colors.Length];
                var ps = Burst(parent, "Satellite" + i, material, 44, new Vector2(7f, 13f), new Vector2(0.16f, 0.32f), new Vector2(0.45f, 0.85f), 0.45f,
                    Colors(c, Color.white, c), false);
                ps.transform.localPosition = camera * offsets[i];
                var main = ps.main;
                main.startDelay = 0.14f + 0.11f * i;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 2.2f;
                r.velocityScale = 0.05f;
            }
        }

        private static void Confetti(Transform parent, Material material, int count)
        {
            var ps = Base(parent, "Confetti", material, count);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 24f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.11f, 0.19f);
            main.startSizeZ = 0.1f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var gradient = new Gradient { mode = GradientMode.Fixed };
            var palette = new[] { new Color(1f, 0.3f, 0.35f), new Color(1f, 0.82f, 0.15f), new Color(0.35f, 0.9f, 0.4f),
                new Color(0.25f, 0.75f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.55f, 0.8f) };
            var keys = new GradientColorKey[palette.Length];
            for (var i = 0; i < palette.Length; i++) keys[i] = new GradientColorKey(palette[i], (i + 1f) / palette.Length);
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = 0.75f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.16f;
            limit.limit = 6f;
            var rotate = ps.rotationOverLifetime;
            rotate.enabled = true;
            rotate.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            var over = ps.sizeOverLifetime;
            over.enabled = true;
            over.separateAxes = true;
            // lật qua lật lại như mảnh giấy: bề ngang co giãn
            var flip = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.2f, 0.2f), new Keyframe(0.4f, 1f), new Keyframe(0.6f, 0.2f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.3f));
            over.x = new ParticleSystem.MinMaxCurve(1f, flip);
            over.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            over.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            Fade(ps, 0.8f);
        }

        internal static void Fade(ParticleSystem ps, float holdUntil)
        {
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, holdUntil), new GradientAlphaKey(0f, 1f) });
            color.color = g;
        }

        internal static ParticleSystem.MinMaxGradient Colors(Color a, Color b, Color c)
        {
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(new[] { new GradientColorKey(a, 0.34f), new GradientColorKey(b, 0.67f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }

        private static Material ParticleMaterial(string name, string shader, Texture2D texture)
        {
            var path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find(shader)) { name = name, mainTexture = texture };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Texture2D Square()
        {
            var path = Dir + "White.asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "White" };
            var px = new Color32[16];
            for (var i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px);
            t.Apply();
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        private static GameObject Ripple()
        {
            var path = Dir + "CoinRipple.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject("CoinRipple", typeof(SpriteRenderer));
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = go.GetComponent<SpriteRenderer>();
            r.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Theme/Water/FoamRing.png");
            r.color = new Color(1f, 1f, 1f, 0.9f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ vương miện, đồng xu
        private static Material Gold(string name, Color color, float spec)
        {
            var path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("WTF/Soft Toy")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadowTint", new Color(0.86f, 0.6f, 0.4f));
            m.SetColor("_RimColor", new Color(1f, 0.92f, 0.5f));
            m.SetFloat("_RimStrength", 0.45f);
            m.SetFloat("_SpecStrength", spec);
            m.SetFloat("_SpecPower", 18f);
            m.SetFloat("_Exposure", 1.12f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Mesh Store(Mesh mesh, string name)
        {
            mesh.name = name;
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Dir + name + ".asset");
            return mesh;
        }

        private static void Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static GameObject Crown()
        {
            var path = Dir + "Crown.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var gold = Gold("CrownGold", new Color(1f, 0.76f, 0.1f), 0.55f);
            var gem = Gold("CrownGem", new Color(0.95f, 0.16f, 0.3f), 0.8f);

            // vành 5 đỉnh nhọn, dày: mặt ngoài, mặt trong và mép trên
            const int seg = 100, points = 5;
            const float outer = 0.25f, inner = 0.21f, band = 0.1f, spike = 0.17f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var k = i / (float)seg;
                var a = k * Mathf.PI * 2f;
                var wave = 1f - Mathf.Abs(Mathf.Repeat(k * points, 1f) - 0.5f) * 2f; // đỉnh ở giữa mỗi múi, đỉnh đầu hướng ra trước
                var top = band + spike * Mathf.Pow(wave, 1.6f);
                var d = new Vector3(Mathf.Sin(a - Mathf.PI / points), 0f, Mathf.Cos(a - Mathf.PI / points));
                var flare = 1f + 0.22f * Mathf.Pow(wave, 1.6f);
                // thứ tự mặt cắt: đáy trong → đáy ngoài → đỉnh ngoài → đỉnh trong → đáy trong (lặp đỉnh để cạnh sắc)
                var ring = new[]
                {
                    d * inner, d * outer, d * outer, d * outer * flare + Vector3.up * top,
                    d * outer * flare + Vector3.up * top, d * inner * flare + Vector3.up * top,
                    d * inner * flare + Vector3.up * top, d * inner,
                };
                verts.AddRange(ring);
            }
            const int n = 8;
            for (var i = 0; i < seg; i++)
                for (var j = 0; j < n; j += 2)
                {
                    int a = i * n + j, b = a + n;
                    tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh = Store(mesh, "CrownMesh");

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphere = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);

            var root = new GameObject("Crown");
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            // đội trên đỉnh đầu, giữa hai mắt, hơi ngả ra sau cho thấy rõ từ camera
            body.localPosition = new Vector3(0f, 1.14f, -0.04f);
            body.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Part(body, "Band", mesh, gold, Vector3.zero, Vector3.one);
            for (var i = 0; i < points; i++)
            {
                var a = i * Mathf.PI * 2f / points + Mathf.PI / points - Mathf.PI / points;
                var flare = 1.22f;
                var p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ((outer + inner) * 0.5f * flare) + Vector3.up * (band + spike + 0.025f);
                Part(body, "Tip" + i, sphere, gold, p, Vector3.one * 0.085f);
            }
            Part(body, "Gem", sphere, gem, new Vector3(0f, band * 0.55f, outer), new Vector3(0.11f, 0.09f, 0.06f));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject Coin()
        {
            var path = Dir + "Coin.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var gold = Gold("CoinGold", new Color(1f, 0.74f, 0.08f), 0.7f);
            var light = Gold("CoinStar", new Color(1f, 0.9f, 0.42f), 0.6f);

            var profile = new[]
            {
                new Vector2(0.001f, -0.03f), new Vector2(0.17f, -0.03f), new Vector2(0.19f, -0.05f), new Vector2(0.235f, -0.05f),
                new Vector2(0.26f, -0.03f), new Vector2(0.26f, 0.03f), new Vector2(0.235f, 0.05f), new Vector2(0.19f, 0.05f),
                new Vector2(0.17f, 0.03f), new Vector2(0.001f, 0.03f),
            };
            const int seg = 32;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var n = profile.Length;
            for (var i = 0; i <= seg; i++)
            {
                var a = i * Mathf.PI * 2f / seg;
                foreach (var p in profile) verts.Add(new Vector3(Mathf.Sin(a) * p.x, p.y, Mathf.Cos(a) * p.x));
            }
            for (var i = 0; i < seg; i++)
                for (var j = 0; j < n - 1; j++)
                {
                    int a = i * n + j, b = a + n;
                    tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var disc = new Mesh();
            disc.SetVertices(verts);
            disc.SetTriangles(tris, 0);
            disc.RecalculateNormals();
            disc = Store(disc, "CoinMesh");

            // ngôi sao nổi trên cả hai mặt
            var sv = new List<Vector3>();
            var st = new List<int>();
            foreach (var side in new[] { 1f, -1f })
            {
                var start = sv.Count;
                sv.Add(new Vector3(0f, side * 0.052f, 0f));
                for (var i = 0; i < 10; i++)
                {
                    var a = i * Mathf.PI / 5f;
                    var r = i % 2 == 0 ? 0.14f : 0.062f;
                    sv.Add(new Vector3(Mathf.Sin(a) * r, side * 0.036f, Mathf.Cos(a) * r));
                }
                for (var i = 0; i < 10; i++)
                {
                    int a = start + 1 + i, b = start + 1 + (i + 1) % 10;
                    st.AddRange(side > 0f ? new[] { start, a, b } : new[] { start, b, a });
                }
            }
            var star = new Mesh();
            star.SetVertices(sv);
            star.SetTriangles(st, 0);
            star.RecalculateNormals();
            star = Store(star, "CoinStarMesh");

            var root = new GameObject("Coin");
            Part(root.transform, "Disc", disc, gold, Vector3.zero, Vector3.one);
            Part(root.transform, "Star", star, light, Vector3.zero, Vector3.one);
            root.transform.localScale = Vector3.one * 1.15f;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
