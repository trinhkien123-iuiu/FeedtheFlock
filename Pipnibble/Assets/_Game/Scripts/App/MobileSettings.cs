using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WTF.App
{
    /// <summary>
    /// Cài đặt lúc chạy trên điện thoại: 60 hình/giây (mặc định của Unity trên máy là 30), không tự tắt màn khi đang
    /// ngẫm nước đi, và máy màn hình quá nét thì vẽ ở độ phân giải thấp hơn cho đỡ nóng máy.
    /// </summary>
    public static class MobileSettings
    {
        private const int FrameRate = 60;
        private const int MaxShortSide = 1080; // cạnh ngắn khung vẽ 3D tối đa (điểm ảnh)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
            if (!Application.isMobilePlatform) return; // trong editor không đụng vào asset URP
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var shortSide = Mathf.Min(Screen.width, Screen.height);
            if (urp != null && shortSide > 0) urp.renderScale = Mathf.Min(1f, MaxShortSide / (float)shortSide);
        }
    }
}
