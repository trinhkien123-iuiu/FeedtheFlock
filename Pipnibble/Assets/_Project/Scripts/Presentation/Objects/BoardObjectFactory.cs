using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Data.Config;
using WTF.Presentation.Boards;

namespace WTF.Presentation.Objects
{
    /// <summary>Tạo / tra / xoá view của vật trên bàn theo Id của Core.</summary>
    public sealed class BoardObjectFactory : MonoBehaviour
    {
        [SerializeField] private BoardObjectView _frogPrefab;
        [SerializeField] private BoardObjectView _foodPrefab;
        [SerializeField] private GameObject _cratePrefab;
        [Tooltip("Màu ếch")]
        [SerializeField] private ColorPalette _palette;
        [Tooltip("Màu khối thức ăn và hạt (để trống = dùng chung màu ếch)")]
        [SerializeField] private ColorPalette _foodPalette;
        [Tooltip("Màu hạt trong nồi (để trống = dùng đúng màu ếch, cho hạt và ếch cùng màu khớp nhau)")]
        [SerializeField] private ColorPalette _seedPalette;
        [SerializeField] private Transform _container;

        private readonly Dictionary<int, BoardObjectView> _views = new Dictionary<int, BoardObjectView>();

        public ColorPalette Palette => _palette;
        public ColorPalette FoodPalette => _foodPalette != null ? _foodPalette : _palette;
        public ColorPalette SeedPalette => _seedPalette != null ? _seedPalette : _palette;
        public GameObject CratePrefab => _cratePrefab;
        public bool UseWaterEffects { get; set; } = true;

        public BoardObjectView Create(int id, ObjectSpec spec, Vector3 position, Quaternion rotation)
        {
            var prefab = spec.Kind == ObjectKind.Frog ? _frogPrefab : _foodPrefab;
            var view = Instantiate(prefab, position, rotation, _container);
            var palette = spec.Kind == ObjectKind.Frog ? _palette : FoodPalette;
            view.Init(id, spec.Kind, spec.Color, palette.Get(spec.Color), palette);
            view.UseWaterVines = UseWaterEffects;
            if (!UseWaterEffects && view.TryGetComponent<WakeSource>(out var wake)) wake.enabled = false;
            if (view.TryGetComponent<LilyPadSource>(out var pad)) pad.UseWaterEffects = UseWaterEffects;
            view.SetHidden(spec.Hidden, _cratePrefab);
            _views[id] = view;
            return view;
        }

        public BoardObjectView Get(int id) => _views.TryGetValue(id, out var v) ? v : null;

        /// <summary>Các view còn nằm trên bàn.</summary>
        public IEnumerable<BoardObjectView> OnBoard => _views.Values;

        /// <summary>Gỡ khỏi bảng tra (vật đã rời bàn) nhưng KHÔNG huỷ — view còn diễn tiếp ở nồi.</summary>
        public void Forget(int id) => _views.Remove(id);

        public void ClearAll()
        {
            _views.Clear();
            for (var i = _container.childCount - 1; i >= 0; i--) Destroy(_container.GetChild(i).gameObject);
        }
    }
}
