"""Blender contact sheet and corridor. Input is offline Preview scene.json."""
from pathlib import Path
import os, sys
import random

source, dest, mode=sys.argv[1:4]
sheet=mode=="turnaround"
dark=mode in ("off","distance")
scale=float(os.getenv("SCALE","1"))
sys.argv=[__file__,"--",source,dest]
loader=(Path(__file__).parent.parent/"preview"/"render.py").read_text(encoding="utf8")
exec(compile(loader.split("# room:")[0],"render.py","exec"))
random.seed(439)
def area(p,target,energy,size,color):
    lamp=bpy.data.lights.new("Softbox","AREA")
    lamp.size=size
    lamp.color=color
    lamp.energy=energy
    ob=bpy.data.objects.new("Softbox",lamp)
    sc.collection.objects.link(ob)
    ob.location=R(*p)
    ob.rotation_euler=(R(*target)-ob.location).to_track_quat("-Z","Y").to_euler()

def paint(label,color,rough=.7):
    m=bpy.data.materials.new(label)
    m.use_nodes=True
    if label in ("Studio","Deck"):
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=(*color,1)
        return m
    nt=m.node_tree
    bs=nt.nodes["Principled BSDF"]
    bs.inputs["Roughness"].default_value=rough
    tex=nt.nodes.new("ShaderNodeTexNoise")
    tex.inputs["Scale"].default_value=5
    tex.inputs["Detail"].default_value=5
    nt.links.new(nt.nodes.new("ShaderNodeTexCoord").outputs["Object"],tex.inputs[0])
    ramp=nt.nodes.new("ShaderNodeValToRGB")
    for e,k,v in zip(ramp.color_ramp.elements,(.61,1.16),(.28,.74)):
        e.position=v
        e.color=(*[x*k for x in color],1)
    nt.links.new(tex.outputs["Fac"],ramp.inputs[0])
    nt.links.new(ramp.outputs[0],bs.inputs["Base Color"])
    bump=nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value=.32
    bump.inputs["Distance"].default_value=.012
    nt.links.new(tex.outputs["Fac"],bump.inputs["Height"])
    nt.links.new(bump.outputs[0],bs.inputs["Normal"])
    return m

def cube(p,size,mat,b=.008,tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=R(*p))
    ob=bpy.context.object
    ob.scale=R(*size)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler.y=tilt
    ob.data.materials.append(mat)
    if b:
        ob.modifiers.new("Chamfer","BEVEL").width=b

def corridor():
    slate=paint("Slate",(.117,.147,.147),.59)
    tar=paint("Tar",(.028,.033,.044))
    wall=paint("Concrete",(.14,.175,.19))
    steel=paint("Rail",(.074,.10,.118),.45)
    yellow=paint("Old paint",(.51,.28,.05))
    cube((0,-.076,1),(9,.1,9),tar)
    for i in range(-4,5):
        for j in range(-2,14 if mode=="distance" else 6):
            cube((i*.78,-.032,j*.78),(.772,.064,.772),slate,.007)
    for j in range(-4,4):
        cube((j*.98,1.5,-1.23),(.969,3,.18),wall,.015)
        cube((j*.98,.29,-1.106),(.973,.58,.07),steel)
    for h in (.09,.59,2.41):
        cube((0,h,-1.054),(8,.043,.076),tar)
    for s in (-1,1):
        cube((s*2.15,1.6,4.5),(.24,3.2,12),wall)
        cube((s*1.41,1.56,-1.034),(.19,3.12,.25),steel,.022)
        cube((s*1.41,1.6,-.897),(.108,3.2,.025),tar)
        for k in range(5):
            cube((s*1.41,.2+.118*k,-.881),(.117,.044,.014),yellow,.003,-.42)
        for k in range(2):
            x=s*(1.61+k*.2)
            for h,l,r,mat in [(1.6,3.2,.077,steel),(.49,.12,.099,tar),(1.85,.13,.099,tar)]:
                bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=l,location=R(x,h,-.86))
                bpy.context.object.data.materials.append(mat)
        for j in range(9):
            cube((s*1.49,.001,.374*j),(.056,.003,.316),yellow,.001)
    for j in range(10):
        cube((.74,1.65+j*.048,-1.111),(.438,.026,.067),tar)
    for j in range(50):
        cube((random.uniform(-1.85,1.85),.002,random.uniform(-.88,2.5)),
             (random.uniform(.008,.04),.004,.012),tar,0)

for ob in list(sc.objects):
    if ob.type=="LIGHT":
        if ob.name.startswith("Flame") and not sheet and not dark:
            ob.data.energy=57
            ob.data.shadow_soft_size=.061
            ob.data.color=(1,.43,.128)
        else:
            bpy.data.objects.remove(ob,do_unlink=True)
    elif sheet:
        if not ob.name.startswith(("Body_","Chest_","Head_","Upper","Fore","Hand","Finger","JL","JR","Eye","Tooth","Smile")):
            bpy.data.objects.remove(ob,do_unlink=True)
    elif ob.name.startswith("Mote") and dark:
        ob.hide_render=True
for (name,glow),mat in mats.items():
    bs=mat.node_tree.nodes["Principled BSDF"]
    emission=bs.inputs["Emission Strength"]
    if name=="eye":
        bs.inputs["Emission Color"].default_value=(1,.282,.012,1)
        emission.default_value=4 if sheet else 7
    elif dark or name in ("gPotion","gLight","spot"):
        emission.default_value=0
    elif name=="glass":
        emission.default_value=2.8
        bs.inputs["Emission Color"].default_value=(1,.405,.092,1)
    if name=="atlas":
        bs.inputs["Specular IOR Level"].default_value=.21
    if name=="grin" and glow==0:
        for obj in sc.objects:
            if obj.type=="MESH" and obj.active_material==mat:
                obj.hide_render=True

world=bpy.data.worlds.new("Air")
sc.world=world
world.use_nodes=True
world.node_tree.nodes["Background"].inputs["Color"].default_value=(
    (.19,.205,.226,1) if sheet else (.004,.007,.015,1))
cam=bpy.data.cameras.new("Portrait")
camera=bpy.data.objects.new("Portrait",cam)
sc.collection.objects.link(camera)
sc.camera=camera
def aim(origin,target):
    camera.location=R(*origin)
    camera.rotation_euler=(R(*target)-camera.location).to_track_quat("-Z","Y").to_euler()
if sheet:
    # Single orthographic exposure. Rotate the same posed mesh about its base.
    for obj in list(sc.objects):
        if obj.type!="MESH": continue
        for offset,angle in [(0,90),(-1.45,180)]:
            copy=obj.copy()
            sc.collection.objects.link(copy)
            copy.matrix_world=Matrix.Translation(R(offset,0,0))@Matrix.Rotation(math.radians(angle),4,"Z")
        obj.location.x+=1.45
    cube((0,-.057,0),(50,.1,50),paint("Deck",(.17,.198,.22)),0)
    cube((0,3,-3),(50,7,.2),paint("Studio",(.132,.157,.18)),0)
    area((-2,4,3.8),(0,1,0),440,4,(1,.89,.77))
    area((3,2,2),(0,.93,0),165,3,(.74,.87,1))
    area((0,3,-1.75),(0,1,0),520,3,(.74,.89,1))
    cam.type="ORTHO"
    cam.ortho_scale=4.32
    aim((0,1.42,8),(0,.96,0))
    resolution=(2880,1440)
else:
    corridor()
    # Cold spill from outside the room separates the silhouette from the wall.
    area((1.37,2.87,-.47),(0,1,-.8),23 if dark else 38,1.65,(.32,.64,1))
    area((1.24,2.3,2.2),(0,1,0),2.1 if dark else 13,3,(.44,.68,1))
    cam.lens=29
    aim((1.48,1.60,3.38),(-.08,.77,.68))
    resolution=(1680,1440)
    if mode=="snicker":
        cam.lens=48
        aim((.78,1.51,2.31),(-.07,1.34,.31))
        resolution=(1600,1200)
    if mode=="distance":
        cam.lens=28
        aim((.23,1.6,10),(0,1.11,0))
        resolution=(1600,900)
sc.render.engine="CYCLES"
sc.cycles.samples=int(os.getenv("SAMPLES","30"))
sc.cycles.max_bounces=4
sc.cycles.use_denoising=True
sc.render.resolution_x,sc.render.resolution_y=[round(v*scale) for v in resolution]
sc.render.image_settings.color_mode="RGB"
sc.view_settings.view_transform="AgX"
sc.view_settings.look="AgX - Medium High Contrast"
sc.render.filepath=str(Path(dest).resolve())
if not sheet:
    tree=bpy.data.node_groups.new("Halation","CompositorNodeTree")
    sc.compositing_node_group=tree
    tree.interface.new_socket(name="Image",in_out="OUTPUT",socket_type="NodeSocketColor")
    rl=tree.nodes.new("CompositorNodeRLayers")
    output=tree.nodes.new("NodeGroupOutput")
    halo=tree.nodes.new("CompositorNodeGlare")
    halo.inputs["Type"].default_value="Fog Glow"
    halo.inputs["Threshold"].default_value=.85
    halo.inputs["Size"].default_value=.45
    halo.inputs["Strength"].default_value=.61
    tree.links.new(rl.outputs["Image"],halo.inputs["Image"])
    tree.links.new(halo.outputs["Image"],output.inputs[0])
bpy.ops.render.render(write_still=True)
