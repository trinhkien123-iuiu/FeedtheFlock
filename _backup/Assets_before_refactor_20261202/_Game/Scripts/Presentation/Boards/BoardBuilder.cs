using System.Collections.Generic;
using UnityEngine;
using WTF.Core.Grid;

namespace WTF.Presentation.Boards
{
    /// <summary>
    /// Dựng phần tĩnh của bàn (tường autotile, nền ô, giếng) theo level, bằng đúng module gốc (Modul_*, GridTile, Well).
    /// Không chứa luật chơi; prefab, vật liệu theme và container đều kéo trong Inspector.
    /// </summary>
    public sealed class BoardBuilder : MonoBehaviour
    {
        [SerializeField] private BoardLayout _layout;
        [SerializeField] private Transform _container;

        [Header("Module tường gốc (mỗi module = 1/4 ô)")]
        [SerializeField] private GameObject _filler;
        [SerializeField] private GameObject _line;
        [SerializeField] private GameObject _corner;
        [SerializeField] private GameObject _inner;

        [Header("Ô nền / giếng")]
        [SerializeField] private GameObject _floorTile;
        [SerializeField] private GameObject _well;

        [Header("Thang máy (sàn 2×2 / 3×3)")]
        [SerializeField] private ElevatorView _elevatorSmall;
        [SerializeField] private ElevatorView _elevatorLarge;

        [Header("Vật liệu theme (để trống = giữ vật liệu của prefab)")]
        [SerializeField] private Material _wallMaterial;
        [SerializeField] private Material _floorMaterial;

        [Tooltip("Hoạ tiết rải trên mặt tường theo theme (để trống = không trang trí)")]
        [SerializeField] private BoardDecorator _decorator;

        private readonly Dictionary<int, GameObject> _wells = new Dictionary<int, GameObject>();

        public GameObject GetWell(int wellId) => _wells.TryGetValue(wellId, out var go) ? go : null;

        private readonly Dictionary<int, ElevatorView> _lifts = new Dictionary<int, ElevatorView>();

        public ElevatorView GetElevator(int id) => _lifts.TryGetValue(id, out var v) ? v : null;

        public void Build(Core.Grid.Board board)
        {
            Clear();
            var quarter = _layout.CellSize * 0.25f;
            var onLift = new Dictionary<GridPos, ElevatorView>(); // ô nền dưới sàn thang: giấu tới khi thang biến mất
            foreach (var lift in board.Elevators)
            {
                var prefab = lift.Size >= 3 ? _elevatorLarge : _elevatorSmall;
                if (lift.Done || prefab == null) continue;
                var corner = _layout.CellToWorld(lift.Origin) - _layout.Rotation * new Vector3(0.5f, 0f, 0.5f) * _layout.CellSize;
                var view = Instantiate(prefab, corner, _layout.Rotation, _container);
                view.transform.localScale *= _layout.CellSize;
                view.name = $"Elevator_{lift.Id}";
                _lifts[lift.Id] = view;
                foreach (var cell in lift.Cells) onLift[cell] = view;
            }
            for (var y = 0; y < board.Height; y++)
            for (var x = 0; x < board.Width; x++)
            {
                var cell = new GridPos(x, y);
                var center = _layout.CellToWorld(cell);
                if (!board.IsBlocked(cell))
                {
                    var tile = Spawn(_floorTile, center, Quaternion.identity, _floorMaterial, $"Tile_{x}_{y}");
                    if (tile != null && onLift.TryGetValue(cell, out var cover)) { tile.SetActive(false); cover.CoveredTiles.Add(tile); }
                    continue;
                }
                for (var qy = 0; qy < 2; qy++)
                for (var qx = 0; qx < 2; qx++)
                {
                    var tile = WallAutoTiler.Resolve(board, cell, qx, qy);
                    var pos = center + _layout.Rotation * new Vector3((qx * 2 - 1) * quarter, 0f, (qy * 2 - 1) * quarter);
                    Spawn(PrefabFor(tile.Piece), pos, Quaternion.Euler(0f, tile.YRotation, 0f), _wallMaterial, $"Wall_{x}_{y}_{qx}{qy}_{tile}");
                }
            }

            foreach (var w in board.Wells)
            {
                if (_well == null) continue;
                var dir = new Vector3(w.SpawnDirection.X, 0f, w.SpawnDirection.Y);
                var rot = Quaternion.LookRotation(dir, Vector3.up);
                var go = _wells[w.Id] = Spawn(_well, _layout.CellToWorld(w.Position), rot, null, $"Well_{w.Id}");
                if (go != null && go.TryGetComponent<WellView>(out var view))
                {
                    view.SetRemaining(w.Remaining);
                    if (Application.isPlaying) view.SetQueue(w.Queue);
                }
            }

            if (_decorator != null) _decorator.Decorate(board, _container);
        }

        public void Clear()
        {
            _wells.Clear();
            _lifts.Clear();
            for (var i = _container.childCount - 1; i >= 0; i--)
            {
                var c = _container.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
        }

        private GameObject PrefabFor(WallPiece piece) => piece switch
        {
            WallPiece.Filler => _filler,
            WallPiece.Line => _line,
            WallPiece.Corner => _corner,
            _ => _inner,
        };

        private GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Material mat, string name)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, _layout.Rotation * rot, _container);
            go.name = name;
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            return go;
        }
    }
}
