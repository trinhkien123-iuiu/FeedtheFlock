using UnityEngine;
using UnityEngine.SceneManagement;

namespace WTF.App
{
    /// <summary>
    /// Chuyển giữa 3 scene: Loading → Home → Game. Mọi lần chuyển đều đi qua scene Loading
    /// (<see cref="LoadingBootstrap"/> nạp scene đích ở nền). Trạng thái chung (level, xu, cài đặt) nằm trong PlayerPrefs.
    /// </summary>
    public static class SceneFlow
    {
        public const string Loading = "Loading";
        public const string Home = "Home";
        public const string Game = "Game";

        /// <summary>Scene mà màn Loading sẽ nạp (mở game lần đầu: Home).</summary>
        public static string Target { get; private set; } = Home;

        public static void Go(string scene)
        {
            Time.timeScale = 1f;
            Target = scene;
            SceneManager.LoadScene(Loading);
        }

        // tắt Domain Reload thì biến static giữ giá trị lần chơi trước → đặt lại khi vào Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Target = Home;
    }
}
