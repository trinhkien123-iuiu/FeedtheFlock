using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WTF.Presentation.Audio;
using WTF.Presentation.Boards;
using WTF.Presentation.Objects;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Mechanic FX: hiệu ứng + âm thanh cho hòm, giếng, thang máy, cú hất của ếch.
    /// Prefab đã có thì giữ nguyên số chỉnh tay, chỉ nối phần còn thiếu; chỉ đụng scene Game khi BoardBuilder chưa có prefab thang máy.
    /// </summary>
    public static class MechanicFxBuilder
    {
        private const string Art = "Assets/_Game/Art/IconMeme/Sliced/";
        private const string CratePieces = "Assets/_Original/WhatTheFlock/GameObject/cratePieces.prefab";
        private const string DustPath = "Assets/_Game/Prefabs/Objects/DustPuff.prefab";
        private const string BurstPath = "Assets/_Game/Prefabs/Board/CrateBurst.prefab";
        private const string WellPath = "Assets/_Game/Prefabs/Board/Well.prefab";
        private const string AudioPath = "Assets/_Game/Prefabs/Audio.prefab";
        private const string BumpClip = "Assets/_Original/FeedTheFlock/AudioClip/SFX_Pop_Mouth_Low_1.ogg";
        private const string ElevatorClip = "Assets/_Original/FeedTheFlock/AudioClip/PadlockOpensound.ogg";
        private const string GameScene = "Assets/_Game/Scenes/Game.unity";
        private static readonly string[] Objects = { "Assets/_Game/Prefabs/Objects/Food.prefab", "Assets/_Game/Prefabs/Objects/Frog.prefab" };

        [MenuItem("WTF/Build/Mechanic FX")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước khi dựng hiệu ứng."); return; }
            var dust = Dust();
            var burst = Burst(dust);
            foreach (var path in Objects)
                Edit(path, root => AssignIfEmpty(root.GetComponent<BoardObjectView>(), "_crateBreak", burst));
            Edit(WellPath, root =>
            {
                var view = root.GetComponent<WellView>();
                if (view == null) view = root.AddComponent<WellView>();
                AssignIfEmpty(view, "_body", root.transform.Find("Rotater"));
                var counter = root.transform.Find("CanvasWell/group/Counter");
                if (counter != null) AssignIfEmpty(view, "_counter", counter.GetComponent<TMPro.TMP_Text>());
                var group = root.transform.Find("CanvasWell/group");
                if (group != null) AssignIfEmpty(view, "_badge", group.gameObject);
                AssignIfEmpty(view, "_spitPuff", dust);
                Badge(root);
                Preview(root, view);
            });
            AddSound(SoundId.Bump, BumpClip, 0.9f, new Vector2(0.85f, 1.15f), 0.15f);
            AddSound(SoundId.Elevator, ElevatorClip, 0.7f, new Vector2(0.95f, 1.05f), 0.1f);
            Elevators();
            HideStencilMasks(WellPath, "Assets/_Game/Prefabs/Board/Elevator2.prefab", "Assets/_Game/Prefabs/Board/Elevator3.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng hiệu ứng hòm / giếng và âm hất nhau.");
        }

        /// <summary>
        /// Ống giếng: mô hình tí hon của vật sắp nhả; tắt phần "Hole" (miệng hố gốc cần stencil, không có thì chỉ còn
        /// một viền đen mảnh lộ trên mặt nước).
        /// </summary>
        private static void Preview(GameObject root, WellView view)
        {
            AssignIfEmpty(view, "_frogPreview", AssetDatabase.LoadAssetAtPath<GameObject>(Objects[1]).GetComponent<WTF.Presentation.Objects.BoardObjectView>());
            AssignIfEmpty(view, "_foodPreview", AssetDatabase.LoadAssetAtPath<GameObject>(Objects[0]).GetComponent<WTF.Presentation.Objects.BoardObjectView>());
            var factory = Object.FindObjectOfType<WTF.Presentation.Objects.BoardObjectFactory>(true);
            if (factory != null)
            {
                var so = new SerializedObject(factory);
                AssignIfEmpty(view, "_palette", so.FindProperty("_palette").objectReferenceValue);
                AssignIfEmpty(view, "_cratePreview", so.FindProperty("_cratePrefab").objectReferenceValue);
            }
            var hole = root.transform.Find("Rotater/Hole");
            if (hole != null) hole.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>
        /// Biển số giếng: prefab gốc mất sprite nền và cỡ chữ (script gốc đặt lúc chạy) → tròn tím, số trắng như icon "Well".
        /// Chỉ chạy khi nền chưa có sprite (đã chỉnh tay thì giữ nguyên).
        /// </summary>
        private static void Badge(GameObject root)
        {
            var bg = root.transform.Find("CanvasWell/group/BG")?.GetComponent<UnityEngine.UI.Image>();
            var text = root.transform.Find("CanvasWell/group/Counter")?.GetComponent<TMPro.TMP_Text>();
            if (bg == null || text == null || bg.sprite != null) return;
            bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Original/WhatTheFlock/Sprite/white_circle.asset");
            bg.color = new Color(0.47f, 0.25f, 0.85f);
            bg.raycastTarget = false;
            bg.rectTransform.sizeDelta = new Vector2(0.58f, 0.58f);
            text.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/_Game/Art/Fonts/Baloo SDF.asset");
            text.fontSize = 0.4f; // canvas thế giới scale 1: cỡ chữ tính thẳng bằng đơn vị thế giới
            text.fontStyle = TMPro.FontStyles.Bold;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TMPro.TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = new Vector2(0.6f, 0.5f);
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

        private static void AssignIfEmpty(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p.objectReferenceValue != null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Dust()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DustPath);
            if (existing != null) return existing;
            var file = Art + "dust.png";
            AssetDatabase.ImportAsset(file);
            var ti = (TextureImporter)AssetImporter.GetAtPath(file);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file);

            var root = new GameObject("DustPuff", typeof(BurstStars));
            for (var i = 0; i < 6; i++)
            {
                var puff = new GameObject("Dust" + i, typeof(SpriteRenderer));
                puff.transform.SetParent(root.transform, false);
                var r = puff.GetComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.color = new Color(1f, 1f, 1f, 0.85f);
                r.sortingOrder = 4;
            }
            var so = new SerializedObject(root.GetComponent<BurstStars>());
            so.FindProperty("_time").floatValue = 0.42f;
            so.FindProperty("_spread").floatValue = 0.65f;
            so.FindProperty("_size").floatValue = 0.6f;
            so.FindProperty("_height").floatValue = 0.35f;
            so.FindProperty("_towardCamera").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, DustPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Mảnh hòm gốc (cratePieces) + diễn hoạt văng mảnh. Script gốc đã mất thì gỡ bỏ trên bản sao.</summary>
        private static GameObject Burst(GameObject dust)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath);
            if (existing != null) return existing;
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CratePieces));
            root.name = "CrateBurst";
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            var fly = root.AddComponent<FlyingPieces>();
            AssignIfEmpty(fly, "_puff", dust);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BurstPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Prefab thang máy từ model gốc (bỏ Animator / script mất, diễn bằng code), nối vào BoardBuilder trong scene Game.</summary>
        private static void Elevators()
        {
            var small = ElevatorPrefab("ElevatorDouble", "Assets/_Game/Prefabs/Board/Elevator2.prefab");
            var large = ElevatorPrefab("ElevatorTriple", "Assets/_Game/Prefabs/Board/Elevator3.prefab");
            MetalLook(small, large);
            var scene = SceneManager.GetActiveScene();
            if (scene.path != GameScene) scene = EditorSceneManager.OpenScene(GameScene);
            var builder = Object.FindObjectOfType<BoardBuilder>(true);
            var so = new SerializedObject(builder);
            if (so.FindProperty("_elevatorSmall").objectReferenceValue != null && so.FindProperty("_elevatorLarge").objectReferenceValue != null) return;
            AssignIfEmpty(builder, "_elevatorSmall", small);
            AssignIfEmpty(builder, "_elevatorLarge", large);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Cửa thang máy kim loại: texture cửa 2 cánh dựng từ cửa của Bounce_Blast (ElevatorCover.png → ElevatorDoorMetal.png, UV cánh gốc trải đúng
        /// nửa trái / nửa phải) trên bản sao material gốc; khung cũng đổi sang màu thép sáng. Material đã có thì giữ nguyên.
        /// </summary>
        private static void MetalLook(params ElevatorView[] views)
        {
            var cover = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Elevator/ElevatorDoorMetal.png");
            foreach (var view in views)
            {
                var path = AssetDatabase.GetAssetPath(view);
                Edit(path, root =>
                {
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.name == "DoorA" || r.name == "DoorB")
                            r.sharedMaterial = Metal("ElevatorDoorMetal", r.sharedMaterial, cover, new Color(0.62f, 0.66f, 0.74f));
                        else if (r.name == "Frame")
                            r.sharedMaterial = Metal("ElevatorFrameMetal", r.sharedMaterial, null, new Color(0.40f, 0.47f, 0.58f));
                    }
                });
            }
        }

        private static Material Metal(string name, Material source, Texture2D texture, Color color)
        {
            var path = $"Assets/_Game/Art/Elevator/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(source) { name = name };
            m.SetTexture("_BaseMap", texture); // khung: màu trơn
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static ElevatorView ElevatorPrefab(string source, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<ElevatorView>();
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Original/WhatTheFlock/GameObject/" + source + ".prefab"));
            root.name = System.IO.Path.GetFileNameWithoutExtension(path);
            root.transform.position = Vector3.zero;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            foreach (var a in root.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            var view = root.AddComponent<ElevatorView>();
            var group = root.transform.Find("Scaler/AnimGRP");
            AssignIfEmpty(view, "_platform", group);
            AssignIfEmpty(view, "_doorA", group.Find("DoorA"));
            AssignIfEmpty(view, "_doorB", group.Find("DoorB"));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ElevatorView>();
        }

        /// <summary>
        /// Tấm "Mask" gốc dùng shader stencil mà bản rip chỉ còn vỏ rỗng (tô TRẮNG đặc): tắt đi, kẻo phủ trắng lên cửa / lòng giếng.
        /// </summary>
        private static void HideStencilMasks(params string[] paths)
        {
            foreach (var path in paths)
                Edit(path, root =>
                {
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.name == "Mask") r.enabled = false;
                });
        }

        private static void AddSound(SoundId id, string clip, float volume, Vector2 pitch, float minInterval)
        {
            Edit(AudioPath, root =>
            {
                var so = new SerializedObject(root.GetComponent<SoundPlayer>());
                var list = so.FindProperty("_sounds");
                for (var i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == (int)id) return;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("id").intValue = (int)id;
                e.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clip);
                e.FindPropertyRelative("volume").floatValue = volume;
                e.FindPropertyRelative("pitch").vector2Value = pitch;
                e.FindPropertyRelative("loop").boolValue = false;
                e.FindPropertyRelative("minInterval").floatValue = minInterval;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }
    }
}
