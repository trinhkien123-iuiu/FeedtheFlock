using System.Collections.Generic;
using Spine.Unity;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WTF.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Dựng UI Home / Shop / Settings / Loading / Settings-trong-game từ prefab FrogMatch đã khôi phục
    /// (Assets/_Original/FrogMatch, chạy "Apply UI Dump (FrogMatch)" trước). Ghép như video tham khảo:
    ///  - Home: nền rừng có biển gỗ (lobby/bg) + ếch Spine trên nấm (mogu) + chữ Level + nút nhiệm vụ + nút PLAY xanh; tim + xu trên cùng;
    ///  - Shop: mái hiên + danh sách gói (mẫu ô do ShopView nhân bản); Settings: 3 nút tròn + Privacy/Language/Contact;
    ///  - thanh tab dưới dùng chung; Loading: nền nốt nhạc + ếch đánh đàn (Spine frog2) + "Loading..." (không logo).
    /// Kết quả lưu thành prefab ở Assets/_Game/Prefabs/UI (chỉnh tay tiếp được), rồi <see cref="FrogMatchSceneSetup"/> đặt vào các scene và nối script.
    /// </summary>
    public static class FrogMatchUiBuilder
    {
        private const string Src = "Assets/_Original/FrogMatch/RipResources/perfab/";
        private const string UiSprites = "Assets/_Original/FrogMatch/RipResources/ui/";
        private const string SpineDir = "Assets/_Original/FrogMatch/Spine/";
        private const string OutDir = "Assets/_Game/Prefabs/UI/";

        [MenuItem("WTF/Build/FrogMatch UI")]
        public static void Build()
        {
            var home = BuildHome();
            var loading = BuildLoading();
            var settings = BuildGameSettings();
            CleanTmpQueues();
            FrogMatchSceneSetup.Run(home, loading, settings);
            Debug.Log("[WTF] Đã dựng UI FrogMatch (FM_Home, FM_GameSettings, FM_Loading) và đặt vào scene Loading / Home / Game.");
        }

        /// <summary>TMP 3.0.7 giữ chữ của object tạm đã huỷ trong hàng đợi culling → canvas báo lỗi mỗi lần vẽ. Dọn đi.</summary>
        private static void CleanTmpQueues()
        {
            var t = typeof(TMP_UpdateManager);
            var prop = t.GetProperty("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var inst = prop != null ? prop.GetValue(null, null) : null;
            if (inst == null) return;
            foreach (var f in t.GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
            {
                if (!(f.GetValue(inst) is System.Collections.IList list)) continue;
                for (var i = list.Count - 1; i >= 0; i--)
                    if (list[i] is Object o && o == null) list.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ HOME (3 trang + thanh tab)
        private static GameObject BuildHome()
        {
            var root = NewRoot("FM_Home");
            var pages = Stretch(new GameObject("Pages", typeof(RectTransform)).transform as RectTransform, root.transform);

            var shopPage = Page("UI_Panel_Shop", "Page_Shop", pages);
            var homePage = Page("UI_Panel_Lobby", "Page_Home", pages);
            var setPage = Page("UI_Panel_LobbySetting", "Page_Settings", pages);

            // thanh tab dưới: lấy của Lobby, thêm chữ tên tab Shop / Setting từ 2 panel kia
            var lobbySrc = Load("UI_Panel_Lobby");
            var bottom = Object.Instantiate(lobbySrc.transform.Find("Panel/BottomArea"), root.transform, false);
            bottom.name = "TabBar";
            CopyLabel("UI_Panel_Shop", "Panel/BottomArea/Btn_shop/txt_count", bottom.Find("Btn_shop"));
            CopyLabel("UI_Panel_LobbySetting", "Panel/BottomArea/Btn_setting/txt_count", bottom.Find("Btn_setting"));
            foreach (var t in new[] { "Btn_shop", "Btn_map", "Btn_setting" })
                Outline(bottom.Find(t + "/txt_count"));

            // --- trang Home: nền rừng có sẵn biển gỗ (ui/lobby/bg), ếch Spine trên nấm, nút nhiệm vụ trên lâu đài, nút PLAY
            var mid = homePage.Find("Panel/MiddleArea");
            Kill(mid, "TestPanel", "ActivityPanel_L");
            var taskPanel = mid.Find("ActivityPanel_R");
            Kill(taskPanel, "Btn_BattlePass", "Btn_Story", "Btn_DailyGift");
            // chỉ còn một nút: không cho layout kéo giãn theo chiều cao khung; đặt đúng chỗ trên lâu đài như video
            var tl = taskPanel.GetComponent<VerticalLayoutGroup>();
            if (tl != null) { tl.childControlHeight = tl.childForceExpandHeight = false; }
            ((RectTransform)taskPanel).anchoredPosition = new Vector2(405f, -140f);
            var task = taskPanel.Find("Btn_Task");
            Kill(task, "redpoint");
            var countdown = task.gameObject.AddComponent<DayCountdown>();
            var cso = new SerializedObject(countdown);
            cso.FindProperty("_label").objectReferenceValue = T(task, "txt_time");
            cso.ApplyModifiedPropertiesWithoutUndo();
            Outline(task.Find("txt_time"));
            var spine = mid.Find("UILobby").GetComponent<SkeletonGraphic>();
            SetSpine(spine, "lobby/mogu", "idle");
            var play = mid.Find("Btn_StartLevel");
            SetSprite(play, "Common_btn_green");
            Kill(play, "HardPanel");
            var playText = play.Find("NormalPanel/txt_count").GetComponent<TextMeshProUGUI>();
            playText.text = "PLAY";
            playText.fontSize = 94f;
            ((RectTransform)play).anchoredPosition = new Vector2(0f, -590f);
            OutlineColored(playText.transform, "Green", new Color(0.04f, 0.32f, 0.06f, 1f));
            var lvText = mid.Find("txt_count");
            var lvt = lvText.GetComponent<TextMeshProUGUI>();
            lvt.text = "Level 1";
            lvt.fontSize = 82f;
            // nền, ếch và chữ level hạ xuống một chút cho khớp khung video (nền cao hơn màn nên không hở mép trên)
            const float drop = 55f;
            foreach (var r in new[] { (RectTransform)homePage.Find("Bg1"), (RectTransform)spine.transform, (RectTransform)lvText })
                r.anchoredPosition += Vector2.down * drop;
            OutlineColored(lvText, "Wood", new Color(0.35f, 0.14f, 0.03f, 1f));
            var top = homePage.Find("Panel/TopArea");
            Kill(top.Find("ui_item_tili"), "Btn_Buy_tili");
            top.gameObject.AddComponent<SafeAreaTop>();
            Outline(top.Find("ui_item_tili/Txt_tili"));
            Dark(top.Find("ui_item_coin/bg_coin/Txt_coin"));
            Dark(top.Find("ui_item_tili/bg_tili/Txt_tiliState"));
            var hearts = top.Find("ui_item_tili/Txt_tili").GetComponent<TMP_Text>();
            var heartState = top.Find("ui_item_tili/bg_tili/Txt_tiliState").GetComponent<TMP_Text>();
            var coinHome = top.Find("ui_item_coin/bg_coin/Txt_coin").GetComponent<TMP_Text>();

            // --- trang Shop
            var shopTop = shopPage.Find("Panel/TopArea");
            Kill(shopTop, "Btn_Close");
            shopTop.Find("ui_item_coin").gameObject.AddComponent<SafeAreaTop>();
            var coinShop = shopTop.Find("ui_item_coin/bg_coin/Txt_coin").GetComponent<TMP_Text>();
            Dark(coinShop.transform);
            var shopView = shopPage.gameObject.AddComponent<ShopView>();
            var scroll = shopPage.Find("Panel/MiddleArea/ScrollRect").GetComponent<ScrollRect>();
            var viewport = (RectTransform)scroll.transform.Find("Viewport");
            if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            var content = viewport.Find("Content") as RectTransform;
            if (content == null) content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var vl = content.GetComponent<VerticalLayoutGroup>();
            if (vl == null) vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.UpperCenter; vl.spacing = 24f; vl.padding = new RectOffset(0, 0, 40, 260);
            vl.childControlWidth = vl.childControlHeight = false; vl.childForceExpandWidth = vl.childForceExpandHeight = false;
            var fit = content.GetComponent<ContentSizeFitter>();
            if (fit == null) fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 30f;
            var bundleHead = Item("UI_ShopItemBundleType", content);
            var bundle = Item("UI_ShopItemBundle", content);
            var coinHead = Item("UI_ShopItemCoinType", content);
            var coin = Item("UI_ShopItemCoin", content);
            WireBundle(bundle);
            WireCoin(coin);
            var sso = new SerializedObject(shopView);
            sso.FindProperty("_content").objectReferenceValue = content;
            sso.FindProperty("_bundleHeader").objectReferenceValue = bundleHead.gameObject;
            sso.FindProperty("_bundleTemplate").objectReferenceValue = bundle.GetComponent<ShopItemView>();
            sso.FindProperty("_coinHeader").objectReferenceValue = coinHead.gameObject;
            sso.FindProperty("_coinTemplate").objectReferenceValue = coin.GetComponent<ShopItemView>();
            sso.ApplyModifiedPropertiesWithoutUndo();

            // --- trang Settings
            var smid = setPage.Find("Panel/MiddleArea");
            Kill(smid, "Btn_restore", "Btn_Close");
            var title = setPage.Find("Panel/TopArea/txt_count").GetComponent<TextMeshProUGUI>();
            title.text = "Settings";
            Outline(title.transform);
            foreach (var b in new[] { "Btn_privacy", "Btn_language", "Btn_contact" }) Outline(smid.Find(b + "/txt_count"));
            var lsv = setPage.gameObject.AddComponent<LobbySettingsView>();
            var lso = new SerializedObject(lsv);
            WireToggle(lso.FindProperty("_sound"), smid.Find("Btn_jingyin"));
            WireToggle(lso.FindProperty("_music"), smid.Find("Btn_music"));
            WireToggle(lso.FindProperty("_haptic"), smid.Find("Btn_zhendong"));
            var cs = lso.FindProperty("_comingSoon");
            cs.arraySize = 3;
            setPage.Find("Panel/TopArea").gameObject.AddComponent<SafeAreaTop>();
            cs.GetArrayElementAtIndex(0).objectReferenceValue = smid.Find("Btn_privacy").GetComponent<Button>();
            cs.GetArrayElementAtIndex(1).objectReferenceValue = smid.Find("Btn_language").GetComponent<Button>();
            cs.GetArrayElementAtIndex(2).objectReferenceValue = smid.Find("Btn_contact").GetComponent<Button>();
            lso.FindProperty("_version").objectReferenceValue = smid.Find("txt_version").GetComponent<TMP_Text>();
            lso.ApplyModifiedPropertiesWithoutUndo();

            // --- HomeView
            var hv = root.AddComponent<HomeView>();
            var hso = new SerializedObject(hv);
            var tabs = hso.FindProperty("_tabs");
            tabs.arraySize = 3;
            SetTab(tabs.GetArrayElementAtIndex(0), bottom.Find("Btn_shop"), shopPage);
            SetTab(tabs.GetArrayElementAtIndex(1), bottom.Find("Btn_map"), homePage);
            SetTab(tabs.GetArrayElementAtIndex(2), bottom.Find("Btn_setting"), setPage);
            hso.FindProperty("_homeTab").intValue = 1;
            hso.FindProperty("_shopTab").intValue = 0;
            hso.FindProperty("_tabHighlight").objectReferenceValue = bottom.Find("Image (1)");
            hso.FindProperty("_play").objectReferenceValue = play.GetComponent<Button>();
            SetArray(hso.FindProperty("_comingSoon"), task.GetComponent<Button>());   // nút nhiệm vụ: chưa có tính năng
            hso.FindProperty("_levelLabel").objectReferenceValue = lvt;
            SetArray(hso.FindProperty("_coinLabels"), coinHome, coinShop);
            SetArray(hso.FindProperty("_heartLabels"), hearts);
            SetArray(hso.FindProperty("_heartStateLabels"), heartState);
            SetArray(hso.FindProperty("_toShop"), top.Find("ui_item_coin/Btn_Buy_coin").GetComponent<Button>());
            hso.ApplyModifiedPropertiesWithoutUndo();

            return Save(root, "FM_Home");
        }

        private static void WireBundle(Transform t)
        {
            var v = t.gameObject.AddComponent<ShopItemView>();
            var so = new SerializedObject(v);
            so.FindProperty("_name").objectReferenceValue = T(t, "Txt_ProductName");
            so.FindProperty("_coins").objectReferenceValue = T(t, "Txt_coin");
            so.FindProperty("_price").objectReferenceValue = T(t, "btn_buy/Txt_Price");
            so.FindProperty("_buy").objectReferenceValue = t.Find("btn_buy").GetComponent<Button>();
            so.FindProperty("_offPanel").objectReferenceValue = t.Find("offPanel").gameObject;
            so.FindProperty("_offText").objectReferenceValue = T(t, "offPanel/Txt_count");
            so.FindProperty("_livesReward").objectReferenceValue = t.Find("PowerReward").gameObject;
            so.FindProperty("_livesText").objectReferenceValue = T(t, "PowerReward/Txt_count");
            var items = so.FindProperty("_items");
            var counts = so.FindProperty("_itemCounts");
            items.arraySize = counts.arraySize = 4;
            for (var i = 0; i < 4; i++)
            {
                var it = t.Find("ItemReward/Item" + (i + 1));
                items.GetArrayElementAtIndex(i).objectReferenceValue = it.gameObject;
                counts.GetArrayElementAtIndex(i).objectReferenceValue = T(it, "Txt_count");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var holder = t.Find("ItemReward").GetComponent<Image>();
            if (holder != null) holder.enabled = false; // ô chứa: chỉ để xếp 4 vật phẩm, không vẽ
            foreach (var p in new[] { "Txt_ProductName", "Txt_coin", "btn_buy/Txt_Price", "offPanel/Txt_count", "offPanel/txt", "PowerReward/Txt_count" })
                Outline(t.Find(p));
            for (var i = 1; i <= 4; i++) Outline(t.Find("ItemReward/Item" + i + "/Txt_count"));
        }

        private static void WireCoin(Transform t)
        {
            var v = t.gameObject.AddComponent<ShopItemView>();
            var so = new SerializedObject(v);
            so.FindProperty("_coins").objectReferenceValue = T(t, "Txt_CoinAmount");
            so.FindProperty("_price").objectReferenceValue = T(t, "btn_buy/Txt_Price");
            so.FindProperty("_buy").objectReferenceValue = t.Find("btn_buy").GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();
            Outline(t.Find("Txt_CoinAmount"));
            Outline(t.Find("btn_buy/Txt_Price"));
        }

        private static void WireToggle(SerializedProperty p, Transform btn)
        {
            p.FindPropertyRelative("button").objectReferenceValue = btn.GetComponent<Button>();
            p.FindPropertyRelative("on").objectReferenceValue = btn.Find("on").gameObject;
            p.FindPropertyRelative("off").objectReferenceValue = btn.Find("off").gameObject;
        }

        private static void SetTab(SerializedProperty p, Transform button, Transform page)
        {
            p.FindPropertyRelative("button").objectReferenceValue = button.GetComponent<Button>();
            p.FindPropertyRelative("page").objectReferenceValue = page;
            var label = button.Find("txt_count");
            p.FindPropertyRelative("label").objectReferenceValue = label != null ? label.gameObject : null;
            p.FindPropertyRelative("icon").objectReferenceValue = button;
        }

        // ------------------------------------------------------------------ LOADING
        private static GameObject BuildLoading()
        {
            var src = Object.Instantiate(Load("UI_Panel_Loading"));
            src.name = "FM_Loading";
            Kill(src.transform, "ipadBg");
            Kill(src.transform.Find("Panel/MiddleArea"), "Image");          // logo tên game — bỏ
            Kill(src.transform.Find("Panel/BottomArea"), "StartButton", "ProgressBar");
            SetSprite(src.transform.Find("Bg1"), "Loading_level_bg");
            var bg = (RectTransform)src.transform.Find("Bg1");
            bg.sizeDelta = new Vector2(1080f, 2520f);
            var mid = src.transform.Find("Panel/MiddleArea");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(OriginalAssetRepair.SpineGraphicMaterial);
            var sg = SkeletonGraphic.NewSkeletonGraphicGameObject(LoadSpine("loading/frog2"), mid, mat);
            sg.name = "Frog";
            sg.startingAnimation = "idle2";
            sg.startingLoop = true;
            ((RectTransform)sg.transform).anchoredPosition = new Vector2(0f, 120f);
            sg.transform.localScale = Vector3.one * 1.45f;   // cỡ như video
            sg.Initialize(true);
            var label = NewText("Loading", mid, "Loading.", 84f, new Vector2(0f, -470f), new Vector2(700f, 140f));
            Outline(label.transform);
            if (src.GetComponent<CanvasGroup>() == null) src.AddComponent<CanvasGroup>();
            var lv = src.AddComponent<LoadingView>();
            var so = new SerializedObject(lv);
            so.FindProperty("_label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            var canvas = src.GetComponent<Canvas>();
            if (canvas != null) { canvas.overrideSorting = true; canvas.sortingOrder = 30; }
            return Save(src, "FM_Loading");
        }

        // ------------------------------------------------------------------ SETTINGS TRONG GAMEPLAY
        private static GameObject BuildGameSettings()
        {
            var src = Object.Instantiate(Load("UI_Panel_GameSetting"));
            src.name = "FM_GameSettings";
            Kill(src.transform.Find("Panel"), "TopArea");
            var dim = src.transform.Find("Bg1").GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);
            var backdrop = dim.gameObject.AddComponent<Button>();
            backdrop.transition = Selectable.Transition.None;
            var mid = src.transform.Find("Panel/MiddleArea");
            var title = mid.Find("txt_count").GetComponent<TextMeshProUGUI>();
            title.text = "Settings";
            Outline(title.transform);
            var restart = mid.Find("Btn_resume");
            restart.GetComponentInChildren<TextMeshProUGUI>(true).text = "Restart";
            Outline(restart.Find("txt_count"));
            Outline(mid.Find("Btn_quit/txt_count"));
            var canvas = src.GetComponent<Canvas>();
            if (canvas != null) { canvas.overrideSorting = true; canvas.sortingOrder = 20; }
            var sv = src.AddComponent<SettingsView>();
            var so = new SerializedObject(sv);
            so.FindProperty("_backdrop").objectReferenceValue = backdrop;
            so.FindProperty("_continue").objectReferenceValue = mid.Find("Btn_Close").GetComponent<Button>();
            so.FindProperty("_restart").objectReferenceValue = restart.GetComponent<Button>();
            so.FindProperty("_quit").objectReferenceValue = mid.Find("Btn_quit").GetComponent<Button>();
            WireIcon(so, "_sound", "_soundOnIcon", "_soundOff", mid.Find("Btn_jingyin"));
            WireIcon(so, "_music", "_musicOnIcon", "_musicOff", mid.Find("Btn_music"));
            WireIcon(so, "_vibration", "_vibrationOnIcon", "_vibrationOff", mid.Find("Btn_zhendong"));
            so.FindProperty("_version").objectReferenceValue = mid.Find("txt_version").GetComponent<TMP_Text>();
            so.FindProperty("_appearSound").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(src, "FM_GameSettings");
        }

        private static void WireIcon(SerializedObject so, string button, string onIcon, string offIcon, Transform t)
        {
            so.FindProperty(button).objectReferenceValue = t.GetComponent<Button>();
            so.FindProperty(onIcon).objectReferenceValue = t.Find("on").gameObject;
            so.FindProperty(offIcon).objectReferenceValue = t.Find("off").gameObject;
        }

        // ------------------------------------------------------------------ tiện ích
        private static GameObject NewRoot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            Stretch((RectTransform)go.transform, null);
            return go;
        }

        private static RectTransform Stretch(RectTransform rt, Transform parent)
        {
            if (parent != null) rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Src + name + ".prefab");

        /// <summary>Một trang = panel gốc bỏ thanh tab riêng, bỏ script Canvas lồng nhau.</summary>
        private static Transform Page(string srcName, string name, Transform parent)
        {
            var go = Object.Instantiate(Load(srcName), parent, false);
            go.name = name;
            Kill(go.transform, "ipadBg");
            Kill(go.transform.Find("Panel"), "BottomArea");
            foreach (var r in go.GetComponents<GraphicRaycaster>()) Object.DestroyImmediate(r);
            foreach (var c in go.GetComponents<Canvas>()) Object.DestroyImmediate(c);
            return go.transform;
        }

        private static Transform Item(string srcName, Transform parent)
        {
            var go = Object.Instantiate(Load(srcName), parent, false);
            go.name = srcName.Replace("UI_", "");
            return go.transform;
        }

        private static void CopyLabel(string srcPanel, string path, Transform toButton)
        {
            if (toButton == null || toButton.Find("txt_count") != null) return;
            var src = Load(srcPanel).transform.Find(path);
            if (src == null) return;
            var l = Object.Instantiate(src, toButton, false);
            l.name = "txt_count";
        }

        private static void Kill(Transform parent, params string[] names)
        {
            if (parent == null) return;
            foreach (var n in names)
            {
                var t = parent.Find(n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
        }

        private static void SetSprite(Transform t, string spriteName)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            var path = FindAsset(spriteName + " t:Sprite", UiSprites);
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (img != null && sp != null) img.sprite = sp;
            else Debug.LogWarning("[WTF] Không gán được sprite " + spriteName + " cho " + t.name);
        }

        private static SkeletonDataAsset LoadSpine(string name) =>
            AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(SpineDir + name + "_SkeletonData.asset");

        private static void SetSpine(SkeletonGraphic sg, string name, string anim)
        {
            sg.skeletonDataAsset = LoadSpine(name);
            sg.material = AssetDatabase.LoadAssetAtPath<Material>(OriginalAssetRepair.SpineGraphicMaterial);
            sg.startingAnimation = anim;
            sg.startingLoop = true;
            sg.raycastTarget = false;
            sg.Initialize(true);
        }

        private static string FindAsset(string filter, string folder = null)
        {
            var name = filter.Split(' ')[0];
            var guids = folder != null ? AssetDatabase.FindAssets(filter, new[] { folder.TrimEnd('/') }) : AssetDatabase.FindAssets(filter);
            foreach (var g in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return p;
            }
            return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = BalooFont();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static TMP_FontAsset BalooFont()
        {
            foreach (var g in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g));
                if (f != null && f.name == "Baloo SDF") return f;
            }
            return null;
        }

        /// <summary>Chữ trắng viền xanh đậm như UI FrogMatch (material preset dùng chung của font Baloo).</summary>
        private static void Outline(Transform t) => OutlineColored(t, "FrogMatch Outline", new Color(0.09f, 0.16f, 0.42f, 1f));

        private static void OutlineColored(Transform t, string preset, Color color)
        {
            if (t == null) return;
            var tmp = t.GetComponent<TextMeshProUGUI>();
            if (tmp == null || tmp.font == null) return;
            var path = $"Assets/_Game/Art/Fonts/Baloo SDF - {preset}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(tmp.font.material);
                m.EnableKeyword("OUTLINE_ON");
                m.SetColor("_OutlineColor", color);
                m.SetFloat("_OutlineWidth", 0.3f);
                m.SetFloat("_FaceDilate", 0.22f);
                AssetDatabase.CreateAsset(m, path);
            }
            tmp.fontSharedMaterial = m;
            tmp.color = Color.white;
        }

        /// <summary>Chữ số trên ô trắng (xu, trạng thái tim): màu xanh đậm, không viền — như video.</summary>
        private static void Dark(Transform t)
        {
            var tmp = t != null ? t.GetComponent<TextMeshProUGUI>() : null;
            if (tmp == null) return;
            if (tmp.font != null) tmp.fontSharedMaterial = tmp.font.material;
            tmp.color = new Color(0.16f, 0.22f, 0.42f, 1f);
        }

        private static TMP_Text T(Transform t, string path)
        {
            var x = t.Find(path);
            return x != null ? x.GetComponent<TMP_Text>() : null;
        }

        private static void SetArray(SerializedProperty p, params Object[] items)
        {
            p.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static GameObject Save(GameObject go, string name)
        {
            System.IO.Directory.CreateDirectory(OutDir);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, OutDir + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
