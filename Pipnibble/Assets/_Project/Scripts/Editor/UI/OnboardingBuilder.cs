using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WTF.App;
using WTF.Presentation.Boards;
using WTF.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Dựng lớp dạy chơi: bàn tay anim gốc (TutorialPanel) + bảng hiệu gỗ cắm cọc (asset Block Jam) thành prefab,
    /// màn mây chuyển cảnh (CloudCurtain gốc), đặt cả hai vào scene Game và nối GameUI / Onboarding.
    /// Chạy lại được: bảng hiệu / mây đã có trên prefab thì giữ nguyên chỉnh tay.
    /// </summary>
    internal static class OnboardingBuilder
    {
        private const string PrefabPath = AssetPaths.Prefabs + "UI/Widgets/Onboarding.prefab";
        private const string CurtainPath = AssetPaths.Prefabs + "UI/Widgets/CloudCurtain.prefab";
        private const string SpriteDir = AssetPaths.UiSprites + "Onboarding/";

        // viền 9-slice của bảng gỗ (trái, dưới, phải, trên) — đo từ ảnh gốc 142×169
        private static readonly Vector4 PanelBorder = new Vector4(60f, 58f, 60f, 66f);

        [MenuItem("WTF/UI/Build Onboarding")]
        public static void Build()
        {
            ImportSprites();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) BuildPrefab();
            else UpgradePrefab();
            var curtainAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CurtainPath);
            if (curtainAsset == null || new SerializedObject(curtainAsset.GetComponent<CloudCurtainView>()).FindProperty("_pieces").arraySize == 0) BuildCurtain(); // chưa có / bố cục cũ
            WireScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] OnboardingBuilder: xong");
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");

        private static void ImportSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                var border = path.EndsWith("BJ_tutorial_panel.png") ? PanelBorder : Vector4.zero;
                if (imp.textureType == TextureImporterType.Sprite && imp.spriteBorder == border) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
                imp.spriteBorder = border;
                imp.SaveAndReimport();
            }
        }

        private static void BuildPrefab()
        {
            var tutorial = PrefabUtility.LoadPrefabContents(AssetPaths.Prefabs + "UI/Popups/TutorialPanel.prefab");
            var root = new GameObject("Onboarding", typeof(RectTransform), typeof(CanvasGroup), typeof(OnboardingView));
            try
            {
                var rt = (RectTransform)root.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;

                // bàn tay gốc (Image + Animator tap), pivot đặt ở đầu ngón trỏ
                var hand = (RectTransform)Object.Instantiate(tutorial.transform.Find("Level1/Seq1/Hand"), root.transform, false);
                hand.name = "Hand";
                hand.anchorMin = hand.anchorMax = new Vector2(0.5f, 0.5f);
                hand.pivot = new Vector2(0.355f, 0.925f);
                hand.sizeDelta = new Vector2(260f, 260f);
                hand.localScale = Vector3.one;
                hand.GetComponent<Image>().raycastTarget = false;

                var so = new SerializedObject(root.GetComponent<OnboardingView>());
                so.FindProperty("_hand").objectReferenceValue = hand;
                so.ApplyModifiedPropertiesWithoutUndo();
                AddSign(root);
                hand.SetAsLastSibling();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
                PrefabUtility.UnloadPrefabContents(tutorial);
            }
        }

        /// <summary>Prefab cũ (bong bóng chữ): bỏ bong bóng, thêm bảng hiệu.</summary>
        private static void UpgradePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var changed = false;
                if (root.transform.Find("Sign") == null)
                {
                    var bubble = root.transform.Find("Bubble");
                    if (bubble != null) Object.DestroyImmediate(bubble.gameObject);
                    AddSign(root);
                    var hand = root.transform.Find("Hand");
                    if (hand != null) hand.SetAsLastSibling();
                    changed = true;
                }
                if (root.transform.Find("Spotlight") == null) { AddSpotlight(root); changed = true; }
                var groundHole = root.transform.Find("Spotlight/GroundSpot/Hole");
                if (groundHole != null && groundHole.Find("Ripples") == null) { AddRipples(groundHole); changed = true; }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Bảng gỗ cam lõi kem cắm trên cọc cỏ, neo giữa mép dưới (bãi cỏ dưới bàn chơi).</summary>
        private static void AddSign(GameObject root)
        {
            var hud = PrefabUtility.LoadPrefabContents(AssetPaths.Prefabs + "UI/Screens/HudPanel.prefab");
            try
            {
                var levelText = hud.transform.Find("LvlIndexBG/LevelIndexText").GetComponent<TMP_Text>();

                var sign = new GameObject("Sign", typeof(RectTransform));
                sign.transform.SetParent(root.transform, false);
                var srt = (RectTransform)sign.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
                srt.pivot = new Vector2(0.5f, 0f);              // nảy từ chân bảng (chỗ cắm cọc)
                srt.sizeDelta = new Vector2(920f, 170f);
                srt.anchoredPosition = new Vector2(0f, 365f);

                var post = NewImage("Post", sign.transform, Load("BJ_tutorial_post"));
                var prt = (RectTransform)post.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.sizeDelta = new Vector2(170f, 162f);
                prt.anchoredPosition = new Vector2(0f, 40f);

                var panel = NewImage("Panel", sign.transform, Load("BJ_tutorial_panel"));
                panel.type = Image.Type.Sliced;
                var pnl = (RectTransform)panel.transform;
                pnl.anchorMin = Vector2.zero;
                pnl.anchorMax = Vector2.one;
                pnl.offsetMin = pnl.offsetMax = Vector2.zero;

                var textGo = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(sign.transform, false);
                var trt = (RectTransform)textGo.transform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(70f, 40f);
                trt.offsetMax = new Vector2(-70f, -34f);
                var tmp = textGo.GetComponent<TextMeshProUGUI>();
                tmp.font = levelText.font;
                tmp.fontSharedMaterial = levelText.fontSharedMaterial;
                tmp.color = new Color(0.36f, 0.18f, 0.05f);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 30f;
                tmp.fontSizeMax = 50f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableWordWrapping = true;   // câu dài: xuống 2 dòng
                tmp.raycastTarget = false;
                tmp.text = "Giải phóng ếch và khối đồ ăn cho chúng";

                var so = new SerializedObject(root.GetComponent<OnboardingView>());
                so.FindProperty("_sign").objectReferenceValue = srt;
                so.FindProperty("_caption").objectReferenceValue = tmp;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(hud);
            }
        }

        /// <summary>
        /// Vùng sáng cho bước nhắc hàng chờ (Lv1) và nhấn giữ tăng tốc (Lv2): màn tối khoét lỗ + dòng chữ trắng viền.
        /// Dựng một lần — sau đó kích thước lỗ (Hole), vị trí / cỡ chữ (Label), độ tối (Dim.color) chỉnh tay trên prefab.
        /// </summary>
        private static void AddSpotlight(GameObject root)
        {
            var view = root.GetComponent<OnboardingView>();
            var so = new SerializedObject(view);
            var caption = (TMP_Text)so.FindProperty("_caption").objectReferenceValue;

            var group = new GameObject("Spotlight", typeof(RectTransform), typeof(CanvasGroup));
            group.transform.SetParent(root.transform, false);
            group.transform.SetAsFirstSibling();   // dưới bàn tay + bảng hiệu
            Stretch((RectTransform)group.transform);
            var cg = group.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(OnboardingSpotlight));
            dimGo.transform.SetParent(group.transform, false);
            var dimRt = (RectTransform)dimGo.transform;
            Stretch(dimRt);
            dimRt.offsetMin = new Vector2(-200f, -200f);   // tràn ra ngoài khung an toàn
            dimRt.offsetMax = new Vector2(200f, 200f);
            var dim = dimGo.GetComponent<OnboardingSpotlight>();
            dim.color = new Color(0f, 0.045f, 0.08f, 0.6f);
            dim.raycastTarget = false;

            var pot = Spot(group.transform, "PotSpot", caption, "Đừng để hàng chờ đầy", new Vector2(250f, 130f), Vector2.zero, new Vector2(0f, -150f));
            var ground = Spot(group.transform, "GroundSpot", caption, "Nhấn giữ nền đất để tăng tốc", new Vector2(260f, 260f), Vector2.zero, new Vector2(-300f, -230f));
            AddRipples(ground.Value);

            so.FindProperty("_spotGroup").objectReferenceValue = cg;
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.FindProperty("_potSpot.root").objectReferenceValue = pot.Key;
            so.FindProperty("_potSpot.hole").objectReferenceValue = pot.Value;
            so.FindProperty("_groundSpot.root").objectReferenceValue = ground.Key;
            so.FindProperty("_groundSpot.hole").objectReferenceValue = ground.Value;
            so.ApplyModifiedPropertiesWithoutUndo();
            group.SetActive(false);
        }

        /// <summary>
        /// Vòng sóng toả ra từ tâm lỗ sáng (gợn nước): 3 vòng sprite gốc Block Jam tx_fx_glow_ring, giãn theo khung Hole.
        /// Số vòng = số Image con (nhân bản để thêm); nhịp / scale / màu chỉnh trên RippleRings.
        /// </summary>
        private static void AddRipples(Transform hole)
        {
            var go = new GameObject("Ripples", typeof(RectTransform), typeof(RippleRings));
            go.transform.SetParent(hole, false);
            Stretch((RectTransform)go.transform);
            var sprite = Load("BJ_fx_glow_ring");
            for (var i = 0; i < 3; i++)
            {
                var ring = NewImage("Ring" + (i + 1), go.transform, sprite);
                Stretch(ring.rectTransform);
            }
        }

        /// <summary>Khối vùng sáng: gốc (code dời tới đích) + Hole (khung lỗ) + Label (chữ). Trả về (gốc, hole).</summary>
        private static KeyValuePair<RectTransform, RectTransform> Spot(Transform parent, string name, TMP_Text style, string text,
            Vector2 holeSize, Vector2 holeOffset, Vector2 labelPos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;

            var hole = new GameObject("Hole", typeof(RectTransform));
            hole.transform.SetParent(rt, false);
            var hrt = (RectTransform)hole.transform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = holeSize;
            hrt.anchoredPosition = holeOffset;

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(rt, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(940f, 120f);
            lrt.anchoredPosition = labelPos;
            var tmp = label.GetComponent<TextMeshProUGUI>();
            if (style != null) tmp.font = style.font;
            var outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Fonts/Baloo SDF - FrogMatch Outline.mat");
            if (outline != null) tmp.fontSharedMaterial = outline;      // chữ trắng viền xanh đậm, nổi trên màn tối
            tmp.text = text;
            tmp.color = Color.white;
            tmp.fontSize = 60f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;   // một dòng, không xuống hàng giữa chữ
            tmp.raycastTarget = false;
            go.SetActive(false);
            return new KeyValuePair<RectTransform, RectTransform>(rt, hrt);
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Mây chuyển cảnh: dựng lại ThemeTransitionOverlay gốc — bố cục lúc che kín nằm trên prefab;
        /// code chỉ phóng / thu cả cụm mây quanh tâm màn và làm mờ.
        /// </summary>
        private static void BuildCurtain()
        {
            var root = new GameObject("CloudCurtain", typeof(RectTransform), typeof(CanvasGroup), typeof(CloudCurtainView));
            try
            {
                var rt = (RectTransform)root.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                // y hệt ThemeTransitionOverlay của Block Jam: nền tím nhạt + 4 mảnh mây giãn theo cả màn + sizeDelta,
                // thứ tự vẽ TR → TL → BL → BR. Vị trí = lúc che kín (cuối clip CloudCurtain_Close); độ lệch = tới đầu clip.
                var fill = NewImage("Background", root.transform, null);
                fill.color = new Color(0.93f, 0.92f, 1f);
                Stretch((RectTransform)fill.transform);
                var clouds = new GameObject("Clouds", typeof(RectTransform));
                clouds.transform.SetParent(root.transform, false);
                Stretch((RectTransform)clouds.transform);
                var pieces = new[]
                {
                    Cloud(clouds.transform, "BJ_cloud_04", "CloudTopRight", new Vector2(-25f, -33f), new Vector2(344.5f, 336.79f), new Vector2(564f, 410f)),
                    Cloud(clouds.transform, "BJ_cloud_03", "CloudTopLeft", new Vector2(69.7f, -74.3f), new Vector2(428.47f, 419.31f), new Vector2(-591.3f, 189.6f)),
                    Cloud(clouds.transform, "BJ_cloud_02", "CloudBottomLeft", new Vector2(73f, -120f), new Vector2(421.84f, 219.79f), new Vector2(-654f, -577f)),
                    Cloud(clouds.transform, "BJ_cloud_01", "CloudBottomRight", new Vector2(39f, -120f), new Vector2(184.54f, 200f), new Vector2(745.3f, -423f)),
                };
                var so = new SerializedObject(root.GetComponent<CloudCurtainView>());
                var arr = so.FindProperty("_pieces");
                arr.arraySize = pieces.Length;
                for (var i = 0; i < pieces.Length; i++)
                {
                    arr.GetArrayElementAtIndex(i).FindPropertyRelative("graphic").objectReferenceValue = pieces[i].Key;
                    arr.GetArrayElementAtIndex(i).FindPropertyRelative("openOffset").vector2Value = pieces[i].Value;
                }
                so.FindProperty("_background").objectReferenceValue = fill;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CurtainPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Mảnh mây giãn theo khung cha (anchor 0–1) + <paramref name="sizeDelta"/>, tâm lệch <paramref name="pos"/> — số lấy từ prefab / clip gốc.</summary>
        private static KeyValuePair<Image, Vector2> Cloud(Transform parent, string sprite, string name, Vector2 pos, Vector2 sizeDelta, Vector2 openOffset)
        {
            var img = NewImage(name, parent, Load(sprite));
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            return new KeyValuePair<Image, Vector2>(img, openOffset);
        }

        private static void WireScene()
        {
            var scene = EditorSceneManager.OpenScene(AssetPaths.GameScene, OpenSceneMode.Single);
            var ui = Object.FindObjectOfType<GameUI>(true);
            var uso = new SerializedObject(ui);
            var view = uso.FindProperty("_onboarding").objectReferenceValue as OnboardingView;
            if (view == null)
            {
                var tutorial = Object.FindObjectOfType<TutorialView>(true);
                var parent = tutorial != null ? tutorial.transform.parent : ui.transform;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), parent);
                if (tutorial != null) inst.transform.SetSiblingIndex(tutorial.transform.GetSiblingIndex() + 1);
                Stretch((RectTransform)inst.transform);
                view = inst.GetComponent<OnboardingView>();
                uso.FindProperty("_onboarding").objectReferenceValue = view;
            }
            var curtain = uso.FindProperty("_curtain").objectReferenceValue as CloudCurtainView;
            if (curtain == null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CurtainPath), view.transform.parent);
                inst.transform.SetAsLastSibling();   // trên cùng: che cả HUD
                Stretch((RectTransform)inst.transform);
                uso.FindProperty("_curtain").objectReferenceValue = inst.GetComponent<CloudCurtainView>();
            }
            uso.ApplyModifiedPropertiesWithoutUndo();

            var game = Object.FindObjectOfType<GameBootstrap>(true);
            var onb = game.GetComponent<Onboarding>() ?? game.gameObject.AddComponent<Onboarding>();
            var oso = new SerializedObject(onb);
            oso.FindProperty("_game").objectReferenceValue = game;
            oso.FindProperty("_ui").objectReferenceValue = ui;
            oso.FindProperty("_layout").objectReferenceValue = Object.FindObjectOfType<BoardLayout>(true);
            oso.FindProperty("_camera").objectReferenceValue = Camera.main;
            oso.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
