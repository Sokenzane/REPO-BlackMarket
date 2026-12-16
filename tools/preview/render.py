import bpy, json, sys, math, os
import numpy as np
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--")+1:]
scene_dir, out_png = argv[0], argv[1]
cam_pos = [float(x) for x in argv[2].split(",")] if len(argv) > 2 else [0.95, 1.45, 3.1]
cam_at = [float(x) for x in argv[3].split(",")] if len(argv) > 3 else [0.0, 0.85, 0.75]
res = argv[4] if len(argv) > 4 else "1280x800"
RW, RH = map(int, res.split("x"))
data = json.load(open(os.path.join(scene_dir, "scene.json")))

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def R(x, y, z):  # Unity (left-handed, Y up) -> Blender (right-handed, Z up)
    return Vector((x, z, y))

imgs = {}
def tex_image(kind):
    if kind in imgs: return imgs[kind]
    raw = np.fromfile(os.path.join(scene_dir, kind + ".raw"), dtype=np.uint8).reshape(-1, 3).astype(np.float32) / 255.0
    if kind == "@atlas": raw = np.where(raw <= 0.04045, raw / 12.92, ((raw + 0.055) / 1.055) ** 2.4)   # sRGB bytes
    else: raw = raw / 0.6
    side = int(round(raw.shape[0] ** 0.5))
    rgba = np.ones((raw.shape[0], 4), dtype=np.float32); rgba[:, :3] = raw
    img = bpy.data.images.new(kind, side, side, float_buffer=True)
    img.pixels.foreach_set(rgba.ravel())
    imgs[kind] = img
    return img

mats = {}
def material(name, glow):
    key = (name, round(glow, 3))
    if key in mats: return mats[key]
    spec = data["mats"][name]
    m = bpy.data.materials.new(f"{name}_{glow:.2f}")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    a = spec["a"]
    bsdf.inputs["Base Color"].default_value = (a[0], a[1], a[2], 1)
    bsdf.inputs["Roughness"].default_value = max(0.05, 1 - spec["g"])
    bsdf.inputs["Metallic"].default_value = spec["m"]
    if spec["tex"] and spec["tex"] != "None" and spec["tex"] != "":
        img = tex_image(spec["tex"])
        ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = img
        uv = nt.nodes.new("ShaderNodeTexCoord")
        mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (spec["tile"], spec["tile"], 1)
        nt.links.new(uv.outputs["UV"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], ti.inputs["Vector"])
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["A"].default_value = (a[0], a[1], a[2], 1)
        nt.links.new(ti.outputs["Color"], mix.inputs["B"])
        nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    e = spec["e"]
    g = glow if spec["dyn"] else 1.0
    mx = max(e) * g
    if mx > 0:
        bsdf.inputs["Emission Color"].default_value = (e[0]/max(e), e[1]/max(e), e[2]/max(e), 1)
        bsdf.inputs["Emission Strength"].default_value = mx * 2.0
    mats[key] = m
    return m

for o in data["objects"]:
    mm = o["m"]
    O = (mm[0], mm[1], mm[2]); ex = mm[3:6]; ey = mm[6:9]; ez = mm[9:12]
    def W(p):
        x = O[0] + ex[0]*p[0] + ey[0]*p[1] + ez[0]*p[2]
        y = O[1] + ex[1]*p[0] + ey[1]*p[1] + ez[1]*p[2]
        z = O[2] + ex[2]*p[0] + ey[2]*p[1] + ez[2]*p[2]
        return R(x, y, z)
    if "v" in o:
        v = o["v"]; verts = [W((v[i], v[i+1], v[i+2])) for i in range(0, len(v), 3)]
        t = o["t"]; faces = [(t[i], t[i+2], t[i+1]) for i in range(0, len(t), 3)]
        me = bpy.data.meshes.new(o["name"])
        me.from_pydata([tuple(p) for p in verts], [], faces)
        uvl = me.uv_layers.new()
        uvs = o["uv"]
        for poly in me.polygons:
            for li in poly.loop_indices:
                vi = me.loops[li].vertex_index
                uvl.data[li].uv = (uvs[2*vi], uvs[2*vi+1])
        me.update()
        ob = bpy.data.objects.new(o["name"], me)
        sc.collection.objects.link(ob)
        ob.data.materials.append(material(o["mat"], o["glow"]))
        if not o.get("shadow", True): ob.visible_shadow = False
        if "n" in o:
            nv = o["n"]
            def WN(q):
                x = ex[0]*q[0] + ey[0]*q[1] + ez[0]*q[2]; y = ex[1]*q[0] + ey[1]*q[1] + ez[1]*q[2]; z = ex[2]*q[0] + ey[2]*q[1] + ez[2]*q[2]
                return R(x, y, z).normalized()
            for p in me.polygons: p.use_smooth = True
            me.normals_split_custom_set_from_vertices([WN((nv[i], nv[i+1], nv[i+2])) for i in range(0, len(nv), 3)])
        elif o["smooth"]:
            for p in me.polygons: p.use_smooth = True
            # weld seams for smooth shading
            import bmesh
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0004); bm.to_mesh(me); bm.free()
            for p in me.polygons: p.use_smooth = True
    if "light" in o:
        l = o["light"]
        p = W((0, 0, 0))
        power = l[4] * o["glow"] * (l[3] ** 2) * 1.2
        if power > 0.001:
            ld = bpy.data.lights.new(o["name"], 'POINT'); ld.energy = power; ld.color = (l[0], l[1], l[2]); ld.shadow_soft_size = 0.02
            lo = bpy.data.objects.new(o["name"] + "_L", ld); lo.location = p; sc.collection.objects.link(lo)
    if "text" in o and o["text"]:
        cu = bpy.data.curves.new(o["name"], 'FONT'); cu.body = o["text"]; cu.size = o["tsize"] * 1.35; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
        tob = bpy.data.objects.new(o["name"] + "_T", cu)
        X = -R(*ex).normalized(); Y = R(*ey).normalized(); Z = R(*ez).normalized()
        M = Matrix((X, Y, Z)).transposed().to_4x4(); M.translation = W((0, 0, 0)) + Z * 0.0015
        tob.matrix_world = M
        tm = bpy.data.materials.new("ink"); tm.use_nodes = True
        tm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*o["tcol"], 1)
        cu.materials.append(tm)
        sc.collection.objects.link(tob)

# room: floor and walls (dark, grimy)
def plane(name, loc, rot, size, col):
    bpy.ops.mesh.primitive_plane_add(size=size, location=loc, rotation=rot)
    ob = bpy.context.object; ob.name = name
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = 0.8
    n = m.node_tree.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 6
    mx = m.node_tree.nodes.new("ShaderNodeMix"); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs["Factor"].default_value=0.6
    mx.inputs["A"].default_value = (*col, 1)
    m.node_tree.links.new(n.outputs["Color"], mx.inputs["B"]); m.node_tree.links.new(mx.outputs["Result"], b.inputs["Base Color"])
    ob.data.materials.append(m)
plane("Floor", (0, 1, 0), (0, 0, 0), 12, (0.16, 0.13, 0.11))
plane("Wall", (0, -0.55, 3), (math.radians(90), 0, 0), 12, (0.13, 0.13, 0.15))
plane("WallL", (-2.2, 1, 3), (0, math.radians(90), 0), 12, (0.12, 0.12, 0.14))

world = bpy.data.worlds.new("w"); sc.world = world; world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.02, 0.025, 0.04, 1)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.35

if os.environ.get("FILL"):
    ld = bpy.data.lights.new("fill", 'AREA'); ld.energy = float(os.environ["FILL"]); ld.size = 2
    lo = bpy.data.objects.new("fill", ld); sc.collection.objects.link(lo); lo.location = R(*cam_pos) + Vector((0.5, 0, 0.6))
    lo.rotation_euler = (R(*cam_at) - lo.location).to_track_quat('-Z', 'Y').to_euler()
cam = bpy.data.cameras.new("cam"); cam.lens = 30
co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
co.location = R(*cam_pos)
d = R(*cam_at) - co.location
co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = int(os.environ.get("SAMPLES", "64"))
sc.cycles.use_denoising = True
sc.render.resolution_x = RW; sc.render.resolution_y = RH
sc.view_settings.view_transform = 'AgX'
sc.view_settings.look = 'AgX - Medium High Contrast'
sc.render.filepath = out_png
bpy.ops.render.render(write_still=True)
print("rendered", out_png)
