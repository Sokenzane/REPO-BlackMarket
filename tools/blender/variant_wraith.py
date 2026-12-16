# B "Le Spectre": a floating, tattered cloak with nothing inside but the void, long pale hands,
# a chain of keys and price tags across his chest. Runs inside model.py (exec), so all helpers exist.
def wraith_cloak():
    seg = 40
    def ring(y, rx, rz, zoff, fold, hem=False, back=0.0):
        def f(th):
            s = round(th / math.tau * seg)
            ridge = 1.0 if s % 5 == 0 else (0.5 if s % 5 in (2, 3) else 0.1)
            k = 1 + fold * (ridge - 0.45)
            x = math.sin(th) * rx * k
            z = math.cos(th) * rz * k + zoff
            if math.cos(th) < 0: z -= back * (-math.cos(th))
            yy = y
            if hem:   # long ragged strips, longest at the back and sides, the front hem shorter
                strip = (s * 7919) % 11 / 10.0
                yy -= (0.05 + 0.17 * strip) * (0.6 + 0.4 * (1 - max(0, math.cos(th))))
                if s % 2: yy += 0.06
            return U(x, yy, z)
        return f
    rings = [ring(0.2, 0.47, 0.42, 0.0, 0.3, hem=True), ring(0.3, 0.45, 0.4, 0.01, 0.28),
             ring(0.5, 0.38, 0.33, 0.03, 0.2), ring(0.72, 0.31, 0.27, 0.06, 0.12),
             ring(0.92, 0.3, 0.27, 0.1, 0.06, back=0.04), ring(1.05, 0.32, 0.28, 0.14, 0.03, back=0.1),
             ring(1.15, 0.3, 0.25, 0.18, 0.0, back=0.12)]
    ob = ring_cage("Robe", rings, seg)
    finish(ob, "Body", "robe", subsurf=2, solidify=0.012, displace=0.012, disp_scale=0.1)
    # black inside so you never see through the open bottom: a dark cone you only notice as "nothing"
    inner = ring_cage("RobeVoid", [lambda th: U(math.sin(th) * 0.4, 0.18, math.cos(th) * 0.34),
                                   lambda th: U(math.sin(th) * 0.25, 0.75, math.cos(th) * 0.2 + 0.05)], 20, cap_top=True)
    finish(inner, "Body", "hoodIn", subsurf=0)
    # wisps of shadow trailing under the hem
    for i in range(7):
        a = i / 7 * math.tau + 0.3
        r = 0.3 + 0.06 * (i % 3)
        pts = [U(math.sin(a) * r, 0.2, math.cos(a) * r * 0.85), U(math.sin(a + 0.25) * (r + 0.05), 0.1, math.cos(a + 0.25) * (r + 0.05) * 0.85),
               U(math.sin(a + 0.55) * (r + 0.02), 0.02, math.cos(a + 0.55) * (r + 0.02) * 0.85)]
        t = tube(f"Wisp{i}", pts, [0.05, 0.03, 0.006], seg=6, flat=0.35)
        finish(t, "Body", "mantle", subsurf=1)

def key_chain():
    # a garland of keys and old price tags strung along the top edge of his open lid (faces the customer)
    n = "Lid"; Dd = 0.36
    N = 30
    pts = []
    for i in range(N + 1):
        t = i / N
        x = -0.46 + 0.92 * t
        sag = 0.07 * math.sin(math.pi * ((t * 2) % 1.0))     # two swags
        pts.append(Vector((x, -0.045, Dd - 0.02 - sag)))
    for i in range(N):
        c = (pts[i] + pts[i + 1]) / 2
        d = pts[i + 1] - pts[i]
        ang = math.degrees(math.atan2(d.z, d.x))
        l = torus(f"Link{i}", (c.x, c.y, c.z), 0.011, 0.0032, rot=(0 if i % 2 else 90, -ang, 0), maj=10, mn=4)
        finish(l, n, "iron", subsurf=0); place(l, n); l["placed"] = 1
    hang = [(3, "key"), (7, "tag"), (11, "key"), (15, "skull"), (19, "key"), (23, "tag"), (27, "key")]
    for j, (i, kind) in enumerate(hang):
        p = pts[i]
        if kind == "key":
            finish(torus(f"KeyBow{j}", (p.x, p.y, p.z - 0.025), 0.016, 0.004, rot=(90, 0, 0), maj=12, mn=4), n, "brass", subsurf=0)
            finish(cyl(f"KeyShaft{j}", (p.x, p.y, p.z - 0.08), 0.0045, 0.08, seg=6, rot=(90, 0, 0)), n, "brass", subsurf=0)
            finish(box(f"KeyBit{j}", (p.x + 0.011, p.y, p.z - 0.112), (0.018, 0.005, 0.016)), n, "brass", subsurf=0)
        elif kind == "tag":
            finish(box(f"Price{j}", (p.x, p.y - 0.002, p.z - 0.045), (0.05, 0.003, 0.065), rot=(0, 10 * (j % 2 * 2 - 1), 0)), n, "paper", subsurf=0)
        else:
            sk = uvsphere(f"Skull{j}", (p.x, p.y, p.z - 0.05), 0.03, scale=(1, 0.9, 1.05), seg=12, rings=8)
            finish(sk, n, "bone", subsurf=1)
            for sx in (-1, 1):
                e = uvsphere(f"SkullEye{j}{sx}", (p.x + sx * 0.011, p.y - 0.026, p.z - 0.048), 0.008, seg=8, rings=5)
                finish(e, n, "hoodIn", subsurf=0); place(e, n); e["placed"] = 1
        for o in PARTS:
            if o.get("node") == n and not o.get("placed") and o.name.startswith(("Key", "Price", "Skull")):
                place(o, n); o["placed"] = 1

def wraith_sleeve(side):
    up = tube("SleeveU" + side, [U(0, 0, -0.06), U(0, -0.01, 0.15), U(0, 0, 0.36)], [0.1, 0.09, 0.085], seg=10)
    finish(up, "Upper" + side, "robe", subsurf=2, displace=0.006); to_node_space(up, "Upper" + side)
    pts = [U(0, 0, -0.03), U(0, 0, 0.12), U(0, -0.01, 0.24), U(0, -0.03, 0.33)]
    fo = tube("SleeveF" + side, pts, [0.085, 0.095, 0.12, 0.15], seg=14, caps=False)
    for v in fo.data.vertices:
        if v.co.y > 0.3:
            k = random.random()
            v.co.y += 0.02 + 0.08 * k; v.co.z -= 0.04 * k
    finish(fo, "Fore" + side, "robe", subsurf=2, solidify=0.012); to_node_space(fo, "Fore" + side)
    w = tube("Wrist" + side, [U(0, 0, 0.2), U(0, 0, 0.33)], [0.024, 0.02], seg=8)
    finish(w, "Fore" + side, "ghost", subsurf=1); to_node_space(w, "Fore" + side)

def spikes():
    # torn mantle points rising off his shoulders like folded wings
    for sx in (-1, 1):
        for k, (dx, h, lean) in enumerate([(0.0, 0.3, 0.0), (0.08, 0.22, 0.08), (-0.07, 0.18, -0.05)]):
            base = Vector((sx * (0.34 + dx * 0.3), 1.1, 0.12 + dx))
            tipp = base + Vector((sx * (0.12 + lean), h, -0.08))
            mid = base.lerp(tipp, 0.5) + Vector((sx * 0.03, 0.0, 0.0))
            t = tube(f"Spike{sx}{k}", [U(*base), U(*mid), U(*tipp)], [0.06, 0.035, 0.004], seg=8, flat=0.35)
            finish(t, "Body", "mantle", subsurf=1, displace=0.006)

wraith_cloak(); shawl(); spikes(); hood(S=1.2, tip=(0.0, 0.55, -0.85), tiplen=1.2, flop=1.3)
for s in ("R", "L"):
    wraith_sleeve(s); hand(s, "ghost", "nail", fat=0.85)

after_props = key_chain
