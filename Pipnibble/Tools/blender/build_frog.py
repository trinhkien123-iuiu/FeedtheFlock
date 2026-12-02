"""
Dựng model con ẾCH TRÒN theo bảng tham khảo 6 góc nhìn.
Chạy:  blender --background --factory-startup --python Tools/blender/build_frog.py -- <out_fbx> [<render_dir>]

Quy ước (Blender): mặt trước nhìn về -Y, lên là +Z; thân đường kính ~1 đơn vị, đáy chạm z = 0.
Các bộ phận là object riêng (tên cố định) để Unity bật/tắt hoặc diễn hoạt bằng code:
  Body (2 material: FrogGreen / FrogBelly), Eye_L/R (EyeWhite), Pupil_L/R (Pupil), Shine_L/R (EyeWhite),
  EyeLid_L/R (FrogGreen, ẩn khi thức — hiện khi ngủ), Mouth (Mouth), Cheek_L/R (Blush, ẩn mặc định),
  Arm_L/R, Foot_L/R, Tail (FrogGreen), Gape (dáng há to khi ăn: FrogGreen / MouthInside / Tongue), MouthPoint (Empty, điểm hạt bay vào).
"""
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_FBX = argv[0] if argv else os.path.abspath("Frog.fbx")
RENDER_DIR = argv[1] if len(argv) > 1 else None

# ------------------------------------------------------------------ dọn scene
bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, rgb, rough=0.6):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1.0)
    return m


def srgb(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)


M_GREEN = mat("FrogGreen", srgb("#6cc43a"))
M_BELLY = mat("FrogBelly", srgb("#f3e6c4"))
M_WHITE = mat("EyeWhite", srgb("#ffffff"), 0.3)
M_PUPIL = mat("Pupil", srgb("#2a2a2a"), 0.2)
M_MOUTH = mat("Mouth", srgb("#3f6b2a"))
M_BLUSH = mat("Blush", srgb("#f19a8a"))
M_TONGUE = mat("Tongue", srgb("#e8707e"), 0.4)


def smooth(obj, level=2):
    for p in obj.data.polygons:
        p.use_smooth = True
    if level:
        mod = obj.modifiers.new("Subsurf", "SUBSURF")
        mod.levels = level
        mod.render_levels = level


def uv_sphere(name, r, loc, scale=(1, 1, 1), seg=32, ring=16, material=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=r, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    if material:
        o.data.materials.append(material)
    return o


def apply_all(o):
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.select_set(False)


# ------------------------------------------------------------------ THÂN: tròn, phình dưới, đáy phẳng nhẹ
R = 0.5
body = uv_sphere("Body", R, (0, 0, R), seg=48, ring=24)
body.data.materials.append(M_GREEN)
body.data.materials.append(M_BELLY)
bm = bmesh.new()
bm.from_mesh(body.data)
for v in bm.verts:
    z = v.co.z            # -R..R (tâm ở gốc object)
    t = z / R
    # phình ở dưới, thu nhỏ ở trên (dáng giọt nước béo), đáy hơi bẹt
    k = 1.03 - 0.08 * max(0.0, t)
    v.co.x *= k
    v.co.y *= k * 0.95
    if t < -0.7:
        v.co.z = -R * (0.7 + (abs(t) - 0.7) * 0.45)
    v.co.z *= 0.94
bm.to_mesh(body.data)
bm.free()
smooth(body, 3)
apply_all(body)
# bụng kem gán SAU khi làm mịn lưới (mặt nhỏ → viền bầu dục trơn, không răng cưa): mặt trước nửa dưới + đáy
bm = bmesh.new()
bm.from_mesh(body.data)
zc = sum(v.co.z for v in bm.verts) / len(bm.verts)
zmin = min(v.co.z for v in bm.verts)
for f in bm.faces:
    c = f.calc_center_median()
    front = c.y < -0.1 and ((c.x / 0.32) ** 2 + ((c.z - zc + 0.07) / 0.29) ** 2) < 1.0
    bottom = c.z < zmin + 0.025
    f.material_index = 1 if (front or bottom) else 0
bm.to_mesh(body.data)
bm.free()
BOTTOM = body.location.z + zmin

TOP = body.location.z + max(v.co.z for v in body.data.vertices)
FRONT_Y = min(v.co.y for v in body.data.vertices)


def on_surface(x, z, inset=0.0):
    """Điểm trên mặt trước thân tại (x, z) — dò bằng tia từ trước ra sau."""
    best = None
    for v in body.data.vertices:
        p = body.matrix_world @ v.co
        if abs(p.x - x) < 0.04 and abs(p.z - z) < 0.04:
            if best is None or p.y < best.y:
                best = p
    if best is None:
        best = Vector((x, FRONT_Y, z))
    return Vector((best.x, best.y + inset, best.z))


# ------------------------------------------------------------------ MẮT: 2 gò lồi trên đỉnh + lòng trắng + con ngươi + chấm sáng
parts = []
for side, sx in (("L", 1), ("R", -1)):
    ex, ey, ez = 0.2 * sx, -0.16, TOP - 0.06
    mound = uv_sphere(f"EyeMound_{side}", 0.17, (ex, ey + 0.03, ez), material=M_GREEN)
    smooth(mound, 1)
    white = uv_sphere(f"Eye_{side}", 0.135, (ex, ey - 0.04, ez + 0.01), scale=(1, 0.85, 1), material=M_WHITE)
    smooth(white, 1)
    pupil = uv_sphere(f"Pupil_{side}", 0.088, (ex - 0.012 * sx, ey - 0.15, ez - 0.005), scale=(1, 0.45, 1.12), material=M_PUPIL)
    smooth(pupil, 1)
    shine = uv_sphere(f"Shine_{side}", 0.03, (ex + 0.025 * sx, ey - 0.185, ez + 0.035), scale=(1, 0.5, 1), material=M_WHITE)
    shine2 = uv_sphere(f"Shine2_{side}", 0.014, (ex - 0.035 * sx, ey - 0.185, ez - 0.035), scale=(1, 0.5, 1), material=M_WHITE)
    parts.append(shine2)
    # mí mắt nhắm (ngủ): nửa quả cầu xanh úp lên mắt, có đường mí cong
    lid = uv_sphere(f"EyeLid_{side}", 0.142, (ex, ey - 0.045, ez + 0.01), scale=(1.02, 0.9, 1.02), material=M_GREEN)
    smooth(lid, 1)
    lid.hide_render = False
    parts += [mound, white, pupil, shine, lid]
    # đường mí nhắm "︶" tối màu vẽ trên mặt trước mí (hiện cùng mí khi ngủ; con ngươi + chấm sáng ẩn đi)
    lc = Vector((ex, ey - 0.045, ez + 0.01))
    lr = (0.142 * 1.02, 0.142 * 0.9, 0.142 * 1.02)
    sl_curve = bpy.data.curves.new(f"SleepLineCurve_{side}", "CURVE")
    sl_curve.dimensions = "3D"
    sl_curve.bevel_depth = 0.011
    sl_curve.bevel_resolution = 3
    sl_spl = sl_curve.splines.new("BEZIER")
    sl_spl.bezier_points.add(2)
    for bp, (dx, dz) in zip(sl_spl.bezier_points, [(-0.085, 0.0), (0.0, -0.038), (0.085, 0.0)]):
        k = max(0.0, 1.0 - (dx / lr[0]) ** 2 - (dz / lr[2]) ** 2)
        bp.co = Vector((lc.x + dx, lc.y - lr[1] * math.sqrt(k) - 0.008, lc.z + dz))
        bp.handle_left_type = bp.handle_right_type = "AUTO"
    sl = bpy.data.objects.new(f"SleepLine_{side}", sl_curve)
    bpy.context.collection.objects.link(sl)
    sl.data.materials.append(M_PUPIL)
    bpy.context.view_layer.objects.active = sl
    sl.select_set(True)
    bpy.ops.object.convert(target="MESH")
    sl.select_set(False)
    parts.append(sl)

# ------------------------------------------------------------------ MIỆNG: đường cười mảnh
curve = bpy.data.curves.new("MouthCurve", "CURVE")
curve.dimensions = "3D"
curve.bevel_depth = 0.008
curve.bevel_resolution = 3
spl = curve.splines.new("BEZIER")
spl.bezier_points.add(2)
mz = TOP - 0.3
pts = [(-0.075, mz + 0.012), (0.0, mz - 0.022), (0.075, mz + 0.012)]
for bp, (x, z) in zip(spl.bezier_points, pts):
    p = on_surface(x, z, -0.004)
    bp.co = p
    bp.handle_left_type = bp.handle_right_type = "AUTO"
mouth = bpy.data.objects.new("Mouth", curve)
bpy.context.collection.objects.link(mouth)
mouth.data.materials.append(M_MOUTH)
bpy.context.view_layer.objects.active = mouth
mouth.select_set(True)
bpy.ops.object.convert(target="MESH")
mouth.select_set(False)
parts.append(mouth)

M_MOUTH_IN = mat("MouthInside", srgb("#8a2f3c"), 0.5)

# ------------------------------------------------------------------ MÁ HỒNG (hiện khi ăn)
for side, sx in (("L", 1), ("R", -1)):
    p = on_surface(0.22 * sx, mz + 0.02, -0.002)
    ck = uv_sphere(f"Cheek_{side}", 0.07, p, scale=(1.1, 0.25, 0.75), material=M_BLUSH)
    parts.append(ck)

# ------------------------------------------------------------------ TAY, CHÂN, ĐUÔI
# Tay và chân là miếng bẹt bo tròn có rãnh (theo ảnh mẫu), ốp sát thân bằng pad(): tay hai bên bụng, chân sát đáy lùi về sau một chút.
# Mỗi miếng dựng từ đường viền + các nếp lõm bằng flat_shell(); đổi hình dạng thì sửa ARM_* / FOOT_* và FOOT_DIR bên dưới.
body_bvh = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
BODY_C = Vector((0, 0, R * 0.94))


def surface(direction):
    """Điểm + pháp tuyến trên mặt thân theo hướng từ tâm (toạ độ thế giới)."""
    d = direction.normalized()
    origin = body.matrix_world.inverted() @ (BODY_C + d * 3.0)
    target = body.matrix_world.inverted() @ BODY_C
    hit, normal, _, _ = body_bvh.ray_cast(origin, (target - origin).normalized())
    return body.matrix_world @ hit, (body.matrix_world.to_3x3() @ normal).normalized()


def pad(name, direction, along, balls=(), voxel=0.0045, smooth_it=2, ratio=0.3, shell=None):
    """
    Dựng một miếng phẳng (u dọc trục ngón, v ngang, h nổi lên — đơn vị = bán kính thân R) rồi uốn ốp lên thân
    quanh hướng <direction>; <along> là hướng trục u trên mặt thân.
    """
    objs = []
    for i, (u, v, h, ru, rv, rh) in enumerate(balls):
        o = uv_sphere(f"{name}_{i}", 1.0, (u * R, v * R, h * R), scale=(ru * R, rv * R, rh * R), seg=28, ring=14, material=M_GREEN)
        apply_all(o)
        objs.append(o)
    if shell is not None:
        objs = [shell]      # khối dựng sẵn (vd. bàn chân theo đường viền)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name
    rm = o.modifiers.new("Remesh", "REMESH")
    rm.mode = "VOXEL"
    rm.voxel_size = voxel
    sm = o.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.5
    sm.iterations = smooth_it
    dc = o.modifiers.new("Decimate", "DECIMATE")
    dc.ratio = ratio
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    apply_all(o)
    d = direction.normalized()
    u_axis = (along - d * along.dot(d)).normalized()
    v_axis = d.cross(u_axis).normalized()
    p0, _ = surface(d)
    radius = (p0 - BODY_C).length
    for vert in o.data.vertices:
        u, v, h = vert.co
        q, n = surface(d * radius + u_axis * u + v_axis * v)
        vert.co = q + n * h
    for poly in o.data.polygons:
        poly.use_smooth = True
        poly.material_index = 0
    o.select_set(False)
    return o



PX = 0.0037     # 1 điểm ảnh = bấy nhiêu R


def _segment_distance(px, py, a, b):
    ax, ay = a
    dx, dy = b[0] - ax, b[1] - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / max(1e-9, dx * dx + dy * dy)))
    return math.hypot(px - ax - dx * t, py - ay - dy * t)


def _smooth_closed(points, steps=6):
    out = []
    n = len(points)
    for i in range(n):
        p0, p1, p2, p3 = (Vector((*points[(i + k - 1) % n], 0)) for k in range(4))
        for j in range(steps):
            t = j / steps
            q = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
            out.append((q.x, q.y))
    return out


def ellipse(cx, cy, rx, ry, n=14, bean=0.0):
    pts = []
    for i in range(n):
        t = 2 * math.pi * i / n
        k = 1.0 - bean * math.cos(t - math.pi) ** 2 * (1 if math.cos(t) < 0 else 0)
        pts.append((cx + rx * math.cos(t) * k, cy + ry * math.sin(t)))
    return pts


def flat_shell(name, outline, creases, flip_v, height, round_px, crease_depth=0.34, crease_w=4.2, step=1.5):
    """Miếng bẹt hình tròn bo mép (cao theo khoảng cách tới mép), lõm thành rãnh dọc các đường nếp."""
    poly = _smooth_closed(outline)
    edges = list(zip(poly, poly[1:] + poly[:1]))
    xs = [p[0] for p in poly]
    ys = [p[1] for p in poly]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    x0, y0 = min(xs) - 3 * step, min(ys) - 3 * step
    nx, ny = int((max(xs) - x0) / step) + 4, int((max(ys) - y0) / step) + 4

    def inside(x, y):
        c = False
        for (x1, y1), (x2, y2) in edges:
            if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1):
                c = not c
        return c

    verts, faces, index = [], [], {}

    def vert(i, j, sign):
        key = (i, j, sign)
        if key not in index:
            x, y = x0 + i * step, y0 + j * step
            d = min(_segment_distance(x, y, p, q) for p, q in edges) if inside(x, y) else 0.0
            k = min(1.0, d / round_px)
            h = height * math.sqrt(max(0.0, k * (2.0 - k)))
            for p, q in creases:
                c = _segment_distance(x, y, p, q)
                h *= 1.0 - crease_depth * math.exp(-(c / crease_w) ** 2)
            h = max(h, 1.2)
            index[key] = len(verts)
            verts.append(((cx - x) * PX * R, (cy - y) * PX * R * flip_v, sign * h * PX * R))
        return index[key]

    cells = {(i, j) for i in range(nx) for j in range(ny) if inside(x0 + (i + 0.5) * step, y0 + (j + 0.5) * step)}
    for i, j in cells:
        for sign in (1, -1):
            q = [vert(i, j, sign), vert(i + 1, j, sign), vert(i + 1, j + 1, sign), vert(i, j + 1, sign)]
            faces.append(q if sign > 0 else q[::-1])
        for (di, dj), (c1, c2) in (((-1, 0), ((0, 1), (0, 0))), ((1, 0), ((1, 0), (1, 1))), ((0, -1), ((0, 0), (1, 0))), ((0, 1), ((1, 1), (0, 1)))):
            if (i + di, j + dj) in cells:
                continue
            a1, a2 = (i + c1[0], j + c1[1]), (i + c2[0], j + c2[1])
            faces.append([vert(*a1, 1), vert(*a2, 1), vert(*a2, -1), vert(*a1, -1)])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(M_GREEN)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data)
    bm.free()
    return o


# ---- hình dạng (toạ độ điểm ảnh, đầu ngón / ngón chân ở phía x nhỏ)
# TAY: găng bầu dục hơi lệch, bẹt, hai rãnh tạo ba thùy. CHÂN: miếng hạt đậu bẹt, hai rãnh dài ở mép trước (theo ảnh mẫu).
ARM_OUT, ARM_CREASE, ARM_H = ellipse(100, 100, 58, 50, bean=0.1), [((42, 86), (80, 92)), ((42, 114), (80, 108))], 25
FOOT_OUT, FOOT_CREASE, FOOT_H = ellipse(100, 100, 66, 54, bean=0.12), [((38, 84), (76, 92)), ((38, 114), (76, 108))], 30

ARM_DIR, ARM_ALONG = Vector((0.70, -0.80, -0.08)), Vector((-0.55, 0.0, -0.83))
GAPE_ARM_DIR, GAPE_ARM_ALONG = Vector((1.0, -0.42, -0.30)), Vector((-0.3, -0.25, -0.92))
FOOT_DIR = Vector((0.55, -0.25, -0.95))     # tâm miếng chân: sát đáy, lùi về phía sau một chút (bên phải nhìn từ trước; bên kia soi gương)
FOOT_TOES = Vector((-0.25, -0.95, -0.15))   # hướng các rãnh ngón: ra trước


def limb(name, shell_fn, direction, along, sx, smooth_it=2):
    d = Vector((direction.x * sx, direction.y, direction.z)).normalized()
    al = Vector((along.x * sx, along.y, along.z))
    u_axis = (al - d * al.dot(d)).normalized()
    up = 1.0 if d.cross(u_axis).z >= 0 else -1.0
    return pad(name, d, al, shell=shell_fn(name, up), smooth_it=smooth_it, ratio=0.3)


gape_arms = []   # tay riêng cho dáng há to

for side, sx in (("L", 1), ("R", -1)):
    arm_fn = lambda n, up: flat_shell(n, ARM_OUT, ARM_CREASE, up, ARM_H, 26)
    foot_fn = lambda n, up: flat_shell(n, FOOT_OUT, FOOT_CREASE, up, FOOT_H, 32)
    gape_arms.append(limb(f"GapeArm_{side}", arm_fn, GAPE_ARM_DIR, GAPE_ARM_ALONG, sx))
    arm = limb(f"Arm_{side}", arm_fn, ARM_DIR, ARM_ALONG, sx)
    foot = limb(f"Foot_{side}", foot_fn, FOOT_DIR, FOOT_TOES, sx)
    parts += [arm, foot]
tail = uv_sphere("Tail", 0.06, (0, 0.43, BOTTOM + 0.12), scale=(1, 0.8, 1), material=M_GREEN)
smooth(tail, 1)
parts.append(tail)

for o in parts:
    if o.type == "MESH":
        apply_all(o)


# ------------------------------------------------------------------ DÁNG HÁ TO (Gape) — hiện thay mặt thường khi ăn
# Theo video "ếch há miệng": cả mặt trước thành một hốc miệng lớn (như cái bát), viền môi dày bo tròn,
# hai u mắt nhô ở mép trên, lòng đỏ sẫm, lưỡi hồng nằm ở đáy. Dựng từ quả cầu có cực trùng trục miệng:
# các vòng gần cực bị lộn vào trong thành lòng bát → lưới sạch, làm mịn không vỡ.
def body_deform(co):
    """Đúng biến dạng thân thường (toạ độ tâm ở gốc, z trong -R..R)."""
    t = co.z / R
    k = 1.03 - 0.08 * max(0.0, t)
    co.x *= k
    co.y *= k * 0.95
    if t < -0.7:
        co.z = -R * (0.7 + (abs(t) - 0.7) * 0.45)
    co.z *= 0.94


GAPE_TILT = math.radians(68)     # trục miệng: lệch từ đỉnh đầu về phía trước bao nhiêu
GAPE_RIM = math.radians(56)      # nửa góc mở của miệng (to = miệng chiếm gần hết mặt)
GAPE_LIP = 0.075                 # độ dày môi
GAPE_DEPTH = 0.36                # độ sâu lòng miệng
A = Vector((0, -math.sin(GAPE_TILT), math.cos(GAPE_TILT)))
B = Vector((0, -math.cos(GAPE_TILT), -math.sin(GAPE_TILT)))   # vuông góc trục, chỉ về phía cằm

gape = uv_sphere("Gape", R, (0, 0, 0), seg=64, ring=48)
gape.rotation_euler = A.to_track_quat("Z", "Y").to_euler()
bpy.context.view_layer.objects.active = gape
gape.select_set(True)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
gape.select_set(False)
bm = bmesh.new()
bm.from_mesh(gape.data)
rho_out, h_out = R * math.sin(GAPE_RIM), R * math.cos(GAPE_RIM)
rho_in, h_in = rho_out - GAPE_LIP, h_out - 0.035
inside = set()
for v in bm.verts:
    d = v.co.normalized()
    phi = math.acos(max(-1.0, min(1.0, d.dot(A))))
    if phi < GAPE_RIM - 1e-4:
        inside.add(v.index)
        s = phi / GAPE_RIM                    # 0 đáy … 1 mép
        th = s * math.pi * 0.5
        u = d - A * d.dot(A)
        u = u.normalized() if u.length > 1e-6 else Vector((1, 0, 0))
        # đáy bát hơi lệch về phía cằm (nhìn như lưỡi nằm dưới)
        v.co = A * (h_in - GAPE_DEPTH * math.cos(th) ** 1.3) + u * (rho_in * math.sin(th) ** 0.8) + B * (0.04 * math.cos(th))
    body_deform(v.co)
bm.verts.ensure_lookup_table()
for f in bm.faces:
    f.material_index = 1 if all(v.index in inside for v in f.verts) else 0
bm.to_mesh(gape.data)
bm.free()
gape.data.materials.append(M_GREEN)
gape.data.materials.append(M_MOUTH_IN)
gape.data.materials.append(M_TONGUE)
gape.location = (0, 0, R)
smooth(gape, 2)
apply_all(gape)
bpy.context.view_layer.objects.active = gape
gape.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
gape.select_set(False)
C = Vector((0, 0, R))
G_TOP = max(v.co.z for v in gape.data.vertices)

# u mắt nhô hai góc trên của miệng (nhìn từ phía miệng chỉ thấy gò, như video)
gape_parts = []
for sx in (1, -1):
    bump = uv_sphere(f"GapeEye_{sx}", 0.15, (0.23 * sx, 0.06, G_TOP - 0.07), scale=(1, 0.95, 0.9), material=M_GREEN)
    smooth(bump, 1)
    apply_all(bump)
    gape_parts.append(bump)
# lưỡi nằm trong đáy miệng
h_bottom = h_in - GAPE_DEPTH
tg = uv_sphere("GapeTongue", 0.2, (0, 0, 0), scale=(1.3, 0.9, 0.3), material=M_TONGUE)
tg.rotation_euler = A.to_track_quat("Z", "Y").to_euler()
tg.location = C + A * (h_bottom + 0.09) + B * 0.15
smooth(tg, 1)
apply_all(tg)
gape_parts.append(tg)
gape_parts += gape_arms
bpy.ops.object.select_all(action="DESELECT")
for o in gape_parts:
    o.select_set(True)
gape.select_set(True)
bpy.context.view_layer.objects.active = gape
bpy.ops.object.join()       # material 0 = FrogGreen (Unity tô màu level vào slot 0)
gape.select_set(False)
parts.append(gape)

# điểm hạt bay vào (Empty — Unity dùng làm điểm miệng)
mouth_pt = bpy.data.objects.new("MouthPoint", None)
bpy.context.collection.objects.link(mouth_pt)
mouth_pt.location = C + A * (h_in - 0.05)
parts.append(mouth_pt)

# ------------------------------------------------------------------ gốc chung
root = bpy.data.objects.new("Frog", None)
bpy.context.collection.objects.link(root)
for o in [body] + parts:
    o.parent = root

# ------------------------------------------------------------------ render 6 góc để so với bảng tham khảo
if RENDER_DIR:
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.82, 0.9, 0.98, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    scene.world = world
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    bpy.context.collection.objects.link(sun)
    # mí mắt ẩn khi render dáng thức
    for o in bpy.data.objects:
        if o.name.startswith("EyeLid_") or o.name.startswith("SleepLine_") or o.name == "Gape":
            o.hide_render = True
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 1.6
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    c = Vector((0, 0, 0.45))
    views = {
        "1_front": Vector((0, -3, 0)), "2_back": Vector((0, 3, 0)), "3_left": Vector((3, 0, 0)),
        "4_right": Vector((-3, 0, 0)), "5_top": Vector((0, -0.01, 3)), "6_bottom": Vector((0, -0.01, -3)), "6b_34": Vector((1.9, -2.4, 0.9)), 
    }
    for name, off in views.items():
        cam.location = c + off
        d = (c - cam.location).normalized()
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, name + ".png")
        bpy.ops.render.render(write_still=True)
    # dáng há to: ẩn mặt thường, hiện Gape
    closed = {"Body", "Mouth"}
    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        if o.name == "Gape":
            o.hide_render = False
        elif o.name in closed or o.name.split("_")[0] in ("Eye", "Pupil", "Shine", "Shine2", "EyeMound", "Cheek", "EyeLid", "SleepLine", "Arm"):
            o.hide_render = True
    gviews = {"7_gape_front": Vector((0, -3, 0)), "8_gape_axis": A * 3, "9_gape_34": Vector((2, -2.2, 1.2))}
    for name, off in gviews.items():
        cam.location = c + off
        d = (c - cam.location).normalized()
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, name + ".png")
        bpy.ops.render.render(write_still=True)
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name != "Gape":
            o.hide_render = False
    for o in bpy.data.objects:
        if o.name.startswith("EyeLid_") or o.name.startswith("Cheek_"):
            o.hide_render = False
    for o in [sun, cam]:
        bpy.data.objects.remove(o)

# ------------------------------------------------------------------ giảm số tam giác cho điện thoại
# Mỗi con ếch có ~14 khối; làm mịn kiểu phim (subsurf 3 → 140k tam giác riêng thân) làm máy yếu lag nặng
# (13 con ≈ 2,7 triệu tam giác, nhân đôi vì đổ bóng). Giữ dáng bằng Decimate lên bản đã làm mịn, đặt mục tiêu theo bộ phận.
TRI_BUDGET = {
    "Body": 9000, "Gape": 11000, "Foot": 1200, "Arm": 1000, "Tail": 400, "EyeMound": 600, "EyeLid": 600,
    "Eye": 600, "Pupil": 160, "Shine": 60, "Shine2": 40, "Cheek": 240, "Mouth": 600, "SleepLine": 200,
}
DEFAULT_BUDGET = 1000


def evaluated_tris(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    n = sum(len(p.vertices) - 2 for p in me.polygons)
    o.evaluated_get(dg).to_mesh_clear()
    return n


report = []
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    key = o.name.split("_")[0]
    budget = TRI_BUDGET.get(key, DEFAULT_BUDGET)
    before = evaluated_tris(o)
    if before > budget:
        dc = o.modifiers.new("LOD", "DECIMATE")
        dc.decimate_type = "COLLAPSE"
        dc.ratio = budget / before
        dc.use_collapse_triangulate = True
    report.append((o.name, before, evaluated_tris(o)))
for name, before, after in report:
    print("TRIS", name, before, "->", after)
print("TRIS_TOTAL", sum(r[1] for r in report), "->", sum(r[2] for r in report))

# ------------------------------------------------------------------ xuất FBX (Unity: +Y lên, mặt trước sẽ xoay bằng prefab)
os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"},
                         mesh_smooth_type="FACE", use_mesh_modifiers=True)
print("FROG_OK", OUT_FBX)
