using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WTF.Presentation.Audio;
using WTF.Presentation.Boards;

namespace WTF.Editor
{
    /// <summary>
    /// Lá sen dưới chân ếch trên bàn chơi. Menu WTF/Build/Frog Pads (bật) / (tắt). Prefab ở Art/Theme/Water
    /// (đã có thì giữ nguyên số chỉnh tay); tiếng ngụp nước thêm vào prefab Audio.
    /// </summary>
    public static class FrogPadBuilder
    {
        private const string Feature = "Environment/Water";
        private const string FrogPath = AssetPaths.FrogPrefab;
        private const string AudioPath = AssetPaths.AudioPrefab;
        private const string Clip = AssetPaths.Audio + "SFX/Environment/PadSink.wav";
        private const float Radius = 0.58f;
        private const float Forward = 0f; // lệch lá về phía camera (âm) nếu muốn lộ nhiều hơn

        [MenuItem("WTF/Build/Frog Pads (bật)")]
        public static void Enable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var pad = Pad();
            Edit(FrogPath, root =>
            {
                var source = root.GetComponent<LilyPadSource>();
                if (source == null) source = root.AddComponent<LilyPadSource>();
                var so = new SerializedObject(source);
                so.FindProperty("_pad").objectReferenceValue = pad.GetComponent<LilyPadView>();
                so.ApplyModifiedPropertiesWithoutUndo();
                SetRing(root, null); // có lá rồi thì bỏ vòng bọt quanh chân ếch
            });
            AddSound();
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Bật lá sen dưới ếch.");
        }

        [MenuItem("WTF/Build/Frog Pads (tắt)")]
        public static void Disable()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            Edit(FrogPath, root =>
            {
                var source = root.GetComponent<LilyPadSource>();
                if (source != null) Object.DestroyImmediate(source, true);
                SetRing(root, AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.Prefab(Feature, "FoamRing")));
            });
            Debug.Log("[WTF] Tắt lá sen dưới ếch.");
        }

        private static void SetRing(GameObject root, GameObject ring)
        {
            var wake = root.GetComponent<WakeSource>();
            if (wake == null) return;
            var so = new SerializedObject(wake);
            so.FindProperty("_ring").objectReferenceValue = ring;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSound()
        {
            AssetDatabase.ImportAsset(Clip);
            Edit(AudioPath, root =>
            {
                var so = new SerializedObject(root.GetComponent<SoundPlayer>());
                var list = so.FindProperty("_sounds");
                for (var i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == (int)SoundId.PadSink) return;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("id").intValue = (int)SoundId.PadSink;
                e.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Clip);
                e.FindPropertyRelative("volume").floatValue = 0.6f;
                e.FindPropertyRelative("pitch").vector2Value = Vector2.one;
                e.FindPropertyRelative("loop").boolValue = false;
                e.FindPropertyRelative("minInterval").floatValue = 0.08f;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static GameObject Pad()
        {
            var path = AssetPaths.Prefab(Feature, "FrogPad");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var mesh = PadMesh();
            AssetDatabase.CreateAsset(mesh, AssetPaths.Mesh(Feature, "FrogPadMesh"));
            var material = new Material(Shader.Find("WTF/Lily Pad")) { name = "FrogPad" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetPaths.Texture("Pot", "PadLeaf")));
            material.SetColor("_BaseColor", new Color(0.78f, 0.92f, 0.74f));
            AssetDatabase.CreateAsset(material, AssetPaths.Material(Feature, "FrogPad"));

            var root = new GameObject("FrogPad");
            var leaf = new GameObject("Leaf", typeof(MeshFilter), typeof(MeshRenderer));
            leaf.transform.SetParent(root.transform, false);
            leaf.transform.localPosition = new Vector3(0f, 0.012f, Forward);
            leaf.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = leaf.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetPaths.Sprite(Feature, "FoamRing"));
            var ripples = new SpriteRenderer[3];
            for (var i = 0; i < ripples.Length; i++)
            {
                var ring = new GameObject("Ripple" + (i + 1), typeof(SpriteRenderer));
                ring.transform.SetParent(root.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.025f + i * 0.002f, Forward * 0.6f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ripples[i] = ring.GetComponent<SpriteRenderer>();
                ripples[i].sprite = sprite;
                ripples[i].color = new Color(0.88f, 0.98f, 1f, 0f);
                ring.SetActive(false);
            }

            var splash = Splash(root.transform);
            var view = root.AddComponent<LilyPadView>();
            var so = new SerializedObject(view);
            so.FindProperty("_leaf").objectReferenceValue = leaf.transform;
            var list = so.FindProperty("_ripples");
            list.arraySize = ripples.Length;
            for (var i = 0; i < ripples.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = ripples[i];
            so.FindProperty("_splash").objectReferenceValue = splash;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Giọt nước bắn quanh mép lá lúc ngụp.</summary>
        private static ParticleSystem Splash(Transform parent)
        {
            var material = new Material(Shader.Find("Mobile/Particles/Additive")) { name = "PadDrop" };
            material.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            AssetDatabase.CreateAsset(material, AssetPaths.Material(Feature, "PadDrop"));

            var go = new GameObject("Splash");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.08f, Forward);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.7f, 0.93f, 1f));
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 14) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = Radius * 0.75f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        /// <summary>Đĩa lá có khía chữ V, mép hơi gờ lên; vertex color đỏ đánh dấu viền.</summary>
        private static Mesh PadMesh()
        {
            const int segments = 56;
            const float notch = 38f;
            // (tỉ lệ bán kính, độ cao, phần viền)
            var rings = new[]
            {
                new Vector3(0.001f, 0.040f, 0f), new Vector3(0.45f, 0.044f, 0f), new Vector3(0.84f, 0.046f, 0f),
                new Vector3(0.89f, 0.058f, 0.75f), new Vector3(0.96f, 0.064f, 0.9f), new Vector3(1f, 0.045f, 0.35f), new Vector3(0.96f, -0.02f, 0f),
            };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (var i = 0; i <= segments; i++)
            {
                var a = Mathf.Lerp(notch * 0.5f, 360f - notch * 0.5f, i / (float)segments) * Mathf.Deg2Rad;
                var wave = 1f + 0.018f * Mathf.Sin(a * 9f);
                foreach (var ring in rings)
                {
                    var r = Radius * ring.x * wave;
                    var p = new Vector3(Mathf.Sin(a) * r, ring.y, Mathf.Cos(a) * r);
                    verts.Add(p);
                    uvs.Add(new Vector2(p.x / (Radius * 2f) + 0.5f, p.z / (Radius * 2f) + 0.5f));
                    colors.Add(new Color(ring.z, 0f, 0f, 1f));
                }
            }
            var n = rings.Length;
            for (var i = 0; i < segments; i++)
                for (var j = 0; j < n - 1; j++)
                {
                    int a = i * n + j, b = a + n;
                    tris.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var mesh = new Mesh { name = "FrogPadMesh" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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
