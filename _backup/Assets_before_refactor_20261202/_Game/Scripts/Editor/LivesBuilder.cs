using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WTF.App;
using WTF.Data.Config;
using WTF.Data.Levels;
using WTF.Presentation.Audio;
using WTF.UI;
using Object = UnityEngine.Object;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Lives &amp; Speed: popup tim, hiệu ứng tim vỡ, xu / tim bay, nhãn tua nhanh (prefab trong Prefabs/UI,
    /// đã có thì giữ chỉnh tay) và nối vào scene Home, Game.
    /// </summary>
    internal static class LivesBuilder
    {
        private const string Prefabs = "Assets/_Game/Prefabs/UI/";
        private const string Art = "Assets/_Game/Art/UI/Lives/";
        private const string Fm = "Assets/_Original/FrogMatch/RipResources/ui/";
        private const string Fonts = "Assets/_Game/Art/Fonts/";

        [MenuItem("WTF/Build/Lives & Speed")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            foreach (var name in new[] { "HeartLeft", "HeartRight", "FastArrow" }) AsSprite(Art + name + ".png");
            CelebrationBuilder.AddSound(SoundId.HeartBreak, "Assets/_Game/Audio/Lives/HeartBreak.wav", 0.9f, Vector2.one, 0.1f);
            CelebrationBuilder.AddSound(SoundId.HeartGain, "Assets/_Game/Audio/Lives/HeartGain.wav", 0.7f, new Vector2(0.98f, 1.08f), 0.05f);

            var dialog = Prefab("HeartDialog", Dialog);
            var loss = Prefab("HeartLoss", HeartLoss);
            var fly = Prefab("RewardFly", Fly);
            var speed = Prefab("SpeedBadge", Speed);

            WireHud();
            WireHome(dialog, loss, fly);
            WireGame(dialog, loss, speed);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng tim / xu / tua nhanh.");
        }

        // ------------------------------------------------------------------ prefab
        private static void Dialog(RectTransform root)
        {
            Stretch(root);
            root.gameObject.AddComponent<Canvas>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            var view = root.gameObject.AddComponent<DialogView>(); // CanvasGroup được thêm kèm
            var dim = Picture(root, "Dim", null, new Color(0f, 0.02f, 0.06f, 0.75f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var card = Picture(root, "Card", Load(Fm + "Common_bg.png"), Color.white);
            Place(card.rectTransform, 0f, -20f, 880f, 1120f);
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            var title = Text(card.transform, "Title", "Hearts", 88f, 0f, 425f, 760f, 120f, true);
            var heart = Picture(card.transform, "Heart", Load(Fm + "Common_icon_tili.png"), Color.white);
            Place(heart.rectTransform, 0f, 190f, 330f, 330f);
            var count = Text(heart.transform, "Count", "5", 140f, 0f, 8f, 260f, 180f, true);
            var message = Text(card.transform, "Message", "Next heart in 30:00", 54f, 0f, -40f, 760f, 140f, false);

            var primary = ButtonOf(card.transform, "Primary", Load(Fm + "Common_btn_green.png"), 0f, -210f, 600f, 190f);
            var primaryLabel = Text(primary.transform, "Label", "Refill  100", 68f, 20f, 8f, 480f, 130f, true);
            var coin = Picture(primary.transform, "Coin", Load(Fm + "Game_coin_icon.png"), Color.white);
            Place(coin.rectTransform, -205f, 8f, 100f, 100f);
            var secondary = ButtonOf(card.transform, "Secondary", Load(Fm + "Common_btn_red.png"), 0f, -390f, 440f, 140f);
            var secondaryLabel = Text(secondary.transform, "Label", "Quit", 56f, 0f, 6f, 400f, 100f, true);
            var close = ButtonOf(card.transform, "Close", Load(Fm + "BT_close.png"), 395f, 505f, 130f, 130f);
            close.GetComponent<Image>().type = Image.Type.Simple;

            Set(view, so =>
            {
                Ref(so, "_title", title);
                Ref(so, "_message", message);
                Ref(so, "_heart", heart);
                Ref(so, "_heartSprite", Load(Fm + "Common_icon_tili.png"));
                Ref(so, "_heartUnlimitedSprite", Load(Fm + "Common_icon_tili_wuxian.png"));
                Ref(so, "_heartCount", count);
                Ref(so, "_primary", primary);
                Ref(so, "_primaryLabel", primaryLabel);
                Ref(so, "_primaryCoin", coin.gameObject);
                Ref(so, "_secondary", secondary);
                Ref(so, "_secondaryLabel", secondaryLabel);
                Ref(so, "_close", close);
                Ref(so, "_card", card.rectTransform);
                so.FindProperty("_appearSound").boolValue = true;
            });
        }

        private static void HeartLoss(RectTransform root)
        {
            Stretch(root);
            root.gameObject.AddComponent<Canvas>();
            var view = root.gameObject.AddComponent<HeartLossView>();
            var holder = Rect(root, "Heart");
            Place(holder, 0f, 220f, 420f, 420f);
            var whole = Picture(holder, "Whole", Load(Fm + "Common_icon_tili.png"), Color.white);
            var left = Picture(holder, "Left", Load(Art + "HeartLeft.png"), Color.white);
            var right = Picture(holder, "Right", Load(Art + "HeartRight.png"), Color.white);
            foreach (var image in new[] { whole, left, right }) Place(image.rectTransform, 0f, 0f, 420f, 420f);
            var count = Text(holder, "Count", "4", 170f, 0f, 10f, 320f, 220f, true);
            var minus = Text(holder, "Minus", "-1", 150f, 250f, 90f, 260f, 180f, true);
            minus.color = new Color(1f, 0.36f, 0.3f);
            Set(view, so =>
            {
                Ref(so, "_root", holder);
                Ref(so, "_whole", whole);
                Ref(so, "_left", left);
                Ref(so, "_right", right);
                Ref(so, "_count", count);
                Ref(so, "_minus", minus);
            });
        }

        private static void Fly(RectTransform root)
        {
            Stretch(root);
            root.gameObject.AddComponent<Canvas>();
            var view = root.gameObject.AddComponent<RewardFlyView>();
            var item = Picture(root, "Item", Load(Fm + "Game_coin_icon.png"), Color.white);
            Place(item.rectTransform, 0f, 0f, 110f, 110f);
            item.gameObject.SetActive(false);
            Set(view, so => Ref(so, "_template", item));
        }

        private static void Speed(RectTransform root)
        {
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 210f);
            root.sizeDelta = new Vector2(380f, 120f);
            root.gameObject.AddComponent<Canvas>();
            var view = root.gameObject.AddComponent<SpeedView>();
            var back = Picture(root, "Back", Load(Fm + "Common_coin_bg.png"), new Color(0.04f, 0.14f, 0.28f, 0.82f));
            Stretch(back.rectTransform);
            back.type = Image.Type.Sliced;
            var label = Text(root, "Label", "x1.4", 72f, -75f, 6f, 200f, 100f, true);
            var arrows = new RectTransform[2];
            for (var i = 0; i < 2; i++)
            {
                var arrow = Picture(root, "Arrow" + i, Load(Art + "FastArrow.png"), new Color(1f, 0.86f, 0.25f));
                Place(arrow.rectTransform, 50f + 62f * i, 0f, 74f, 74f);
                arrows[i] = arrow.rectTransform;
            }
            Set(view, so =>
            {
                Ref(so, "_label", label);
                var list = so.FindProperty("_arrows");
                list.arraySize = arrows.Length;
                for (var i = 0; i < arrows.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = arrows[i];
            });
            root.GetComponent<CanvasGroup>().alpha = 0f;
        }

        // ------------------------------------------------------------------ scene
        /// <summary>Nhãn level trên HUD: nền đỏ cho màn đặc biệt.</summary>
        private static void WireHud()
        {
            const string red = "Assets/_Game/Art/UI/Hud/LevelBadgeRed.png";
            AssetDatabase.ImportAsset(red);
            var importer = (TextureImporter)AssetImporter.GetAtPath(red);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(99f, 99f, 99f, 99f); // như sprite gốc "Asset 28"
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var root = PrefabUtility.LoadPrefabContents(Prefabs + "HudPanel.prefab");
            Set(root.GetComponent<HudView>(), so =>
            {
                Ref(so, "_levelBack", root.transform.Find("LvlIndexBG").GetComponent<Image>());
                Ref(so, "_specialBack", AssetDatabase.LoadAssetAtPath<Sprite>(red));
            });
            PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "HudPanel.prefab");
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void WireHome(GameObject dialog, GameObject loss, GameObject fly)
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Home.unity");
            var boot = Object.FindObjectOfType<HomeBootstrap>(true);
            var home = Object.FindObjectOfType<HomeView>(true);
            var canvas = home.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            var d = Instance(dialog, canvas, 40).GetComponent<DialogView>();
            var h = Instance(loss, canvas, 45).GetComponent<HeartLossView>();
            var f = Instance(fly, canvas, 46).GetComponent<RewardFlyView>();
            d.gameObject.SetActive(false);
            h.gameObject.SetActive(false);

            var pages = home.transform.Find("Pages");
            var tili = pages.Find("Page_Home/Panel/TopArea/ui_item_tili");
            var icon = tili.Find("Image").GetComponent<Image>();
            icon.raycastTarget = true;
            var button = tili.GetComponent<Button>();
            if (button == null)
            {
                button = tili.gameObject.AddComponent<Button>();
                button.targetGraphic = icon;
                tili.Find("bg_tili").GetComponent<Image>().raycastTarget = true;
            }
            // dấu + cạnh tim, giống ô xu
            var plus = tili.Find("Btn_Buy_heart");
            if (plus == null)
            {
                var source = pages.Find("Page_Home/Panel/TopArea/ui_item_coin/Btn_Buy_coin");
                plus = Object.Instantiate(source.gameObject, tili, false).transform;
                plus.name = "Btn_Buy_heart";
            }
            Set(home, so =>
            {
                List(so, "_heartIcons", icon);
                var buttons = so.FindProperty("_heartButtons");
                buttons.arraySize = 2;
                buttons.GetArrayElementAtIndex(0).objectReferenceValue = button;
                buttons.GetArrayElementAtIndex(1).objectReferenceValue = plus.GetComponent<Button>();
                Ref(so, "_specialPlaySprite", Load(Fm + "Common_btn_red.png"));
                Ref(so, "_heartSprite", Load(Fm + "Common_icon_tili.png"));
                Ref(so, "_heartUnlimitedSprite", Load(Fm + "Common_icon_tili_wuxian.png"));
                Ref(so, "_coinTargetHome", pages.Find("Page_Home/Panel/TopArea/ui_item_coin/Image"));
                Ref(so, "_coinTargetShop", pages.Find("Page_Shop/Panel/TopArea/ui_item_coin/Image"));
            });
            Set(boot, so =>
            {
                Ref(so, "_config", AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset"));
                Ref(so, "_levels", AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/_Game/Data/LevelCatalog.asset"));
                Ref(so, "_dialog", d);
                Ref(so, "_heartLoss", h);
                Ref(so, "_fly", f);
                Ref(so, "_coinSprite", Load(Fm + "Game_coin_icon.png"));
                Ref(so, "_heartSprite", Load(Fm + "Common_icon_tili.png"));
            });
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireGame(GameObject dialog, GameObject loss, GameObject speed)
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Game.unity");
            var ui = Object.FindObjectOfType<GameUI>(true);
            var so = new SerializedObject(ui);
            var win = (ResultView)so.FindProperty("_win").objectReferenceValue;
            var canvas = win.transform.parent;
            if (so.FindProperty("_dialog").objectReferenceValue == null)
            {
                var d = Instance(dialog, canvas, 40);
                so.FindProperty("_dialog").objectReferenceValue = d.GetComponent<DialogView>();
                d.SetActive(false);
            }
            if (so.FindProperty("_heartLoss").objectReferenceValue == null)
            {
                var h = Instance(loss, canvas, 45);
                so.FindProperty("_heartLoss").objectReferenceValue = h.GetComponent<HeartLossView>();
                h.SetActive(false);
            }
            if (so.FindProperty("_speed").objectReferenceValue == null)
                so.FindProperty("_speed").objectReferenceValue = Instance(speed, canvas, 13).GetComponent<SpeedView>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject Instance(GameObject prefab, Transform canvas, int order)
        {
            var old = canvas.Find(prefab.name);
            if (old != null) return old.gameObject;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            go.SetActive(true);
            var c = go.GetComponent<Canvas>(); // chỉ bật được override sorting khi đã nằm dưới canvas cha
            c.overrideSorting = true;
            c.sortingOrder = order;
            return go;
        }

        // ------------------------------------------------------------------ đồ nghề
        private static GameObject Prefab(string name, Action<RectTransform> build)
        {
            var path = Prefabs + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            build((RectTransform)go.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void AsSprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite && !importer.mipmapEnabled) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Sprite Load(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) sprite = AssetDatabase.LoadAssetAtPath<Sprite>(System.IO.Path.ChangeExtension(path, ".asset"));
            if (sprite == null) Debug.LogWarning("[WTF] Thiếu sprite " + path);
            return sprite;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            var image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button ButtonOf(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Picture(parent, name, sprite, Color.white);
            Place(image.rectTransform, x, y, w, h);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.5f;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string value, float size, float x, float y, float w, float h, bool outline)
        {
            var text = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            Place(text.rectTransform, x, y, w, h);
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "Baloo SDF.asset");
            if (outline) text.fontSharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Fonts + "Baloo SDF - FrogMatch Outline.mat");
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.5f;
            text.raycastTarget = false;
            return text;
        }

        private static void Set(Object target, Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Ref(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        private static void List(SerializedObject so, string field, Object value)
        {
            var list = so.FindProperty(field);
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = value;
        }
    }
}
