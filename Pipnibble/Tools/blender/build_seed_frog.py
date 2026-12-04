# Hạt kẹo ếch con (kẹo dẻo hình ếch) — theo ảnh mẫu "Option 1: Frog-shaped candy beads".
# Hai object: FrogBody (nhuộm theo màu ếch trong Unity) + FrogDetails (mắt, má, miệng, vân xoắn — giữ màu riêng).
# Thân cao ~2 đơn vị (bán kính ~1), gốc ở tâm thân. Trục: +Z lên, -Y là mặt trước.
# Chạy: blender -b -P build_seed_frog.py -- <out.fbx> [preview.png]
import bpy, bmesh, math, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "SeedFrog.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
C = bpy.context


def sphere(name, loc, scale, seg=24, ring=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=1, location=loc)
    o = C.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o


def join(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    C.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = C.active_object
    o.name = name
    return o


# ---------------------------------------------------------------- thân (khối dẻo liền)
parts = []
body = sphere("body", (0, 0, 0), (1.0, 0.86, 0.80), 32, 16)
# phình đáy: béo ở dưới như giọt kẹo ngồi
for v in body.data.vertices:
    if v.co.z < 0:
        k = 1 + 0.16 * min(1.0, -v.co.z / 0.8)
        v.co.x *= k; v.co.y *= k
parts.append(body)
for sx in (-1, 1):
    parts.append(sphere("bump", (0.43 * sx, -0.20, 0.62), (0.36, 0.33, 0.32), 20, 10))     # u mắt trên đỉnh
    parts.append(sphere("arm", (0.46 * sx, -0.74, -0.10), (0.21, 0.19, 0.27), 16, 8))      # tay ôm bụng
    parts.append(sphere("foot", (0.50 * sx, -0.55, -0.70), (0.30, 0.26, 0.15), 16, 8))     # bàn chân trước
frog = join(parts, "FrogBody")
# gộp thành một khối liền mịn (voxel remesh) rồi giảm đỉnh cho nhẹ
rm = frog.modifiers.new("remesh", "REMESH"); rm.mode = 'VOXEL'; rm.voxel_size = 0.035
bpy.ops.object.modifier_apply(modifier="remesh")
sm = frog.modifiers.new("smooth", "SMOOTH"); sm.iterations = 6; sm.factor = 0.6
bpy.ops.object.modifier_apply(modifier="smooth")
dc = frog.modifiers.new("dec", "DECIMATE"); dc.ratio = 0.08
bpy.ops.object.modifier_apply(modifier="dec")
bpy.ops.object.shade_smooth()


def surface_point(x, z, push=0.0):
    """Điểm trên mặt trước của thân tại (x, z) — bắn tia từ phía trước vào."""
    ok, loc, nrm, _ = frog.ray_cast(Vector((x, -3, z)), Vector((0, 1, 0)))
    if not ok: return Vector((x, -0.8, z)), Vector((0, -1, 0))
    return loc + nrm * push, nrm


# ---------------------------------------------------------------- chi tiết (giữ màu)
details = []
mats = {}
def mat(name, rgba):
    if name not in mats:
        m = bpy.data.materials.new(name); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = rgba
        mats[name] = m
    return mats[name]

def tag(o, m):
    o.data.materials.clear(); o.data.materials.append(m)
    details.append(o)

for sx in (-1, 1):
    # mắt: tròng đen to + chấm sáng
    p, n = surface_point(0.43 * sx, 0.66, 0.0)
    eye = sphere("eye", p + n * 0.02, (0.20, 0.11, 0.22), 16, 8)
    tag(eye, mat("Eye", (0.04, 0.03, 0.05, 1)))
    hl = sphere("hl", p + n * 0.11 + Vector((-0.06 * sx, 0, 0.08)), (0.07, 0.03, 0.07), 10, 6)
    tag(hl, mat("Highlight", (1, 1, 1, 1)))
    # má hồng
    p, n = surface_point(0.62 * sx, 0.22, 0.0)
    blush = sphere("blush", p + n * 0.01, (0.13, 0.04, 0.08), 12, 6)
    tag(blush, mat("Blush", (1.0, 0.45, 0.55, 1)))

# miệng: cung cười
pts = []
for i in range(9):
    t = i / 8
    x = -0.16 + 0.32 * t
    z = 0.33 - 0.07 * math.sin(math.pi * t)
    pts.append(surface_point(x, z, 0.015)[0])
cu = bpy.data.curves.new("smile", 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = 0.022; cu.bevel_resolution = 2
sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
for i, p in enumerate(pts): sp.points[i].co = (p.x, p.y, p.z, 1)
smile = bpy.data.objects.new("smile", cu); C.collection.objects.link(smile)
C.view_layer.objects.active = smile; smile.select_set(True)
bpy.ops.object.convert(target='MESH')
smile = C.active_object
tag(smile, mat("Mouth", (0.25, 0.06, 0.08, 1)))

# vân xoắn trên bụng (sáng hơn thân — trong Unity là vật liệu trắng mờ)
pts = []
turns = 1.7
for i in range(40):
    t = i / 39
    a = t * turns * 2 * math.pi
    r = 0.04 + 0.24 * t
    pts.append(surface_point(r * math.cos(a), -0.18 + r * math.sin(a) * 0.9, 0.012)[0])
cu = bpy.data.curves.new("swirl", 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = 0.035; cu.bevel_resolution = 2
sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
for i, p in enumerate(pts): sp.points[i].co = (p.x, p.y, p.z, 1)
swirl = bpy.data.objects.new("swirl", cu); C.collection.objects.link(swirl)
bpy.ops.object.select_all(action='DESELECT')
C.view_layer.objects.active = swirl; swirl.select_set(True)
bpy.ops.object.convert(target='MESH')
swirl = C.active_object
tag(swirl, mat("Swirl", (1, 1, 1, 1)))

det = join(details, "FrogDetails")
bpy.ops.object.shade_smooth()

body_mat = bpy.data.materials.new("Body"); body_mat.use_nodes = True
body_mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (1, 1, 1, 1)
frog.data.materials.append(body_mat)

bpy.ops.object.select_all(action='DESELECT')
frog.select_set(True); det.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, bake_space_transform=True,
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
print("exported", OUT, "body", len(frog.data.vertices), "details", len(det.data.vertices))

if PREVIEW:
    bsdf = body_mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.95, 0.12, 0.10, 1)
    bsdf.inputs["Roughness"].default_value = 0.25
    try: bsdf.inputs["Subsurface Weight"].default_value = 0.3
    except Exception: pass
    sw = mats["Swirl"].node_tree.nodes["Principled BSDF"]
    sw.inputs["Alpha"].default_value = 0.35
    mats["Swirl"].blend_method = 'BLEND' if hasattr(mats["Swirl"], "blend_method") else None
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); C.collection.objects.link(cam)
    cam.location = (0.0, -5.2, 1.2); cam.rotation_euler = (math.radians(80), 0, 0)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), math.radians(-25), math.radians(-20)); C.collection.objects.link(sun)
    sc = C.scene; sc.camera = cam
    w = bpy.data.worlds.new("w"); w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.95, 0.9, 0.82, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sc.world = w
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = sc.render.resolution_y = 600
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)
