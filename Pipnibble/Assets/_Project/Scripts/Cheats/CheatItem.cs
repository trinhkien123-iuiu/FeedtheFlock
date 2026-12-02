using System;

namespace WTF.Cheats
{
    /// <summary>Phân loại một mục cheat: nút, công tắc hoặc bộ tăng giảm.</summary>
    public enum CheatKind { Button, Toggle, Stepper }

    /// <summary>Một dòng trong panel cheat.</summary>
    public sealed class CheatItem
    {
        public string group;
        public string label;
        public CheatKind kind;

        public Action onClick;

        public Func<bool> get;
        public Action<bool> set;

        public Func<int> initial;
        public int min = 1, max = 999;
        public Action<int> go;
        public string goLabel = "GO";

        /// <summary>Nhãn động (vd. nút "bấm lần nữa để xác nhận").</summary>
        public Func<string> dynamicLabel;

        public string Label => dynamicLabel != null ? dynamicLabel() : label;
    }
}
