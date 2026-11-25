using System;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.UI
{
    /// <summary>Panel kết quả (Well Done / Thua): một nút hành động (Next / Try Again).</summary>
    public sealed class ResultView : PanelView
    {
        [SerializeField] private Button _actionButton;

        public event Action ActionClicked;

        private void Awake() => Bind(_actionButton, () => ActionClicked?.Invoke());
    }
}
