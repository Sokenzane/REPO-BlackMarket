import sys, numpy as np
from PIL import Image
d=sys.argv[1]
c=np.asarray(Image.open(d+"/atlas_col.png").convert("RGB")).astype(np.float32)/255
ao=np.asarray(Image.open(d+"/atlas_ao.png").convert("L")).astype(np.float32)[...,None]/255
lin=np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
lin=lin*(0.25+0.75*ao)
s=np.where(lin<=0.0031308,lin*12.92,1.055*np.power(np.clip(lin,0,None),1/2.4)-0.055)
Image.fromarray((np.clip(s,0,1)*255+0.5).astype(np.uint8)).save(d+"/vendor_atlas.png")
# game atlas: "BMA1", int size, RGB rows bottom-first (Unity texture origin), gzipped
import gzip, struct
img=(np.clip(s,0,1)*255+0.5).astype(np.uint8)[::-1]
with gzip.open(d+"/vendor_atlas.bin.gz","wb",compresslevel=9) as f:
    f.write(b"BMA1"+struct.pack("<i",img.shape[0])+img.tobytes())
