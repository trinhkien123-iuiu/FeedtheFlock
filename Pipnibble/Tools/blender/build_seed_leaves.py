# Dựng vỏ lá ôm quanh hạt (hạt sen bọc lá). Lõi = CandySphere bán kính 1 (trong Unity nhân scale).
# Chạy: blender -b -P build_seed_leaves.py -- <out.fbx> [preview.png]
import bpy, bmesh, math, sys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "SeedLeaves.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)

def petal(bm, az, width_deg, th0, th1, r0, flare, cup, nu=6, nv=7):
    """Một cánh lá cong ôm mặt cầu. az: góc phương vị tâm cánh; th: góc cực (0 = đáy, 180 = đỉnh)."""
    rows = []
    for j in range(nv + 1):
        v = j / nv
        th = math.radians(th0 + (th1 - th0) * v)
        # bề ngang: hẹp ở gốc, phình giữa, nhọn ở ngọn
        # lá bầu tròn: rộng nhất ở ~55% chiều cao, ngọn tròn hơi nhọn (không gai)
        e = (v - 0.42) / 0.6
        w = max(0.0, 1 - e * e) ** 0.5
        w = max(w, 0.22 * (1 - v) + 0.06)
        r = r0 * (1 + flare * v * v)
        row = []
        for i in range(nu + 1):
            u = (i / nu) * 2 - 1
            ph = math.radians(az) + u * math.radians(width_deg) * 0.5 * w
            rr = r * (1 - cup * (1 - u * u) * 0.0) + 0.035 * (1 - abs(u)) * math.sin(math.pi * v)  # gân giữa hơi gồ
            # mép lá vểnh ra ngoài ở ngọn
            rr += 0.06 * abs(u) ** 2 * v
            x = rr * math.sin(th) * math.cos(ph)
            y = rr * math.sin(th) * math.sin(ph)
            z = -rr * math.cos(th)
            row.append(bm.verts.new((x, y, z)))
        rows.append(row)
    for j in range(nv):
        for i in range(nu):
            bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))

mesh = bpy.data.meshes.new("SeedLeaves")
bm = bmesh.new()
N = 5
for k in range(N):  # lớp ngoài: ôm cao
    petal(bm, k * 360 / N, 120, 6, 116, 1.07, 0.16, 0.0)
for k in range(N):  # lớp trong lệch nửa cánh, thấp hơn
    petal(bm, k * 360 / N + 36, 108, 3, 104, 1.035, 0.09, 0.0)
bm.normal_update()
bm.to_mesh(mesh)
bm.free()
obj = bpy.data.objects.new("SeedLeaves", mesh)
bpy.context.collection.objects.link(obj)
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
sol = obj.modifiers.new("thick", "SOLIDIFY"); sol.thickness = 0.05; sol.offset = 1.0
bpy.ops.object.modifier_apply(modifier="thick")
for p in mesh.polygons: p.use_smooth = True
# màu theo chiều cao (gốc đậm, ngọn sáng) — Unity đọc vertex color
col = mesh.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
for poly in mesh.polygons:
    for li in poly.loop_indices:
        z = mesh.vertices[mesh.loops[li].vertex_index].co.z
        t = max(0.0, min(1.0, (z + 1.05) / 1.7))
        c0, c1 = (0.10, 0.36, 0.06), (0.45, 0.76, 0.20)
        col.data[li].color = (*[a + (b - a) * t for a, b in zip(c0, c1)], 1.0)

bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, bake_space_transform=True,
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB')
print("exported", OUT, len(mesh.vertices), "verts", len(mesh.polygons), "faces")

if PREVIEW:
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1.0, segments=32, ring_count=16)
    core = bpy.context.active_object
    bpy.ops.object.shade_smooth()
    m = bpy.data.materials.new("core"); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.9, 0.12, 0.1, 1)
    core.data.materials.append(m)
    lm = bpy.data.materials.new("leaf"); lm.use_nodes = True
    nt = lm.node_tree; bsdf = nt.nodes["Principled BSDF"]
    attr = nt.nodes.new("ShaderNodeVertexColor"); attr.layer_name = "Col"
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    obj.data.materials.append(lm)
    cam_data = bpy.data.cameras.new("cam"); cam = bpy.data.objects.new("cam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (0, -4.2, 2.6); cam.rotation_euler = (math.radians(60), 0, 0)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 4
    sun.rotation_euler = (math.radians(40), math.radians(20), math.radians(30))
    bpy.context.collection.objects.link(sun)
    sc = bpy.context.scene; sc.camera = cam
    world = bpy.data.worlds.new("w"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.95, 0.9, 0.82, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.5
    sc.world = world
    try: sc.render.engine = 'BLENDER_EEVEE'
    except Exception: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = sc.render.resolution_y = 600
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)
