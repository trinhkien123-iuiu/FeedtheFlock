using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.Cheats
{
    /// <summary>View của prefab CheatPanel (tab theo nhóm, dòng nút / công tắc / bước số).</summary>
    public sealed class CheatPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _closeButton;
        [Tooltip("Các nút tab theo thứ tự CheatRegistry.Groups")]
        [SerializeField] private Button[] _tabButtons = new Button[0];
        [SerializeField] private TMP_Text[] _tabLabels = new TMP_Text[0];
        [SerializeField] private RectTransform _content;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private CheatButtonRow _buttonTemplate;
        [SerializeField] private CheatStepperRow _stepperTemplate;

#if UNITY_EDITOR || DEVELOPMENT_BUILD || WTF_CHEATS
        private static readonly Color TabOn = new Color(0.98f, 0.74f, 0.1f), TabOff = new Color(0.25f, 0.27f, 0.45f);
        private static readonly Color RowOn = new Color(0.2f, 0.7f, 0.3f), RowOff = new Color(0.3f, 0.32f, 0.5f);

        private List<CheatItem> _items = new List<CheatItem>();
        private readonly List<GameObject> _rows = new List<GameObject>();
        private readonly List<Action> _refreshers = new List<Action>();
        private int _tab;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
            for (var i = 0; i < _tabButtons.Length; i++)
            {
                var idx = i;
                if (_tabButtons[i] != null) _tabButtons[i].onClick.AddListener(() => SelectTab(idx));
            }
            if (_buttonTemplate != null) _buttonTemplate.gameObject.SetActive(false);
            if (_stepperTemplate != null) _stepperTemplate.gameObject.SetActive(false);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void SetItems(List<CheatItem> items) => _items = items ?? new List<CheatItem>();
        public void Show() { if (_panelRoot != null) { _panelRoot.SetActive(true); SelectTab(_tab); } }
        public void Hide() { if (_panelRoot != null) _panelRoot.SetActive(false); }
        public void Toggle() { if (IsOpen) Hide(); else Show(); }

        private void SelectTab(int index)
        {
            _tab = Mathf.Clamp(index, 0, CheatRegistry.Groups.Length - 1);
            for (var i = 0; i < _tabButtons.Length; i++)
            {
                if (_tabButtons[i] == null) continue;
                var img = _tabButtons[i].GetComponent<Image>();
                if (img != null) img.color = i == _tab ? TabOn : TabOff;
                if (i < _tabLabels.Length && _tabLabels[i] != null)
                {
                    _tabLabels[i].text = i < CheatRegistry.Groups.Length ? CheatRegistry.Groups[i] : "";
                    _tabLabels[i].color = i == _tab ? Color.black : Color.white;
                }
            }
            Rebuild();
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        private void Rebuild()
        {
            foreach (var r in _rows) if (r != null) Destroy(r);
            _rows.Clear();
            _refreshers.Clear();
            var group = CheatRegistry.Groups[_tab];
            foreach (var item in _items)
            {
                if (item.group != group) continue;
                if (item.kind == CheatKind.Stepper) BuildStepper(item);
                else BuildButton(item);
            }
        }

        private void RefreshAll() { foreach (var a in _refreshers) a(); }

        private void BuildButton(CheatItem item)
        {
            var row = Instantiate(_buttonTemplate, _content);
            row.gameObject.SetActive(true);
            _rows.Add(row.gameObject);
            Action refresh = () =>
            {
                var on = item.kind == CheatKind.Toggle && item.get != null && item.get();
                var text = item.Label;
                row.label.text = item.kind == CheatKind.Toggle ? (on ? "[ON]  " : "[off]  ") + text : text;
                if (row.background != null) row.background.color = item.kind == CheatKind.Toggle && on ? RowOn : RowOff;
            };
            _refreshers.Add(refresh);
            refresh();
            row.button.onClick.AddListener(() =>
            {
                try
                {
                    if (item.kind == CheatKind.Toggle) item.set?.Invoke(!(item.get != null && item.get()));
                    else item.onClick?.Invoke();
                }
                catch (Exception e) { Debug.LogError("[Cheat] " + item.label + ": " + e); }
                RefreshAll();
            });
        }

        private void BuildStepper(CheatItem item)
        {
            var row = Instantiate(_stepperTemplate, _content);
            row.gameObject.SetActive(true);
            _rows.Add(row.gameObject);
            var value = item.initial != null ? item.initial() : item.min;
            row.label.text = item.Label;
            row.goLabel.text = item.goLabel;
            Action show = () => row.value.text = value.ToString();
            void Step(int d) { value = Mathf.Clamp(value + d, item.min, item.max); show(); }
            row.minus10.onClick.AddListener(() => Step(-10));
            row.minus1.onClick.AddListener(() => Step(-1));
            row.plus1.onClick.AddListener(() => Step(1));
            row.plus10.onClick.AddListener(() => Step(10));
            row.go.onClick.AddListener(() =>
            {
                try { item.go?.Invoke(value); }
                catch (Exception e) { Debug.LogError("[Cheat] " + item.label + ": " + e); }
                RefreshAll();
            });
            show();
        }
#endif
    }
}
