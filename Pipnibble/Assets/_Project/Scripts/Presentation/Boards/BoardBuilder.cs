using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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

        [Tooltip("Gộp tường thành 1 mesh lúc chạy (giảm ~670 renderer/draw call + vật đổ bóng). Shader Grass Bank tính theo world space nên gộp không đổi hình")]
        [SerializeField] private bool _combineWalls;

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
                    var wall = Spawn(PrefabFor(tile.Piece), pos, Quaternion.Euler(0f, tile.YRotation, 0f), _wallMaterial, $"Wall_{x}_{y}_{qx}{qy}_{tile}");
                    if (wall != null) _walls.Add(wall);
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

            if (Application.isPlaying && _combineWalls) CombineWalls();
            if (_decorator != null) _decorator.Decorate(board, _container);
        }

        /// <summary>
        /// Tường là hàng trăm mảnh nhỏ (mỗi ô 4 module) → hàng trăm draw call + cùng ngần ấy vật đổ bóng, mà chúng không bao giờ động.
        /// Gộp tất cả mảnh cùng vật liệu thành một mesh (cần module tường bật Read/Write — xem WTF/Perf/Make wall meshes readable).
        /// </summary>
        private void CombineWalls()
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var walls = new List<GameObject>();
            var toContainer = _container.worldToLocalMatrix;
            ShadowCastingMode shadow = ShadowCastingMode.On;
            // CHỈ gộp tường vừa dựng cho level này. Không duyệt con của _container: tường level trước bị Destroy
            // nhưng tới cuối khung hình mới mất → bị gộp lẫn vào, đè lên khối của level mới (lỗi "mất khối").
            foreach (var wallGo in _walls)
            {
                if (wallGo == null) continue;
                var child = wallGo.transform;
                var any = false;
                foreach (var filter in child.GetComponentsInChildren<MeshFilter>())
                {
                    var rend = filter.GetComponent<MeshRenderer>();
                    var mesh = filter.sharedMesh;
                    if (rend == null || mesh == null || !mesh.isReadable) continue;
                    shadow = rend.shadowCastingMode;
                    var mats = rend.sharedMaterials;
                    for (var sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                    {
                        if (!groups.TryGetValue(mats[sub], out var list)) groups[mats[sub]] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toContainer * filter.transform.localToWorldMatrix });
                    }
                    any = true;
                }
                if (any) walls.Add(child.gameObject);
            }
            if (walls.Count < 8) return;
            foreach (var wall in walls) Destroy(wall);
            foreach (var kv in groups)
            {
                var combined = new Mesh { name = "WallsCombined", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                combined.CombineMeshes(kv.Value.ToArray(), true, true);
                combined.UploadMeshData(true);
                _combined.Add(combined);
                var go = new GameObject("Walls_" + kv.Key.name);
                go.transform.SetParent(_container, false);
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = kv.Key;
                renderer.shadowCastingMode = shadow;
            }
        }

        private readonly List<Mesh> _combined = new List<Mesh>();
        private readonly List<GameObject> _walls = new List<GameObject>();

        public void Clear()
        {
            _wells.Clear();
            _lifts.Clear();
            _walls.Clear();
            foreach (var mesh in _combined) if (mesh != null) Destroy(mesh);
            _combined.Clear();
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
