using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;
using WTF.Data.Config;

namespace WTF.Presentation.Objects
{
    /// <summary>Tạo / tra / xoá view của vật trên bàn theo Id của Core.</summary>
    public sealed class BoardObjectFactory : MonoBehaviour
    {
        [SerializeField] private BoardObjectView _birdPrefab;
        [SerializeField] private BoardObjectView _foodPrefab;
        [SerializeField] private GameObject _cratePrefab;
        [SerializeField] private ColorPalette _palette;
        [SerializeField] private Transform _container;

        private readonly Dictionary<int, BoardObjectView> _views = new Dictionary<int, BoardObjectView>();

        public ColorPalette Palette => _palette;
        public GameObject CratePrefab => _cratePrefab;

        public BoardObjectView Create(int id, ObjectSpec spec, Vector3 position, Quaternion rotation)
        {
            var prefab = spec.Kind == ObjectKind.Bird ? _birdPrefab : _foodPrefab;
            var view = Instantiate(prefab, position, rotation, _container);
            view.Init(id, spec.Kind, spec.Color, _palette.Get(spec.Color));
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
