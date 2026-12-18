"""Run bake.py with a private palette. Same arguments, BK_REST and DECIMATE."""
import os
from pathlib import Path

def pigment(light,dark,scale=18,**options):
    def linear(rgb):
        return tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(rgb))
    return dict(c=linear(light),c2=linear(dark),scale=scale,**options)

colors={
    "petrol":pigment("385059","1d2b37",18,grime=True,streak=True),
    "edge":pigment("657975","344851"),
    "soot":pigment("1d1b20","090a10"),
    "voidBlack":dict(c=(0,0,0),c2=(0,0,0)),
    "welt":pigment("653e2c","301e20",27),
    "repair":pigment("768381","425450",30),
    "ochre":pigment("d98b42","894723",22),
    "flax":pigment("eec07e","997a4b",20),
    "rust":pigment("ce4825","792021",40),
    "wine":pigment("9d3021","541524",30),
    "sage":pigment("a79766","716d4a",37),
    "leather":pigment("995532","633627",27,grime=True),
    "leather2":pigment("623b2a","301f1f",21),
    "iron":pigment("60605b","24242b",22),
    "copper":pigment("d77843","415948",12),
    "brass":pigment("f1bf67","83562c",27,grime=True),
    "yellow":pigment("ffc014","c4790a",34),
    "wood":pigment("5d4035","31262a",wood=True),
    "woodDark":pigment("382b26","20181a",wood=True),
    "velvet":pigment("92222a","4d0c20",32),
}

# The shared script currently has no palette callback. Run its stages in one
# namespace so the original UV, Cycles, combine and node export code is shared.
path=Path(__file__).with_name("bake.py")
setup, materials=path.read_text(encoding="utf8").split("img = bpy.data.images.new",1)
exec(compile(setup,str(path),"exec"))
PAL.update(colors)
assert not {o["mat"] for o in parts}-PAL.keys()
# Batch by node and pigment after decimation. Cuts down Cycles bake targets.
batch={}
for ob in parts:
    batch.setdefault((ob["node"],ob["mat"]),[]).append(ob)
bpy.ops.object.select_all(action="DESELECT")
parts=[]
for group in batch.values():
    for ob in group:
        ob.select_set(True)
    active=group[0]
    bpy.context.view_layer.objects.active=active
    if len(group)>1:
        bpy.ops.object.join()
    active.select_set(False)
    parts.append(active)
print("Baking",len(parts),"surfaces",flush=True)
materials="img = bpy.data.images.new"+materials
if os.getenv("BK_COMBINE_PYTHON"):
    materials=materials.replace("[sys.executable,", '[os.environ["BK_COMBINE_PYTHON"], "-E",')
exec(compile(materials,str(path),"exec"))
