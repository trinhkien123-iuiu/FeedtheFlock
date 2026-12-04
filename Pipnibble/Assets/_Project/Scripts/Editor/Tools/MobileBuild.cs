using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using System.Xml.Linq;
using UnityEditor.Android;
#endif

namespace WTF.Editor
{
#if UNITY_ANDROID
    internal sealed class AndroidVibrationPermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var document = XDocument.Load(manifestPath, LoadOptions.PreserveWhitespace);
            var manifest = document.Root;
            XNamespace android = "http://schemas.android.com/apk/res/android";
            const string permission = "android.permission.VIBRATE";
            if (manifest.Elements("uses-permission").Any(element => (string)element.Attribute(android + "name") == permission))
                return;

            manifest.AddFirst(new XElement("uses-permission", new XAttribute(android + "name", permission)));
            document.Save(manifestPath);
        }
    }
#endif

    /// <summary>
    /// Menu WTF/Build/Android APK (thử máy) và Android AAB (đưa lên Google Play). Ra ở thư mục Builds/ cạnh Assets;
    /// báo cáo dung lượng ghi vào Builds/build-report.txt.
    /// </summary>
    public static class MobileBuild
    {
        [MenuItem("WTF/Build/Android APK")]
        public static void Apk() => Build("Builds/Pipnibble.apk", false);

        [MenuItem("WTF/Build/Android AAB (Google Play)")]
        public static void Aab()
        {
            if (!PlayerSettings.Android.useCustomKeystore)
                Debug.LogWarning("[WTF] Chưa đặt keystore riêng: AAB ký bằng khoá debug, Google Play sẽ không nhận. Đặt ở Project Settings → Player → Publishing Settings.");
            Build("Builds/Pipnibble.aab", true);
        }

        private static void Build(string path, bool bundle)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[WTF] Dừng Play trước khi build."); return; }
            Directory.CreateDirectory("Builds");
            var wasBundle = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = bundle;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.CompressWithLz4HC,
                });
                Write(report, path);
            }
            finally { EditorUserBuildSettings.buildAppBundle = wasBundle; }
        }

        private static void Write(BuildReport report, string path)
        {
            var s = report.summary;
            var text = new StringBuilder();
            text.AppendLine($"result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime.TotalMinutes:0.0} phút");
            if (File.Exists(path)) text.AppendLine($"file={path} {new FileInfo(path).Length / 1048576f:0.0} MB");
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) text.AppendLine("ERROR " + m.content);
            var assets = new Dictionary<string, ulong>();
            foreach (var packed in report.packedAssets)
                foreach (var c in packed.contents)
                {
                    ulong v;
                    assets.TryGetValue(c.sourceAssetPath, out v);
                    assets[c.sourceAssetPath] = v + c.packedSize;
                }
            text.AppendLine($"asset trước khi nén: {assets.Values.Aggregate(0UL, (a, b) => a + b) / 1048576f:0.0} MB");
            foreach (var kv in assets.OrderByDescending(k => k.Value).Take(40)) text.AppendLine($"{kv.Value / 1048576f,7:0.00} MB  {kv.Key}");
            File.WriteAllText("Builds/build-report.txt", text.ToString());
            Debug.Log("[WTF] Build " + s.result + " → " + path + "\n" + text);
        }
    }
}
