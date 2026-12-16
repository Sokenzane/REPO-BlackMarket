import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index("--")+1:]
blend, out = a[0], a[1]
cam_pos = [float(x) for x in a[2].split(",")]; cam_at = [float(x) for x in a[3].split(",")]
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
def U(x,y,z): return Vector((x,z,y))
COL = {"robe":(0.16,0.11,0.12),"mantle":(0.12,0.09,0.1),"scarf":(0.55,0.38,0.1),"leather":(0.3,0.17,0.08),"leather2":(0.18,0.1,0.05),
 "brass":(0.65,0.5,0.2),"glassGreen":(0.2,0.6,0.3),"wood":(0.35,0.22,0.12),"burlap":(0.45,0.37,0.24),"rope":(0.55,0.45,0.3),"rug":(0.5,0.12,0.1),
 "iron":(0.12,0.12,0.13),"hoodIn":(0.01,0.01,0.01),"bandage":(0.6,0.55,0.45),"skin":(0.42,0.45,0.36),"nail":(0.05,0.04,0.03),"velvet":(0.35,0.03,0.06),"paper":(0.8,0.72,0.55),"dark":(0.02,0.02,0.02),"coat":(0.13,0.1,0.08),"hood":(0.05,0.04,0.035),"coatIn":(0.04,0.03,0.03),"patchA":(0.3,0.18,0.08),"patchB":(0.16,0.18,0.1),"patchC":(0.22,0.21,0.19),"tunic":(0.2,0.22,0.1),"copper":(0.6,0.25,0.1),"hazard":(0.8,0.6,0.05),"canvas":(0.5,0.45,0.3),"dial":(0.85,0.8,0.65),"woodDark":(0.2,0.12,0.06)}
mats = {}
for ob in list(sc.objects):
    if ob.type != 'MESH': continue
    k = ob.get("mat", "robe")
    if k not in mats:
        m = bpy.data.materials.new(k); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*COL.get(k,(0.5,0.5,0.5)),1)
        m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.4 if k in ("brass","iron","glassGreen","nail") else 0.85
        if k in ("brass","iron"): m.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 0.6
        mats[k] = m
    ob.data.materials.clear(); ob.data.materials.append(mats[k])
bpy.ops.mesh.primitive_plane_add(size=10)
ld = bpy.data.lights.new("k",'AREA'); ld.energy=300; ld.size=3
lo = bpy.data.objects.new("k",ld); sc.collection.objects.link(lo); lo.location = U(1.5,2.5,2.5); lo.rotation_euler = (U(0,1,0)-lo.location).to_track_quat('-Z','Y').to_euler()
ld2 = bpy.data.lights.new("r",'AREA'); ld2.energy=150; ld2.size=2
lo2 = bpy.data.objects.new("r",ld2); sc.collection.objects.link(lo2); lo2.location = U(-1.5,1.8,-1.5); lo2.rotation_euler = (U(0,1,0)-lo2.location).to_track_quat('-Z','Y').to_euler()
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs["Color"].default_value=(0.05,0.05,0.06,1)
cam = bpy.data.cameras.new("c"); cam.lens = 35; co = bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera = co
co.location = U(*cam_pos); co.rotation_euler = (U(*cam_at)-co.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'; sc.cycles.samples=int(a[5]) if len(a)>5 else 24; sc.cycles.use_denoising=True
r = a[4] if len(a)>4 else "900x900"
sc.render.resolution_x, sc.render.resolution_y = map(int, r.split("x"))
sc.view_settings.view_transform='AgX'
sc.render.filepath = out; bpy.ops.render.render(write_still=True)
