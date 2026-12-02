using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WTF.App
{
    /// <summary>Scene Loading: nạp scene đích (<see cref="SceneFlow.Target"/>) ở nền, giữ màn ếch đánh đàn tối thiểu một lúc.</summary>
    public sealed class LoadingBootstrap : MonoBehaviour
    {
        [Tooltip("Màn loading hiện ít nhất ngần này giây (tránh nháy khi scene nạp quá nhanh)")]
        [SerializeField, Min(0f)] private float _minTime = 0.8f;

        private IEnumerator Start()
        {
            var started = Time.realtimeSinceStartup;
            yield return null; // vẽ màn loading ra trước rồi mới nạp
            var op = SceneManager.LoadSceneAsync(SceneFlow.Target);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f || Time.realtimeSinceStartup - started < _minTime) yield return null;
            op.allowSceneActivation = true;
        }
    }
}
