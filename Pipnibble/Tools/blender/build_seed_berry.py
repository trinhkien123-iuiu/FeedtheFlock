# Hạt "quả mọng xoắn múi" (Option 6: Spiral candy berry): quả tròn hơi dẹt, múi xoắn, đài lá + cuống trên đỉnh.
# Hai object: BerryBody (nhuộm màu ếch) + BerryCap (đài lá + cuống; cũng nhuộm nhưng vật liệu tối hơn một tông).
# Bán kính thân ~1, +Z lên. Chạy: blender -b -P build_seed_berry.py -- <out.fbx> [preview.png]
import bpy, bmesh, math, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "SeedBerry.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None

RIBS = 7          # số múi
TWIST = 2.2       # độ xoắn (radian từ đáy lên đỉnh)
GROOVE = 0.16     # độ sâu rãnh giữa các múi
SQUASH = 0.86     # dẹt theo chiều cao

bpy.ops.wm.read_factory_settings(use_empty=True)
C = bpy.context

# ---------------------------------------------------------------- thân
bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=20, radius=1)
body = C.active_object; body.name = "BerryBody"
for v in body.data.vertices:
    x, y, z = v.co
    phi = math.atan2(y, x)
    h = z  # -1..1
    rib = 0.5 - 0.5 * math.cos(RIBS * (phi + TWIST * (h + 1) * 0.5))   # 0 ở giữa múi, 1 ở rãnh
    rib = rib ** 1.6                                                      # rãnh hẹp, múi tròn đầy
    pole = 1 - abs(h) ** 4                                                # rãnh mờ dần ở hai cực
    r = 1 - GROOVE * rib * pole
    # lõm nhẹ ở đỉnh (chỗ cuống) và đáy
    dip = 0.10 * math.exp(-((1 - abs(h)) / 0.08) ** 2)
    v.co = Vector((x * r, y * r, z * SQUASH * r)) - Vector((0, 0, math.copysign(dip, h)))
bpy.ops.object.shade_smooth()

# ---------------------------------------------------------------- đài lá + cuống
top = SQUASH - 0.10
caps = []
for k in range(5):
    a = k * 2 * math.pi / 5
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=1)
    leaf = C.active_object
    leaf.scale = (0.30, 0.12, 0.05)
    leaf.rotation_euler = (0, math.radians(-14), a)   # cụp nhẹ ôm lấy đỉnh quả
    leaf.location = (0.20 * math.cos(a), 0.20 * math.sin(a), top + 0.03)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    caps.append(leaf)
bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.07, depth=0.32, location=(0, 0, top + 0.16))
stem = C.active_object
for v in stem.data.vertices:   # cuống cong nhẹ
    t = (v.co.z + 0.16) / 0.32
    v.co.x += 0.07 * t * t
caps.append(stem)
bpy.ops.object.select_all(action='DESELECT')
for o in caps: o.select_set(True)
C.view_layer.objects.active = caps[0]
bpy.ops.object.join()
cap = C.active_object; cap.name = "BerryCap"
bpy.ops.object.shade_smooth()

mb = bpy.data.materials.new("Body"); mb.use_nodes = True
mc = bpy.data.materials.new("Cap"); mc.use_nodes = True
body.data.materials.append(mb); cap.data.materials.append(mc)

bpy.ops.object.select_all(action='DESELECT')
body.select_set(True); cap.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, bake_space_transform=True,
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
print("exported", OUT, "body", len(body.data.vertices), "cap", len(cap.data.vertices))

if PREVIEW:
    for m, c in ((mb, (1.0, 0.55, 0.08, 1)), (mc, (0.75, 0.38, 0.05, 1))):
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = c; b.inputs["Roughness"].default_value = 0.3
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); C.collection.objects.link(cam)
    cam.location = (0, -4.6, 2.2); cam.rotation_euler = (math.radians(66), 0, 0)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(45), math.radians(-25), math.radians(-20)); C.collection.objects.link(sun)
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
