using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WTF.App;
using WTF.Presentation.Audio;
using WTF.Presentation.Flow;

namespace WTF.Editor
{
    /// <summary>
    /// Menu WTF/Build/Finale: prefab quả pháo hoa (Art/Celebrate/FireworkShell) và object FireworkShow trong scene Game.
    /// Prefab / ô đã có thì giữ nguyên số chỉnh tay; muốn dựng lại quả pháo thì xoá prefab rồi chạy lại.
    /// </summary>
    internal static class FinaleBuilder
    {
        private const string GameScene = AssetPaths.GameScene;
        private const string Art = AssetPaths.Materials + "Effects/Celebration/";
        private const int Order = 16; // trên bảng kết quả (15)
        private static readonly Quaternion ScreenPlane = Quaternion.Euler(60f, 0f, 0f);

        [MenuItem("WTF/Build/Finale")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[WTF] Dừng Play trước."); return; }
            var dot = AssetDatabase.LoadAssetAtPath<Material>(Art + "DotParticle.mat");
            if (dot == null) { Debug.LogWarning("[WTF] Chạy WTF/Build/Celebration trước."); return; }
            var shell = CelebrationBuilder.Prefab("FireworkShell", root =>
            {
                var flash = CelebrationBuilder.Base(root, "Flash", dot, 1);
                var f = flash.main;
                f.startLifetime = 0.35f;
                f.startSpeed = 0f;
                f.startSize = 7f;
                var off = flash.shape;
                off.enabled = false;
                CelebrationBuilder.Fade(flash, 0.2f);
                flash.GetComponent<ParticleSystemRenderer>().sortingOrder = Order;

                Spray(root, "Spokes", dot, 48, new Vector2(8.5f, 10.5f), new Vector2(0.2f, 0.28f), new Vector2(0.95f, 1.35f), 0.2f, 0.3f);
                Spray(root, "Inner", dot, 30, new Vector2(3.5f, 6f), new Vector2(0.18f, 0.26f), new Vector2(0.7f, 1f), 0.15f, 0.22f);
                Twinkle(Spray(root, "Tips", dot, 40, new Vector2(10f, 11.5f), new Vector2(0.35f, 0.55f), new Vector2(1f, 1.5f), 0.2f, 0f));
                var glitter = Spray(root, "Glitter", dot, 55, new Vector2(2f, 9f), new Vector2(0.18f, 0.34f), new Vector2(0.7f, 1.4f), 0.3f, 0f);
                var main = glitter.main;
                main.startDelay = 0.35f;
                Twinkle(glitter);
            });

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != GameScene) EditorSceneManager.OpenScene(GameScene);
            var show = Object.FindObjectOfType<FireworkShow>(true);
            if (show == null)
            {
                var celebration = Object.FindObjectOfType<FrogCelebration>(true);
                var go = new GameObject("FireworkShow");
                go.transform.SetParent(celebration.transform.parent, false);
                show = go.AddComponent<FireworkShow>();
            }
            var so = new SerializedObject(show);
            Assign(so, "_camera", Camera.main);
            Assign(so, "_sound", Object.FindObjectOfType<SoundPlayer>(true));
            Assign(so, "_shell", shell);
            so.ApplyModifiedPropertiesWithoutUndo();
            var app = new SerializedObject(Object.FindObjectOfType<GameBootstrap>(true));
            Assign(app, "_fireworkShow", show);
            app.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(show.gameObject.scene);
            EditorSceneManager.SaveScene(show.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] Đã dựng dàn pháo hoa kết màn.");
        }

        private static void Assign(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p.objectReferenceValue == null) p.objectReferenceValue = value;
        }

        /// <summary>Chùm hạt toả tròn trên mặt phẳng màn hình, chậm dần; <paramref name="tail"/> > 0 thì vẽ thành tia.</summary>
        private static ParticleSystem Spray(Transform root, string name, Material material, int count, Vector2 speed, Vector2 size,
            Vector2 life, float gravity, float tail)
        {
            var ps = CelebrationBuilder.Base(root, name, material, count);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            shape.rotation = ScreenPlane.eulerAngles;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = speed.x * 0.2f;
            limit.dampen = 0.09f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = Order;
            CelebrationBuilder.Fade(ps, 0.6f);
            if (tail <= 0f) return ps;
            var trails = ps.trails;
            trails.enabled = true;
            trails.ratio = 1f;
            trails.lifetime = tail;
            trails.minVertexDistance = 0.08f;
            trails.worldSpace = true;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            renderer.renderMode = ParticleSystemRenderMode.None;
            renderer.trailMaterial = material;
            return ps;
        }

        /// <summary>Hạt chớp tắt liên tục.</summary>
        private static void Twinkle(ParticleSystem ps)
        {
            var over = ps.sizeOverLifetime;
            over.enabled = true;
            over.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(0.35f, 0.35f),
                new Keyframe(0.5f, 1f), new Keyframe(0.65f, 0.3f), new Keyframe(0.8f, 0.9f), new Keyframe(1f, 0f)));
        }
    }
}
