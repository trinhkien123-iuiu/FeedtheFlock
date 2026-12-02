using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WTF.Presentation.Flow;

namespace WTF.Editor
{
    /// <summary>
    /// Các mảnh mặt đắp lên ếch lúc ăn mừng (toạ độ theo object Model của Frog.prefab): mắt cười, mắt sao, mắt tim,
    /// mắt lác, kính ngầu, miệng cười to, lưỡi. Mảnh tên "Eye" được FrogCelebration cho nảy / đập, "Drop" thì rơi xuống
    /// mặt. Gọi từ menu WTF/Build/Celebration.
    /// </summary>
    internal static class CelebrationFaces
    {
        private const string Dir = "Assets/_Game/Art/Celebrate/Faces/";
        private const string FrogPath = "Assets/_Game/Prefabs/Objects/Frog.prefab";

        private const float EyeX = 0.2f, EyeY = 0.915f, EyeZ = 0.372f; // ngay trước chấm sáng mắt
        private const float MouthY = 0.628f;

        private static MeshCollider _body;

        public static FrogCelebration.Look[] Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Celebrate/Faces")) AssetDatabase.CreateFolder("Assets/_Game/Art/Celebrate", "Faces");
            var holder = new GameObject("BodyProbe");
            try
            {
                var frog = AssetDatabase.LoadAssetAtPath<GameObject>(FrogPath);
                var part = frog.transform.Find("Model/Body");
                holder.transform.position = part.localPosition + new Vector3(500f, 0f, 0f);
                _body = holder.AddComponent<MeshCollider>();
                _body.sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();

                return new[]
                {
                    Look("Nháy mắt lè lưỡi", FrogCelebration.Move.Tilt, Face("Wink", root => Tongue(root, 0.095f, 0.085f)), true, false, false, true),
                    Look("Cười híp mắt", FrogCelebration.Move.Bounce, Face("Happy", root => { HappyEyes(root); Laugh(root); }), true, true, false, true, true),
                    Look("Mắt sao", FrogCelebration.Move.Wiggle, Face("Star", root => { Eyes(root, Star(), 0.34f, "Gold", "GoldEdge"); Laugh(root); }), false, false, true, true),
                    Look("Mắt tim", FrogCelebration.Move.Heartbeat, Face("Heart", root => { Eyes(root, Heart(), 0.33f, "Pink", "PinkEdge"); Laugh(root); }), false, false, true, true),
                    Look("Đeo kính ngầu", FrogCelebration.Move.Swagger, Face("Cool", Glasses), false, false, false, false),
                    Look("Lác mắt lêu lêu", FrogCelebration.Move.Shake, Face("Silly", root => { CrossEyes(root); Tongue(root, 0.13f, 0.15f); }), false, false, true, true),
                };
            }
            finally { UnityEngine.Object.DestroyImmediate(holder); }
        }

        private static FrogCelebration.Look Look(string name, FrogCelebration.Move move, GameObject overlay, bool closeLeft, bool closeRight, bool hideEyes, bool hideMouth, bool hideLidLines = false) =>
            new FrogCelebration.Look { name = name, move = move, overlay = overlay, closeLeft = closeLeft, closeRight = closeRight, hideEyes = hideEyes, hideMouth = hideMouth, hideLidLines = hideLidLines };

        private static GameObject Face(string name, Action<Transform> build)
        {
            var path = Dir + "Face" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var root = new GameObject("Face" + name);
            build(root.transform);
            // lưới sinh ra được lưu cạnh prefab
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                if (AssetDatabase.Contains(mesh)) continue;
                mesh.name = name + "_" + f.transform.parent.name + "_" + f.name + f.transform.GetSiblingIndex();
                AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(Dir + mesh.name + ".asset"));
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ mắt
        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        /// <summary>Một hình (sao, tim) đè lên mỗi mắt: viền đậm phía sau, hình sáng phía trước, một chấm bóng.</summary>
        private static void Eyes(Transform root, Vector2[] shape, float size, string fill, string edge)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = Group(root, "Eye", new Vector3(side * EyeX, EyeY, EyeZ));
                Part(eye, "Edge", Fan(Scale(shape, size * 1.22f)), edge, Vector3.zero);
                Part(eye, "Fill", Fan(Scale(shape, size)), fill, new Vector3(0f, 0f, 0.008f));
                Part(eye, "Shine", Fan(Scale(Circle(), size * 0.17f)), "White", new Vector3(-size * 0.17f, size * 0.12f, 0.016f));
            }
        }

        /// <summary>Hai cung "∩" trên mí mắt nhắm: cười tít.</summary>
        private static void HappyEyes(Transform root)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = Group(root, "Eye", new Vector3(side * EyeX, EyeY - 0.015f, EyeZ));
                Part(eye, "Arc", Arc(0.085f, 0.04f, 20f, 160f), "Dark", Vector3.zero);
            }
        }

        /// <summary>Tròng đen chụm vào giữa, một to một nhỏ.</summary>
        private static void CrossEyes(Transform root)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var r = side < 0f ? 0.15f : 0.115f;
                var eye = Group(root, "Eye", new Vector3(side * 0.135f, EyeY + (side < 0f ? -0.01f : 0.02f), EyeZ - 0.012f));
                Part(eye, "Pupil", Fan(Scale(Circle(), r)), "Dark", Vector3.zero);
                Part(eye, "Shine", Fan(Scale(Circle(), r * 0.34f)), "White", new Vector3(-r * 0.16f, r * 0.2f, 0.008f));
            }
        }

        private static void Glasses(Transform root)
        {
            var glasses = Group(root, "Drop", new Vector3(0f, EyeY, EyeZ + 0.03f));
            foreach (var side in new[] { -1f, 1f })
            {
                var at = new Vector3(side * 0.205f, 0f, 0f);
                Part(glasses, "Rim", Fan(Scale(Lens(), 0.36f)), "Rim", at);
                Part(glasses, "Glass", Fan(Scale(Lens(), 0.31f)), "Lens", at + new Vector3(0f, 0f, 0.008f));
                Part(glasses, "Glint", Strip(new[] { new Vector2(-0.095f, -0.005f), new Vector2(-0.045f, 0.065f) }, 0.028f), "White", at + new Vector3(0f, 0f, 0.016f));
                Part(glasses, "Glint2", Strip(new[] { new Vector2(-0.04f, -0.02f), new Vector2(-0.012f, 0.02f) }, 0.014f), "White", at + new Vector3(0f, 0f, 0.016f));
            }
            Part(glasses, "Bridge", Strip(new[] { new Vector2(-0.07f, 0.035f), new Vector2(0f, 0.062f), new Vector2(0.07f, 0.035f) }, 0.036f), "Rim", new Vector3(0f, 0f, 0.01f));
        }

        // ------------------------------------------------------------------ miệng (ép theo mặt cong của thân)
        private static void Laugh(Transform root)
        {
            var mouth = Group(root, "Mouth", Vector3.zero);
            var top = MouthY + 0.025f;
            var outline = new List<Vector2>();
            for (var i = 0; i <= 20; i++) // nửa dưới: nửa elip
            {
                var a = Mathf.PI + Mathf.PI * i / 20f;
                outline.Add(new Vector2(Mathf.Cos(a) * 0.14f, top + Mathf.Sin(a) * 0.135f));
            }
            for (var i = 9; i >= -9; i--) outline.Add(new Vector2(i / 10f * 0.14f, top - 0.014f * (1f - i * i / 100f))); // môi trên hơi trũng
            Part(mouth, "Inside", Wrapped(outline.ToArray(), new Vector2(0f, top - 0.065f), 0.016f), "Mouth", Vector3.zero);
            var tongue = new List<Vector2>();
            for (var i = 0; i < 24; i++)
            {
                var a = Mathf.PI * 2f * i / 24f;
                tongue.Add(new Vector2(Mathf.Cos(a) * 0.072f, top - 0.097f + Mathf.Sin(a) * 0.03f));
            }
            Part(mouth, "Tongue", Wrapped(tongue.ToArray(), new Vector2(0f, top - 0.097f), 0.022f), "Tongue", Vector3.zero);
        }

        private static void Tongue(Transform root, float width, float length)
        {
            var group = Group(root, "Tongue", Vector3.zero);
            var top = MouthY - 0.008f;
            Func<float, float, Vector2[]> shape = (w, l) =>
            {
                var list = new List<Vector2> { new Vector2(-w * 0.5f, top) };
                for (var i = 0; i <= 16; i++)
                {
                    var a = Mathf.PI + Mathf.PI * i / 16f;
                    list.Add(new Vector2(Mathf.Cos(a) * w * 0.5f, top - l + w * 0.5f + Mathf.Sin(a) * w * 0.5f));
                }
                list.Add(new Vector2(w * 0.5f, top));
                return list.ToArray();
            };
            var center = new Vector2(0f, top - length * 0.45f);
            Part(group, "Edge", Wrapped(shape(width + 0.022f, length + 0.012f), center, 0.026f), "PinkEdge", Vector3.zero);
            Part(group, "Fill", Wrapped(shape(width, length), center, 0.034f), "Tongue", Vector3.zero);
            Part(group, "Line", Wrapped(new[] { new Vector2(-0.006f, top), new Vector2(-0.005f, top - length * 0.62f), new Vector2(0.005f, top - length * 0.62f), new Vector2(0.006f, top) },
                new Vector2(0f, top - length * 0.31f), 0.04f), "PinkEdge", Vector3.zero);
        }

        /// <summary>Đa giác phẳng ép lên mặt thân, nhô ra <paramref name="lift"/>.</summary>
        private static Mesh Wrapped(Vector2[] outline, Vector2 center, float lift)
        {
            const int rings = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var n = outline.Length;
            for (var r = 0; r <= rings; r++)
                foreach (var p in outline)
                {
                    var q = Vector2.Lerp(center, p, r / (float)rings);
                    verts.Add(new Vector3(q.x, q.y, Surface(q) + lift));
                }
            for (var r = 0; r < rings; r++)
                for (var i = 0; i < n; i++)
                {
                    int a = r * n + i, b = r * n + (i + 1) % n, c = a + n, d = b + n;
                    Triangle(verts, tris, a, c, d);
                    Triangle(verts, tris, a, d, b);
                }
            return Mesh(verts, tris);
        }

        private static float Surface(Vector2 p)
        {
            RaycastHit hit;
            var from = new Vector3(500f + p.x, p.y, 3f);
            return _body.Raycast(new Ray(from, Vector3.back), out hit, 6f) ? hit.point.z : 0.46f;
        }

        // ------------------------------------------------------------------ hình phẳng (mặt quay về +z)
        private static Vector2[] Circle()
        {
            var p = new Vector2[32];
            for (var i = 0; i < p.Length; i++) p[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 16f), Mathf.Sin(i * Mathf.PI / 16f)) * 0.5f;
            return p;
        }

        private static Vector2[] Star()
        {
            var p = new Vector2[10];
            for (var i = 0; i < p.Length; i++)
            {
                var a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 0.55f : 0.27f);
            }
            return p;
        }

        private static Vector2[] Heart()
        {
            var p = new Vector2[40];
            for (var i = 0; i < p.Length; i++)
            {
                var t = i * Mathf.PI * 2f / p.Length;
                var s = Mathf.Sin(t);
                p[i] = new Vector2(16f * s * s * s, 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t) + 2f) / 32f;
            }
            return p;
        }

        private static Vector2[] Lens()
        {
            var p = new Vector2[40];
            for (var i = 0; i < p.Length; i++)
            {
                var a = i * Mathf.PI * 2f / p.Length;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                // chữ nhật bo tròn, đáy thu nhẹ
                p[i] = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.65f) * 0.5f * (s < 0f ? 1f + 0.12f * s : 1f),
                    Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.75f) * 0.34f);
            }
            return p;
        }

        private static Vector2[] Scale(Vector2[] p, float k)
        {
            var q = new Vector2[p.Length];
            for (var i = 0; i < p.Length; i++) q[i] = p[i] * k;
            return q;
        }

        private static Mesh Fan(Vector2[] outline)
        {
            var verts = new List<Vector3> { Vector3.zero };
            foreach (var p in outline) verts.Add(p);
            var tris = new List<int>();
            for (var i = 0; i < outline.Length; i++) Triangle(verts, tris, 0, 1 + i, 1 + (i + 1) % outline.Length);
            return Mesh(verts, tris);
        }

        private static Mesh Arc(float radius, float width, float from, float to)
        {
            var p = new Vector2[17];
            for (var i = 0; i < p.Length; i++)
            {
                var a = Mathf.Lerp(from, to, i / (p.Length - 1f)) * Mathf.Deg2Rad;
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a) - 0.5f) * radius;
            }
            return Strip(p, width);
        }

        /// <summary>Nét vẽ dày <paramref name="width"/> đi qua các điểm, hai đầu bo tròn.</summary>
        private static Mesh Strip(Vector2[] points, float width)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i < points.Length; i++)
            {
                var dir = (points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                var side = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                verts.Add(points[i] + side);
                verts.Add(points[i] - side);
                if (i == 0) continue;
                var k = (i - 1) * 2;
                Triangle(verts, tris, k, k + 2, k + 3);
                Triangle(verts, tris, k, k + 3, k + 1);
            }
            foreach (var end in new[] { points[0], points[points.Length - 1] })
            {
                var c = verts.Count;
                verts.Add(end);
                for (var i = 0; i < 12; i++) verts.Add(end + new Vector2(Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f)) * (width * 0.5f));
                for (var i = 0; i < 12; i++) Triangle(verts, tris, c, c + 1 + i, c + 1 + (i + 1) % 12);
            }
            return Mesh(verts, tris);
        }

        private static void Triangle(List<Vector3> v, List<int> tris, int a, int b, int c)
        {
            var z = Vector3.Cross(v[b] - v[a], v[c] - v[a]).z;
            tris.Add(a);
            tris.Add(z >= 0f ? b : c);
            tris.Add(z >= 0f ? c : b);
        }

        private static Mesh Mesh(List<Vector3> verts, List<int> tris)
        {
            var m = new Mesh();
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void Part(Transform parent, string name, Mesh mesh, string color, Vector3 position)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Material(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Material Material(string name)
        {
            var path = Dir + "Face" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Color c;
            switch (name)
            {
                case "Gold": c = new Color(1f, 0.83f, 0.08f); break;
                case "GoldEdge": c = new Color(0.55f, 0.24f, 0.02f); break;
                case "Pink": c = new Color(1f, 0.2f, 0.42f); break;
                case "PinkEdge": c = new Color(0.6f, 0.04f, 0.2f); break;
                case "Tongue": c = new Color(1f, 0.45f, 0.55f); break;
                case "Mouth": c = new Color(0.4f, 0.05f, 0.12f); break;
                case "Lens": c = new Color(0.07f, 0.08f, 0.16f); break;
                case "Rim": c = new Color(0.02f, 0.02f, 0.03f); break;
                case "Dark": c = new Color(0.07f, 0.04f, 0.04f); break;
                default: c = Color.white; break;
            }
            // màu phẳng như nét vẽ, không đổ bóng theo đèn
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Face" + name };
            m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
