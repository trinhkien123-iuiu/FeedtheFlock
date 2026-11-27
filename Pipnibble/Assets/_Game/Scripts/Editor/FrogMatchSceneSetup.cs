using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WTF.App;
using WTF.Presentation.Audio;
using WTF.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Đặt prefab UI FrogMatch vào 3 scene Loading → Home → Game và nối script.
    /// Scene Loading / Home chưa có thì tạo mới; có rồi thì chỉ thay các prefab FM_* và nối lại (giữ chỉnh tay khác).
    /// </summary>
    public static class FrogMatchSceneSetup
    {
        private const string SceneDir = "Assets/_Game/Scenes/";
        private const string AudioPrefab = "Assets/_Game/Prefabs/Audio.prefab";
        private const string ToastPrefab = "Assets/_Game/Prefabs/UI/FM_Toast.prefab";

        public static void Run(GameObject home, GameObject loading, GameObject gameSettings)
        {
            EditorSceneManager.SaveOpenScenes();
            var toast = SetupGame(gameSettings);
            var audio = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefab);
            SetupLoading(loading);
            SetupHome(home, toast, audio);
            EditorBuildSettings.scenes = new[]
            {
                Entry(SceneFlow.Loading), Entry(SceneFlow.Home), Entry(SceneFlow.Game),
            };
            EditorSceneManager.OpenScene(SceneDir + SceneFlow.Game + ".unity");
        }

        private static EditorBuildSettingsScene Entry(string name) => new EditorBuildSettingsScene(SceneDir + name + ".unity", true);

        // ------------------------------------------------------------------ GAME
        private static GameObject SetupGame(GameObject gameSettings)
        {
            var scene = EditorSceneManager.OpenScene(SceneDir + SceneFlow.Game + ".unity");
            var ui = Object.FindObjectOfType<GameUI>(true);
            var uiCamera = ui.GetComponent<Canvas>().worldCamera;
            var fm = Canvas(scene, uiCamera);
            Remove(fm.transform, "FM_Home");
            Remove(fm.transform, "FM_Loading"); // màn loading chỉ nằm ở scene Loading
            var settingsI = Place(gameSettings, fm.transform);

            var so = new SerializedObject(ui);
            Hide(so.FindProperty("_settings").objectReferenceValue, settingsI);
            so.FindProperty("_settings").objectReferenceValue = settingsI.GetComponent<SettingsView>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // âm thanh thành prefab để scene Home dùng chung danh sách clip
            var sound = Object.FindObjectOfType<SoundPlayer>(true);
            if (sound != null && !PrefabUtility.IsPartOfPrefabInstance(sound.gameObject))
                PrefabUtility.SaveAsPrefabAssetAndConnect(sound.gameObject, AudioPrefab, InteractionMode.AutomatedAction);

            // dòng nhắc của game làm mẫu cho dòng "Coming soon" ở Home
            var toastSrc = so.FindProperty("_toast").objectReferenceValue as Component;
            GameObject toast = null;
            if (toastSrc != null)
            {
                var copy = Object.Instantiate(toastSrc.gameObject);
                copy.name = "FM_Toast";
                var c = copy.GetComponent<Canvas>();
                if (c != null) Object.DestroyImmediate(c);
                toast = PrefabUtility.SaveAsPrefabAsset(copy, ToastPrefab);
                Object.DestroyImmediate(copy);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return toast;
        }

        private static void Hide(Object old, GameObject replacement)
        {
            if (old is Component c && c != null && c.transform.root != replacement.transform.root) c.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ LOADING
        private static void SetupLoading(GameObject loading)
        {
            var scene = OpenOrCreate(SceneFlow.Loading);
            var cam = Camera(scene);
            var fm = Canvas(scene, cam);
            var i = Place(loading, fm.transform);
            i.SetActive(true);
            Component<LoadingBootstrap>(scene, "Loading");
            Save(scene, SceneFlow.Loading);
        }

        // ------------------------------------------------------------------ HOME
        private static void SetupHome(GameObject home, GameObject toast, GameObject audio)
        {
            var scene = OpenOrCreate(SceneFlow.Home);
            var cam = Camera(scene);
            var fm = Canvas(scene, cam);
            if (Find(scene, "EventSystem") == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var homeI = Place(home, fm.transform);

            ToastView toastView = null;
            if (toast != null)
            {
                Remove(fm.transform, "ToastHolder");
                // ToastPopup làm cho canvas 800 px; canvas Home rộng 1080 → phóng lớn bằng khung bọc (ToastView tự đổi scale của nó)
                var holder = new GameObject("ToastHolder", typeof(RectTransform));
                holder.transform.SetParent(fm.transform, false);
                var rt = (RectTransform)holder.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one * 1.35f;
                toastView = ((GameObject)PrefabUtility.InstantiatePrefab(toast, holder.transform)).GetComponent<ToastView>();
            }

            var soundGo = Find(scene, "Audio");
            if (soundGo == null && audio != null) soundGo = (GameObject)PrefabUtility.InstantiatePrefab(audio, scene);

            var boot = Component<HomeBootstrap>(scene, "Home");
            var so = new SerializedObject(boot);
            so.FindProperty("_home").objectReferenceValue = homeI.GetComponent<HomeView>();
            so.FindProperty("_shop").objectReferenceValue = homeI.GetComponentInChildren<ShopView>(true);
            so.FindProperty("_settingsPage").objectReferenceValue = homeI.GetComponentInChildren<LobbySettingsView>(true);
            so.FindProperty("_toast").objectReferenceValue = toastView;
            so.FindProperty("_sound").objectReferenceValue = soundGo != null ? soundGo.GetComponent<SoundPlayer>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, SceneFlow.Home);
        }

        // ------------------------------------------------------------------ tiện ích
        private static Scene OpenOrCreate(string name)
        {
            var path = SceneDir + name + ".unity";
            return System.IO.File.Exists(path)
                ? EditorSceneManager.OpenScene(path)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void Save(Scene scene, string name)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SceneDir + name + ".unity");
        }

        private static GameObject Find(Scene scene, string name)
        {
            var roots = new List<GameObject>();
            scene.GetRootGameObjects(roots);
            return roots.Find(g => g.name == name);
        }

        private static T Component<T>(Scene scene, string name) where T : MonoBehaviour
        {
            var go = Find(scene, name);
            if (go == null) go = new GameObject(name);
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static Camera Camera(Scene scene)
        {
            var go = Find(scene, "Main Camera");
            if (go != null) return go.GetComponent<Camera>();
            go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.45f, 0.85f);
            return cam;
        }

        /// <summary>Canvas FM_Canvas: Screen Space Camera, 1080×1920 khớp chiều ngang (thông số CanvasScaler gốc của FrogMatch).</summary>
        private static Canvas Canvas(Scene scene, Camera cam)
        {
            var go = Find(scene, "FM_Canvas");
            if (go != null) return go.GetComponent<Canvas>();
            go = new GameObject("FM_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 5f;
            c.sortingOrder = 10;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080f, 1920f);
            s.matchWidthOrHeight = 0f;
            s.referencePixelsPerUnit = 100f;
            return c;
        }

        private static void Remove(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        private static GameObject Place(GameObject prefab, Transform parent)
        {
            Remove(parent, prefab.name);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }
    }
}
