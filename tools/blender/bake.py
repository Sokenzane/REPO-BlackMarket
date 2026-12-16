# Paints procedural materials, bakes colour + AO into one atlas, exports per-node meshes for the mod.
import bpy, bmesh, json, math, os, sys, struct, gzip
import numpy as np
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--")+1:]
blend, out = a[0], a[1]
SIZE = int(a[2]) if len(a) > 2 else 1024
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
REST = json.load(open(os.environ.get("BK_REST", "rest.json")))
def U(x,y,z): return Vector((x,z,y))
def node_matrix(name):
    r = REST[name]
    o = U(r[0], r[1], r[2]); X = U(r[3], r[4], r[5]); Y = U(r[6], r[7], r[8]); Z = U(r[9], r[10], r[11])
    m = Matrix((X, Z, Y)).transposed().to_4x4(); m.translation = o
    return m

parts = [o for o in sc.objects if o.type == 'MESH' and "node" in o]
# apply modifiers
for o in parts:
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        try: bpy.ops.object.modifier_apply(modifier=m.name)
        except Exception as e: print("mod fail", o.name, m.name, e)
# polygon budget: collapse-decimate the dense cloth and cage meshes (keeps the silhouette, drops flat-area density)
budget = float(os.environ.get("DECIMATE", "0"))
if budget:
    for o in parts:
        t = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if t > 600:
            r = max(0.25, min(1.0, (600 + (t - 600) * budget) / t))
            d = o.modifiers.new("dec", 'DECIMATE'); d.ratio = r
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier="dec")

# ---------------- materials ----------------
PAL = {
 "robe": dict(c=(0.085,0.055,0.065), c2=(0.05,0.03,0.04), scale=9, streak=True, grime=True),
 "mantle": dict(c=(0.055,0.045,0.055), c2=(0.03,0.025,0.03), scale=10, streak=True, grime=True),
 "scarf": dict(c=(0.42,0.27,0.06), c2=(0.3,0.06,0.04), stripes=14),
 "leather": dict(c=(0.24,0.12,0.05), c2=(0.12,0.06,0.025), scale=25),
 "leather2": dict(c=(0.11,0.06,0.03), c2=(0.06,0.035,0.02), scale=25),
 "brass": dict(c=(0.6,0.45,0.17), c2=(0.22,0.25,0.14), scale=12),
 "iron": dict(c=(0.075,0.075,0.08), c2=(0.22,0.09,0.03), scale=15),
 "wood": dict(c=(0.32,0.18,0.08), c2=(0.17,0.09,0.04), wood=True),
 "woodDark": dict(c=(0.13,0.075,0.04), c2=(0.07,0.04,0.02), wood=True),
 "velvet": dict(c=(0.3,0.025,0.045), c2=(0.16,0.01,0.025), scale=30),
 "burlap": dict(c=(0.4,0.32,0.2), c2=(0.25,0.19,0.11), scale=60),
 "rope": dict(c=(0.48,0.38,0.24), c2=(0.3,0.22,0.13), scale=80),
 "rug": dict(c=(0.42,0.07,0.05), c2=(0.6,0.45,0.15), stripes=10),
 "skin": dict(c=(0.29,0.31,0.25), c2=(0.17,0.17,0.14), scale=40),
 "nail": dict(c=(0.04,0.035,0.03), c2=(0.02,0.02,0.02), scale=10),
 "bandage": dict(c=(0.55,0.5,0.4), c2=(0.3,0.25,0.17), scale=20, grime=True),
 "bone": dict(c=(0.7,0.65,0.5), c2=(0.45,0.4,0.3), scale=20),
 "glassGreen": dict(c=(0.12,0.4,0.18), c2=(0.05,0.2,0.08), scale=5),
 "paper": dict(c=(0.74,0.66,0.48), c2=(0.5,0.4,0.25), scale=6),
 "dial": dict(c=(0.85,0.8,0.65), c2=(0.6,0.55,0.42), scale=6),
 "hoodIn": dict(c=(0.01,0.008,0.01), c2=(0.0,0.0,0.0), scale=5),
}
PAL["ghost"] = dict(c=(0.52,0.58,0.56), c2=(0.3,0.36,0.37), scale=30)
PAL["botMetal"] = dict(c=(0.5,0.27,0.04), c2=(0.1,0.09,0.08), scale=14, grime=True)
PAL["visor"] = dict(c=(0.008,0.01,0.014), c2=(0.02,0.03,0.04), scale=4)
V = os.environ.get("VARIANT", "peddler")
if V == "wraith":
    PAL["robe"] = dict(c=(0.03,0.045,0.05), c2=(0.012,0.02,0.024), scale=9, streak=True, grime=True)
    PAL["mantle"] = dict(c=(0.02,0.028,0.032), c2=(0.008,0.012,0.014), scale=10, streak=True, grime=True)
    PAL["velvet"] = dict(c=(0.03,0.12,0.1), c2=(0.01,0.05,0.04), scale=30)
    PAL["wood"] = dict(c=(0.11,0.07,0.05), c2=(0.05,0.03,0.02), wood=True)
if V in ("repo2", "drifter2"):
    PAL["coat"] = dict(c=(0.045,0.037,0.03), c2=(0.02,0.016,0.013), scale=8, streak=True, grime=True)
    PAL["hood"] = dict(c=(0.022,0.018,0.016), c2=(0.008,0.007,0.006), scale=8, streak=True, grime=True)
    PAL["coatIn"] = dict(c=(0.03,0.025,0.02), c2=(0.015,0.012,0.01), scale=8)
    PAL["patchA"] = dict(c=(0.16,0.1,0.05), c2=(0.08,0.05,0.025), scale=20, grime=True)
    PAL["patchB"] = dict(c=(0.09,0.1,0.06), c2=(0.045,0.05,0.03), scale=20, grime=True)
    PAL["patchC"] = dict(c=(0.12,0.115,0.1), c2=(0.06,0.055,0.05), scale=20, grime=True)
    PAL["tunic"] = dict(c=(0.11,0.12,0.06), c2=(0.05,0.055,0.03), scale=12, streak=True, grime=True)
    PAL["scarf"] = dict(c=(0.17,0.15,0.08), c2=(0.09,0.08,0.04), stripes=60, dir='Y', thr=0.5)
    PAL["brass"] = dict(c=(0.5,0.36,0.12), c2=(0.18,0.12,0.05), scale=14, grime=True)
    PAL["copper"] = dict(c=(0.45,0.18,0.08), c2=(0.12,0.2,0.15), scale=10)
    PAL["hazard"] = dict(c=(0.62,0.45,0.03), c2=(0.02,0.02,0.02), stripes=10, dir='DIAGONAL', thr=0.5)
    PAL["canvas"] = dict(c=(0.3,0.27,0.18), c2=(0.17,0.15,0.1), scale=30, grime=True)
    PAL["leather"] = dict(c=(0.25,0.12,0.05), c2=(0.12,0.055,0.025), scale=22, grime=True)
    PAL["wood"] = dict(c=(0.16,0.13,0.11), c2=(0.22,0.09,0.03), scale=12, grime=True)
    PAL["velvet"] = dict(c=(0.26,0.03,0.04), c2=(0.12,0.01,0.02), scale=30)
if V == "bot":
    PAL["robe"] = dict(c=(0.13,0.12,0.05), c2=(0.06,0.055,0.025), scale=9, streak=True, grime=True)
    PAL["scarf"] = dict(c=(0.4,0.05,0.03), c2=(0.2,0.02,0.02), stripes=14)
img = bpy.data.images.new("atlas_col", SIZE, SIZE, alpha=False); img.colorspace_settings.name = 'sRGB'
img_ao = bpy.data.images.new("atlas_ao", SIZE, SIZE, alpha=False); img_ao.colorspace_settings.name = 'Non-Color'
mats = {}
def make_mat(k):
    spec = PAL.get(k, dict(c=(0.5,0.5,0.5), c2=(0.3,0.3,0.3), scale=10))
    m = bpy.data.materials.new("bk_"+k); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; L = nt.links
    bsdf = N["Principled BSDF"]
    tc = N.new("ShaderNodeTexCoord")
    if spec.get("wood"):
        t = N.new("ShaderNodeTexWave"); t.wave_type='BANDS'; t.bands_direction='X'; t.inputs["Scale"].default_value=6; t.inputs["Distortion"].default_value=6; t.inputs["Detail"].default_value=4
        L.new(tc.outputs["Object"], t.inputs["Vector"]); fac = t.outputs["Fac"]
    elif spec.get("stripes"):
        t = N.new("ShaderNodeTexWave"); t.wave_type='BANDS'; t.bands_direction=spec.get('dir','Z'); t.inputs["Scale"].default_value=spec["stripes"]; t.wave_profile='SAW'
        L.new(tc.outputs["Object"], t.inputs["Vector"])
        mr = N.new("ShaderNodeMath"); mr.operation='GREATER_THAN'; mr.inputs[1].default_value=spec.get('thr',0.8)
        L.new(t.outputs["Fac"], mr.inputs[0]); fac = mr.outputs[0]
    else:
        t = N.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value=spec.get("scale",10); t.inputs["Detail"].default_value=6
        L.new(tc.outputs["Object"], t.inputs["Vector"])
        cr = N.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value=0.35; cr.inputs["From Max"].default_value=0.7
        L.new(t.outputs["Fac"], cr.inputs["Value"]); fac = cr.outputs["Result"]
    mix = N.new("ShaderNodeMix"); mix.data_type='RGBA'
    mix.inputs["A"].default_value=(*spec["c"],1); mix.inputs["B"].default_value=(*spec["c2"],1)
    L.new(fac, mix.inputs["Factor"])
    col = mix.outputs["Result"]
    if spec.get("streak"):
        s2 = N.new("ShaderNodeTexWave"); s2.wave_type='BANDS'; s2.bands_direction='X'; s2.inputs["Scale"].default_value=18; s2.inputs["Distortion"].default_value=3
        L.new(tc.outputs["Object"], s2.inputs["Vector"])
        m2 = N.new("ShaderNodeMix"); m2.data_type='RGBA'; m2.blend_type='MULTIPLY'; m2.inputs["Factor"].default_value=0.25
        L.new(col, m2.inputs["A"]); L.new(s2.outputs["Color"], m2.inputs["B"]); col = m2.outputs["Result"]
    if spec.get("grime"):
        # darker, dirtier toward the floor
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(N.new("ShaderNodeNewGeometry").outputs["Position"], sep.inputs[0])
        mr = N.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value=0.0; mr.inputs["From Max"].default_value=0.5
        mr.inputs["To Min"].default_value=0.45; mr.inputs["To Max"].default_value=1.0
        L.new(sep.outputs["Z"], mr.inputs["Value"])
        m3 = N.new("ShaderNodeMix"); m3.data_type='RGBA'; m3.blend_type='MULTIPLY'; m3.inputs["Factor"].default_value=1.0
        L.new(col, m3.inputs["A"]); L.new(mr.outputs["Result"], m3.inputs["B"]); col = m3.outputs["Result"]
    L.new(col, bsdf.inputs["Base Color"])
    it = N.new("ShaderNodeTexImage"); it.image = img; N.active = it; it.select = True
    m["it"] = it.name
    return m
for o in parts:
    k = o["mat"]
    if k not in mats: mats[k] = make_mat(k)
    o.data.materials.clear(); o.data.materials.append(mats[k])

# ---------------- UV atlas ----------------
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, scale_to_bounds=False)
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------- bake ----------------
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
sc.cycles.samples = 16
sc.render.bake.margin = 4
sc.render.bake.use_clear = True
bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})
img.filepath_raw = os.path.join(out, "atlas_col.png"); img.file_format='PNG'; img.save()
for m in mats.values():
    m.node_tree.nodes[m["it"]].image = img_ao
sc.cycles.samples = 48
w = bpy.data.worlds.new("w"); sc.world = w
bpy.ops.object.bake(type='AO')
img_ao.filepath_raw = os.path.join(out, "atlas_ao.png"); img_ao.file_format='PNG'; img_ao.save()
import subprocess; subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)),"combine.py"), out], check=True)

# ---------------- export ----------------
groups = {}
for o in parts:
    groups.setdefault(o["node"], []).append(o)
blob = bytearray(b"BMV1")
blob += struct.pack("<i", len(groups))
total_tris = 0
for node, objs in groups.items():
    inv = node_matrix(node).inverted()
    rot = inv.to_3x3()
    verts, idx, key = [], [], {}
    for o in objs:
        me = o.data
        me.calc_loop_triangles()
        uvl = me.uv_layers.active.data
        mw = o.matrix_world; nw = mw.to_3x3().inverted().transposed()
        cn = me.corner_normals
        for tri in me.loop_triangles:
            ids = []
            for li in tri.loops:
                vi = me.loops[li].vertex_index
                p = inv @ (mw @ me.vertices[vi].co)
                n = (rot @ (nw @ cn[li].vector)).normalized()
                uv = uvl[li].uv
                g = (p.x, p.z, p.y, n.x, n.z, n.y, uv.x, uv.y)
                k = tuple(round(x, 5) for x in g)
                if k not in key:
                    key[k] = len(verts); verts.append(g)
                ids.append(key[k])
            idx += [ids[0], ids[2], ids[1]]   # mirror swizzle flips winding
    total_tris += len(idx) // 3
    nb = node.encode()
    blob += struct.pack("<i", len(nb)) + nb + struct.pack("<ii", len(verts), len(idx))
    for g in verts: blob += struct.pack("<8f", *g)
    blob += struct.pack(f"<{len(idx)}i", *idx)
with gzip.open(os.path.join(out, "vendor_mesh.bin.gz"), "wb") as f: f.write(bytes(blob))
print("nodes", len(groups), "tris", total_tris, "bytes", len(blob))
