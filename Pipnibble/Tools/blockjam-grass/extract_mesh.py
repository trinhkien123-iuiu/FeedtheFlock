import os, json, glob, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

R = r"D:\GitHub\FeedtheFlock\prototype\assets\Block Jam 3D\XAPK_Raw\assets\bin\Data"
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "bljmesh")
os.makedirs(OUT, exist_ok=True)
A = R.replace("bin\Data", "aa\Android")
env = UnityPy.load(A + "\scenes_scenes_all_5470c8fb86c8033e1093da0204807a52.bundle")
import collections
print(collections.Counter(o.assets_file.name for o in env.objects if o.type.name == "Mesh"))
want = ("SM_forest_01", "SM_forest_01_shadows", "SM_grass_A", "SM_grass_B", "SM_grass_C", "SM_grass_D", "SM_grass_E", "SM_flower_white",
        "wall_0", "wall_1", "wall_2", "wall_3", "wall_4", "wall_5", "wall_corner", "SM_forest_02", "SM_forest_03", "Wall_Diagonal")
done = set()
for obj in env.objects:
    if obj.type.name != "Mesh" or "4a1a7d9e6d4955" not in obj.assets_file.name.lower():
        continue
    m = obj.read()
    n = getattr(m, "m_Name", None) or getattr(m, "name", "")
    if n not in want or n in done:
        continue
    done.add(n)
    h = MeshHandler(m)
    h.process()
    tris = h.get_triangles()
    data = {"v": [list(map(float, p[:3])) for p in h.m_Vertices],
            "n": [list(map(float, p[:3])) for p in (h.m_Normals or [])],
            "c": [list(map(float, p[:4])) for p in (h.m_Colors or [])],
            "uv": [list(map(float, p[:2])) for p in (h.m_UV0 or [])],
            "tris": [[int(i) for t in sub for i in t] for sub in tris]}
    json.dump(data, open(os.path.join(OUT, n + ".json"), "w"))
    xs = list(zip(*data["v"]))
    cols = {}
    for c in data["c"]:
        k = tuple(round(x, 2) for x in c)
        cols[k] = cols.get(k, 0) + 1
    print(n, "v", len(data["v"]), "sub", [len(t) // 3 for t in data["tris"]], "uv", len(data["uv"]),
          "bounds", [(round(min(a), 2), round(max(a), 2)) for a in xs], "colors", sorted(cols.items(), key=lambda kv: -kv[1])[:6])
print("found", sorted(done))
