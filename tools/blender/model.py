# Black Market vendor, modelled in Blender (run with the bpy pip package).
# Coordinates are written in the game's frame (x right, y up, z toward the customer) through U(); Blender gets (x, z, y).
import bpy, bmesh, json, math, os, sys, random
from mathutils import Vector, Matrix, noise

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/tmp/bk/out"
REST = json.load(open(os.environ.get("BK_REST", "rest.json")))
os.makedirs(OUT, exist_ok=True)
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
COLL = sc.collection

def U(x, y, z): return Vector((x, z, y))

def node_matrix(name):
    r = REST[name]
    o = U(r[0], r[1], r[2]); X = U(r[3], r[4], r[5]); Y = U(r[6], r[7], r[8]); Z = U(r[9], r[10], r[11])
    m = Matrix((X, Z, Y)).transposed().to_4x4(); m.translation = o  # Blender-local (x, z, y) = game-local (x, y, z)
    return m

PARTS = []   # (object, node name, material key)

def finish(obj, node, mat, subsurf=2, smooth=True, solidify=0.0, bevel=0.0, displace=0.0, disp_scale=0.3):
    COLL.objects.link(obj) if obj.name not in COLL.objects else None
    if solidify:
        m = obj.modifiers.new("solid", 'SOLIDIFY'); m.thickness = solidify; m.offset = -1
    if bevel:
        m = obj.modifiers.new("bevel", 'BEVEL'); m.width = bevel; m.segments = 2; m.limit_method = 'ANGLE'
    if subsurf:
        m = obj.modifiers.new("sub", 'SUBSURF'); m.levels = subsurf; m.render_levels = subsurf
    if displace:
        tex = bpy.data.textures.new(obj.name + "_n", 'CLOUDS'); tex.noise_scale = disp_scale
        m = obj.modifiers.new("disp", 'DISPLACE'); m.texture = tex; m.strength = displace; m.mid_level = 0.5
    if smooth:
        for p in obj.data.polygons: p.use_smooth = True
    obj["node"] = node; obj["mat"] = mat
    PARTS.append(obj)
    return obj

def mesh_obj(name, verts, faces):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    ob = bpy.data.objects.new(name, me); COLL.objects.link(ob); return ob

def ring_cage(name, rings, seg, cap_top=False, cap_bottom=False):
    """rings: list of functions th -> Vector (game frame point) for each ring, bottom to top."""
    verts, faces = [], []
    for r, f in enumerate(rings):
        for s in range(seg):
            th = s / seg * math.tau
            verts.append(f(th))
    for r in range(len(rings) - 1):
        for s in range(seg):
            a = r * seg + s; b = r * seg + (s + 1) % seg
            faces.append((a, b, b + seg, a + seg))
    if cap_bottom: faces.append(tuple(reversed(range(seg))))
    if cap_top: faces.append(tuple((len(rings) - 1) * seg + i for i in range(seg)))
    ob = mesh_obj(name, verts, faces)
    fix_normals(ob)
    return ob

def fix_normals(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(ob.data); bm.free()

def tube(name, pts, radii, seg=8, caps=True, flat=1.0):
    """Tube cage along game-frame points."""
    rings = []
    n = len(pts)
    prev = None
    for i in range(n):
        t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        if prev is None:
            prev = t.orthogonal().normalized()
        nrm = (prev - t * prev.dot(t)).normalized(); prev = nrm
        bi = t.cross(nrm).normalized()
        rings.append((pts[i], nrm, bi, radii[i]))
    verts, faces = [], []
    for (c, nrm, bi, r) in rings:
        for s in range(seg):
            a = s / seg * math.tau
            verts.append(c + nrm * math.cos(a) * r + bi * math.sin(a) * r * flat)
    for i in range(n - 1):
        for s in range(seg):
            a = i * seg + s; b = i * seg + (s + 1) % seg
            faces.append((a, b, b + seg, a + seg))
    if caps:
        faces.append(tuple(reversed(range(seg)))); faces.append(tuple((n - 1) * seg + s for s in range(seg)))
    ob = mesh_obj(name, verts, faces); fix_normals(ob); return ob

def box(name, c, size, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1)
    ob = bpy.context.object; ob.name = name
    ob.scale = (size[0], size[2], size[1]); ob.location = U(*c)
    ob.rotation_euler = (math.radians(rot[0]), math.radians(rot[2]), math.radians(-rot[1]))
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob

def uvsphere(name, c, r, scale=(1, 1, 1), seg=16, rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=r)
    ob = bpy.context.object; ob.name = name
    ob.scale = (scale[0], scale[2], scale[1]); ob.location = U(*c)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob

def cyl(name, c, r, h, seg=12, rot=(0, 0, 0), r2=None):
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    ob = bpy.context.object; ob.name = name
    ob.location = U(*c)
    ob.rotation_euler = (math.radians(rot[0]), math.radians(rot[2]), math.radians(-rot[1]))
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob

def torus(name, c, R, r, rot=(0, 0, 0), maj=24, mn=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=maj, minor_segments=mn)
    ob = bpy.context.object; ob.name = name
    ob.location = U(*c)
    ob.rotation_euler = (math.radians(rot[0]), math.radians(rot[2]), math.radians(-rot[1]))
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob

def to_node_space(ob, node):
    """Move an object modelled in node-local game coordinates to the node's rest place (for preview)."""
    ob.matrix_world = node_matrix(node) @ ob.matrix_world

# =====================================================================
#  Figure
# =====================================================================
# key rest points (game frame)
HEAD = Vector((0, 1.285, 0.305))

def robe():
    # Heavy robe: deep vertical fold ridges that grow toward a flared, pointed-tatter hem; hips back, chest forward.
    seg = 32
    def ring(y, rx, rz, zoff, fold, hem=False, back=0.0):
        def f(th):
            s = round(th / math.tau * seg)
            ridge = 1.0 if s % 4 == 0 else (0.55 if s % 2 == 0 else 0.0)   # ridges every 4 segments, smaller in between
            k = 1 + fold * (ridge - 0.45)
            x = math.sin(th) * rx * k
            z = math.cos(th) * rz * k + zoff
            if math.cos(th) < 0: z -= back * (-math.cos(th))
            yy = y
            if hem:
                yy += 0.0 if s % 4 == 0 else (0.09 if s % 4 == 2 else 0.05)   # pointed tatters hang lowest at the ridges
                yy += 0.025 * (random.random() - 0.5)
            return U(x, yy, z)
        return f
    rings = [
        ring(0.0, 0.5, 0.42, 0.0, 0.22, hem=True),
        ring(0.12, 0.46, 0.39, 0.01, 0.2),
        ring(0.38, 0.37, 0.31, 0.03, 0.15),
        ring(0.62, 0.3, 0.26, 0.05, 0.08),
        ring(0.82, 0.3, 0.27, 0.09, 0.04, back=0.03),
        ring(0.98, 0.33, 0.28, 0.14, 0.02, back=0.1),
        ring(1.1, 0.31, 0.26, 0.18, 0.0, back=0.13),
    ]
    ob = ring_cage("Robe", rings, seg)
    finish(ob, "Body", "robe", subsurf=2, solidify=0.014, displace=0.01, disp_scale=0.12)

def shawl():
    # cape over the shoulders and back: pointed shoulders, long tattered back flap over the hump
    seg = 24
    def ring(y, rx, rz, zoff, ragged=0.0, shoulder=0.0):
        def f(th):
            s = round(th / math.tau * seg)
            side = abs(math.sin(th))
            back = max(0, -math.cos(th))
            x = math.sin(th) * rx * (1 + shoulder * side ** 4)
            z = math.cos(th) * rz + zoff - 0.07 * back
            yy = y - ragged * (0.35 + 0.65 * back) * (1.0 if s % 2 == 0 else 0.55) * (0.8 + 0.4 * random.random())
            return U(x, yy, z)
        return f
    rings = [ring(0.9, 0.43, 0.37, 0.15, ragged=0.28), ring(1.0, 0.44, 0.37, 0.16, ragged=0.06),
             ring(1.13, 0.41, 0.33, 0.19, shoulder=0.12), ring(1.23, 0.3, 0.25, 0.22, shoulder=0.05), ring(1.3, 0.16, 0.14, 0.25)]
    ob = ring_cage("Mantle", rings, seg)
    finish(ob, "Body", "mantle", subsurf=2, solidify=0.016, displace=0.012, disp_scale=0.18)

def scarf():
    # thick wrapped scarf around the neck, mustard, with one end hanging down the chest
    c = Vector((0, 0.99, 0.3))
    for i, (yo, rr, tilt) in enumerate([(0.0, 0.19, 22), (0.045, 0.165, 14)]):
        t = torus(f"Scarf{i}", (c.x, c.y + yo, c.z), rr, 0.045, rot=(tilt, 0, 0), maj=20, mn=8)
        for v in t.data.vertices:
            v.co += Vector((0, 0, 0.01 * math.sin(v.co.x * 40)))
        finish(t, "Body", "scarf", subsurf=1, displace=0.01, disp_scale=0.1)
    end = tube("ScarfEnd", [U(0.08, 1.04, 0.4), U(0.11, 0.95, 0.43), U(0.1, 0.85, 0.44), U(0.12, 0.76, 0.44)],
               [0.035, 0.04, 0.045, 0.048], seg=8, flat=0.35)
    finish(end, "Body", "scarf", subsurf=2)
    fr = tube("ScarfFringe", [U(0.12, 0.76, 0.44), U(0.125, 0.72, 0.44)], [0.05, 0.05], seg=8, flat=0.3)
    finish(fr, "Body", "scarf", subsurf=1)

def belt():
    seg = 20
    rings = []
    for y in (0.72, 0.78):
        rings.append(lambda th, y=y: U(math.sin(th) * 0.305, y, math.cos(th) * 0.265 + 0.08))
    b = ring_cage("Belt", rings, seg); finish(b, "Body", "leather", subsurf=1, solidify=0.012)
    finish(box("Buckle", (0.0, 0.75, 0.35), (0.07, 0.07, 0.02)), "Body", "brass", subsurf=0, bevel=0.006)
    for i, (x, z, s) in enumerate([(0.24, 0.27, 1.0), (-0.22, 0.28, 0.85), (0.3, 0.06, 0.9)]):
        p = uvsphere(f"Pouch{i}", (x, 0.69, z), 0.07 * s, scale=(1.0, 1.15, 0.65), seg=10, rings=6)
        finish(p, "Body", "leather", subsurf=1)
        finish(box(f"Flap{i}", (x, 0.745, z + 0.01), (0.12 * s, 0.03, 0.08 * s)), "Body", "leather2", subsurf=1)
    # little bottle and a bell on the belt
    finish(cyl("BeltBottle", (-0.13, 0.66, 0.36), 0.025, 0.08, seg=10), "Body", "glassGreen", subsurf=1)
    finish(cyl("BeltCork", (-0.13, 0.71, 0.36), 0.012, 0.02, seg=8), "Body", "leather", subsurf=0)
    finish(uvsphere("Bell", (0.13, 0.66, 0.355), 0.022, seg=10, rings=6), "Body", "brass", subsurf=1)

def boots():
    for i, (x, yaw) in enumerate([(-0.13, -14), (0.14, 18)]):
        pts = [U(x, 0.04, 0.22), U(x + math.sin(math.radians(yaw)) * 0.12, 0.04, 0.22 + 0.13), U(x + math.sin(math.radians(yaw)) * 0.22, 0.07, 0.22 + 0.2)]
        t = tube(f"Boot{i}", pts, [0.06, 0.045, 0.01], seg=8, flat=0.7)
        finish(t, "Body", "leather2", subsurf=2)

def backpack():
    first = len(PARTS)
    # peddler's pack on a wooden frame: two poles sticking up behind his head, a fat sack, a rolled rug, pots
    for sx in (-1, 1):
        finish(cyl(f"Pole{sx}", (sx * 0.2, 1.25, -0.28), 0.022, 1.0, seg=8, rot=(-8, 0, sx * -4)), "Body", "wood", subsurf=1)
        pass  # knobs removed: read as floating dots in the dark
        # finish(uvsphere(f"PoleKnob{sx}", (sx * 0.215, 1.77, -0.35), 0.035, seg=8, rings=6), "Body", "wood", subsurf=1)
    for y in (0.95, 1.45, 1.68):
        finish(cyl(f"Bar{y}", (0, y, -0.28 - (y - 1.25) * 0.14), 0.017, 0.46, seg=8, rot=(0, 0, 90)), "Body", "wood", subsurf=1)
    sack = uvsphere("Sack", (0, 1.2, -0.42), 0.27, scale=(1.0, 1.2, 0.75), seg=16, rings=10)
    for v in sack.data.vertices:
        n = noise.noise(v.co * 6) * 0.04
        v.co += v.co.normalized() * n
    finish(sack, "Body", "burlap", subsurf=2)
    finish(torus("SackRope", (0, 1.35, -0.42), 0.22, 0.012, rot=(0, 0, 0), maj=20, mn=6), "Body", "rope", subsurf=1)
    rug = cyl("Rug", (0, 1.58, -0.36), 0.09, 0.62, seg=12, rot=(0, 0, 90))
    finish(rug, "Body", "rug", subsurf=1)
    for sx in (-0.18, 0.18):
        finish(torus(f"RugTie{sx}", (sx, 1.58, -0.36), 0.095, 0.01, rot=(0, 0, 90), maj=14, mn=5), "Body", "rope", subsurf=0)
    pot = cyl("Pot", (0.33, 1.08, -0.38), 0.09, 0.13, seg=14, r2=0.075)
    finish(pot, "Body", "iron", subsurf=1, solidify=0.008)
    finish(torus("PotHandle", (0.33, 1.18, -0.38), 0.07, 0.006, rot=(90, 0, 0), maj=14, mn=4), "Body", "iron", subsurf=0)
    pan = cyl("Pan", (-0.33, 1.05, -0.36), 0.11, 0.025, seg=16, rot=(0, 0, 80))
    finish(pan, "Body", "iron", subsurf=1, solidify=0.006)
    finish(cyl("PanHandle", (-0.34, 1.22, -0.37), 0.012, 0.22, seg=6, rot=(0, 0, -8)), "Body", "wood", subsurf=0)
    # straps over the shoulders
    for sx in (-1, 1):
        t = tube(f"Strap{sx}", [U(sx * 0.17, 1.3, -0.2), U(sx * 0.2, 1.34, 0.05), U(sx * 0.21, 1.22, 0.3), U(sx * 0.2, 0.98, 0.33)],
                 [0.03, 0.03, 0.03, 0.03], seg=6, flat=0.25)
        finish(t, "Body", "leather2", subsurf=1)
    for ob in PARTS[first:]:
        if not ob.name.startswith("Strap"):
            for v in ob.data.vertices: v.co.y += 0.1

def junk_pile():
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "junk.py")).read(), globals())

def hood(S=1.0, void=True, mat="robe", tip=(0.0, 0.8, -0.6), tiplen=1.0, flop=1.0, bell=True):
    # Deep pointed cowl: brow overhang that shades the face, a long tip that rises then flops to his left
    # with a bell on the end, a pointed-arch face opening and a black interior. Head-local coordinates.
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=36, v_segments=20, radius=1.0)
    tipdir = Vector(tip).normalized()
    best = None
    for v in bm.verts:
        d = Vector((v.co.x, v.co.z, v.co.y))
        p = Vector((d.x * 0.25 * (1 - 0.12 * max(0, d.y)), d.y * 0.29, d.z * 0.27 + 0.03))
        # brow: the upper front pushes forward and slightly down -> overhang
        fr = max(0.0, d.z) ** 2 * max(0.0, d.y + 0.2)
        p.z += 0.09 * fr; p.y -= 0.02 * fr
        t = max(0.0, d.dot(tipdir)) ** 3.2
        p += tipdir * (0.34 * t * tiplen)               # rise along the tip direction
        p.x += -0.2 * flop * t ** 2.2; p.y -= 0.26 * flop * t ** 2.4; p.z -= 0.08 * flop * t ** 2.4   # flop to his left and down
        sw = 1 - 0.75 * t                                # taper
        p.x = p.x * sw + (-0.2 * t ** 2.2) * (1 - sw) if False else p.x
        p = p * S
        v.co = U(p.x, p.y, p.z)
        if best is None or t > best[0]: best = (t, Vector((p.x, p.y, p.z)))
    # taper the tip radially around its own spine
    for v in bm.verts:
        g = Vector((v.co.x, v.co.z, v.co.y))
    dele = []
    for f in bm.faces:
        c = Vector((0, 0, 0))
        for v in f.verts: c += v.co
        c /= len(f.verts)
        g = Vector((c.x, c.z, c.y))
        ex = g.x / 0.145; ey = (g.y + 0.02) / 0.19
        arch = ex * ex + ey * ey if ey < 0 else (abs(ex) * 1.0 + ey * 0.75) ** 2 + ex * ex * 0.2
        if g.z > 0.08 and arch < 1.0: dele.append(f)
        elif g.y < -0.25 and g.z > -0.05: dele.append(f)
        elif g.y < -0.27: dele.append(f)
    bmesh.ops.delete(bm, geom=dele, context='FACES')
    for _ in range(6):   # relax the cut edge so the opening is a smooth arch, not a staircase
        bverts = [v for v in bm.verts if v.is_boundary]
        newp = {}
        for v in bverts:
            nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if len(nb) == 2: newp[v] = v.co * 0.4 + (nb[0].co + nb[1].co) * 0.3
        for v, c in newp.items(): v.co = c
    me = bpy.data.meshes.new("Hood"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("Hood", me); COLL.objects.link(ob)
    fix_normals(ob)
    finish(ob, "Head", mat, subsurf=2, solidify=0.03, displace=0.008, disp_scale=0.15)
    to_node_space(ob, "Head")
    if not void: return best
    void = uvsphere("HoodVoid", (0, -0.06, 0.0), 1.0, scale=(0.2, 0.27, 0.2), seg=16, rings=10)
    finish(void, "Head", "hoodIn", subsurf=0); to_node_space(void, "Head")
    if not bell: return best
    tip = best[1]
    bell = uvsphere("TipBell", (tip.x - 0.01, tip.y - 0.04, tip.z), 0.035, seg=10, rings=6)
    finish(bell, "Head", "brass", subsurf=1); to_node_space(bell, "Head")

def sleeve(side):
    sx = 1 if side == "R" else -1
    up = tube("SleeveU" + side, [U(0, 0, -0.06), U(0, -0.01, 0.15), U(0, 0, 0.36)], [0.1, 0.085, 0.08], seg=10)
    finish(up, "Upper" + side, "robe", subsurf=2, displace=0.006)
    to_node_space(up, "Upper" + side)
    # bell sleeve with a ragged cuff
    pts = [U(0, 0, -0.03), U(0, 0, 0.12), U(0, -0.01, 0.22), U(0, -0.02, 0.29)]
    fo = tube("SleeveF" + side, pts, [0.08, 0.085, 0.1, 0.12], seg=12, caps=False)
    for v in fo.data.vertices:
        if v.co.y > 0.25:   # Blender y = game z (along the bone)
            v.co.y += 0.03 * random.random()
    finish(fo, "Fore" + side, "robe", subsurf=2, solidify=0.012)
    to_node_space(fo, "Fore" + side)
    # bandaged wrist poking out
    w = tube("Wrap" + side, [U(0, 0, 0.22), U(0, 0, 0.33)], [0.032, 0.028], seg=8)
    finish(w, "Fore" + side, "bandage", subsurf=1, displace=0.004, disp_scale=0.02)
    to_node_space(w, "Fore" + side)

def hand(side, mat="skin", nails="nail", fat=1.0):
    sx = 1 if side == "R" else -1
    palm = uvsphere("Palm" + side, (0, 0, 0.04), 0.05, scale=(1.0, 0.45, 1.15), seg=12, rings=8)
    finish(palm, "Hand" + side, mat, subsurf=1)
    to_node_space(palm, "Hand" + side)
    # knuckle bumps
    for i in range(4):
        k = uvsphere(f"Knuckle{side}{i}", ((-0.027 + i * 0.018) * sx, 0.01, 0.075), 0.0135, seg=8, rings=6)
        finish(k, "Hand" + side, mat, subsurf=0); to_node_space(k, "Hand" + side)
    lens = [0.06, 0.07, 0.066, 0.052]
    for i in list(range(4)) + [9]:
        L = 0.048 if i == 9 else lens[i]
        a, b = L * 0.55, L * 0.45
        nm = f"Finger{side}{'T' if i == 9 else i}"
        p1 = tube(f"P1{side}{i}", [U(0, 0, -0.005), U(0, 0, a * 0.5), U(0, 0, a)], [0.013*fat, 0.011*fat, 0.012*fat], seg=7)
        finish(p1, nm, mat, subsurf=1); to_node_space(p1, nm)
        jn = f"J{side}{i}"
        p2 = tube(f"P2{side}{i}", [U(0, 0, -0.003), U(0, 0, b * 0.6), U(0, -0.001, b)], [0.0115*fat, 0.0095*fat, 0.005*fat], seg=7)
        finish(p2, jn, mat, subsurf=1); to_node_space(p2, jn)
        nail = cyl(f"Nail{side}{i}", (0, 0.004, b + 0.002), 0.006, 0.022, seg=6, rot=(-90, 0, 0), r2=0.0008)
        # cyl() takes game coords: rotate the nail to lie along +Z of the joint
        finish(nail, jn, nails, subsurf=0); to_node_space(nail, jn)

VARIANT = os.environ.get("VARIANT", "peddler")
if VARIANT == "peddler":
    robe(); shawl(); scarf(); belt(); boots(); backpack(); hood(); junk_pile()
    for s in ("R", "L"):
        sleeve(s); hand(s)
else:
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "variant_" + VARIANT + ".py")).read())

# =====================================================================
#  Trunk, lid, pole, lantern, tray, tags (node-local game coordinates)
# =====================================================================
W, D, TOP, LEG = 1.04, 0.36, 0.62, 0.40
BASEH = TOP - LEG

def place(ob, node):
    to_node_space(ob, node); return ob

def trunk():
    n = "Trunk"
    case = box("Case", (0, LEG + BASEH / 2, 0), (W, BASEH, D))
    finish(case, n, "wood", subsurf=0, bevel=0.012); place(case, n)
    # plank grooves on front and back
    for k in (1, 2):
        y = LEG + BASEH * k / 3
        for zs in (1, -1):
            g = box(f"Groove{k}{zs}", (0, y, zs * (D / 2 + 0.001)), (W - 0.06, 0.008, 0.004))
            finish(g, n, "woodDark", subsurf=0); place(g, n)
    # tufted velvet cushion on top
    cush = box("Cushion", (0, TOP - 0.01, 0), (W - 0.06, 0.03, D - 0.06))
    finish(cush, n, "velvet", subsurf=0, bevel=0.01); place(cush, n)
    for ix in range(6):
        for iz in range(2):
            b = uvsphere(f"Tuft{ix}{iz}", (-0.42 + ix * 0.168, TOP + 0.003, -0.08 + iz * 0.16), 0.008, seg=8, rings=5)
            finish(b, n, "brass", subsurf=0); place(b, n)
    # brass corner caps, leather straps, studs, clasp, side handles
    for sx in (-1, 1):
        for sz in (-1, 1):
            c = box(f"Corner{sx}{sz}", (sx * (W / 2 - 0.025), LEG + BASEH / 2, sz * (D / 2 - 0.025)), (0.06, BASEH + 0.012, 0.06))
            finish(c, n, "brass", subsurf=0, bevel=0.008); place(c, n)
            st = uvsphere(f"Stud{sx}{sz}", (sx * (W / 2 - 0.025), LEG + BASEH / 2, sz * (D / 2 + 0.006)), 0.009, seg=8, rings=5)
            finish(st, n, "iron", subsurf=0); place(st, n)
        strap = box(f"TStrap{sx}", (sx * 0.3, LEG + BASEH / 2, 0), (0.06, BASEH + 0.014, D + 0.014))
        finish(strap, n, "leather2", subsurf=0, bevel=0.004); place(strap, n)
        bk = box(f"TBuckle{sx}", (sx * 0.3, LEG + 0.05, D / 2 + 0.01), (0.07, 0.05, 0.012))
        finish(bk, n, "brass", subsurf=0, bevel=0.004); place(bk, n)
        h = torus(f"Handle{sx}", (sx * (W / 2 + 0.01), LEG + BASEH * 0.6, 0), 0.05, 0.009, rot=(0, 0, 90), maj=14, mn=6)
        finish(h, n, "iron", subsurf=0); place(h, n)
    clasp = box("Clasp", (0, TOP - 0.045, D / 2 + 0.01), (0.07, 0.08, 0.02))
    finish(clasp, n, "brass", subsurf=0, bevel=0.006); place(clasp, n)
    # folding X legs
    for sx in (-1, 1):
        for a in (26, -26):
            leg = box(f"Leg{sx}{a}", (sx * (W / 2 - 0.12), LEG / 2, 0), (0.04, 0.47, 0.04), rot=(a, 0, 0))
            finish(leg, n, "woodDark", subsurf=0, bevel=0.006); place(leg, n)
        pin = cyl(f"LegPin{sx}", (sx * (W / 2 - 0.12), LEG / 2, 0), 0.014, 0.07, seg=8, rot=(0, 0, 90))
        finish(pin, n, "iron", subsurf=0); place(pin, n)
    bar = box("LegBar", (0, 0.08, 0.1), (W - 0.24, 0.03, 0.03))
    finish(bar, n, "woodDark", subsurf=0, bevel=0.005); place(bar, n)
    # gauge housing (needle and ticks stay animated)
    gx, gy, gz = 0.3, LEG + BASEH / 2 + 0.005, D / 2 + 0.012
    rim = torus("GaugeRim", (gx, gy, gz + 0.01), 0.072, 0.01, rot=(90, 0, 0), maj=24, mn=8)
    finish(rim, n, "brass", subsurf=0); place(rim, n)
    face = cyl("GaugeFace", (gx, gy, gz + 0.006), 0.068, 0.012, seg=24, rot=(90, 0, 0))
    finish(face, n, "dial", subsurf=0); place(face, n)

def lid():
    n = "Lid"   # closed lid lies along +Z from the hinge; its inside is -Y
    body = box("LidBox", (0, 0.035, D / 2), (W, 0.07, D))
    finish(body, n, "wood", subsurf=0, bevel=0.012); place(body, n)
    lin = box("LidLining", (0, -0.004, D / 2), (W - 0.07, 0.012, D - 0.07))
    finish(lin, n, "velvet", subsurf=0, bevel=0.006); place(lin, n)
    for sx in (-1, 1):
        c = box(f"LidCorner{sx}", (sx * (W / 2 - 0.025), 0.035, D - 0.025), (0.06, 0.08, 0.06))
        finish(c, n, "brass", subsurf=0, bevel=0.008); place(c, n)
        st = box(f"LidStrap{sx}", (sx * 0.3, 0.035, D / 2), (0.06, 0.076, D + 0.012))
        finish(st, n, "leather2", subsurf=0, bevel=0.004); place(st, n)
        hk = cyl(f"Hook{sx}", (sx * 0.16, -0.02, 0.16), 0.007, 0.04, seg=6)
        finish(hk, n, "iron", subsurf=0); place(hk, n)
    # little hanging charms on the lid's top edge
    for i, x in enumerate((-0.38, -0.2, 0.22, 0.4)):
        ch = uvsphere(f"Charm{i}", (x, -0.03, D - 0.01), 0.014, scale=(1, 1.4, 1), seg=8, rings=6)
        finish(ch, n, "brass" if i % 2 else "bone", subsurf=0); place(ch, n)

def pole():
    n = "Trunk"
    c0 = Vector((-0.5, 0.42, 0.86 - 0.7))
    pts = [c0, c0 + Vector((-0.01, 0.4, 0.005)), Vector((-0.53, 1.22, 0.18)), Vector((-0.56, 1.36, 0.2)), Vector((-0.64, 1.41, 0.25)), Vector((-0.74, 1.39, 0.3))]
    t = tube("Pole", [U(p.x, p.y, p.z) for p in pts], [0.016, 0.015, 0.013, 0.012, 0.011, 0.009], seg=8)
    finish(t, n, "iron", subsurf=1); place(t, n)
    for i, y in enumerate((0.5, 0.6)):
        c = box(f"Clamp{i}", (-0.5, y, 0.16), (0.055, 0.04, 0.055))
        finish(c, n, "iron", subsurf=0, bevel=0.006); place(c, n)
    n2 = "LanternPivot"
    hk = torus("PHook", (0, 0.0, 0), 0.014, 0.0035, rot=(0, 90, 90), maj=12, mn=5)
    finish(hk, n2, "iron", subsurf=0); place(hk, n2)
    ch = cyl("Chain", (0, -0.04, 0), 0.0035, 0.07, seg=6)
    finish(ch, n2, "iron", subsurf=0); place(ch, n2)

def lantern():
    n = "Lantern"
    b = cyl("LBase", (0, 0.015, 0), 0.085, 0.03, seg=8, r2=0.078)
    finish(b, n, "iron", subsurf=0, bevel=0.004); place(b, n)
    for i in range(4):
        a = math.radians(45 + 90 * i)
        p = box(f"LPost{i}", (math.cos(a) * 0.07, 0.135, math.sin(a) * 0.07), (0.014, 0.22, 0.014))
        finish(p, n, "iron", subsurf=0, bevel=0.002); place(p, n)
    for y in (0.06, 0.21):
        r = torus(f"LBand{y}", (0, y, 0), 0.068, 0.005, maj=8, mn=4)
        finish(r, n, "brass", subsurf=0); place(r, n)
    roof = cyl("LRoof", (0, 0.28, 0), 0.095, 0.08, seg=8, r2=0.025)
    finish(roof, n, "iron", subsurf=0, bevel=0.003); place(roof, n)
    cap = cyl("LCap", (0, 0.335, 0), 0.025, 0.035, seg=8, r2=0.018)
    finish(cap, n, "iron", subsurf=0); place(cap, n)
    ring = torus("LRing", (0, 0.385, 0), 0.035, 0.005, rot=(90, 0, 0), maj=14, mn=5)
    finish(ring, n, "iron", subsurf=0); place(ring, n)

def tray():
    n = "Tray"
    R = 0.46
    plate = cyl("TPlate", (0, 0.008, 0), R - 0.02, 0.016, seg=40)
    finish(plate, n, "woodDark", subsurf=0, bevel=0.004); place(plate, n)
    felt = cyl("TFelt", (0, 0.017, 0), R - 0.06, 0.004, seg=40)
    finish(felt, n, "velvet", subsurf=0); place(felt, n)
    rim = torus("TRim", (0, 0.02, 0), R - 0.018, 0.018, maj=48, mn=8)
    finish(rim, n, "brass", subsurf=0); place(rim, n)
    coin = cyl("TCoin", (0, 0.021, 0), 0.085, 0.006, seg=24)
    finish(coin, n, "brass", subsurf=0, bevel=0.002); place(coin, n)
    for i in range(12):
        a = i / 12 * math.tau
        cup = cyl(f"TCup{i}", (math.sin(a) * (R - 0.018), 0.03, math.cos(a) * (R - 0.018)), 0.022, 0.02, seg=8, r2=0.017)
        finish(cup, n, "brass", subsurf=0); place(cup, n)

def tags():
    for c in range(5):
        n = f"Tag{c}"
        pts = [(-0.045, -0.024), (0.045, -0.024), (0.045, 0.024), (-0.03, 0.024), (-0.052, 0.0)]
        verts = [U(x, y, 0.0015) for x, y in pts] + [U(x, y, -0.0015) for x, y in pts]
        faces = [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(i, i + 5, (i + 1) % 5 + 5, (i + 1) % 5) for i in range(5)]
        ob = mesh_obj(f"Card{c}", verts, faces); fix_normals(ob)
        finish(ob, n, "paper", subsurf=0, smooth=False); place(ob, n)

trunk(); lid(); pole(); lantern(); tray(); tags()
if 'after_props' in globals(): after_props()

# upper-body parts ride on the Chest node so they move with the hood when he breathes and snickers
CHEST = ("Mantle", "Scarf", "Pole", "Bar", "Sack", "Rug", "Pot", "Pan", "Strap", "HoodBack", "HoodSack", "Pack", "Spike")
for o in PARTS:
    if o.get("node") == "Body" and o.name.startswith(CHEST): o["node"] = "Chest"
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "figure.blend"))
print("parts", len(PARTS))
