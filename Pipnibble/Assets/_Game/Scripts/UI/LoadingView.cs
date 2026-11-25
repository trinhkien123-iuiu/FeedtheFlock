using System;
using System.Collections;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>Màn LOADING (logo + nền trời) che lúc chuyển level, giống game gốc.</summary>
    public sealed class LoadingView : PanelView
    {
        [Tooltip("Thời gian giữ màn loading sau khi đã che kín")]
        [SerializeField, Min(0f)] private float _hold = 0.45f;
        [SerializeField, Min(0f)] private float _fadeWait = 0.2f;

        /// <summary>Che màn → gọi <paramref name="whileCovered"/> (nạp level) → mở màn.</summary>
        public IEnumerator Cover(Action whileCovered)
        {
            Show();
            yield return new WaitForSecondsRealtime(_fadeWait);
            whileCovered?.Invoke();
            yield return new WaitForSecondsRealtime(_hold);
            Hide();
        }
    }
}
