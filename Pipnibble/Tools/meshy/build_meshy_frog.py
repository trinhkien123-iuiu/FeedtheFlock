"""
Ếch Meshy → Frog.fbx cho game (giữ tên bộ phận mà prefab Frog đọc).
Chạy: blender --background --factory-startup --python Tools/meshy/build_meshy_frog.py -- <meshy.fbx> <tint.png> <out.fbx> [<render_dir>]

- Body: lưới Meshy (≈20k tam giác, giữ UV + texture tô màu: alpha = vùng tô màu ếch).
- Gape: bản sao Body với miệng giãn to (dáng há khi ăn).
- EyeLid_L/R + SleepLine_L/R: mí mắt (khớp mặt cầu của mắt) và đường mí khi ngủ.
- MouthPoint: điểm hạt bay vào miệng.
Quy ước: mặt trước -Y, lên +Z, đáy z = 0, cao HEIGHT.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, TINT, OUT = argv[0], argv[1], argv[2]
RENDER_DIR = argv[3] if len(argv) > 3 else None
HEIGHT = 0.96

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
mesh_obj = next(o for o in bpy.data.objects if o.type == "MESH")
# đưa hết biến đổi vào lưới, bỏ các Empty cha
mw = mesh_obj.matrix_world.copy()
mesh_obj.parent = None
mesh_obj.data.transform(mw)
mesh_obj.matrix_world = Matrix.Identity(4)
for o in list(bpy.data.objects):
    if o is not mesh_obj:
        bpy.data.objects.remove(o)
me = mesh_obj.data
co = np.array([v.co[:] for v in me.vertices])
mn, mx = co.min(0), co.max(0)
s = HEIGHT / (mx[2] - mn[2])
offset = Vector((-(mn[0] + mx[0]) / 2, -(mn[1] + mx[1]) / 2, -mn[2]))
me.transform(Matrix.Scale(s, 4) @ Matrix.Translation(offset))
mesh_obj.name = "Body"
me.name = "Body"


def material(name, rgb):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1)
    return m


M_GREEN = material("FrogGreen", (0.5, 0.85, 0.3))
M_LID = material("FrogLid", (0.5, 0.85, 0.3))
M_PUPIL = material("Pupil", (0.05, 0.05, 0.05))
me.materials.clear()
me.materials.append(M_GREEN)
for p in me.polygons:
    p.use_smooth = True

# ------------------------------------------------------------------ đọc texture tại UV từng đỉnh để tìm mắt / miệng
img = bpy.data.images.load(TINT)
W, Hh = img.size
pix = np.empty(W * Hh * 4, dtype=np.float32)
img.pixels.foreach_get(pix)
pix = pix.reshape(Hh, W, 4)
uv = me.uv_layers.active.data
vert_rgba = np.zeros((len(me.vertices), 4))
counts = np.zeros(len(me.vertices))
for loop in me.loops:
    u, v = uv[loop.index].uv
    x = min(W - 1, max(0, int(u % 1.0 * W)))
    y = min(Hh - 1, max(0, int(v % 1.0 * Hh)))
    vert_rgba[loop.vertex_index] += pix[y, x]
    counts[loop.vertex_index] += 1
vert_rgba /= np.maximum(counts, 1)[:, None]
r, g, b, a = vert_rgba.T
pos = np.array([v.co[:] for v in me.vertices])
keep = a < 0.5
white = keep & (r > 0.8) & (g > 0.8) & (b > 0.8)
black = keep & (np.maximum(np.maximum(r, g), b) < 0.25)
pink = keep & (r > 0.6) & (g < 0.6) & (b < 0.65) & ~white
eye_mask = white | black
W_MODEL = pos[:, 0].max() - pos[:, 0].min()
print("verts", len(pos), "eye", eye_mask.sum(), "pink", pink.sum())


def fit_sphere(p):
    A = np.c_[2 * p, np.ones(len(p))]
    f = (p ** 2).sum(1)
    c, *_ = np.linalg.lstsq(A, f, rcond=None)
    center = c[:3]
    radius = math.sqrt(max(1e-9, c[3] + (center ** 2).sum()))
    return Vector(center), radius


parts = []
fits = {}
for sx, side in ((1, "L"), (-1, "R")):
    m = eye_mask & (pos[:, 0] * sx > 0.04) & (pos[:, 1] < 0) & (pos[:, 2] > HEIGHT * 0.5)
    fits[side] = fit_sphere(pos[m])
    print("eye fit", side, tuple(round(x, 3) for x in fits[side][0]), round(fits[side][1], 3), m.sum())
ok = {k: 0.08 < r < 0.25 for k, (c, r) in fits.items()}
# model đối xứng: mắt nào khớp hỏng thì lấy mắt kia lật qua
for side, other in (("L", "R"), ("R", "L")):
    if not ok[side] and ok[other]:
        c, r = fits[other]
        fits[side] = (Vector((-c.x, c.y, c.z)), r)
for sx, side in ((1, "L"), (-1, "R")):
    c, rad = fits[side]
    print("eye", side, tuple(round(x, 3) for x in c), round(rad, 3))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=rad * 1.07, location=c)
    lid = bpy.context.active_object
    lid.name = f"EyeLid_{side}"
    lid.data.name = lid.name
    lid.data.materials.append(M_LID)
    for p in lid.data.polygons:
        p.use_smooth = True
    parts.append(lid)
    # đường mí nhắm: cung tối hơi dưới tâm mắt, bám mặt mí
    curve = bpy.data.curves.new(f"SleepLine_{side}", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = rad * 0.07
    curve.bevel_resolution = 2
    spl = curve.splines.new("POLY")
    pts = []
    for k in range(15):
        t = -1 + 2 * k / 14
        phi = math.radians(55) * t
        d = Vector((math.sin(phi), -math.cos(phi), -0.12 - 0.22 * (1 - t * t))).normalized()
        pts.append(c + d * rad * 1.05)
    spl.points.add(len(pts) - 1)
    for k, p in enumerate(pts):
        spl.points[k].co = (*p, 1)
    line = bpy.data.objects.new(f"SleepLine_{side}", curve)
    bpy.context.collection.objects.link(line)
    line.data.materials.append(M_PUPIL)
    bpy.ops.object.select_all(action="DESELECT")
    line.select_set(True)
    bpy.context.view_layer.objects.active = line
    bpy.ops.object.convert(target="MESH")
    line = bpy.context.view_layer.objects.active
    line.name = f"SleepLine_{side}"
    parts.append(line)

# ------------------------------------------------------------------ miệng: vùng hồng giữa mặt (má ở hai bên, loại ra)
mouth_m = pink & (np.abs(pos[:, 0]) < W_MODEL * 0.16) & (pos[:, 1] < 0)
mc = Vector(pos[mouth_m].mean(0)) if mouth_m.any() else Vector((0, -0.4, 0.45))
front_y = pos[mouth_m][:, 1].min() if mouth_m.any() else mc.y
mouth_w = (pos[mouth_m][:, 0].max() - pos[mouth_m][:, 0].min()) if mouth_m.any() else 0.2
print("mouth center", tuple(round(x, 3) for x in mc), "width", round(mouth_w, 3), "n", int(mouth_m.sum()))

# ------------------------------------------------------------------ Gape: há to — khoét lỗ miệng, dựng hốc miệng sâu có lưỡi ở đáy
import bmesh

M_INSIDE = material("MouthInside", (0.45, 0.05, 0.09))
M_TONGUE = material("Tongue", (1.0, 0.45, 0.5))
gape = mesh_obj.copy()
gape.data = mesh_obj.data.copy()
gape.name = "Gape"
gape.data.name = "Gape"
bpy.context.collection.objects.link(gape)
gape.data.materials.append(M_INSIDE)
gape.data.materials.append(M_TONGUE)
A_W = mouth_w * 0.78         # nửa bề rộng lỗ miệng (miệng há chiếm ~ nửa mặt như video mẫu)
A_H = mouth_w * 0.44         # nửa chiều cao
CZ = mc.z - A_H * 0.15


def in_hole(p):
    dx = (p.x - mc.x) / A_W
    dz = (p.z - CZ) / A_H
    # chữ D úp: mép trên gần phẳng, mép dưới tròn sâu
    return dx * dx + (abs(dz) ** (5 if dz > 0 else 2)) < 1.0


from mathutils.bvhtree import BVHTree
BODY_BVH = BVHTree.FromObject(mesh_obj, bpy.context.evaluated_depsgraph_get())


def d_shape(theta, scale=1.0):
    """Viền miệng chữ D úp (x, z): mép trên gần phẳng, mép dưới tròn sâu."""
    c, s_ = math.cos(theta), math.sin(theta)
    zz = (abs(s_) ** (2 / 5) if s_ > 0 else -abs(s_)) * A_H * scale
    return mc.x + A_W * scale * c, CZ + zz


def face_hit(x, z):
    hit = BODY_BVH.ray_cast(Vector((x, mc.y - 1.5, z)), Vector((0, 1, 0)), 4.0)
    return (hit[0], hit[1]) if hit[0] is not None else (Vector((x, mc.y, z)), Vector((0, -1, 0)))


N_RIM = 120
rim = []
for i in range(N_RIM):
    p_, n_ = face_hit(*d_shape(2 * math.pi * i / N_RIM))
    rim.append(p_.copy())
cen = sum(rim, Vector()) / N_RIM
loop_co = rim


def in_hole(p, scale):
    dx = (p.x - mc.x) / (A_W * scale)
    dz = (p.z - CZ) / (A_H * scale)
    return dx * dx + (abs(dz) ** (5 if dz > 0 else 2)) < 1.0


# khoét mặt (nhỏ hơn viền chút — ống môi che mép khoét)
bm = bmesh.new()
bm.from_mesh(gape.data)
bm.normal_update()
kill = []
for f in bm.faces:
    c_ = f.calc_center_median()
    if not in_hole(c_, 1.04):
        continue
    front = face_hit(c_.x, c_.z)[0]
    if c_.y < front.y + 0.07:          # chỉ lớp mặt trước (không đụng gáy)
        kill.append(f)
kill_verts = {v for f in kill for v in f.verts}
bmesh.ops.delete(bm, geom=kill, context="FACES")
dense = []
for i in range(720):
    p_, _ = face_hit(*d_shape(2 * math.pi * i / 720))
    dense.append(p_.copy())
snapped = 0
for v in bm.verts:
    if v not in kill_verts or not v.is_boundary:
        continue
    best = min(dense, key=lambda q: (q.x - v.co.x) ** 2 + (q.z - v.co.z) ** 2)
    v.co = best
    snapped += 1
# đỉnh mép kéo trùng nhau → gộp cho lưới gọn
bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=0.0015)
bm.to_mesh(gape.data)
print("GAPE snapped", snapped)
bm.free()

# hốc miệng: các vòng thu nhỏ dần và lùi sâu vào trong đầu, đáy kín
DEPTH = mouth_w * 0.75
K = 12
bm = bmesh.new()
rings = [[bm.verts.new(p) for p in rim]]
for k in range(1, K + 1):
    t = k / K
    sc = 1 - 0.72 * t ** 1.3
    ring = []
    for p in rim:
        q = cen + (p - cen) * sc
        q.y = cen.y + DEPTH * math.sin(t * math.pi / 2) + (p.y - cen.y) * sc
        q.z -= A_H * 0.25 * t
        ring.append(bm.verts.new(q))
    rings.append(ring)
for k in range(K):
    r0, r1 = rings[k], rings[k + 1]
    for i in range(N_RIM):
        bm.faces.new((r0[i], r0[(i + 1) % N_RIM], r1[(i + 1) % N_RIM], r1[i]))
cap = bm.verts.new(cen + Vector((0, DEPTH * 1.05, -A_H * 0.25)))
for i in range(N_RIM):
    bm.faces.new((rings[-1][i], rings[-1][(i + 1) % N_RIM], cap))
bm.normal_update()
# pháp tuyến phải hướng ra phía người xem (lòng hốc): đáy hốc nhìn về -Y
if sum(f.normal.y for f in bm.faces) > 0:
    for f in bm.faces:
        f.normal_flip()
cav_me = bpy.data.meshes.new("Cavity")
bm.to_mesh(cav_me)
bm.free()
cavity = bpy.data.objects.new("Cavity", cav_me)
bpy.context.collection.objects.link(cavity)
cav_me.materials.append(M_INSIDE)
for f in cav_me.polygons:
    f.use_smooth = True
print("GAPE hole faces", len(kill), "rim", N_RIM)

gape_extra = [cavity]
# lưỡi nằm ở đáy hốc miệng
bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1.0,
                                     location=cen + Vector((0, DEPTH * 0.35, -A_H * 0.55)))
gt = bpy.context.active_object
gt.scale = (A_W * 0.62, DEPTH * 0.45, A_H * 0.32)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
gt.data.materials.append(M_TONGUE)
gape_extra.append(gt)
# viền môi đỏ chạy quanh mép lỗ
curve = bpy.data.curves.new("Lip", "CURVE")
curve.dimensions = "3D"
curve.bevel_depth = mouth_w * 0.045
curve.bevel_resolution = 5
spl = curve.splines.new("POLY")
spl.points.add(N_RIM - 1)
for i, c_ in enumerate(loop_co):
    spl.points[i].co = (*(c_ + (c_ - cen).normalized() * 0.002), 1)
spl.use_cyclic_u = True
lip = bpy.data.objects.new("Lip", curve)
bpy.context.collection.objects.link(lip)
lip.data.materials.append(M_TONGUE)
bpy.ops.object.select_all(action="DESELECT")
lip.select_set(True)
bpy.context.view_layer.objects.active = lip
bpy.ops.object.convert(target="MESH")
gape_extra.append(bpy.context.view_layer.objects.active)
for o in gape_extra:
    for p_ in o.data.polygons:
        p_.use_smooth = True
bpy.ops.object.select_all(action="DESELECT")
for o in gape_extra + [gape]:
    o.select_set(True)
bpy.context.view_layer.objects.active = gape
bpy.ops.object.join()
gape = bpy.context.view_layer.objects.active
gape.name = "Gape"
parts.append(gape)

mp = bpy.data.objects.new("MouthPoint", None)
bpy.context.collection.objects.link(mp)
mp.location = cen + Vector((0, DEPTH * 0.3, 0))
parts.append(mp)

# ------------------------------------------------------------------ LƯỠI (Meshy, tuỳ chọn: biến môi trường FROG_TONGUE = đường dẫn fbx)
# Gốc lưỡi đặt ở MouthPoint, dài theo -Y (ra trước mặt), rãnh hướng lên; Unity kéo dài theo trục Z cục bộ khi phóng lưỡi.
TONGUE = os.environ.get("FROG_TONGUE")
if TONGUE:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=TONGUE)
    new = [o for o in bpy.data.objects if o not in before]
    tmesh = next(o for o in new if o.type == "MESH")
    tw = tmesh.matrix_world.copy()
    tmesh.parent = None
    tmesh.data.transform(tw)
    tmesh.matrix_world = Matrix.Identity(4)
    for o in new:
        if o is not tmesh:
            bpy.data.objects.remove(o)
    tco = np.array([v.co[:] for v in tmesh.data.vertices])
    axis = int(np.argmax(tco.max(0) - tco.min(0)))            # trục dài nhất = chiều dài lưỡi
    lo, hi = tco[:, axis].min(), tco[:, axis].max()
    span = hi - lo
    others = [i for i in range(3) if i != axis]

    def width_near(x0):
        m = np.abs(tco[:, axis] - x0) < span * 0.12
        return (tco[m][:, others].max(0) - tco[m][:, others].min(0)).max()

    root_end = lo if width_near(lo) < width_near(hi) else hi   # gốc = đầu mảnh, đầu lưỡi tròn to ở xa
    sign = 1.0 if root_end == lo else -1.0
    # đưa về: gốc ở 0, chiều dài theo -Y
    M = Matrix.Identity(4)
    if axis == 0:
        M = Matrix.Rotation(math.radians(-90 * sign), 4, "Z")   # +X → -Y (hoặc -X → -Y)
    elif axis == 1:
        M = Matrix.Identity(4) if sign < 0 else Matrix.Rotation(math.pi, 4, "Z")
    origin = Vector((0, 0, 0))
    origin[axis] = root_end
    mids = (tco.max(0) + tco.min(0)) / 2
    for i in others:
        origin[i] = mids[i]
    tmesh.data.transform(M @ Matrix.Translation(-origin))
    tco2 = np.array([v.co[:] for v in tmesh.data.vertices])
    width = (tco2[:, 0].max() - tco2[:, 0].min())
    tmesh.data.transform(Matrix.Scale(0.16 / width, 4))        # bề ngang đầu lưỡi ≈ 0,16 (miệng ≈ 0,35)
    tmesh.location = mp.location
    tmesh.name = "Tongue"
    tmesh.data.name = "Tongue"
    tmesh.data.materials.clear()
    tmesh.data.materials.append(M_TONGUE)
    for p in tmesh.data.polygons:
        p.use_smooth = True
    parts.append(tmesh)
    tco3 = np.array([v.co[:] for v in tmesh.data.vertices])
    print("TONGUE len", round(-tco3[:, 1].min(), 3), "width", round(tco3[:, 0].max() - tco3[:, 0].min(), 3), "upz", round(tco3[:, 2].max(), 3), round(tco3[:, 2].min(), 3))

root = bpy.data.objects.new("Frog", None)
bpy.context.collection.objects.link(root)
for o in [mesh_obj] + parts:
    o.parent = root

tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons) if o.type == "MESH" else 0
print("TRIS", {o.name: tri(o) for o in bpy.data.objects if o.type == "MESH"})

# ------------------------------------------------------------------ render kiểm tra (texture gốc lên thân)
if RENDER_DIR:
    os.makedirs(RENDER_DIR, exist_ok=True)
    preview = bpy.data.materials.new("Preview")
    preview.use_nodes = True
    nt = preview.node_tree
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(os.path.dirname(SRC), "textures", "conversion_material_0_map.png"))
    nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    nt.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.35
    lidm = bpy.data.materials.new("LidPreview")
    lidm.use_nodes = True
    lidm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.35, 0.75, 0.2, 1)
    for o in (mesh_obj, gape):
        o.data.materials[0] = preview
    for o in parts:
        if o.name.startswith("EyeLid_"):
            o.data.materials[0] = lidm
    scene = bpy.context.scene
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
    scene.render.resolution_x = scene.render.resolution_y = 400
    w = bpy.data.worlds.new("W")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.8, 0.85, 1)
    scene.world = w
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 1.3
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    bpy.context.collection.objects.link(sun)
    c0 = Vector((0, 0, HEIGHT / 2))

    def shoot(name, off, show):
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o.name not in show and not any(o.name.startswith(x) for x in show)
        cam.location = c0 + off
        cam.rotation_euler = (c0 - cam.location).normalized().to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, name + ".png")
        bpy.ops.render.render(write_still=True)

    shoot("1_front", Vector((0, -3, 0)), ["Body"])
    shoot("2_sleep", Vector((0, -3, 0)), ["Body", "EyeLid_", "SleepLine_"])
    shoot("3_gape", Vector((0, -3, 0)), ["Gape"])
    shoot("4_gape34", Vector((1.9, -2.4, 0.9)), ["Gape"])
    shoot("5_sleep34", Vector((1.9, -2.4, 0.9)), ["Body", "EyeLid_", "SleepLine_"])
    shoot("6_tongue34", Vector((1.9, -2.4, 0.9)), ["Gape", "Tongue"])
    shoot("7_tongueSide", Vector((3, 0, 0)), ["Gape", "Tongue"])
    for o in (mesh_obj, gape):
        o.data.materials[0] = M_GREEN
    for o in parts:
        if o.name.startswith("EyeLid_"):
            o.data.materials[0] = M_LID
    for o in (cam, sun):
        bpy.data.objects.remove(o)
    for o in bpy.data.objects:
        o.hide_render = False

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"},
                         mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False)
print("FROG_OK", OUT)
