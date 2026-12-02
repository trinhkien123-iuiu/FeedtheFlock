using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Presentation.Boards;
using WTF.Presentation.Objects;
using WTF.Presentation.Pot;

namespace WTF.Editor
{
    /// <summary>
    /// Chỉnh tay tư thế khối trong máy nghiền NGAY LÚC PLAY (menu WTF/Grinder Tuner):
    /// đặt một khối thử đứng trong cửa máy, kéo thanh trượt là thấy ngay; "Chạy thử" cho khối trượt vào và nghiền;
    /// "Lưu vào scene" giữ số lại sau khi thoát Play.
    /// </summary>
    public sealed class GrinderTunerWindow : EditorWindow
    {
        private const string SaveKey = "wtf.grinderTuner.pending";
        private const int PreviewId = 987654;

        private static readonly (string path, string label, float min, float max)[] Sliders =
        {
            ("_grindOffset.x", "Dịch ngang (X)", -1f, 1f),
            ("_grindOffset.y", "Dịch lên (Y)", -1f, 1f),
            ("_grindOffset.z", "Dịch vào trong (Z)", -1f, 1f),
            ("_grindRotation.x", "Xoay chúi/ngửa (X°)", -90f, 90f),
            ("_grindRotation.y", "Xoay quanh trục đứng (Y°)", -90f, 90f),
            ("_grindRotation.z", "Xoay nghiêng (Z°)", -90f, 90f),
            ("_blockScaleInWindow", "Cỡ khối trong cửa", 0.1f, 1f),
            (null, "Hình lúc bị ép", 0f, 0f),
            ("_grind.spread", "Bè ngang", 0.5f, 2f),
            ("_grind.slabHeight", "Dày lúc mới ép", 0.05f, 1f),
            ("_grind.endHeight", "Dày lúc gần hết", 0f, 0.6f),
            ("_grind.depth", "Dày theo chiều sâu", 0.1f, 1f),
            ("_grind.tipTaper", "Vuốt nhọn đầu vào", 0f, 1f),
            ("_grind.sink", "Thấp hơn khe lúc mới ép", -0.5f, 0.5f),
            (null, "Nhịp", 0f, 0f),
            ("_enterProgress", "Ép sẵn khi trượt vào", 0f, 0.5f),
            ("_enterTime", "Thời gian trượt vào (s)", 0.05f, 1f),
            ("_streamInterval", "Khoảng cách 2 hạt (s) — lớn = nghiền lâu hơn", 0.01f, 0.1f),
            ("_grindPull", "Tiến vào khi nghiền", 0f, 1f),
            ("_grindPullEase", "Nhịp tiến (>1: chậm đầu, nhanh cuối)", 0.3f, 4f),
        };

        private GameObject _block;
        private GrindDeformer _deformer;
        private Vector3 _chuteScale;
        private float _progress = 0.3f;
        private Vector3 _rotationUsed;
        private Vector2 _scroll;

        [MenuItem("WTF/Grinder Tuner")]
        public static void Open() => GetWindow<GrinderTunerWindow>("Grinder Tuner").minSize = new Vector2(380, 520);

        private void OnEnable() => EditorApplication.update += Follow;

        private void OnDisable()
        {
            EditorApplication.update -= Follow;
            RemovePreview();
        }

        private static PotView Pot => FindObjectOfType<PotView>();

        private void OnGUI()
        {
            var pot = Pot;
            if (pot == null) { EditorGUILayout.HelpBox("Mở scene Game.", MessageType.Info); return; }
            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Bấm Play (scene Game) rồi dùng các nút thử. Kéo thanh trượt lúc không Play sẽ sửa thẳng scene (nhớ Ctrl+S).", MessageType.Info);

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(_block == null ? "Đặt khối thử" : "Tạo lại khối thử", GUILayout.Height(26))) CreatePreview(pot);
                    if (GUILayout.Button("Xoá khối thử", GUILayout.Height(26))) RemovePreview();
                    if (GUILayout.Button("Chạy thử nghiền", GUILayout.Height(26))) RunOnce(pot);
                }
                _progress = EditorGUILayout.Slider("Xem ở tiến độ nghiền", _progress, 0f, 1f);
            }

            EditorGUILayout.Space();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var so = new SerializedObject(pot);
            foreach (var row in Sliders)
            {
                if (row.path == null) { EditorGUILayout.Space(); EditorGUILayout.LabelField(row.label, EditorStyles.boldLabel); continue; }
                var prop = so.FindProperty(row.path);
                if (prop == null) continue;
                prop.floatValue = EditorGUILayout.Slider(row.label, prop.floatValue, row.min, row.max);
            }
            if (so.hasModifiedProperties) so.ApplyModifiedProperties();
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            if (Application.isPlaying)
            {
                if (GUILayout.Button("Lưu vào scene (áp dụng khi thoát Play)", GUILayout.Height(30)))
                {
                    SessionState.SetString(SaveKey, Capture(so));
                    ShowNotification(new GUIContent("Đã ghi nhớ — thoát Play là lưu vào scene"));
                }
                if (!string.IsNullOrEmpty(SessionState.GetString(SaveKey, "")))
                    EditorGUILayout.HelpBox("Đang chờ lưu: thoát Play để ghi vào scene. Chỉnh tiếp thì bấm Lưu lại.", MessageType.None);
            }
        }

        // ------------------------------------------------------------------ khối thử
        private void CreatePreview(PotView pot)
        {
            RemovePreview();
            var factory = FindObjectOfType<BoardObjectFactory>();
            var layout = FindObjectOfType<BoardLayout>();
            if (factory == null || layout == null) return;
            var view = factory.Create(PreviewId, new ObjectSpec(ObjectKind.Food, 1, false), pot.GrinderWindow, layout.Rotation);
            view.SetGroundShadow(false);
            factory.Forget(PreviewId);
            _block = view.gameObject;
            _block.name = "GrinderPreview";
            var baseScale = _block.transform.localScale;
            _chuteScale = pot.ChuteScale(baseScale);
            _deformer = pot.PreviewInGrinder(_block.transform, baseScale);
            _rotationUsed = new SerializedObject(pot).FindProperty("_grindRotation").vector3Value;
        }

        private void RemovePreview()
        {
            if (_block != null) { if (Application.isPlaying) Destroy(_block); else DestroyImmediate(_block); }
            _block = null;
            _deformer = null;
        }

        /// <summary>Mỗi khung: khối thử bám theo số đang chỉnh.</summary>
        private void Follow()
        {
            if (_block == null || !Application.isPlaying) return;
            var pot = Pot;
            if (pot == null) return;
            // đổi góc xoay → trục ép đổi theo, phải gắn lại biến dạng
            if (new SerializedObject(pot).FindProperty("_grindRotation").vector3Value != _rotationUsed) { CreatePreview(pot); return; }
            pot.PreviewPlace(_block.transform, _chuteScale, _progress);
            if (_deformer != null) _deformer.Progress = _progress;
            if (EditorApplication.isPaused) SceneView.RepaintAll();
        }

        /// <summary>Cho một khối từ đầu hàng trượt vào máy và nghiền đúng như trong game.</summary>
        private void RunOnce(PotView pot)
        {
            RemovePreview();
            var factory = FindObjectOfType<BoardObjectFactory>();
            var layout = FindObjectOfType<BoardLayout>();
            if (factory == null || layout == null || pot.GrinderBusy) return;
            pot.PreviewChuteHead(out var position, out var rotation);
            var view = factory.Create(PreviewId, new ObjectSpec(ObjectKind.Food, 1, false), position, rotation);
            view.SetGroundShadow(false);
            factory.Forget(PreviewId);
            var t = view.transform;
            t.localScale = pot.ChuteScale(t.localScale);
            pot.StartCoroutine(EnterAndSpray(pot, t));
        }

        private static IEnumerator EnterAndSpray(PotView pot, Transform block)
        {
            yield return pot.AcquireGrinder();
            yield return pot.EnterGrinder(block);
            yield return pot.Spray(1, Color.cyan, 2, pot.Center, block);
        }

        // ------------------------------------------------------------------ giữ số sau khi thoát Play
        private static string Capture(SerializedObject so)
        {
            var text = new System.Text.StringBuilder();
            foreach (var row in Sliders)
            {
                if (row.path == null) continue;
                var prop = so.FindProperty(row.path);
                if (prop != null) text.Append(row.path).Append('=').Append(prop.floatValue.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            }
            return text.ToString();
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            var saved = SessionState.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(saved)) return;
            var pot = Pot;
            if (pot == null) return;
            SessionState.EraseString(SaveKey);
            var so = new SerializedObject(pot);
            foreach (var pair in saved.Split(';'))
            {
                var kv = pair.Split('=');
                if (kv.Length != 2) continue;
                var prop = so.FindProperty(kv[0]);
                if (prop != null) prop.floatValue = float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
            }
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(pot.gameObject.scene);
            EditorSceneManager.SaveScene(pot.gameObject.scene);
            Debug.Log("[WTF] Grinder Tuner: đã lưu số chỉnh vào scene " + pot.gameObject.scene.name);
        };
    }
}
