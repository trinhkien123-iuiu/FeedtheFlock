using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WTF.Editor
{
    /// <summary>
    /// Tối ưu cho điện thoại (chạy lại được): cắt đổ bóng thừa, bỏ SSAO / MSAA nặng, bỏ copy màu mỗi khung hình,
    /// bật Read/Write cho module tường để gộp mesh lúc chạy. Mô hình ếch được giảm tam giác ở Tools/blender/build_frog.py.
    /// </summary>
    internal static class PerfOptimizer
    {
        private static readonly string[] WallMeshes =
        {
            AssetPaths.Meshes + "Board/Modul_Filler.asset", AssetPaths.Meshes + "Board/Modul_Line.asset",
            AssetPaths.Meshes + "Board/Modul_Corner.asset", AssetPaths.Meshes + "Board/Modul_Inner.asset",
        };

        // phần nhỏ của ếch nằm trong bóng của thân: không cần đổ bóng riêng
        private static readonly string[] NoShadowPrefixes =
            { "Eye", "EyeMound", "EyeLid", "Pupil", "Shine", "Shine2", "Cheek", "SleepLine", "Mouth", "HolderShadow" };

        [MenuItem("WTF/Perf/Apply mobile optimizations")]
        public static void Apply()
        {
            WallMeshesReadable();
            FrogShadowCasters();
            Urp();
            Quality();
            AndroidPlayer();
            Scenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[WTF] PerfOptimizer: xong");
        }

        private static void WallMeshesReadable()
        {
            foreach (var path in WallMeshes)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                var so = new SerializedObject(mesh);
                var p = so.FindProperty("m_IsReadable");
                if (p != null && !p.boolValue) { p.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(mesh); }
            }
        }

        private static void FrogShadowCasters()
        {
            const string path = AssetPaths.Prefabs + "Characters/Frog.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var key = r.name.Split('_')[0];
                    if (System.Array.IndexOf(NoShadowPrefixes, key) >= 0) r.shadowCastingMode = ShadowCastingMode.Off;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Urp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP-Mobile.asset");
            if (asset == null) return;
            var so = new SerializedObject(asset);
            so.FindProperty("m_MSAA").intValue = 2;                         // 4x → 2x
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0; // Disabled
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            // SSAO: rất nặng trên điện thoại (cần depth-normals toàn màn hình); tắt feature, không xoá để bật lại được
            var list = so.FindProperty("m_RendererDataList");
            for (var i = 0; i < list.arraySize; i++)
            {
                var data = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (data == null) continue;
                var rso = new SerializedObject(data);
                var features = rso.FindProperty("m_RendererFeatures");
                for (var k = 0; k < features.arraySize; k++)
                {
                    var f = features.GetArrayElementAtIndex(k).objectReferenceValue as ScriptableRendererFeature;
                    if (f == null) continue;
                    var fso = new SerializedObject(f);
                    var active = fso.FindProperty("m_Active");
                    if (active != null && active.boolValue) { active.boolValue = false; fso.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f); }
                }
            }
        }

        private static void Quality()
        {
            var current = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(1, false);                       // "Mobile" — mức Android dùng
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.antiAliasing = 2;
            QualitySettings.SetQualityLevel(current, false);
        }

        /// <summary>Camera không copy màu mỗi khung hình (ResultView tự bật khi cần); đổ bóng cứng thay vì mềm.</summary>
        private static void Scenes()
        {
            foreach (var path in new[] { AssetPaths.GameScene, AssetPaths.HomeScene, AssetPaths.LoadingScene })
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
                var dirty = false;
                foreach (var cam in Object.FindObjectsOfType<Camera>(true))
                {
                    if (!cam.TryGetComponent<UniversalAdditionalCameraData>(out var data)) continue;
                    if (data.requiresColorOption != CameraOverrideOption.Off) { data.requiresColorOption = CameraOverrideOption.Off; EditorUtility.SetDirty(data); dirty = true; }
                }
                foreach (var light in Object.FindObjectsOfType<Light>(true))
                {
                    if (light.shadows == LightShadows.Soft) { light.shadows = LightShadows.Hard; EditorUtility.SetDirty(light); dirty = true; }
                }
                if (dirty) UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(AssetPaths.GameScene, UnityEditor.SceneManagement.OpenSceneMode.Single);
        }

        private static void AndroidPlayer()
        {
            // GLES3 trước, Vulkan dự phòng: Vulkan trên nhiều máy tầm trung giật hơn / lỗi driver hơn với URP
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
        }
    }
}
