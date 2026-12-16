# C "Le Semibot receleur": a battered robot of the game's own kind, hood thrown back on his shoulders so his round
# helmet and dark visor show, poncho with a striped band, metal arms and clamp hands, crates and a whip antenna on his back.
def bot_head():
    n = "Head"
    h = uvsphere("Helmet", (0, 0.0, 0.02), 1.0, scale=(0.17, 0.16, 0.165), seg=24, rings=16)
    finish(h, n, "botMetal", subsurf=1); to_node_space(h, n)
    v = uvsphere("Visor", (0, -0.035, 0.13), 1.0, scale=(0.145, 0.15, 0.07), seg=24, rings=14)
    finish(v, n, "visor", subsurf=1); to_node_space(v, n)
    rim = torus("VisorRim", (0, -0.035, 0.13), 1.0, 0.012, rot=(90, 0, 0), maj=32, mn=6)
    rim.scale = (0.15, 1, 0.155); bpy.ops.object.select_all(action='DESELECT'); rim.select_set(True); bpy.context.view_layer.objects.active = rim
    bpy.ops.object.transform_apply(scale=True)
    finish(rim, n, "iron", subsurf=0); to_node_space(rim, n)
    for sx in (-1, 1):
        e = cyl(f"Ear{sx}", (sx * 0.17, 0.0, 0.02), 0.05, 0.04, seg=16, rot=(0, 0, 90))
        finish(e, n, "iron", subsurf=0, bevel=0.006); to_node_space(e, n)
    a = cyl("Antenna", (0.06, 0.24, -0.03), 0.006, 0.16, seg=6, rot=(-10, 0, -12))
    finish(a, n, "iron", subsurf=0); to_node_space(a, n)
    b = uvsphere("AntennaBulb", (0.077, 0.32, -0.045), 0.02, seg=10, rings=6)
    finish(b, n, "brass", subsurf=1); to_node_space(b, n)
    # dents and a stitched patch: small plates riveted on the helmet
    p = box("HelmPatch", (-0.09, 0.1, 0.06), (0.07, 0.05, 0.01), rot=(-30, -30, 15))
    finish(p, n, "iron", subsurf=0, bevel=0.004); to_node_space(p, n)
    neck = cyl("NeckPipe", (0, -0.17, 0.0), 0.05, 0.1, seg=12)
    finish(neck, n, "iron", subsurf=0); to_node_space(neck, n)

def poncho():
    seg = 36
    def ring(y, rx, rz, zoff, hem=False):
        def f(th):
            s = round(th / math.tau * seg)
            fold = 1 + 0.05 * math.sin(th * 7)
            x = math.sin(th) * rx * fold; z = math.cos(th) * rz * fold + zoff
            yy = y - (0.02 * (s % 2) if hem else 0)
            return U(x, yy, z)
        return f
    rings = [ring(0.52, 0.5, 0.44, 0.08, hem=True), ring(0.7, 0.44, 0.38, 0.1), ring(0.92, 0.38, 0.32, 0.12),
             ring(1.08, 0.33, 0.28, 0.14), ring(1.16, 0.22, 0.2, 0.16)]
    ob = ring_cage("Poncho", rings, seg)
    finish(ob, "Body", "robe", subsurf=2, solidify=0.012, displace=0.008, disp_scale=0.12)
    band = ring_cage("PonchoBand", [ring(0.6, 0.48, 0.42, 0.09), ring(0.68, 0.455, 0.4, 0.095)], seg)
    for v in band.data.vertices: v.co *= 1.0
    finish(band, "Body", "rug", subsurf=1, solidify=0.016)
    for i in range(36):
        a = i / 36 * math.tau
        t = tube(f"Tassel{i}", [U(math.sin(a) * 0.5, 0.52, math.cos(a) * 0.44 + 0.08), U(math.sin(a) * 0.52, 0.45, math.cos(a) * 0.46 + 0.08)], [0.01, 0.006], seg=5)
        finish(t, "Body", "rope", subsurf=0)
    # the hood thrown back: a thick fold of cloth lying on the shoulders behind the head
    hb = torus("HoodBack", (0, 1.17, 0.12), 0.2, 0.065, rot=(-15, 0, 0), maj=24, mn=10)
    for v in hb.data.vertices:
        g = Vector((v.co.x, v.co.z, v.co.y))
        if g.z > 0.2: v.co.z -= 0.04       # front of the roll is lower, so it sits round the neck
    finish(hb, "Chest", "robe", subsurf=2, displace=0.01)
    flap = uvsphere("HoodSack", (0, 1.13, -0.08), 0.16, scale=(1.0, 0.9, 0.55), seg=16, rings=10)
    finish(flap, "Chest", "robe", subsurf=2)

def bot_body():
    torso = uvsphere("Torso", (0, 0.82, 0.12), 1.0, scale=(0.27, 0.36, 0.24), seg=24, rings=14)
    finish(torso, "Body", "botMetal", subsurf=1)
    for sx in (-1, 1):
        leg = cyl(f"Leg{sx}", (sx * 0.12, 0.27, 0.12), 0.06, 0.5, seg=12)
        finish(leg, "Body", "iron", subsurf=0, bevel=0.01)
        foot = box(f"Foot{sx}", (sx * 0.12, 0.04, 0.2), (0.13, 0.08, 0.22))
        finish(foot, "Body", "botMetal", subsurf=0, bevel=0.03)
    # cargo on his back: two crates and a duffel, strapped to a frame, with a whip antenna and a little flag
    c1 = box("Crate1", (0, 1.05, -0.32), (0.44, 0.34, 0.3), rot=(0, 4, 0)); finish(c1, "Body", "wood", subsurf=0, bevel=0.015)
    c2 = box("Crate2", (0.03, 1.36, -0.33), (0.34, 0.26, 0.26), rot=(0, -8, 3)); finish(c2, "Body", "woodDark", subsurf=0, bevel=0.012)
    for i, y in enumerate((1.0, 1.12, 1.3, 1.42)):
        st = box(f"CrateStrap{i}", (0, y, -0.32), (0.46 if y < 1.2 else 0.36, 0.03, 0.32)); finish(st, "Body", "leather2", subsurf=0, bevel=0.004)
    duf = cyl("CrateDuffel", (0, 1.56, -0.3), 0.08, 0.46, seg=14, rot=(0, 0, 90)); finish(duf, "Body", "burlap", subsurf=1)
    ant = cyl("AntennaWhip", (0.2, 1.85, -0.36), 0.006, 0.9, seg=6, rot=(-6, 0, -6)); finish(ant, "Body", "iron", subsurf=0)
    flag = box("AntennaFlag", (0.27, 2.2, -0.39), (0.14, 0.09, 0.004)); finish(flag, "Body", "scarf", subsurf=0)

def bot_arm(side):
    up = tube("ArmU" + side, [U(0, 0, -0.03), U(0, 0, 0.33)], [0.045, 0.04], seg=12)
    finish(up, "Upper" + side, "botMetal", subsurf=0, bevel=0.0); to_node_space(up, "Upper" + side)
    sh = uvsphere("ShoulderBall" + side, (0, 0, 0), 0.075, seg=14, rings=8); finish(sh, "Upper" + side, "iron", subsurf=1); to_node_space(sh, "Upper" + side)
    el = uvsphere("Elbow" + side, (0, 0, 0), 0.05, seg=12, rings=8); finish(el, "Fore" + side, "iron", subsurf=1); to_node_space(el, "Fore" + side)
    fo = tube("ArmF" + side, [U(0, 0, 0.0), U(0, 0, 0.3)], [0.04, 0.045], seg=12)
    finish(fo, "Fore" + side, "botMetal", subsurf=0); to_node_space(fo, "Fore" + side)
    cuff = tube("Cuff" + side, [U(0, 0, 0.27), U(0, 0, 0.33)], [0.055, 0.055], seg=12)
    finish(cuff, "Fore" + side, "iron", subsurf=0, bevel=0.004); to_node_space(cuff, "Fore" + side)

bot_body(); poncho(); bot_head(); scarf()
for s in ("R", "L"):
    bot_arm(s); hand(s, "botMetal", "iron", fat=1.3)
