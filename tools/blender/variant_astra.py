"""Astra, the lock keeper. Loaded by model.py with VARIANT=astra."""
from math import sin, cos, pi, tau, copysign
from collections import defaultdict

# Parts are authored in their own joint frame unless specified in rest space.
def part(o, joint, key, sub=0, wall=0, bevel=0, world=False, smooth=True):
    finish(o, joint, key, subsurf=sub, solidify=wall, bevel=bevel, smooth=smooth)
    if not world:
        to_node_space(o, joint)
    return o

def cloth(name, joint, mat, rows, loop=False, caps=False, **kw):
    n = len(rows[0])
    faces = []
    for i in range(len(rows)-1):
        for j in range(n if loop else n-1):
            a = i*n+j
            b = i*n+(j+1)%n
            faces.append((a,a+n,b+n,b))
    if caps:
        faces.extend([tuple(range(n)), tuple(range(len(rows)*n-1,(len(rows)-1)*n-1,-1))])
    ob = mesh_obj(name, [v for row in rows for v in row], faces)
    fix_normals(ob)
    return part(ob,joint,mat,**kw)

def cord(joint, key, pts, r, seg=7, name="Binding", **kw):
    rr = [r]*len(pts) if isinstance(r,(int,float)) else r
    return part(tube(name,pts,rr,seg=seg),joint,key,**kw)

def rod(joint,key,a,b,r,seg=10,**kw):
    return cord(joint,key,[U(*a),U(*b)],r,seg,**kw)

def block(joint,key,c,size,b=.004,rot=(0,0,0),**kw):
    return part(box("Casting",c,size,rot),joint,key,bevel=b,smooth=False,**kw)

def loop(joint,key,c,R,r,rot=(90,0,0),n=20,**kw):
    return part(torus("Bead",c,R,r,rot,maj=n,mn=6),joint,key,**kw)

def angles(n):
    return [tau*i/n for i in range(n)]

def power(v,p):
    return copysign(abs(v)**p,v)

def shell(name, joint, key, profiles, n=24, exponent=.75, **kw):
    # cross sections (height, half width, depth radius, centre depth, centre x)
    rows = [[U(x+rx*power(sin(t),exponent),y,z+rz*power(cos(t),exponent))
             for t in angles(n)] for y,rx,rz,z,x in profiles]
    return cloth(name,joint,key,rows,True,True,**kw)

def darn(joint, surface, key, count=5):
    # A bent patch and saddle stitches sharing the garment's parameterization.
    rows = [[surface(i/6,j/5,.003) for i in range(7)] for j in range(6)]
    cloth("Darning",joint,key,rows,wall=.004)
    for k in range(count):
        u=(k+.5)/count
        for a,b,c,d in [(u,-.04,u+.025,.07),(u,.93,u-.025,1.04),
                        (-.04,u,.06,u-.02),(.94,u,1.04,u+.02)]:
            cord(joint,"flax",[surface(a,b,.001),surface((a+c)/2,(b+d)/2,.008),
                               surface(c,d,.001)],.0026,4)

def hood_astra():
    # Axial rings from the shadow well over the lip and up to a collapsed, kicked-back crown.
    # x offset, height, depth, width, half height, brow throw, peak
    levels = [(0,-.013,.167,.185,.19,0,.01),
              (0,-.013,.206,.181,.197,.016,.028),
              (0,-.014,.269,.183,.199,.051,.035),
              (0,-.014,.287,.188,.207,.055,.038),
              (0,-.012,.29,.206,.222,.056,.043),
              (0,-.009,.276,.218,.232,.053,.05),
              (.002,0,.229,.25,.249,.033,.063),
              (.005,.01,.155,.275,.267,.015,.069),
              (.012,.026,.057,.287,.279,0,.085),
              (.021,.044,-.055,.278,.268,0,.108),
              (.04,.09,-.154,.245,.224,0,.124),
              (.072,.18,-.222,.193,.165,0,.109),
              (.118,.282,-.254,.127,.106,0,.081),
              (.178,.347,-.275,.076,.064,0,.035),
              (.241,.363,-.29,.033,.032,0,.008),
              (.28,.345,-.285,.007,.008,0,0)]
    def at(i,t,extra=0):
        x,y,z,w,h,brow,peak=levels[i]
        a,c=sin(t),cos(t)
        crease=(sin(7*t+i*.45)+.55*sin(11*t-i*.32))*(.009 if 5<i<13 else .002)
        arch=1-.26*max(0,c)**2-.11*max(0,-c)**4
        return U(x+(w+crease+extra)*a*arch+.024*c**4*w,
                 y+(h+crease+extra)*c+peak*max(0,c)**10+.014*a*w/.25,
                 z+brow*c+.014*sin(3*t)*w/.25)
    rows=[[at(i,t) for t in angles(48)] for i in range(len(levels))]
    # A continuous inward return, with a near-black back wall behind both runtime eyes and teeth.
    cloth("Well","Head","voidBlack",rows[:4],True,sub=1).data.flip_normals()
    cloth("Night","Head","voidBlack",[rows[0],[U(.001*sin(t),.001*cos(t),.13) for t in angles(48)]],True,caps=False)
    part(cyl("Plug",(0,0,.13),.003,.003,rot=(90,0,0)),"Head","voidBlack")
    cloth("Turnback","Head","welt",rows[3:6],True,sub=1)
    cloth("Cowl","Head","petrol",rows[5:],True,sub=1)
    cap=mesh_obj("Crown",rows[-1],[tuple(range(48))])
    if cap.data.polygons[0].normal.x<0:
        cap.data.flip_normals()
    part(cap,"Head","petrol")
    cord("Head","edge",[at(4,t)+U(0,0,.001) for t in angles(64)+[tau]],.007)
    for k in range(44):
        t=tau*(k+.3)/44
        cord("Head","flax",[at(3,t),at(4,t+.02)+U(0,0,.006),at(5,t+.042)],.0029,5)
    # Piped centre seam, two mismatched repairs over the temples.
    cord("Head","edge",[at(i,0,.002) for i in range(5,16)],.006,sub=1)
    for side,key,base in [(1,"ochre",1.33),(-1,"repair",1.76)]:
        def panel(u,v,d):
            f=7+2.25*u+.32*v
            i=int(f)
            t=side*(base-.55*v+.13*u)
            return at(i,t,d).lerp(at(i+1,t,d),f-i)
        darn("Head",panel,key)
    # Heavy repair stitches over the brow.
    for s in (-1,1):
        for j in range(3):
            t=s*(.6+j*.115)
            cord("Head","flax",[at(5,t),at(6,t+.04*s,.009),at(7,t+.12*s)],.005,6)

def coat_astra():
    # The front panels sweep away from the shins, the tails fall into a split fishtail.
    def skirt(u,h,d=0):
        t=u+(1-u/pi)*(.2+.53*(1-h)**1.55)
        folds=(.036*sin(10*t+.7*h)+.013*sin(17*t-2*h)+.012*cos(6*t))*(1-h)**1.25
        r=.253+.17*(1-h)**1.75+folds+d
        back=max(0,-cos(t))
        y=.155+.79*h+(1-h)**3*(.16*max(0,cos(t))-.06*back+.046*sin(6*t+.6))
        return U(r*sin(t),y,.006-.1*(1-h)**2+(.81*r)*cos(t))
    def point(j,h,d=0):
        v=skirt(tau*j/96,h,d)
        v.z+=((.1 if j in (11,30,61,83) else 0)+(.225 if j==48 else 0)
              +.023*sin(37*j)+.016*cos(8*j))*max(0,1-h*9)
        return v
    rows=[[point(j,h) for j in range(97)] for h in (0,.018,.11,.31,.52,.71,.89,1)]
    tails=cloth("Split tails","Body","petrol",rows,sub=1,wall=.012)
    from mathutils.bvhtree import BVHTree
    surf=BVHTree.FromObject(tails,bpy.context.evaluated_depsgraph_get())
    def sew(u,h,d):
        p=skirt(u,h)
        direction=U(p.x,0,p.y+.065).normalized()
        q,normal,_,_=surf.ray_cast(p+.13*direction,-direction,.27)
        if q is None:
            return p+direction*d
        return q+direction*(d+.0015)
    for j in (0,96):
        cord("Body","edge",[r[j] for r in rows],.012,sub=1)
    for u,h,w,l,m in [(1.26,.24,.46,.21,"repair"),(4.85,.13,.35,.15,"ochre"),
                       (2.47,.43,.45,.16,"ochre"),(3.47,.23,.47,.23,"repair"),
                       (5.86,.48,.35,.18,"welt"),(.37,.35,.32,.13,"welt")]:
        darn("Body",lambda a,b,d:sew(u+w*a-.08*b,h+l*b+.028*a,d),m)
    shell("Undersuit","Body","soot",[(.54,.195,.14,.01,0),(.72,.213,.174,.02,0),
                                     (.94,.23,.178,.02,0),(1.11,.22,.173,0,0)],sub=1)
    shell("Jacket","Chest","petrol",[(-.32,.228,.17,.045,0),(-.17,.262,.21,.01,0),
          (.01,.295,.22,-.015,0),(.115,.326,.236,-.02,0),(.2,.304,.21,0,0),
          (.29,.186,.157,.046,0),(.36,.127,.125,.1,0)],sub=1)
    # Waistband and brass lock.
    shell("Girth","Body","welt",[(.859,.273,.221,.006,0),(.878,.276,.224,.006,0),
          (.952,.27,.218,.006,0),(.974,.26,.21,.006,0)],n=36,exponent=.95)
    block("Body","brass",(0,.918,.23),(.115,.093,.017),.008)
    keyhole("Body",0,.92,.24,1)
    for s in (-1,1):
        block("Body","leather",(s*.165,.775,.166),(.133,.172,.074),.024,(0,s*34,0))
        block("Body","welt",(s*.181,.817,.188),(.14,.08,.052),.016,(0,s*34,0))
        rod("Body","brass",(s*.189,.805,.207),(s*.199,.805,.222),.014)
        for i in range(3):
            y=.58+i*.105
            x=s*(.116-.02*i)
            rod("Body","brass",(x,y,.166),(x,y,.207),.013)
    # Wrapped asymmetric scarf. Vary height, compression and sag around each turn.
    for i in range(3):
        rows=[]
        for a in angles(44):
            y=1.218+i*.052+.036*sin(a+i*2.7)-.033*cos(a)
            rows.append([U((.286-i*.011+.043*cos(b))*sin(a),
                            y+.053*sin(b),.115+(.193+.052*cos(b))*cos(a)) for b in angles(10)])
        cloth("Muffler","Chest","rust" if i!=1 else "wine",rows+[rows[0]],True,world=True,sub=1)
    def tail(u,v):
        return U(-.141+.095*u+.04*sin(v*4)+.01*v,
                 1.21-.51*v+.024*u,.279-.053*min(1,v*3)+.033*v+.007*sin(u*8+3*v))
    for a,b,m in [(0,.75,"rust"),(.75,.79,"ochre"),(.79,.84,"wine"),(.84,.92,"ochre"),(.92,1,"rust")]:
        cloth("Scarf tail","Chest",m,[[tail(j/8,a+(b-a)*i/6) for j in range(9)]
                                      for i in range(7)],world=True,wall=.011)
    for j in range(10):
        p=tail(j/10,.99)
        cord("Chest","rust",[p,p+U(.009,-.038-.01*sin(j*6.7),.009)],.005,5,world=True)

def keyhole(nd,x,y,z,s):
    rod(nd,"soot",(x,y+.012,z),(x,y+.012,z+s*.005),.019,16)
    block(nd,"soot",(x,y-.012,z+s*.002),(.016,.038,.006),0)


def hazard(nd,start,end,r,axis=False,x=0,z=0):
    # Helical boundaries keep the paint registered around a cuff even after a UV seam.
    for j in range(12):
        def stripe(u,v):
            a=tau*(j+u+.85*v)/12
            w=start+(end-start)*v
            return U(x+r*sin(a),w,z+r*cos(a)) if axis else U(r*sin(a),r*cos(a),w)
        rows=[[stripe(k/3,i/8) for k in range(4)] for i in range(9)]
        ob=cloth("Warning",nd,"yellow" if j%2 else "soot",rows)
        poly=ob.data.polygons[0]
        if poly.normal.dot(poly.center-(U(x,poly.center.z,z) if axis else U(0,0,poly.center.y)))<0:
            ob.data.flip_normals()

def limbs():
    for s,side in [(-1,"L"),(1,"R")]:
        x=s*.133
        nd="Body"
        rod(nd,"iron",(x,.495,.061),(x,.73,.021),.063)
        rod(nd,"brass",(x,.17,.047),(x,.47,.061),[.055,.069],14)
        rod(nd,"soot",(x-.078,.493,.061),(x+.078,.493,.061),.073,14)
        rod(nd,"brass",(x+s*.075,.493,.061),(x+s*.087,.493,.061),.046,10)
        rod(nd,"iron",(x,.144,.05),(x,.255,.05),.074,18)
        hazard(nd,.164,.236,.075,True,x,.05)
        for y in (.16,.24):
            loop(nd,"brass",(x,y,.05),.073,.008,(0,0,0))
        rod(nd,"iron",(x,.076,.05),(x,.15,.05),.044)
        shell("Tread",nd,"soot",[(.002,.097,.159,.095,x),(.04,.102,.164,.095,x),
                                   (.057,.1,.161,.095,x)],exponent=.48)
        shell("Clog",nd,"brass",[(.048,.101,.161,.095,x),(.082,.097,.157,.095,x),
               (.125,.079,.102,.065,x),(.14,.06,.073,.055,x)],exponent=.57)
        # A folded toe guard, with fasteners set into the raised flange.
        for dx in (-.058,.058):
            rod(nd,"iron",(x+dx,.071,.232),(x+dx,.071,.251),.009,8)
        block(nd,"welt",(x,.076,.25),(.1,.022,.009),.003)
        for k in (-1,1):
            rod(nd,"iron",(x+.045*k,.25,.082),(x+.045*k,.449,.1),.012,8)
        up,fore,palm="Upper"+side,"Fore"+side,"Hand"+side
        def sleeve(node,key,profile,n=18,sub=0):
            rows=[[U(r*sin(a),r*cos(a),w) for a in angles(n)] for w,r in profile]
            return cloth("Socket",node,key,rows,True,True,sub=sub)
        sleeve(up,"petrol",[(-.086,.072),(-.045,.121),(.024,.135),(.095,.127),(.13,.103),
              (.153,.11),(.19,.084),(.228,.091),(.253,.079),(.27,.073)],sub=1)
        # Riveted overlapping plates on the outside of each shoulder.
        for band in range(2):
            def pauldron(u,v):
                a=(u-.5)*2.65
                w=-.049+.081*band+.098*v+.022*cos(2*a)
                r=.152-.01*band-.004*v+.003*cos(3*a)
                return U(r*sin(a),r*cos(a),w)
            rows=[[pauldron(i/14,j/5) for i in range(15)] for j in range(6)]
            cloth("Spaulder",up,"brass" if band==0 else "welt",rows,wall=.009)
            cord(up,"iron",rows[-1],.007)
            for u in (.12,.5,.88):
                p=pauldron(u,.72)
                vec=Vector((p.x,p.y,0)).normalized()
                cord(up,"iron" if band==0 else "brass",[p-.005*vec,p+.007*vec],.01,8)
        sleeve(up,"edge",[(.226,.09),(.237,.093),(.262,.089),(.27,.081)])
        sleeve(up,"brass",[(.264,.068),(.28,.071),(.3,.056),(.356,.052)])
        sleeve(up,"iron",[(.338,.047),(.352,.072),(.38,.08),(.413,.067),(.442,.034)],sub=1)
        for k in (-1,1):
            rod(up,"brass",(k*.057,0,.38),(k*.083,0,.38),.044,12)
            rod(up,"soot",(k*.083,0,.38),(k*.089,0,.38),.022,6)
        first=len(PARTS)
        sleeve(fore,"soot",[(.02,.051),(.06,.069),(.18,.064),(.242,.057)])
        sleeve(fore,"brass",[(.061,.071),(.07,.083),(.095,.084),(.101,.078)])
        for a in angles(6):
            def at(r,w): return U(sin(a)*r,cos(a)*r,w)
            cord(fore,"brass",[at(.063,.092),at(.073,.117),at(.074,.21)],
                 [.012,.017,.017],8)
        sleeve(fore,"iron",[(.191,.083),(.2,.099),(.213,.1),(.219,.084),
                              (.287,.084),(.294,.099),(.309,.098),(.315,.066)],24)
        hazard(fore,.215,.292,.096)
        for w in (.207,.3):
            loop(fore,"brass",(0,0,w),.098,.005,(90,0,0),24)
        sleeve(fore,"brass",[(.311,.056),(.321,.053),(.329,.035),(.351,.031)])
        # Swan-neck wrist linkage rises over the instrument case as the IK folds.
        for ob in PARTS[first:]:
            for v in ob.data.vertices:
                w=v.co.y
                bend=max(0,min((w-.025)/.17,1,(.36-w)/.08))
                v.co.x=v.co.x*.83-s*.041*bend
                v.co.z=v.co.z*.83-.065*bend
        part(uvsphere("Wrist",(0,0,.36),.033,seg=12,rings=7),fore,"iron")
        block(palm,"brass",(0,.009,.041),(.071,.024,.055),.009)
        for k in range(4):
            x=s*(k-1.5)*.018
            rod(palm,"iron",(x,.016,.029),(x,.018,.069),.004,6)
        for i,length in enumerate([.06,.07,.066,.052,.048]):
            f="Finger"+side+("T" if i==4 else str(i))
            j="J"+side+str(9 if i==4 else i)
            a,b=.55*length,.45*length
            for joint in (f,j):
                rod(joint,"soot",(-.008,0,0),(.008,0,0),.009,8)
            sleeve(f,"brass",[(.003,.008),(.011,.0085),(a-.004,.007)],8)
            cord(j,"brass",[U(0,0,.002),U(0,0,b*.69),U(0,-.006,b+.004)],
                 [.007,.008,.003],8)

def rucksack():
    nd="Chest"
    # The bag is carried high on rails, leaving the tails and the head free to move.
    shell("Satchel",nd,"leather",[(-.276,.176,.107,-.397,0),(-.24,.249,.136,-.397,0),
          (-.108,.274,.139,-.394,0),(.06,.26,.155,-.39,0),(.237,.26,.137,-.39,0),
          (.28,.216,.11,-.39,0)],exponent=.44,sub=1)
    for s in (-1,1):
        x=s*.153
        block(nd,"welt",(x,-.125,-.223),(.086,.09,.095),.013)
        rod(nd,"iron",(x,-.232,-.247),(x,.295,-.247),.024)
        pts=[(x,.18,-.25),(x,.285,-.168),(x,.288,.012),(x,.225,.155),
             (x,.09,.207),(x,-.12,.204),(x,-.243,.21)]
        cloth("Harness",nd,"welt",[[U(a-.032,b,c),U(a+.032,b,c)] for a,b,c in pts],wall=.016,sub=1)
        block(nd,"leather",(x,-.135,-.538),(.198,.179,.077),.031)
        block(nd,"welt",(x,-.078,-.58),(.2,.071,.029),.013)
        rod(nd,"brass",(x,-.086,-.59),(x,-.086,-.603),.017)
        cloth("Roll strap",nd,"welt",[[U(x+dx,y,z) for dx in (-.023,.023)]
            for y,z in [(.012,-.558),(.11,-.565),(.195,-.544),(.27,-.531),
                        (.327,-.505),(.375,-.511)]],wall=.011)
        block(nd,"brass",(x,.097,-.558),(.073,.064,.014))
        block(nd,"welt",(x,.097,-.568),(.044,.037,.008),0)
    # Rain flap with a scalloped edge and a lock escutcheon.
    def flap(u,v):
        return U(.256*u,.265-v*(.245-.042*abs(u)), -.51-.05*sin(pi*v*.65)+.054*u**6)
    cloth("Flap",nd,"leather",[[flap(j/10-1,i/7) for j in range(21)]
          for i in range(8)],wall=.012,sub=1)
    cord(nd,"welt",[flap(j/10-1,1) for j in range(21)],.009)
    for i in range(26):
        u=(i+.5)/13-1
        cord(nd,"flax",[flap(u-.019,.91)+U(0,0,.009),flap(u,.91)+U(0,0,-.008),flap(u+.019,.91)+U(0,0,.009)],.0025,4)
    rod(nd,"brass",(0,.06,-.553),(0,.06,-.588),.062,12)
    keyhole(nd,0,.06,-.589,-1)
    # A spiral cross section on each end of the quilt, cinched where the belts cross.
    rows=[]
    for x,r in [(-.331,.096),(-.315,.112),(-.238,.111),(-.16,.098),(-.1,.111),
                (.041,.114),(.16,.098),(.224,.112),(.312,.115),(.33,.096)]:
        rows.append([U(x,.375+r*sin(t),-.401+r*cos(t)) for t in angles(24)])
    cloth("Bedroll",nd,"sage",rows,True,True,sub=1)
    for s in (-1,1):
        cord(nd,"edge",[U(s*.328,.375+(.006+i*.00138)*sin(i*.28),
             -.401+(.006+i*.00138)*cos(i*.28)) for i in range(64)],.006,5)
        cloth("Cinch",nd,"welt",[[U(s*.153+u,.375+.11*sin(a),-.401+.11*cos(a))
              for a in angles(28)] for u in (-.023,.023)],True,wall=.009)
        for i in range(3):
            y=.155+.021*i
            rod(nd,"iron",(s*.153,y,-.538),(s*.153,y,-.562+.004*i),.004,6)
    for k,(s,h) in enumerate([(1,.571),(-1,.467)]):
        x=.296*s
        # Bent steam pipes outside the roll, with sockets, clamps and a recessed bore.
        cord(nd,"copper",[U(.218*s,-.122,-.285),U(x,-.122,-.285),U(.31*s,-.092,-.285),
             U(.31*s,.16,-.285),U(.31*s,.205,-.285),U(.373*s,.262,-.285),
             U(.38*s,.314,-.285),U(.38*s,h,-.285)],.032,12,sub=1)
        for y in (.002,.176):
            block(nd,"iron",(.278*s,y,-.285),(.118,.038,.075),.008)
        x=.38*s
        rod(nd,"iron",(x,h-.08,-.285),(x,h-.036,-.285),.04,14)
        rod(nd,"copper",(x,h-.036,-.285),(x,h,-.285),[.041,.055],14)
        loop(nd,"brass",(x,h,-.285),.052,.007,(0,0,0),16)
        rod(nd,"soot",(x,h,-.285),(x,h+.002,-.285),.042,14)
    # Oversize side pressure instrument.
    rod(nd,"iron",(.222,.043,-.45),(.321,.043,-.45),.096,18)
    rod(nd,"brass",(.318,.043,-.45),(.34,.043,-.45),.102,24)
    rod(nd,"dial",(.34,.043,-.45),(.344,.043,-.45),.083,24)
    loop(nd,"welt",(.345,.043,-.45),.085,.006,(0,0,90))
    for j in range(11):
        a=(j-5)*.44
        rod(nd,"wine" if j>7 else "iron",(.346,.043+.06*cos(a),-.45+.06*sin(a)),
            (.346,.043+.075*cos(a),-.45+.075*sin(a)),.004,5)
    rod(nd,"wine",(.35,.03,-.47),(.35,.076,-.398),[.008,.003],6)
    rod(nd,"iron",(.344,.043,-.45),(.356,.043,-.45),.012)

hood_astra()
coat_astra()
limbs()
rucksack()


def after_props():
    # Keep the stock pivots. Replace the intersecting scissor legs and loose lid beads.
    for o in PARTS[:]:
        if o.name.startswith(("Leg","Charm","Chain","PHook","LRing","LRoof","LCap","TBuckle","Handle")):
            PARTS.remove(o)
            bpy.data.objects.remove(o,do_unlink=True)
        elif o.name.startswith(("LidBox","LidStrap","LidCorner")):
            for v in o.data.vertices:
                v.co.z*=.34
                v.co.y*=.94
        elif o.name=="LidLining":
            for v in o.data.vertices:
                v.co.z+=.004
                v.co.y*=.94
        elif o.name=="Cushion":
            for v in o.data.vertices:
                v.co.z-=.005
    for s in (-1,1):
        x=.397*s
        for k in (-1,1):
            block("Trunk","welt",(x+k*.022,.201,0),(.04,.433,.039),.004,(27*k,0,0))
        rod("Trunk","brass",(x-.055,.201,0),(x+.055,.201,0),.023)
        rod("Trunk","iron",(x-.057,.201,0),(x+.057,.201,0),.012,6)
        rod("Trunk","brass",(s*.52,.505,-.045),(s*.52,.505,.045),.018)
        cord("Trunk","welt",[U(s*.52,.505,-.045),U(s*.555,.45,-.04),
             U(s*.555,.45,.04),U(s*.52,.505,.045)],.012)
        for h in (.44,.58):
            rod("Trunk","brass",(s*.3,h,.184),(s*.3,h,.195),.011)
        rod("Trunk","iron",(x-.049,.621,-.18),(x+.049,.621,-.18),.018)
        block("Lid","brass",(s*.45,-.006,.17),(.008,.009,.272),.002)
        for z in (.055,.305):
            rod("Lid","brass",(s*.45,0,z),(s*.45,-.014,z),.012,8)
    rod("Trunk","welt",(-.42,.09,.056),(.42,.09,.056),.016)
    for i in range(-5,6):
        a=i*.407
        rod("Trunk","wine" if i>3 else "iron",(.3+.046*sin(a),.515+.046*cos(a),.205),
            (.3+.059*sin(a),.515+.059*cos(a),.205),.003,5)
    # A pin through the end of the crook carries a short bail on the swing pivot.
    rod("Trunk","iron",(-.739,1.392,.3),(-.74,1.36,.3),.011)
    rod("LanternPivot","brass",(0,0,-.023),(0,0,.023),.012)
    cord("Lantern","iron",[U(-.051,.289,0),U(-.057,.349,0),U(-.03,.389,0),
         U(0,.405,0),U(.03,.389,0),U(.057,.349,0),U(.051,.289,0)],.008)
    shell("Rain hood","Lantern","iron",[(.228,.092,.092,0,0),(.242,.109,.109,0,0),
          (.255,.11,.11,0,0),(.29,.058,.058,0,0),(.312,.044,.044,0,0),
          (.339,.039,.039,0,0)],n=12,exponent=1)
    for y,r in [(.041,.078),(.248,.108),(.31,.045)]:
        loop("Lantern","brass",(0,y,0),r,.005,(0,0,0),12)
    for y in (.08,.18):
        loop("Lantern","iron",(0,y,0),.069,.008,(0,0,0),12)
    for i in range(2):
        loop("Tray","brass",(0,.019,0),.356+.019*i,.004,(0,0,0),48)
    rod("Tray","welt",(0,.024,.021),(0,.026,.021),.032,16)
    block("Tray","welt",(0,.025,-.025),(.032,.003,.065),0)
    for a in angles(12):
        rod("Tray","brass",(.31*sin(a),.02,.31*cos(a)),(.353*sin(a),.02,.353*cos(a)),[.003,.011],6)
    # Close the crook into the pivot pin, even at full swing.
    cord("Trunk","iron",[U(-.711,1.395,.286),U(-.74,1.39,.30),U(-.74,1.366,.30)],.01)
    # Paper tag is on the rig's independent tag pivot. Tie it through the lid lining.
    rod("Tag3","brass",(-.036,0,-.017),(-.036,0,.005),.006,8)
    dg=bpy.context.evaluated_depsgraph_get()
    totals=defaultdict(int)
    for ob in PARTS:
        t=sum(len(p.vertices)-2 for p in ob.evaluated_get(dg).data.polygons)
        totals[ob["node"]]+=int(min(t,600+max(0,t-600)*.25))
    print("Estimated triangles",sum(totals.values()),dict(totals))
