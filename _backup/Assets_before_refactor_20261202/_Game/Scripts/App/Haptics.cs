using UnityEngine;

namespace WTF.App
{
    /// <summary>
    /// Rung ngắn khi chạm. Android 8+ dùng VibrationEffect (rung vài chục ms, nhẹ hơn Handheld.Vibrate);
    /// trong Editor / nền tảng khác thì không làm gì.
    /// </summary>
    public sealed class Haptics
    {
        public bool Enabled { get; set; } = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private int _sdk = -1;

        private AndroidJavaObject Vibrator
        {
            get
            {
                if (_vibrator != null) return _vibrator;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdk = version.GetStatic<int>("SDK_INT");
                return _vibrator;
            }
        }
#endif

        /// <summary>Rung <paramref name="milliseconds"/> ms với cường độ 1..255.</summary>
        public void Pulse(long milliseconds, int amplitude)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var v = Vibrator;
                if (v == null) return;
                if (_sdk >= 26)
                {
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, Mathf.Clamp(amplitude, 1, 255)))
                        v.Call("vibrate", oneShot);
                }
                else v.Call("vibrate", milliseconds);
            }
            catch (System.Exception) { /* máy không hỗ trợ rung: bỏ qua */ }
#endif
        }
    }
}
