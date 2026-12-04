using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WTF.UI;
using Object = UnityEngine.Object;

namespace WTF.Editor
{
    /// <summary>
    /// Dựng panel thua hai nút (Bỏ rơi / Hồi sinh) và panel Thất bại (trái tim nứt -1 + Thử lại), nối vào GameUI trong scene Game.
    /// Mượn nút / chữ / icon từ HeartDialog và HeartLoss để giữ đúng sprite, font, vật liệu. Chạy lại được (dựng lại từ đầu).
    /// </summary>
    internal static class LoseChoiceBuilder
    {
        private const string LosePath = AssetPaths.Prefabs + "UI/Screens/LosePanel.prefab";
        private const string DefeatPath = AssetPaths.Prefabs + "UI/Screens/DefeatPanel.prefab";
        private const string DialogPath = AssetPaths.Prefabs + "UI/Popups/HeartDialog.prefab";
        private const string HeartLossPath = AssetPaths.Prefabs + "UI/Widgets/HeartLoss.prefab";
        private const string ScenePath = AssetPaths.GameScene;

        [MenuItem("WTF/UI/Build Lose Choice + Defeat Panel")]
        public static void Build()
        {
            ImportSprites();
            var dialog = PrefabUtility.LoadPrefabContents(DialogPath);
            var heartLoss = PrefabUtility.LoadPrefabContents(HeartLossPath);
            try
            {
                BuildLose(dialog);
                BuildDefeat(dialog, heartLoss);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(dialog);
                PrefabUtility.UnloadPrefabContents(heartLoss);
            }
            WireScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] LoseChoiceBuilder: xong");
        }

        // ------------------------------------------------------------ sprite lấy từ Block Jam 3D (bản rip)
        private const string SpriteDir = AssetPaths.Sprites + "UI/GameOver/";

        private static Sprite BJ(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

        private static void ImportSprites()
        {
            foreach (var name in new[] { "BJ_btn_red", "BJ_btn_green", "BJ_btn_close", "BJ_btn_back", "BJ_icon_retry", "BJ_bg_pond", "BJ_heart", "BJ_heart_crack", "BJ_bg_gradient" })
            {
                var path = SpriteDir + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.maxTextureSize = name == "BJ_bg_pond" ? 2048 : 512;
                imp.spritePixelsPerUnit = 100f;
                imp.spriteBorder = name.StartsWith("BJ_btn_r") || name.StartsWith("BJ_btn_g") ? new Vector4(64f, 64f, 64f, 64f) : Vector4.zero;
                imp.SaveAndReimport();
            }
        }

        /// <summary>Đổi hình nút mượn từ HeartDialog sang sprite Block Jam (cắt 9 mảnh nếu có viền).</summary>
        private static void Skin(Transform button, string sprite)
        {
            var img = button.GetComponent<Image>();
            img.sprite = BJ(sprite);
            img.type = img.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.preserveAspect = false;
        }

        // ------------------------------------------------------------ panel thua
        private static void BuildLose(GameObject dialog)
        {
            var root = PrefabUtility.LoadPrefabContents(LosePath);
            try
            {
                var parent = root.transform.Find("AnimationGRP");
                // đã dựng rồi thì giữ nguyên (vị trí / cỡ chỉnh tay trên prefab) — muốn dựng lại thì xoá hai nút trước
                if (parent.Find("GiveUpButton") != null && parent.Find("ReviveButton") != null) return;
                var card = dialog.transform.Find("Card");

                var revive = Clone(card.Find("Primary"), parent, "ReviveButton", new Vector2(250f, -430f), new Vector2(470f, 200f));
                Skin(revive, "BJ_btn_green");
                Label(revive, "Label", "Hồi sinh", new Vector2(0f, 40f), 62f);
                var reviveRow = Row(revive);
                var coin = revive.Find("Coin");
                coin.SetParent(reviveRow, false);
                Icon(coin, 76f, 76f);
                var cost = Clone(revive.Find("Label"), reviveRow, "Cost", Vector2.zero, new Vector2(100f, 90f));
                var costText = cost.GetComponent<TMP_Text>();
                Style(costText.transform, "50", 64f);
                costText.alignment = TextAlignmentOptions.Midline;

                var giveUp = Clone(card.Find("Secondary"), parent, "GiveUpButton", new Vector2(-250f, -430f), new Vector2(470f, 200f));
                Skin(giveUp, "BJ_btn_red");
                Label(giveUp, "Label", "Bỏ rơi", new Vector2(0f, 40f), 62f);
                var giveUpRow = Row(giveUp);
                var heart = Clone(card.Find("Heart"), giveUpRow, "HeartIcon", Vector2.zero, new Vector2(84f, 74f));
                foreach (Transform c in heart) Object.DestroyImmediate(c.gameObject);
                var heartImage = heart.GetComponent<Image>();
                heartImage.sprite = BJ("BJ_heart");
                heartImage.raycastTarget = false;
                Icon(heart, 84f, 74f);
                var minus = Clone(card.Find("Title"), giveUpRow, "Minus", Vector2.zero, new Vector2(100f, 90f));
                Style(minus, "-1", 64f);
                minus.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Midline;

                var view = root.GetComponent<ResultView>();
                var so = new SerializedObject(view);
                so.FindProperty("_giveUpButton").objectReferenceValue = giveUp.GetComponent<Button>();
                so.FindProperty("_reviveButton").objectReferenceValue = revive.GetComponent<Button>();
                so.FindProperty("_reviveCostLabel").objectReferenceValue = costText;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, LosePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------ panel Thất bại
        private static void BuildDefeat(GameObject dialog, GameObject heartLoss)
        {
            // đã có prefab thì giữ nguyên (chỉnh tay) — muốn dựng lại thì xoá prefab trước
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DefeatPath) != null) return;
            var root = new GameObject("DefeatPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(DefeatView));
            try
            {
                var rt = (RectTransform)root.transform;
                Stretch(rt);
                var card = dialog.transform.Find("Card");

                var bg = MakeImage(root.transform, "BG", Color.white);
                bg.sprite = BJ("BJ_bg_pond");
                // ảnh nền 841x1870: phủ kín mọi tỉ lệ màn mà không méo (CoverParent phóng đều khi khung rộng / cao hơn)
                bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                bg.rectTransform.sizeDelta = new Vector2(1080f, 2401f);
                bg.rectTransform.anchoredPosition = Vector2.zero;
                bg.gameObject.AddComponent<CoverParent>();

                // toạ độ vết nứt / "-1" đo từ video mẫu (heartbreak.mp4) theo hộp bao của trái tim
                var heart = Clone(heartLoss.transform.Find("Heart"), root.transform, "Heart", new Vector2(0f, 130f), new Vector2(560f, 495f));
                Object.DestroyImmediate(heart.Find("Count").gameObject);
                Object.DestroyImmediate(heart.Find("Left").gameObject);
                Object.DestroyImmediate(heart.Find("Right").gameObject);
                var whole = heart.Find("Whole");
                Place(whole, Vector2.zero, new Vector2(560f, 495f));
                whole.GetComponent<Image>().sprite = BJ("BJ_heart");
                var crack = Clone(whole, heart, "Crack", new Vector2(-31f, 59f), new Vector2(135f, 328f));
                crack.GetComponent<Image>().sprite = BJ("BJ_heart_crack");
                var minus = heart.Find("Minus");
                Place(minus, new Vector2(140f, -127f), new Vector2(320f, 220f));
                Style(minus, "-1", 200f);
                var minusText = minus.GetComponent<TMP_Text>();
                minusText.color = new Color(1f, 0.96f, 0.88f);
                minusText.fontSharedMaterial = OutlineMaterial(minusText.fontSharedMaterial, new Color(0.55f, 0.07f, 0.12f));
                minus.SetAsLastSibling();

                // nút Thử lại ở dưới (chữ), nút X ở trên về Home
                var retry = Clone(card.Find("Primary"), root.transform, "RetryButton", new Vector2(0f, -820f), new Vector2(620f, 210f));
                Skin(retry, "BJ_btn_green");
                Label(retry, "Label", "Thử lại", new Vector2(0f, 8f), 88f);
                Object.DestroyImmediate(retry.Find("Coin").gameObject);

                var close = Clone(card.Find("Close"), root.transform, "CloseButton", Vector2.zero, new Vector2(150f, 155f));
                Skin(close, "BJ_btn_close");
                close.anchorMin = close.anchorMax = new Vector2(1f, 1f);
                close.anchoredPosition = new Vector2(-110f, -170f);

                var so = new SerializedObject(root.GetComponent<DefeatView>());
                so.FindProperty("_heart").objectReferenceValue = heart;
                so.FindProperty("_whole").objectReferenceValue = whole.GetComponent<Image>();
                so.FindProperty("_crack").objectReferenceValue = crack;
                so.FindProperty("_minus").objectReferenceValue = minusText;
                so.FindProperty("_retry").objectReferenceValue = retry.GetComponent<Button>();
                so.FindProperty("_close").objectReferenceValue = close.GetComponent<Button>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, DefeatPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ------------------------------------------------------------ scene
        private static void WireScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var ui = Object.FindObjectOfType<GameUI>(true);
            var so = new SerializedObject(ui);
            var lose = (ResultView)so.FindProperty("_lose").objectReferenceValue;
            var existing = (DefeatView)so.FindProperty("_defeat").objectReferenceValue;
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefeatPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, lose.transform.parent);
            instance.transform.SetSiblingIndex(lose.transform.GetSiblingIndex() + 1);
            var rt = (RectTransform)instance.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            instance.SetActive(false);
            so.FindProperty("_defeat").objectReferenceValue = instance.GetComponent<DefeatView>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------ tiện ích
        private static void Delete(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        private static RectTransform Clone(Transform source, Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = Object.Instantiate(source.gameObject, parent, false);
            go.name = name;
            var rt = (RectTransform)go.transform;
            rt.localScale = Vector3.one;
            Place(rt, pos, size);
            return rt;
        }

        private static void Place(Transform t, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)t;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Hàng icon + số nằm giữa phần dưới của nút, tự căn giữa theo bề rộng thật.</summary>
        private static RectTransform Row(Transform button)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(button, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -42f);
            rt.sizeDelta = new Vector2(420f, 90f);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 4f;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return rt;
        }

        private static void Icon(Transform t, float w, float h)
        {
            var e = t.GetComponent<LayoutElement>() ?? t.gameObject.AddComponent<LayoutElement>();
            e.preferredWidth = w;
            e.preferredHeight = h;
        }

        /// <summary>Bản sao vật liệu chữ với viền màu khác (lưu thành asset để prefab giữ được).</summary>
        private static Material OutlineMaterial(Material source, Color outline)
        {
            const string dir = AssetPaths.Materials + "UI";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(AssetPaths.Materials.TrimEnd('/'), "UI");
            var path = dir + "/HeartMinusOutline.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(source);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.CopyPropertiesFromMaterial(source);
            mat.SetColor("_OutlineColor", outline);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Chữ cỡ cố định (mẫu HeartDialog bật tự co chữ nên đặt cỡ không ăn).</summary>
        private static void Style(Transform t, string text, float size)
        {
            var tmp = t.GetComponent<TMP_Text>();
            tmp.enableAutoSizing = false;
            tmp.enableWordWrapping = false;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Color.white;
        }

        private static void Label(Transform parent, string child, string text, Vector2 pos, float size)
        {
            var t = parent.Find(child);
            Place(t, pos, new Vector2(440f, 100f));
            Style(t, text, size);
            t.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Center;
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
