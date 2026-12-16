# towering peddler's pile above his pack: birdcage, clock, umbrella, a string of bottles (Chest node via "Pack" prefix)
cx, cy, cz = 0.08, 1.7, -0.27
for i, y in enumerate((0.0, 0.2)):
    finish(torus(f"PackCageRing{i}", (cx, cy + y, cz), 0.09, 0.006, maj=20, mn=4), "Body", "brass", subsurf=0)
for i in range(10):
    a = i / 10 * math.tau
    finish(cyl(f"PackCageBar{i}", (cx + math.sin(a) * 0.09, cy + 0.1, cz + math.cos(a) * 0.09), 0.003, 0.2, seg=4), "Body", "brass", subsurf=0)
dome = uvsphere("PackCageDome", (cx, cy + 0.2, cz), 0.09, scale=(1, 0.6, 1), seg=16, rings=8)
finish(dome, "Body", "brass", subsurf=0, solidify=0.004)
finish(torus("PackCageHook", (cx, cy + 0.3, cz), 0.02, 0.004, rot=(90, 0, 0), maj=10, mn=4), "Body", "brass", subsurf=0)
bird = uvsphere("PackBird", (cx, cy + 0.06, cz), 0.035, scale=(0.8, 1, 1.3), seg=10, rings=6); finish(bird, "Body", "bone", subsurf=1)
finish(cyl("PackCageBase", (cx, cy - 0.01, cz), 0.095, 0.02, seg=20), "Body", "woodDark", subsurf=0, bevel=0.004)
# mantel clock leaning on the cage
ck = cyl("PackClock", (-0.17, 1.74, -0.3), 0.1, 0.05, seg=24, rot=(90, 12, 8)); finish(ck, "Body", "woodDark", subsurf=0, bevel=0.008)
cf = cyl("PackClockFace", (-0.165, 1.74, -0.27), 0.08, 0.01, seg=24, rot=(90, 12, 8)); finish(cf, "Body", "dial", subsurf=0)
cr = torus("PackClockRim", (-0.165, 1.74, -0.267), 0.083, 0.008, rot=(0, 12, 8), maj=24, mn=5); finish(cr, "Body", "brass", subsurf=0)
# umbrella sticking out diagonally
um = cyl("PackUmbrella", (0.3, 1.5, -0.3), 0.06, 0.55, seg=8, rot=(-12, 0, -28), r2=0.012); finish(um, "Body", "robe", subsurf=0)
uh = tube("PackUmbrellaHandle", [U(0.18, 1.26, -0.28), U(0.16, 1.2, -0.27), U(0.2, 1.17, -0.27)], [0.01, 0.01, 0.01], seg=6); finish(uh, "Body", "wood", subsurf=0)
# bottles strung on a rope between the poles
for i in range(4):
    x = -0.15 + i * 0.1
    y = 1.6 - 0.04 * math.sin(math.pi * i / 3)
    b = cyl(f"PackBottle{i}", (x, y - 0.06, -0.16), 0.022, 0.08, seg=8); finish(b, "Body", "glassGreen" if i % 2 else "brass", subsurf=1)
finish(tube("PackRope", [U(-0.2, 1.62, -0.16), U(0.0, 1.57, -0.16), U(0.2, 1.62, -0.16)], [0.005] * 3, seg=4), "Body", "rope", subsurf=0)
