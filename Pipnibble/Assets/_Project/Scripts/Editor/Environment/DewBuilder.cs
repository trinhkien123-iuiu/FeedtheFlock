using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WTF.Presentation.Objects;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Vines (giọt sương): thay viên tròn trắng trên lá bằng giọt nước hình giọt, đặt sẵn giọt trên lá sen
    /// ngọn dây và hai lá nhỏ; lúc chơi mỗi dây chỉ hiện ngẫu nhiên vài giọt (có dây không giọt nào). Giữ nguyên phần
    /// còn lại của prefab dây.
    /// </summary>
    internal static class DewBuilder
    {
        private const string Feature = "Gameplay/Vine";

        [MenuItem("WTF/Build/Vines (giọt sương)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var mesh = Drop();
            var matPath = AssetPaths.Material(Feature, "DewDrop");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("WTF/Dew Drop")) { name = "DewDrop" };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var root = PrefabUtility.LoadPrefabContents(AssetPaths.Prefab(Feature, "Vine"));
            try
            {
                var old = new List<GameObject>();
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Dew")) old.Add(t.gameObject);
                foreach (var go in old) if (go != null) Object.DestroyImmediate(go);

                var dews = new List<GameObject>
                {
                    Place(root.transform.Find("LilyPad"), "Dew", mesh, mat, new Vector3(-0.075f, 0.03f, 0.035f), 35f, 1f),
                    Place(root.transform.Find("LilyPad"), "DewSmall", mesh, mat, new Vector3(0.07f, 0.028f, -0.06f), -60f, 0.6f),
                    Place(root.transform.Find("SmallLeaf0"), "Dew", mesh, mat, new Vector3(0.012f, 0.024f, 0.09f), 10f, 0.85f),
                    Place(root.transform.Find("SmallLeaf1"), "Dew", mesh, mat, new Vector3(-0.014f, 0.024f, 0.11f), -15f, 0.9f),
                };
                var so = new SerializedObject(root.GetComponent<VineBind>());
                var list = so.FindProperty("_dews");
                list.arraySize = dews.Count;
                for (var i = 0; i < dews.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = dews[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, AssetPaths.Prefab(Feature, "Vine"));
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã thay giọt sương trên dây leo.");
        }

        private static GameObject Place(Transform parent, string name, Mesh mesh, Material mat, Vector3 at, float yaw, float size)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>Giọt nước nằm trên lá: đáy hình giọt (bầu một đầu, nhọn về +z), mặt trên phồng như thấu kính.</summary>
        private static Mesh Drop()
        {
            const int around = 40, rings = 10;
            const float half = 0.082f, wide = 0.074f, high = 0.052f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var j = 0; j <= rings; j++)
            {
                var u = j / (float)rings * Mathf.PI * 0.5f;
                var shrink = Mathf.Cos(u);
                for (var i = 0; i < around; i++)
                {
                    var t = i / (float)around * Mathf.PI * 2f;
                    // đường giọt nước: t = 0 là mũi nhọn
                    var x = Mathf.Sin(t) * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 0.5f)), 0.9f) * wide;
                    var z = Mathf.Cos(t) * half;
                    // đỉnh phồng lệch về phía đầu bầu
                    var centre = -0.3f * half * (1f - shrink);
                    vertices.Add(new Vector3(x * shrink, high * Mathf.Sin(u), centre + z * shrink));
                }
            }
            for (var j = 0; j < rings; j++)
                for (var i = 0; i < around; i++)
                {
                    int a = j * around + i, b = j * around + (i + 1) % around, c = a + around, d = b + around;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            var path = AssetPaths.Mesh(Feature, "DewDrop");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "DewDrop" };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // mặt phải nhìn ra ngoài (lên trên); sai chiều thì lật
            var normals = mesh.normals;
            if (normals[(rings - 1) * around].y < 0f)
            {
                triangles.Reverse();
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
