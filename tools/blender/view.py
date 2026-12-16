import bpy, sys, json, gzip, struct, math
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--")+1:]
binp, atlas, out = a[0], a[1], a[2]
cam_pos=[float(x) for x in a[3].split(",")]; cam_at=[float(x) for x in a[4].split(",")]
res = a[5] if len(a)>5 else "900x900"; samples=int(a[6]) if len(a)>6 else 32
REST=json.load(open(__import__("os").environ.get("BK_REST", "rest.json")))
def U(x,y,z): return Vector((x,z,y))
def node_matrix(name):
    r=REST[name]; o=U(r[0],r[1],r[2]); X=U(r[3],r[4],r[5]); Y=U(r[6],r[7],r[8]); Z=U(r[9],r[10],r[11])
    m=Matrix((X,Z,Y)).transposed().to_4x4(); m.translation=o; return m
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
img=bpy.data.images.load(atlas)
mat=bpy.data.materials.new("atlas"); mat.use_nodes=True; nt=mat.node_tree
bs=nt.nodes["Principled BSDF"]; tx=nt.nodes.new("ShaderNodeTexImage"); tx.image=img
nt.links.new(tx.outputs["Color"], bs.inputs["Base Color"]); bs.inputs["Roughness"].default_value=0.8
d=gzip.open(binp).read(); p=0
def rd(fmt):
    global p; v=struct.unpack_from(fmt,d,p); p+=struct.calcsize(fmt); return v
assert d[:4]==b"BMV1"; p=4; n,=rd("<i")
for _ in range(n):
    ln,=rd("<i"); name=d[p:p+ln].decode(); p+=ln
    vc,ic=rd("<ii"); V=rd("<%df"%(vc*8)); I=rd("<%di"%ic)
    verts=[U(V[i*8],V[i*8+1],V[i*8+2]) for i in range(vc)]
    tris=[(I[i],I[i+2],I[i+1]) for i in range(0,ic,3)]
    me=bpy.data.meshes.new(name); me.from_pydata(verts,[],tris)
    uv=me.uv_layers.new()
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi=me.loops[li].vertex_index; uv.data[li].uv=(V[vi*8+6],V[vi*8+7])
    me.normals_split_custom_set_from_vertices([U(V[i*8+3],V[i*8+4],V[i*8+5]) for i in range(vc)])
    me.materials.append(mat)
    ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); ob.matrix_world=node_matrix(name)
bpy.ops.mesh.primitive_plane_add(size=12); fl=bpy.context.object; fm=bpy.data.materials.new("fl"); fm.use_nodes=True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=(0.06,0.05,0.045,1); fl.data.materials.append(fm)
def light(pos,e,s,col=(1,1,1)):
    ld=bpy.data.lights.new("l",'AREA'); ld.energy=e; ld.size=s; ld.color=col
    lo=bpy.data.objects.new("l",ld); sc.collection.objects.link(lo); lo.location=U(*pos)
    lo.rotation_euler=(U(0,0.9,0.6)-lo.location).to_track_quat('-Z','Y').to_euler()
light((1.6,2.4,2.8),float(__import__("os").environ.get("KEY","70")),3); light((-1.8,1.8,-1.4),35,2,(0.7,0.8,1)); light((-0.74,1.0,1.0),25,0.2,(1,0.6,0.3))
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs["Color"].default_value=(0.04,0.04,0.05,1)
cam=bpy.data.cameras.new("c"); cam.lens=35; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
co.location=U(*cam_pos); co.rotation_euler=(U(*cam_at)-co.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.cycles.use_denoising=True
sc.render.resolution_x,sc.render.resolution_y=map(int,res.split("x")); sc.view_settings.view_transform='AgX'
sc.render.filepath=out; bpy.ops.render.render(write_still=True)
