using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WTF.Presentation.Objects;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Vines: dựng dây leo (lá sen ở ngọn, hai lá nhỏ) cho khối chưa có đường ra, gắn vào Food.prefab.
    /// Prefab có sẵn thì giữ số chỉnh tay; "(dựng lại)" thì dựng đè.
    /// </summary>
    public static class VineBuilder
    {
        private const string Feature = "Gameplay/Vine";
        private static readonly string PrefabPath = AssetPaths.Prefab(Feature, "Vine");
        private const string FoodPath = AssetPaths.FoodPrefab;

        [MenuItem("WTF/Build/Vines")]
        public static void Build() => Build(false);

        [MenuItem("WTF/Build/Vines (dựng lại)")]
        public static void Rebuild() => Build(true);

        private static void Build(bool force)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || force) prefab = Vine();

            var root = PrefabUtility.LoadPrefabContents(FoodPath);
            var so = new SerializedObject(root.GetComponent<BoardObjectView>());
            so.FindProperty("_vinePrefab").objectReferenceValue = prefab.GetComponent<VineBind>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, FoodPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng dây leo cho khối chưa có đường.");
        }

        private static GameObject Vine()
        {
            var stemMat = Toy("VineStem", new Color(0.07f, 0.55f, 0.33f), 0.25f);
            var leafMat = Toy("VineLeaf", new Color(0.50f, 0.93f, 0.66f), 0.2f);
            var rimMat = Toy("VineLeafRim", new Color(0.13f, 0.62f, 0.40f), 0.15f);
            var dropMat = Toy("VineDrop", new Color(0.90f, 0.99f, 1f), 0.9f);

            var pad = Mesh("VinePad", Pad(0.185f, 0.012f));
            var padRim = Mesh("VinePadRim", Pad(0.21f, 0f));
            var padVein = Mesh("VinePadVein", PadVeins(0.185f));
            var leaf = Mesh("VineSmallLeaf", Blade(0.2f, 0.115f, 0.012f));
            var leafRim = Mesh("VineSmallLeafRim", Blade(0.23f, 0.145f, 0f));
            var rib = Mesh("VineSmallLeafRib", Rib(0.16f, 0.014f));

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var ball = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(sphere);

            var root = new GameObject("Vine");
            var stem = Part(root.transform, "Stem", null, stemMat, Vector3.zero, Vector3.one);

            var lily = new GameObject("LilyPad").transform;
            lily.SetParent(root.transform, false);
            var lilyParts = new[]
            {
                Part(lily, "Rim", padRim, rimMat, Vector3.zero, Vector3.one),
                Part(lily, "Leaf", pad, leafMat, new Vector3(0f, 0.006f, 0f), Vector3.one),
                Part(lily, "Veins", padVein, rimMat, new Vector3(0f, 0.024f, 0f), Vector3.one),
            };
            Part(lily, "Dew", ball, dropMat, new Vector3(-0.06f, 0.05f, 0.03f), new Vector3(0.055f, 0.045f, 0.055f));

            var small = new List<Transform>();
            for (var i = 0; i < 2; i++)
            {
                var t = new GameObject("SmallLeaf" + i).transform;
                t.SetParent(root.transform, false);
                Part(t, "Rim", leafRim, rimMat, new Vector3(0f, 0f, -0.012f), Vector3.one);
                Part(t, "Leaf", leaf, leafMat, new Vector3(0f, 0.006f, 0f), Vector3.one);
                Part(t, "Rib", rib, rimMat, new Vector3(0f, 0.016f, 0.012f), Vector3.one);
                if (i == 1) t.localScale = Vector3.one * 0.8f;
                small.Add(t);
            }

            var view = root.AddComponent<VineBind>();
            var so = new SerializedObject(view);
            // gốc dưới nước → leo mặt trước → qua mép → uốn chữ S trên nóc → ngọn
            var up = Vector3.up;
            var front = Vector3.back;
            var nodes = new[]
            {
                (new Vector3(-0.08f, -0.24f, -0.52f), front),
                (new Vector3(-0.15f, 0.04f, -0.52f), front),
                (new Vector3(-0.25f, 0.30f, -0.50f), front),
                (new Vector3(-0.20f, 0.51f, -0.40f), (up + front).normalized),
                (new Vector3(-0.01f, 0.555f, -0.28f), up),
                (new Vector3(0.20f, 0.56f, -0.14f), up),
                (new Vector3(0.20f, 0.56f, 0.04f), up),
                (new Vector3(0.07f, 0.57f, 0.19f), up),
            };
            var path = so.FindProperty("_path");
            path.arraySize = nodes.Length;
            for (var i = 0; i < nodes.Length; i++)
            {
                path.GetArrayElementAtIndex(i).FindPropertyRelative("point").vector3Value = nodes[i].Item1;
                path.GetArrayElementAtIndex(i).FindPropertyRelative("normal").vector3Value = nodes[i].Item2;
            }
            so.FindProperty("_stem").objectReferenceValue = stem.GetComponent<MeshFilter>();
            var lilyRenderers = so.FindProperty("_lilyPadParts");
            lilyRenderers.arraySize = lilyParts.Length;
            for (var i = 0; i < lilyParts.Length; i++)
                lilyRenderers.GetArrayElementAtIndex(i).objectReferenceValue = lilyParts[i].GetComponent<MeshRenderer>();
            var leaves = so.FindProperty("_leaves");
            var setup = new[] { (lily, 0f, 0f), (small[0], 0.40f, -72f), (small[1], 0.68f, 68f) };
            leaves.arraySize = setup.Length;
            for (var i = 0; i < setup.Length; i++)
            {
                var e = leaves.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("transform").objectReferenceValue = setup[i].Item1;
                e.FindPropertyRelative("fromTip").floatValue = setup[i].Item2;
                e.FindPropertyRelative("yaw").floatValue = setup[i].Item3;
            }
            var ripple = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPaths.Prefab("Effects/Celebration", "CoinRipple"));
            if (ripple != null) so.FindProperty("_ripple").objectReferenceValue = ripple.GetComponent<SpriteRenderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static Material Toy(string name, Color color, float spec)
        {
            var path = AssetPaths.Material(Feature, name);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("WTF/Soft Toy")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadowTint", new Color(0.55f, 0.72f, 0.72f));
            m.SetColor("_RimColor", new Color(0.75f, 1f, 0.85f));
            m.SetFloat("_RimStrength", 0.2f);
            m.SetFloat("_SpecStrength", spec);
            m.SetFloat("_SpecPower", 30f);
            m.SetFloat("_Exposure", 1.08f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Mesh Mesh(string name, Mesh source)
        {
            var path = AssetPaths.Mesh(Feature, name);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                source.name = name;
                AssetDatabase.CreateAsset(source, path);
                return source;
            }
            existing.Clear();
            existing.vertices = source.vertices;
            existing.triangles = source.triangles;
            existing.RecalculateNormals();
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Tam giác mặt ngửa (nhìn từ trên xuống), kèm mặt dưới.</summary>
        private static Mesh Finish(List<Vector3> v, List<int> t)
        {
            var count = v.Count;
            var tris = new List<int>();
            for (var i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y < 0f) { var s = b; b = c; c = s; }
                tris.AddRange(new[] { a, b, c, a + count, c + count, b + count });
            }
            v.AddRange(v.ToArray());
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Lá sen: đĩa hơi vồng, khuyết một góc chữ V.</summary>
        private static Mesh Pad(float radius, float dome)
        {
            const int seg = 36, rings = 4;
            const float notch = 38f, notchAt = 125f;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var r = 0; r <= rings; r++)
                for (var i = 0; i <= seg; i++)
                {
                    var a = (notchAt + notch * 0.5f + (360f - notch) * i / seg) * Mathf.Deg2Rad;
                    var k = r / (float)rings;
                    var wave = 1f + 0.035f * Mathf.Sin(i * 1.4f) * k;
                    v.Add(new Vector3(Mathf.Sin(a) * radius * k * wave, dome * (1f - k * k) + 0.012f * k * k * k, Mathf.Cos(a) * radius * k * wave));
                }
            for (var r = 0; r < rings; r++)
                for (var i = 0; i < seg; i++)
                {
                    int a = r * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
                    t.AddRange(new[] { a, c, d, a, d, b });
                }
            return Finish(v, t);
        }

        private static Mesh PadVeins(float radius)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var angle in new[] { 170f, 225f, 280f, 335f, 30f, 80f })
            {
                var a = angle * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var side = new Vector3(dir.z, 0f, -dir.x) * 0.0075f;
                var s = v.Count;
                v.Add(side); v.Add(-side); v.Add(dir * radius * 0.72f + Vector3.down * 0.006f);
                t.AddRange(new[] { s, s + 1, s + 2 });
            }
            return Finish(v, t);
        }

        /// <summary>Lá nhọn: gốc ở (0,0,0), vươn theo +z, hai mép hơi nhếch lên.</summary>
        private static Mesh Blade(float length, float width, float cup)
        {
            const int seg = 14;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var k = i / (float)seg;
                var w = Mathf.Sin(Mathf.Pow(k, 0.75f) * Mathf.PI) * width * 0.5f;
                var y = 0.02f * Mathf.Sin(k * Mathf.PI);
                v.Add(new Vector3(-w, y + cup, k * length));
                v.Add(new Vector3(0f, y, k * length));
                v.Add(new Vector3(w, y + cup, k * length));
            }
            for (var i = 0; i < seg; i++)
                for (var j = 0; j < 2; j++)
                {
                    int a = i * 3 + j, b = a + 1, c = a + 3, d = c + 1;
                    t.AddRange(new[] { a, c, d, a, d, b });
                }
            return Finish(v, t);
        }

        private static Mesh Rib(float length, float width)
        {
            var v = new List<Vector3>
            {
                new Vector3(-width * 0.5f, 0f, 0f), new Vector3(width * 0.5f, 0f, 0f),
                new Vector3(0f, 0.014f, length * 0.5f), new Vector3(0f, 0.002f, length),
            };
            return Finish(v, new List<int> { 0, 2, 1, 0, 3, 2, 1, 2, 3 });
        }
    }
}
