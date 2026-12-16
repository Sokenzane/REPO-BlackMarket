# "Le Receleur" after Sokenzane's reference sheets: tall hunched drifter in a long patched, tattered coat over a green tunic,
# chunky knitted scarf, deep pointed hood with round glowing eyes, leather rucksack with bedroll, copper pipes,
# a valve wheel and a pressure gauge. ROBO=1 (default): R.E.P.O. style, brass mechanical arms and legs, hazard cuffs.
ROBO = os.environ.get("VARIANT", "repo2") == "repo2"
rnd = random.Random(11)
CHM = node_matrix("Chest")
def CH(x, y, z): return CHM @ U(x, y, z)          # chest-local game point -> Blender world (rest pose)

def loft(name, rows, closed=False):
    """rows: bottom->top lists of Blender points (same length). Open sheet unless closed."""
    n = len(rows[0]); verts = [p for r in rows for p in r]; faces = []
    for i in range(len(rows) - 1):
        for j in range(n if closed else n - 1):
            a = i * n + j; b = i * n + (j + 1) % n
            faces.append((a, a + n, b + n, b))
    ob = mesh_obj(name, verts, faces); fix_normals(ob); return ob

def patch_on(name, node, center, normal, w, h, mat, spin=0.0):
    """thin stitched patch sitting on a surface: center/normal in Blender world space"""
    nrm = normal.normalized()
    dg = bpy.context.evaluated_depsgraph_get()
    hit, loc, hn, idx, hob, _ = bpy.context.scene.ray_cast(dg, center + nrm * 0.6, -nrm)
    if hit and hob is not None and hob.get("mat") in ("coat", "leather", "tunic"):
        center = loc; nrm = hn.normalized() if hn.dot(nrm) > 0 else -hn.normalized()
    up = Vector((0, 0, 1)); side = up.cross(nrm)
    if side.length < 1e-3: side = Vector((1, 0, 0))
    side.normalize(); upv = nrm.cross(side).normalized()
    ca, sa = math.cos(spin), math.sin(spin)
    s2 = side * ca + upv * sa; u2 = upv * ca - side * sa
    c = center + nrm * 0.006
    pts = []
    for (x, y) in [(-1, -1), (1, -1), (1, 1), (-1, 1)]:
        pts.append(c + s2 * (x * w / 2 * (1 + 0.12 * rnd.random())) + u2 * (y * h / 2 * (1 + 0.12 * rnd.random())))
    ob = mesh_obj(name, pts, [(0, 1, 2, 3)])
    finish(ob, node, mat, subsurf=0, solidify=0.006, bevel=0.002)
    return ob

# ------------------------------------------------------------------ coat
def coat():
    cols = 56
    # skirt: hem to waist, open at the front, tattered hem with a back vent
    levels = [(0.12, 0.40, 0.33, 0.62), (0.3, 0.37, 0.3, 0.55), (0.52, 0.32, 0.26, 0.45), (0.74, 0.28, 0.22, 0.34),
              (0.92, 0.26, 0.2, 0.25), (1.06, 0.27, 0.205, 0.2)]
    rows = []
    for li, (y, rx, rz, gap) in enumerate(levels):
        r = []
        for j in range(cols):
            th = gap + (math.tau - 2 * gap) * j / (cols - 1)
            depth = 1 - li / (len(levels) - 1)
            fold = 1 + 0.07 * depth * math.sin(th * 9 + 0.7) + 0.03 * depth * math.sin(th * 23)
            x = math.sin(th) * rx * fold; z = math.cos(th) * rz * fold + 0.03 - 0.03 * (y - 0.6)
            yy = y
            if li == 0:
                tooth = (j % 4 == 0) * 0.07 + (j % 4 == 2) * 0.03 + 0.04 * rnd.random()
                back = abs(th - math.pi) < 0.07          # vent at the back
                yy = y - tooth + (0.18 if back else 0)
            r.append(U(x, yy, z))
        rows.append(r)
    sk = loft("CoatSkirt", rows)
    finish(sk, "Body", "coat", subsurf=2, solidify=0.014, displace=0.01, disp_scale=0.12)
    # front edges: thick folded placket on each side
    for side in (0, cols - 1):
        pts = [rows[i][side] for i in range(len(rows))]
        t = tube(f"CoatEdge{side}", pts, [0.016] * len(pts), seg=6, flat=0.35)
        finish(t, "Body", "coat", subsurf=1)
    # hip pockets with flaps
    for sx in (-1, 1):
        th = math.pi / 2 - sx * 0.0
        c = U(sx * 0.285, 0.8, 0.12); nrm = U(sx * 0.8, 0, 0.6)
        patch_on(f"PocketFlap{sx}", "Body", c, nrm, 0.15, 0.06, "coat", spin=0.05 * sx)
        patch_on(f"Pocket{sx}", "Body", c - Vector((0, 0, 0.06)), nrm, 0.14, 0.1, "coatIn")
    # upper coat (rides the chest): shoulders, open V front, collar
    ulev = [(-0.16, 0.27, 0.21, 0.24), (0.0, 0.3, 0.22, 0.3), (0.1, 0.34, 0.23, 0.36), (0.18, 0.31, 0.21, 0.42),
            (0.25, 0.2, 0.16, 0.5), (0.3, 0.13, 0.12, 0.55)]
    urows = []
    for (y, rx, rz, gap) in ulev:
        r = []
        for j in range(cols):
            th = gap + (math.tau - 2 * gap) * j / (cols - 1)
            back = max(0, -math.cos(th))
            x = math.sin(th) * rx; z = math.cos(th) * rz - 0.02 - 0.05 * back * (1 if y > 0 else 0.5)
            r.append(CH(x, y, z))
        urows.append(r)
    up = loft("CoatTop", urows)
    finish(up, "Chest", "coat", subsurf=2, solidify=0.014, displace=0.006, disp_scale=0.15)
    for side, sx in ((0, 1), (cols - 1, -1)):
        pts = [urows[i][side] for i in range(len(urows))]
        lap = tube(f"Lapel{side}", pts, [0.02, 0.03, 0.04, 0.045, 0.035, 0.02], seg=6, flat=0.3)
        finish(lap, "Chest", "coat", subsurf=1)
    # collar standing up behind the neck
    col = loft("Collar", [[CH(math.sin(t) * 0.15, 0.29, math.cos(t) * 0.13 - 0.03) for t in [math.pi * (0.35 + 1.3 * k / 15) for k in range(16)]],
                          [CH(math.sin(t) * 0.17, 0.39, math.cos(t) * 0.15 - 0.05) for t in [math.pi * (0.35 + 1.3 * k / 15) for k in range(16)]]])
    finish(col, "Chest", "coat", subsurf=1, solidify=0.016)
    # patches: a few on the coat, different cloths
    P = [("Body", U(-0.3, 0.42, -0.05), U(-0.9, 0, -0.2), 0.1, 0.13, "patchA"),
         ("Body", U(0.18, 0.3, -0.27), U(0.4, 0, -0.9), 0.12, 0.1, "patchB"),
         ("Body", U(-0.12, 0.66, -0.24), U(-0.3, 0, -0.9), 0.09, 0.09, "patchC"),
         ("Body", U(0.31, 0.25, 0.1), U(0.9, 0, 0.3), 0.08, 0.12, "patchC"),
         ("Chest", CH(-0.25, 0.05, -0.1), (CHM.to_3x3() @ U(-0.9, 0, -0.3)), 0.1, 0.08, "patchA"),
         ("Chest", CH(0.2, -0.05, 0.14), (CHM.to_3x3() @ U(0.6, 0, 0.8)), 0.07, 0.09, "patchB")]
    for i, (nd, c, nrm, w, h, m) in enumerate(P):
        patch_on(f"CoatPatch{i}", nd, c, nrm, w, h, m, spin=rnd.uniform(-0.3, 0.3))
    # dark inside of the coat so the open front never shows a hole
    inner = ring_cage("CoatInner", [lambda th: U(math.sin(th) * 0.36, 0.14, math.cos(th) * 0.3 + 0.03),
                                    lambda th: U(math.sin(th) * 0.24, 0.6, math.cos(th) * 0.19 + 0.04)], 24)
    finish(inner, "Body", "coatIn", subsurf=0)

# ------------------------------------------------------------------ tunic, belts
def tunic():
    rings = []
    for (y, r_, rz) in [(0.55, 0.23, 0.18), (0.75, 0.21, 0.16), (0.95, 0.22, 0.165), (1.12, 0.24, 0.18)]:
        def f(th, y=y, r_=r_, rz=rz):
            yy = y
            if y == 0.55:
                s = round(th / math.tau * 28); yy -= (s % 3 == 0) * 0.06 + 0.02 * rnd.random()
            return U(math.sin(th) * r_, yy, math.cos(th) * rz + 0.04)
        rings.append(f)
    t = ring_cage("Tunic", rings, 28); finish(t, "Body", "tunic", subsurf=2, solidify=0.008, displace=0.006)
    ut = ring_cage("TunicTop", [lambda th: CH(math.sin(th) * 0.25, -0.12, math.cos(th) * 0.19),
                                lambda th: CH(math.sin(th) * 0.27, 0.08, math.cos(th) * 0.2),
                                lambda th: CH(math.sin(th) * 0.14, 0.3, math.cos(th) * 0.12)], 28)
    finish(ut, "Chest", "tunic", subsurf=2, solidify=0.008)
    # cross-over fold of the tunic front
    fold = tube("TunicFold", [CH(-0.12, 0.27, 0.12), CH(0.0, 0.1, 0.2), CH(0.13, -0.1, 0.19)], [0.012, 0.016, 0.012], seg=6, flat=0.4)
    finish(fold, "Chest", "tunic", subsurf=1)
    # wrapped waist cloth + two leather belts, buckle, pouches, a hanging ring of keys
    for i, (y, rr) in enumerate([(0.98, 0.235), (1.03, 0.235)]):
        w = torus(f"Wrap{i}", (0, y, 0.04), 1.0, 0.03, maj=28, mn=6); w.scale = (rr, rr * 0.8, 1)
        bpy.context.view_layer.objects.active = w; bpy.ops.object.select_all(action='DESELECT'); w.select_set(True); bpy.ops.object.transform_apply(scale=True)
        finish(w, "Body", "bandage", subsurf=1, displace=0.004)
    def ring_belt(name, y, tilt, mat):
        rows = [[U(math.sin(t) * 0.25, y + 0.03 * math.sin(t) * tilt - 0.022, math.cos(t) * 0.2 + 0.04) for t in [k / 32 * math.tau for k in range(32)]],
                [U(math.sin(t) * 0.25, y + 0.03 * math.sin(t) * tilt + 0.022, math.cos(t) * 0.2 + 0.04) for t in [k / 32 * math.tau for k in range(32)]]]
        b = loft(name, rows, closed=True); finish(b, "Body", mat, subsurf=1, solidify=0.01, bevel=0.0); return b
    ring_belt("BeltA", 0.92, 1.0, "leather"); ring_belt("BeltB", 0.86, -1.5, "leather2")
    finish(box("BeltBuckle", (0.02, 0.92, 0.255), (0.06, 0.055, 0.012)), "Body", "brass", subsurf=0, bevel=0.005)
    for i, (x, z) in enumerate([(0.2, 0.18), (-0.21, 0.17)]):
        p = box(f"BeltPouch{i}", (x, 0.83, z), (0.08, 0.1, 0.05), rot=(0, 50 * (1 if x > 0 else -1), 0))
        finish(p, "Body", "leather", subsurf=1, bevel=0.012)
        f = box(f"BeltPouchFlap{i}", (x, 0.875, z + 0.008), (0.085, 0.035, 0.055), rot=(0, 50 * (1 if x > 0 else -1), 0))
        finish(f, "Body", "leather2", subsurf=1, bevel=0.01)
    finish(torus("KeyRing", (-0.1, 0.84, 0.25), 0.022, 0.004, rot=(90, 0, 0), maj=12, mn=4), "Body", "iron", subsurf=0)
    for k in range(3):
        finish(box(f"BeltKey{k}", (-0.1 + (k - 1) * 0.012, 0.79, 0.252), (0.008, 0.06, 0.003), rot=(0, 0, (k - 1) * 14)), "Body", "brass", subsurf=0)

# ------------------------------------------------------------------ legs
def legs():
    for sx in (-1, 1):
        hip = Vector((sx * 0.11, 0.86, 0.05)); knee = Vector((sx * 0.12, 0.48, 0.1)); ank = Vector((sx * 0.12, 0.11, 0.05))
        if ROBO:
            finish(tube(f"Thigh{sx}", [U(*hip), U(*knee)], [0.065, 0.055], seg=12), "Body", "iron", subsurf=1)
            finish(tube(f"ThighPlate{sx}", [U(*(hip + Vector((0, -0.06, 0.04)))), U(*(knee + Vector((0, 0.08, 0.05))))], [0.07, 0.058], seg=12, flat=0.7), "Body", "brass", subsurf=1, bevel=0.0)
            finish(cyl(f"Knee{sx}", tuple(knee), 0.055, 0.1, seg=16, rot=(0, 0, 90)), "Body", "iron", subsurf=0, bevel=0.01)
            finish(cyl(f"KneeCap{sx}", (knee.x + sx * 0.052, knee.y, knee.z), 0.035, 0.012, seg=14, rot=(0, 0, 90)), "Body", "brass", subsurf=0, bevel=0.004)
            finish(tube(f"Shin{sx}", [U(*knee), U(*ank)], [0.06, 0.045], seg=12), "Body", "brass", subsurf=1)
            finish(tube(f"ShinPiston{sx}", [U(knee.x, knee.y - 0.05, knee.z - 0.06), U(ank.x, ank.y + 0.1, ank.z - 0.05)], [0.012, 0.012], seg=6), "Body", "iron", subsurf=0)
            finish(box(f"Foot{sx}", (ank.x, 0.045, ank.z + 0.07), (0.12, 0.09, 0.24)), "Body", "brass", subsurf=1, bevel=0.025)
            finish(box(f"Sole{sx}", (ank.x, 0.012, ank.z + 0.07), (0.13, 0.024, 0.25)), "Body", "iron", subsurf=0, bevel=0.006)
            finish(cyl(f"Ankle{sx}", tuple(ank), 0.04, 0.09, seg=12, rot=(0, 0, 90)), "Body", "iron", subsurf=0)
        else:
            finish(tube(f"Thigh{sx}", [U(*hip), U(*knee)], [0.07, 0.06], seg=12), "Body", "tunic", subsurf=2)
            finish(tube(f"Shin{sx}", [U(*knee), U(*ank)], [0.06, 0.05], seg=12), "Body", "bandage", subsurf=2, displace=0.004)
            finish(tube(f"Boot{sx}", [U(ank.x, 0.3, ank.z), U(ank.x, 0.06, ank.z + 0.02), U(ank.x, 0.05, ank.z + 0.18)], [0.065, 0.06, 0.045], seg=12, flat=0.8), "Body", "leather", subsurf=2)

# ------------------------------------------------------------------ scarf
def scarf2():
    for i, (y, R, r, tilt) in enumerate([(0.2, 0.235, 0.075, 10), (0.26, 0.21, 0.07, -6), (0.31, 0.18, 0.06, 12)]):
        t = torus(f"Scarf{i}", (0, 0, 0), R, r, rot=(tilt, i * 25, 0), maj=28, mn=10)
        for v in t.data.vertices: v.co += v.co.normalized() * 0.008 * math.sin(v.co.x * 50 + v.co.y * 30)
        t.matrix_world = CHM @ Matrix.Translation(U(0, y, 0.03)) ; bpy.context.view_layer.update()
        bpy.ops.object.select_all(action='DESELECT'); t.select_set(True); bpy.context.view_layer.objects.active = t; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        finish(t, "Chest", "scarf", subsurf=1, displace=0.008, disp_scale=0.06)
    ends = [("ScarfEndL", [CH(-0.1, 0.2, 0.22), CH(-0.14, 0.05, 0.28), CH(-0.13, -0.12, 0.29), CH(-0.14, -0.32, 0.27)], [0.06, 0.07, 0.072, 0.075]),
            ("ScarfEndR", [CH(0.09, 0.2, 0.22), CH(0.13, 0.06, 0.27), CH(0.14, -0.1, 0.27)], [0.06, 0.065, 0.068])]
    for name, pts, rr in ends:
        t = tube(name, pts, rr, seg=10, flat=0.28)
        finish(t, "Chest", "scarf", subsurf=2, displace=0.006, disp_scale=0.06)
        end, prev = pts[-1], pts[-2]
        d = (end - prev).normalized()
        for k in range(9):
            x = (k - 4) / 4 * rr[-1] * 0.9
            side = d.cross(Vector((0, 1, 0))).normalized() if abs(d.y) < 0.9 else Vector((1, 0, 0))
            a = end + side * x
            fr = tube(f"{name}Fringe{k}", [a, a + d * (0.05 + 0.02 * rnd.random())], [0.007, 0.004], seg=4)
            finish(fr, "Chest", "scarf", subsurf=0)

# ------------------------------------------------------------------ rucksack
def pack():
    nd = "Chest"
    def B(name, c, s, mat, rot=(0, 0, 0), bev=0.03, sub=1):
        ob = box(name, (0, 0, 0), s, rot=rot); ob.matrix_world = CHM @ Matrix.Translation(U(*c)) @ ob.matrix_world
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        finish(ob, nd, mat, subsurf=sub, bevel=bev); return ob
    def T(name, pts, rr, mat, seg=10, flat=1.0, sub=1):
        finish(tube(name, [CH(*p) for p in pts], rr, seg=seg, flat=flat), nd, mat, subsurf=sub)
    def CY(name, c, r, h, mat, rot=(0, 0, 0), seg=16, r2=None, bev=0.0, sub=0):
        ob = cyl(name, (0, 0, 0), r, h, seg=seg, rot=rot, r2=r2); ob.matrix_world = CHM @ Matrix.Translation(U(*c)) @ ob.matrix_world
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        finish(ob, nd, mat, subsurf=sub, bevel=bev); return ob
    def TO(name, c, R, r, mat, rot=(0, 0, 0)):
        ob = torus(name, (0, 0, 0), R, r, rot=rot, maj=24, mn=6); ob.matrix_world = CHM @ Matrix.Translation(U(*c)) @ ob.matrix_world
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        finish(ob, nd, mat, subsurf=0); return ob
    B("PackBody", (0, 0.06, -0.36), (0.42, 0.5, 0.24), "leather", bev=0.05)
    B("PackFlap", (0, 0.29, -0.35), (0.44, 0.07, 0.27), "leather2", rot=(-6, 0, 0), bev=0.03)
    for sx in (-1, 1):
        B(f"PackPocket{sx}", (sx * 0.11, -0.03, -0.5), (0.17, 0.17, 0.07), "leather", bev=0.025)
        B(f"PackPocketFlap{sx}", (sx * 0.11, 0.05, -0.525), (0.18, 0.06, 0.035), "leather2", rot=(15, 0, 0), bev=0.012)
        B(f"PackSide{sx}", (sx * 0.235, -0.02, -0.36), (0.06, 0.2, 0.16), "leather", bev=0.02)
        B(f"PackStrapBack{sx}", (sx * 0.11, 0.2, -0.485), (0.03, 0.22, 0.012), "leather2", bev=0.003, sub=0)
        B(f"PackBuckle{sx}", (sx * 0.11, 0.13, -0.495), (0.045, 0.035, 0.01), "brass", bev=0.004, sub=0)
        # shoulder straps over the shoulders, down to the belt
        T(f"PackShoulderStrap{sx}", [(sx * 0.15, 0.2, -0.24), (sx * 0.2, 0.3, -0.02), (sx * 0.2, 0.2, 0.19), (sx * 0.17, -0.05, 0.23), (sx * 0.15, -0.2, 0.21)],
          [0.025] * 5, "leather2", seg=6, flat=0.28)
    B("PackPatch", (0.06, -0.1, -0.54), (0.1, 0.08, 0.008), "canvas", rot=(0, 0, 8), bev=0.002, sub=0)
    # bedroll on top
    CY("PackRoll", (0, 0.4, -0.33), 0.085, 0.56, "canvas", rot=(0, 0, 90), seg=20, sub=1)
    for sx in (-1, 1):
        CY(f"PackRollEnd{sx}", (sx * 0.282, 0.4, -0.33), 0.07, 0.01, "coatIn", rot=(0, 0, 90), seg=18)
        TO(f"PackRollTie{sx}", (sx * 0.16, 0.4, -0.33), 0.09, 0.008, "leather2", rot=(0, 0, 90))
    # copper pipes with elbows, valve wheel on the right one
    for sx in (-1, 1):
        x = sx * 0.17
        T(f"PackPipe{sx}", [(x, 0.2, -0.27), (x, 0.55, -0.27), (x, 0.6, -0.27), (x + sx * 0.03, 0.63, -0.27), (x + sx * 0.1, 0.635, -0.27)],
          [0.024] * 5, "copper", seg=10, sub=1)
        CY(f"PackPipeCollar{sx}", (x, 0.45, -0.27), 0.03, 0.03, "iron", seg=12)
        CY(f"PackPipeCap{sx}", (x + sx * 0.105, 0.635, -0.27), 0.03, 0.02, "iron", rot=(0, 0, 90), seg=12)
    TO("PackValve", (0.17, 0.52, -0.235), 0.045, 0.008, "iron", rot=(90, 0, 0))
    for k in range(3):
        a = k / 3 * math.pi
        T(f"PackValveSpoke{k}", [(0.17 + math.cos(a) * 0.045, 0.52 + math.sin(a) * 0.045, -0.235), (0.17 - math.cos(a) * 0.045, 0.52 - math.sin(a) * 0.045, -0.235)], [0.005, 0.005], "iron", seg=4, sub=0)
    # pressure gauge on the right side
    CY("PackGauge", (0.27, 0.1, -0.36), 0.05, 0.03, "brass", rot=(0, 0, 90), seg=20, bev=0.004)
    CY("PackGaugeFace", (0.286, 0.1, -0.36), 0.04, 0.004, "dial", rot=(0, 0, 90), seg=20)
    T("PackGaugeNeedle", [(0.289, 0.1, -0.36), (0.289, 0.13, -0.34)], [0.003, 0.002], "iron", seg=4, sub=0)
    # hanging bits: canteen, cable coil, carabiner and keys
    CY("PackCanteen", (-0.26, -0.18, -0.38), 0.05, 0.14, "iron", seg=14, bev=0.01, sub=1)
    TO("PackCable", (0.14, -0.24, -0.47), 0.05, 0.01, "patchA", rot=(80, 0, 10))
    TO("PackCarabiner", (-0.05, -0.23, -0.49), 0.022, 0.004, "iron", rot=(90, 0, 0))
    for k in range(2):
        B(f"PackKey{k}", (-0.05 + k * 0.015, -0.285, -0.49), (0.008, 0.07, 0.003), "brass", rot=(0, 0, (k - 0.5) * 20), bev=0.0, sub=0)

# ------------------------------------------------------------------ arms and hands
def arm(side):
    sx = 1 if side == "R" else -1
    U_, F_ = "Upper" + side, "Fore" + side
    up = tube("Sleeve" + side, [U(0, 0, -0.06), U(0, -0.005, 0.18), U(0, 0, 0.4)], [0.09, 0.08, 0.078], seg=14)
    finish(up, U_, "coat", subsurf=2, displace=0.006); to_node_space(up, U_)
    fo = tube("SleeveF" + side, [U(0, 0, -0.04), U(0, 0, 0.12), U(0, 0, 0.24)], [0.078, 0.08, 0.085], seg=14, caps=False)
    finish(fo, F_, "coat", subsurf=2, solidify=0.012); to_node_space(fo, F_)
    if ROBO:
        cuff = tube("Cuff" + side, [U(0, 0, 0.21), U(0, 0, 0.29)], [0.092, 0.092], seg=16)
        finish(cuff, F_, "hazard", subsurf=0, bevel=0.006); to_node_space(cuff, F_)
        fa = tube("ForeMech" + side, [U(0, 0, 0.26), U(0, 0, 0.35)], [0.042, 0.036], seg=12)
        finish(fa, F_, "brass", subsurf=0); to_node_space(fa, F_)
        for k, a in enumerate((0.6, 2.4)):
            p = tube(f"ForePiston{side}{k}", [U(math.cos(a) * 0.04, math.sin(a) * 0.04, 0.27), U(math.cos(a) * 0.03, math.sin(a) * 0.03, 0.36)], [0.008, 0.008], seg=6)
            finish(p, F_, "iron", subsurf=0); to_node_space(p, F_)
        wr = uvsphere("WristBall" + side, (0, 0, 0.365), 0.035, seg=12, rings=8); finish(wr, F_, "iron", subsurf=0); to_node_space(wr, F_)
        pa = uvsphere("Pauldron" + side, (sx * 0.02, 0.03, 0.02), 1.0, scale=(0.11, 0.1, 0.13), seg=18, rings=10)
        finish(pa, U_, "brass", subsurf=1, solidify=0.01); to_node_space(pa, U_)
        for k in range(4):
            a = k / 4 * math.tau
            rv = uvsphere(f"Rivet{side}{k}", (sx * 0.02 + math.cos(a) * 0.075, 0.03 + 0.07, 0.02 + math.sin(a) * 0.09), 0.009, seg=6, rings=4)
            finish(rv, U_, "iron", subsurf=0); to_node_space(rv, U_)
        hand(side, "brass", "iron", fat=1.45)
        for nm in ("Palm", "Knuckle"):
            pass
    else:
        cuff = tube("Cuff" + side, [U(0, 0, 0.2), U(0, 0, 0.27)], [0.09, 0.088], seg=16)
        finish(cuff, F_, "coat", subsurf=1); to_node_space(cuff, F_)
        w = tube("Wrap" + side, [U(0, 0, 0.24), U(0, 0, 0.37)], [0.034, 0.03], seg=8)
        finish(w, F_, "bandage", subsurf=1, displace=0.004); to_node_space(w, F_)
        hand(side, "skin", "nail", fat=1.25)

# ------------------------------------------------------------------ hood patches
def hood_patches():
    for i, (x, y, z, ny, w, h, m) in enumerate([(0.27, 0.06, -0.06, 0.0, 0.08, 0.1, "patchA"), (-0.25, 0.16, -0.14, 0.2, 0.07, 0.07, "patchC"),
                                                (0.0, 0.25, -0.24, 0.6, 0.09, 0.07, "patchB")]):
        M = node_matrix("Head")
        c = M @ U(x * 1.12, y * 1.12, z * 1.12); nrm = M.to_3x3() @ U(x, ny, z)
        patch_on(f"HoodPatch{i}", "Head", c, nrm, w, h, m, spin=rnd.uniform(-0.4, 0.4))

coat(); tunic(); legs(); scarf2(); pack()
hood(S=0.95, mat="hood", tip=(0.0, 0.85, -0.5), tiplen=0.75, flop=0.2, bell=False)
hood_patches()
for s in ("R", "L"):
    arm(s)
