using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Presentation.Audio;
using WTF.Presentation.Flow;
using WTF.Presentation.Objects;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Special Mode: hiệu ứng ếch rơi (bóng lớn dần, bụi + sao khi đáp), 2 âm thanh, mũi tên báo màu con
    /// sắp rơi (mũi tên trên đĩa), nối vào scene Game. Có sẵn thì giữ số chỉnh tay. Menu WTF/Levels/Play Special n để chơi thử ngay.
    /// </summary>
    public static class SpecialModeBuilder
    {
        private const string GameScene = AssetPaths.GameScene;
        private static readonly string MarkerPath = AssetPaths.Prefab("Effects/Celebration", "FrogDropMarker");
        private const string Celebrate = AssetPaths.Materials + "Effects/Celebration/";

        [MenuItem("WTF/Build/Special Mode")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            CelebrationBuilder.AddSound(SoundId.DropWhoosh, AssetPaths.Audio + "SFX/SpecialMode/DropWhoosh.ogg", 0.8f, new Vector2(0.95f, 1.12f), 0.08f);
            CelebrationBuilder.AddSound(SoundId.DropLand, AssetPaths.Audio + "SFX/SpecialMode/DropLand.ogg", 0.95f, new Vector2(0.9f, 1.05f), 0.06f);

            var star = AssetDatabase.LoadAssetAtPath<Material>(Celebrate + "StarParticle.mat");
            var ring = AssetDatabase.LoadAssetAtPath<Material>(Celebrate + "RingParticle.mat");
            var dot = AssetDatabase.LoadAssetAtPath<Material>(Celebrate + "DotParticle.mat");
            var cloud = AssetDatabase.LoadAssetAtPath<Material>(AssetPaths.Materials + "Effects/Particles/cloud_2x2_default_AB.mat");
            if (cloud == null) cloud = dot;

            var land = CelebrationBuilder.Prefab("FrogDropLand", root =>
            {
                // vòng sóng xung kích nằm ngang trên đĩa
                CelebrationBuilder.Flash(root, "Ring", ring, new Color(1f, 1f, 1f, 0.95f), 3.4f, 0.4f, true);
                var flat = root.Find("Ring");
                flat.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var r = flat.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                // bụi tung ra hai bên
                var dust = CelebrationBuilder.Burst(root, "Dust", cloud, 10, new Vector2(1.5f, 3.2f), new Vector2(0.45f, 0.8f), new Vector2(0.35f, 0.6f), -0.05f,
                    CelebrationBuilder.Colors(new Color(1f, 1f, 1f, 0.9f), new Color(0.92f, 0.96f, 1f, 0.85f), new Color(1f, 0.98f, 0.9f, 0.85f)), true);
                var shape = dust.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.35f;
                shape.rotation = new Vector3(90f, 0f, 0f);
                // vài ngôi sao chóng mặt bật lên
                CelebrationBuilder.Burst(root, "Stars", star, 6, new Vector2(2.5f, 4.5f), new Vector2(0.28f, 0.45f), new Vector2(0.45f, 0.7f), 0.6f,
                    CelebrationBuilder.Colors(new Color(1f, 0.88f, 0.25f), Color.white, new Color(1f, 0.7f, 0.2f)), true, true);
            });

            var shadowPath = AssetPaths.Prefab("Effects/Celebration", "FrogDropShadow");
            var shadow = AssetDatabase.LoadAssetAtPath<GameObject>(shadowPath);
            if (shadow == null)
            {
                var frog = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.FrogPrefab);
                var src = frog.transform.Find("HolderShadow");
                var go = new GameObject("FrogDropShadow", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = src.GetComponent<MeshRenderer>().sharedMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.localScale = Vector3.one * 1.25f;
                shadow = PrefabUtility.SaveAsPrefabAsset(go, shadowPath);
                Object.DestroyImmediate(go);
            }

            var marker = AssetDatabase.LoadAssetAtPath<GameObject>(MarkerPath);
            if (marker == null) marker = BuildMarker();
            Wire(marker, shadow, land);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng màn ếch rơi (hiệu ứng, âm thanh, mũi tên báo trước).");
        }

        /// <summary>Mũi tên tam giác chĩa xuống: viền trắng, lõi tô màu con sắp rơi (màu đặt lúc chạy), chấm bóng.</summary>
        private static GameObject BuildMarker()
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Material Mat(string name, Color c)
            {
                var path = AssetPaths.Material("Effects/Celebration", name);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null) return m;
                m = new Material(unlit) { name = name };
                m.SetColor("_BaseColor", c);
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
            Mesh Tri(string name, float w, float h, float r)
            {
                var path = AssetPaths.Mesh("Effects/Celebration", name);
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (m != null) return m;
                // tam giác chĩa xuống, ba góc bo tròn: tam giác thu nhỏ "cộng" một hình tròn bán kính r, lấy bao lồi
                var centroid = new Vector2(0f, h / 6f);
                var corners = new[] { new Vector2(-w * 0.5f, h * 0.5f), new Vector2(w * 0.5f, h * 0.5f), new Vector2(0f, -h * 0.5f) };
                var cloud = new System.Collections.Generic.List<Vector2>();
                foreach (var c in corners)
                {
                    var inset = centroid + (c - centroid) * (1f - 2.2f * r / Mathf.Max(0.01f, (c - centroid).magnitude));
                    for (var k = 0; k < 24; k++)
                    {
                        var t = k * Mathf.PI * 2f / 24f;
                        cloud.Add(inset + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r);
                    }
                }
                cloud.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
                var hull = new System.Collections.Generic.List<Vector2>();
                for (var pass = 0; pass < 2; pass++)
                {
                    var start = hull.Count;
                    for (var k = 0; k < cloud.Count; k++)
                    {
                        var q = cloud[pass == 0 ? k : cloud.Count - 1 - k];
                        while (hull.Count >= start + 2)
                        {
                            Vector2 o = hull[hull.Count - 2], a = hull[hull.Count - 1];
                            if ((a.x - o.x) * (q.y - o.y) - (a.y - o.y) * (q.x - o.x) > 0f) break;
                            hull.RemoveAt(hull.Count - 1);
                        }
                        hull.Add(q);
                    }
                    hull.RemoveAt(hull.Count - 1);
                }
                var pts = new System.Collections.Generic.List<Vector3>();
                foreach (var q in hull) pts.Add(q);
                var verts = new System.Collections.Generic.List<Vector3> { Vector3.zero };
                verts.AddRange(pts);
                var tris = new System.Collections.Generic.List<int>();
                for (var k = 0; k < pts.Count; k++)
                {
                    int p0 = 1 + k, p1 = 1 + (k + 1) % pts.Count;
                    var z = Vector3.Cross(verts[p0] - verts[0], verts[p1] - verts[0]).z;
                    // mặt nhìn về -z (phía camera khi quay theo camera)
                    if (z > 0f) tris.AddRange(new[] { 0, p1, p0 }); else tris.AddRange(new[] { 0, p0, p1 });
                }
                m = new Mesh { name = name };
                m.SetVertices(verts);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
            GameObject Part(Transform parent, string name, Mesh mesh, Material mat, float z)
            {
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(0f, 0f, z);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                return go;
            }

            var root = new GameObject("FrogDropMarker");
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            Part(body, "Shade", Tri("MarkerShade", 0.98f, 0.86f, 0.12f), Mat("MarkerShade", new Color(0f, 0f, 0f, 1f)), 0.03f).transform.localPosition = new Vector3(0.03f, -0.06f, 0.03f);
            Part(body, "Outline", Tri("MarkerOutline", 0.98f, 0.86f, 0.12f), Mat("MarkerOutline", Color.white), 0.02f);
            var fill = Part(body, "Fill", Tri("MarkerFill", 0.72f, 0.6f, 0.07f), Mat("MarkerFill", Color.white), 0.01f);
            Part(body, "Shine", Tri("MarkerShine", 0.22f, 0.12f, 0.04f), Mat("MarkerShine", new Color(1f, 1f, 1f, 1f)), 0f).transform.localPosition = new Vector3(-0.12f, 0.14f, 0f);
            var view = root.AddComponent<DropMarker>();
            var so = new SerializedObject(view);
            var list = so.FindProperty("_tinted");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = fill.GetComponent<MeshRenderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, MarkerPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Wire(GameObject marker, GameObject shadow, GameObject land)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GameScene) scene = EditorSceneManager.OpenScene(GameScene);
            var player = Object.FindObjectOfType<EventPlayer>(true);
            var po = new SerializedObject(player);
            if (po.FindProperty("_dropShadow").objectReferenceValue == null) po.FindProperty("_dropShadow").objectReferenceValue = shadow;
            if (po.FindProperty("_dropLand").objectReferenceValue == null) po.FindProperty("_dropLand").objectReferenceValue = land;
            if (po.FindProperty("_dropMarker").objectReferenceValue == null) po.FindProperty("_dropMarker").objectReferenceValue = marker.GetComponent<DropMarker>();
            po.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------------ chơi thử
        [MenuItem("WTF/Levels/Play Special 1")] private static void Play1() => Play(0);
        [MenuItem("WTF/Levels/Play Special 2")] private static void Play2() => Play(1);
        [MenuItem("WTF/Levels/Play Special 3")] private static void Play3() => Play(2);
        [MenuItem("WTF/Levels/Play Special 4")] private static void Play4() => Play(3);
        [MenuItem("WTF/Levels/Play Special 5")] private static void Play5() => Play(4);
        [MenuItem("WTF/Levels/Play Special 6")] private static void Play6() => Play(5);
        [MenuItem("WTF/Levels/Play Special 7")] private static void Play7() => Play(6);
        [MenuItem("WTF/Levels/Play Special 8")] private static void Play8() => Play(7);
        [MenuItem("WTF/Levels/Play Special 9")] private static void Play9() => Play(8);
        [MenuItem("WTF/Levels/Play Special 10")] private static void Play10() => Play(9);

        /// <summary>Đặt màn đặc biệt đang chờ rồi vào Play ở scene Game (chơi xong thắng thì tự xoá).</summary>
        private static void Play(int index)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            PlayerPrefs.SetInt("wtf.special", index);
            PlayerPrefs.Save();
            if (EditorSceneManager.GetActiveScene().path != GameScene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(GameScene);
            }
            EditorApplication.isPlaying = true;
        }
    }
}
