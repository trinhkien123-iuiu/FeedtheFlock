using System;
using UnityEngine;

namespace WTF.UI
{
    /// <summary>
    /// Bàn tay hướng dẫn (prefab + Animator gốc): mỗi bước là một nhóm Seq đặt sẵn trên canvas,
    /// chạm đúng một lần thì sang bước kế. Không chặn chạm xuống bàn chơi.
    /// </summary>
    public sealed class TutorialView : PanelView
    {
        [Tooltip("Level có hướng dẫn")]
        [SerializeField, Min(1)] private int _levelNumber = 1;
        [Tooltip("Các bước theo thứ tự (Seq1, Seq2…)")]
        [SerializeField] private GameObject[] _steps = Array.Empty<GameObject>();

        private int _step = -1;

        protected override bool BlocksInput => false;

        public bool Running => _step >= 0;

        public void Begin(int levelNumber)
        {
            if (levelNumber != _levelNumber || _steps.Length == 0) { End(); return; }
            _step = 0;
            Apply();
            Show();
        }

        /// <summary>Người chơi vừa chạm hợp lệ → bước kế, hết bước thì tắt.</summary>
        public void Advance()
        {
            if (_step < 0) return;
            _step++;
            if (_step >= _steps.Length) End();
            else Apply();
        }

        public void End()
        {
            _step = -1;
            Hide(true);
        }

        private void Apply()
        {
            for (var i = 0; i < _steps.Length; i++) if (_steps[i] != null) _steps[i].SetActive(i == _step);
        }
    }
}
