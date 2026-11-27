using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WTF.App;
using WTF.Data.Config;
using WTF.Presentation.Flow;
using WTF.Presentation.Objects;
using WTF.Presentation.Pot;
using WTF.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Frog Emotes: nhập icon cảm xúc (Art/IconMeme/Sliced), tạo EmoteSet, prefab bong bóng và chùm sao,
    /// đặt lớp bong bóng + bộ va chạm vào scene Game rồi nối script. Chạy lại được; prefab / object đã có thì giữ nguyên số chỉnh tay.
    /// </summary>
    public static class FrogEmoteBuilder
    {
        private const string Art = "Assets/_Game/Art/IconMeme/Sliced/";
        private const string SetPath = "Assets/_Game/Data/EmoteSet.asset";
        private const string BubblePath = "Assets/_Game/Prefabs/UI/EmoteBubble.prefab";
        private const string StarsPath = "Assets/_Game/Prefabs/Objects/DizzyStars.prefab";
        private const string PuffPath = "Assets/_Game/Prefabs/Objects/HitPuff.prefab";
        private const string GameScene = "Assets/_Game/Scenes/Game.unity";
        private const float BubbleWidthRatio = 0.17f; // so với bề ngang canvas

        private static readonly string[] Colors = { "red", "blue", "yellow", "green", "purple", "orange" };
        private static readonly string[] Moods = { "smug", "shock", "angry", "cry", "wink", "yummy" };

        [MenuItem("WTF/Build/Frog Emotes")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước khi dựng icon cảm xúc."); return; }
            foreach (var file in Directory.GetFiles(Art, "*.png")) ImportSprite(file.Replace('\\', '/'));

            var set = LoadOrCreateSet();
            var scene = EditorSceneManager.OpenScene(GameScene);
            var ui = Object.FindObjectOfType<GameUI>(true);
            var canvas = (RectTransform)ui.GetComponent<Canvas>().transform;
            var bubble = LoadOrCreateBubble(canvas.rect.width > 1f ? canvas.rect.width : 800f);
            var stars = LoadOrCreateStars();
            var puff = LoadOrCreatePuff();

            // lớp bong bóng: trên HUD / chữ combo, dưới panel giới thiệu và kết quả
            var layerT = canvas.Find("EmoteLayer");
            if (layerT == null)
            {
                var go = new GameObject("EmoteLayer", typeof(RectTransform));
                go.layer = canvas.gameObject.layer;
                layerT = go.transform;
                layerT.SetParent(canvas, false);
                var rt = (RectTransform)layerT;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var before = canvas.Find("FeaturePanel");
                if (before != null) layerT.SetSiblingIndex(before.GetSiblingIndex());
            }
            var layer = layerT.GetComponent<EmoteLayer>();
            if (layer == null) layer = layerT.gameObject.AddComponent<EmoteLayer>();
            Assign(layer, ("_set", set), ("_prefab", bubble.GetComponent<EmoteBubbleView>()), ("_worldCamera", Camera.main));
            Assign(ui, ("_emotes", layer));

            var player = Object.FindObjectOfType<EventPlayer>(true);
            var crowd = player.GetComponent<PotCrowd>();
            if (crowd == null) crowd = player.gameObject.AddComponent<PotCrowd>();
            Assign(crowd, ("_pot", Object.FindObjectOfType<PotView>(true)), ("_dizzyStars", stars), ("_hitPuff", puff));
            Assign(player, ("_crowd", crowd));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng icon cảm xúc + va chạm ếch vào scene Game.");
        }

        private static void ImportSprite(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) { AssetDatabase.ImportAsset(path); ti = (TextureImporter)AssetImporter.GetAtPath(path); }
            if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 512;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        private static EmoteSet LoadOrCreateSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<EmoteSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<EmoteSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            var list = new EmoteSet.ColorFaces[Colors.Length];
            for (var c = 0; c < Colors.Length; c++)
            {
                var faces = new Sprite[Moods.Length];
                for (var m = 0; m < Moods.Length; m++) faces[m] = Load($"frog_{Colors[c]}_{Moods[m]}");
                list[c] = new EmoteSet.ColorFaces { colorId = c, faces = faces };
            }
            set.Set(list);
            EditorUtility.SetDirty(set);
            return set;
        }

        private static GameObject LoadOrCreateBubble(float canvasWidth)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BubblePath);
            if (existing != null) return existing;
            // ảnh khung 320 × 368; chóp đuôi ở y = 356, tâm vòng ở (160, 160) tính từ mép trên
            var width = Mathf.Round(canvasWidth * BubbleWidthRatio);
            var k = width / 320f;
            var root = new GameObject("EmoteBubble", typeof(RectTransform), typeof(CanvasGroup), typeof(EmoteBubbleView));
            root.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(320f, 368f) * k;
            rt.pivot = new Vector2(0.5f, 12f / 368f);
            Layer(rt, "Back", Load("bubble_back"));
            var ring = Layer(rt, "Ring", Load("bubble_ring"));
            Layer(rt, "Inner", Load("bubble_inner"));
            var face = Layer(rt, "Face", Load("frog_green_wink"));
            var f = face.rectTransform;
            f.anchorMin = f.anchorMax = new Vector2(0.5f, 1f - 160f / 368f);
            f.sizeDelta = Vector2.one * (232f * k);
            f.anchoredPosition = Vector2.zero;
            Assign(root.GetComponent<EmoteBubbleView>(), ("_ring", ring), ("_face", face));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BubblePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Image Layer(RectTransform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private static GameObject LoadOrCreateStars()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(StarsPath);
            if (existing != null) return existing;
            var root = new GameObject("DizzyStars", typeof(OrbitStars));
            var sprite = Load("star");
            for (var i = 0; i < 3; i++)
            {
                var star = new GameObject("Star" + i, typeof(SpriteRenderer));
                star.transform.SetParent(root.transform, false);
                var a = Mathf.PI * 2f * i / 3f;
                star.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.14f, 0f);
                star.transform.localScale = Vector3.one * 0.3f;
                var r = star.GetComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = 5;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, StarsPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject LoadOrCreatePuff()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            if (existing != null) return existing;
            var root = new GameObject("HitPuff", typeof(BurstStars));
            var sprite = Load("star");
            for (var i = 0; i < 6; i++)
            {
                var star = new GameObject("Star" + i, typeof(SpriteRenderer));
                star.transform.SetParent(root.transform, false);
                var r = star.GetComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = 5;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PuffPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Assign(Object target, params (string name, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in fields) so.FindProperty(name).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
