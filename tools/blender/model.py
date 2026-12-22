"""CHOMP-O! Cast skins, springs and stock. Metres, Z up, +Y toward the buyer."""
from math import sin, cos, pi, tau, radians
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
SLOTS = [.344, .172, 0, -.172, -.344]
MACHINE = dict(Body=(0,0,0), Glass=(0,.395,1.49), Header=(0,.418,1.79),
               Screen=(-.297,.422,1.049), Flap=(.157,.37,1.126), Lever=(-.306,.469,.78))
MACHINE.update({f'Button{i}': (x,.444,1.254) for i,x in enumerate(SLOTS)})
MACHINE.update({f'Coil{i}': (x,-.115,1.407) for i,x in enumerate(SLOTS)})
ITEMS = dict.fromkeys('Can Bar Smoke Foam Flare Mystery Change Duck'.split(), (0,0,0))
parts = []
node = 'Body'


def shell(loops, material, ends=None, cycle=False):
    """Loft connected bevels, steps or an annular section. Keep each band's pigment."""
    n = len(loops[0])
    faces, paint = [], []
    for i in range(len(loops) if cycle else len(loops)-1):
        a,b = i*n, (i+1)%len(loops)*n
        for j in range(n):
            k = (j+1)%n
            faces.append((a+j,a+k,b+k,b+j))
            paint.append(material if isinstance(material,str) else material[i])
    if not cycle:
        last = n*(len(loops)-1)
        faces += [tuple(range(n)), tuple(range(last,last+n))]
        paint.extend(ends or [paint[0],paint[-1]])
    me = bpy.data.meshes.new(node)
    me.from_pydata([p for ring in loops for p in ring], [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    me.update()
    assert len(me.polygons)==len(paint)
    parts.append((node,me,paint))


def octagon(x,y,c):
    return [(-x+c,-y),(x-c,-y),(x,-y+c),(x,y-c),(x-c,y),(-x+c,y),(-x,y-c),(-x,-y+c)]


def casting(p, profiles, mat, ends=None, vertical=False, cycle=False, angle=0):
    loops = []
    for h,w,d,c in profiles:
        ring=[]
        for x,y in octagon(w/2,d/2,c):
            a,b = x*cos(angle)-y*sin(angle), x*sin(angle)+y*cos(angle)
            ring.append(Vector(p)+Vector((a,h,b) if vertical else (a,b,h)))
        loops.append(ring)
    shell(loops,mat,ends,cycle)


def block(p,w,d,h,c,b,mat,front=False,cap=None,edge=None,angle=0):
    c=min(c,min(w,d)*.33)
    layers = [(-h/2+b,w,d,c),(h/2-b,w,d,c)]
    if b:
        layers=[(-h/2,w-2*b,d-2*b,c*.65)]+layers+[(h/2,w-2*b,d-2*b,c*.65)]
    casting(p,layers,[edge or mat,mat,edge or mat] if b else mat,
            [mat,cap or mat],front,angle=angle)


def turn(p,axis,rows,mat,n=16,ends=None,cycle=False,flute=0):
    z = Vector(axis).normalized()
    x = Vector((1,0,0)) if abs(z.x)<.001 else z.orthogonal().normalized()
    y = z.cross(x)
    ring = [x*cos(tau*j/n)+y*sin(tau*j/n) for j in range(n)]
    shell([[Vector(p)+z*t+v*(r-(j%2)*flute) for j,v in enumerate(ring)]
           for t,r in rows],mat,ends,cycle)


Y,Z = (0,1,0),(0,0,1)


def rivet(p,r=.009,axis=Y,mat='bronze',n=8):
    turn(p,axis,[(-.002,r),(.28*r,r),(.56*r,.68*r)],mat,n)



def loop(w,h,r,steps=4):
    return [(cx+r*cos(t),cz+r*sin(t))
            for i,(cx,cz) in enumerate([(w/2-r,h/2-r),(-w/2+r,h/2-r),
                                       (-w/2+r,-h/2+r),(w/2-r,-h/2+r)])
            for j in range(steps+1) for t in [(i+j/steps)*pi/2]]


def surround(x,z,rows,colors,steps=4):
    shell([[(x+a,y,z+b) for a,b in loop(w,h,r,steps)] for y,w,h,r in rows],
          colors,cycle=True)


def plate(x,y,z,w,h,depth,key,cap=None,b=.003,c=.01,edge=None,angle=0):
    block((x,y,z),w,h,depth,c,b,key,True,cap,edge,radians(angle))


def case():
    # Rolled case, door seam, polished outer lip and an uninterrupted delivery shaft.
    surround(0,.976,[(-.399,.936,1.782,.075),(-.384,.98,1.826,.092),
        (-.345,1,1.85,.098),(.296,1,1.85,.098),(.318,.993,1.842,.092),
        (.323,.97,1.82,.085),(.334,.97,1.82,.085),(.341,.997,1.847,.094),
        (.372,1,1.85,.098),(.397,.983,1.83,.085),(.408,.952,1.799,.076),
        (.408,.921,1.77,.066),(.399,.898,1.75,.058),(.372,.89,1.74,.054),
        (.35,.88,1.73,.049),(-.399,.88,1.73,.049)],
        ['edge','blue','blue','edge','steel','black','iron','blue','edge',
         'blue','trim','steel','black','iron','dark','blue'])
    # Assign the two flat side walls to the lithographed sheet.
    skin=parts[-1][1]
    pigments=list(dict.fromkeys(parts[-1][2]))
    for f,k in zip(skin.polygons,parts[-1][2]):
        f.material_index=2+pigments.index(k)
    bm=bmesh.new()
    bm.from_mesh(skin)
    bm.faces.ensure_lookup_table()
    for i in [9,19]:
        bm.faces[40+i].material_index=1
    # Subdivide only the side sheets. Pin the perimeter to the rolled seams.
    edges=[e for f in bm.faces if f.material_index==1 for e in f.edges]
    bmesh.ops.subdivide_edges(bm,edges=edges,cuts=15,use_grid_fill=True)
    for v in bm.verts:
        x,y,z=v.co
        if abs(x)<.499 or not (-.344<y<.295 and .151<z<1.8):
            continue
        for cy,cz,r,depth in [(.156,.719,.154,.023),(-.218,1.486,.112,.013)]:
            distance=((y-cy+.35*(z-cz))**2+(.71*(z-cz))**2)**.5
            v.co.x-=depth*max(0,1-distance/r)**1.4*(1 if x>0 else -1)
    bm.to_mesh(skin)
    bm.free()
    # Resolve material IDs after topology changes.
    parts[-1]=(node,skin,['side' if f.material_index==1 else pigments[f.material_index-2] for f in skin.polygons])
    plate(0,-.372,.976,.935,1.78,.056,'dark',b=.008,c=.066)
    # Recessed side service covers. Faces pick up the vents and fasteners.
    for s in (-1,1):
        rings=[]
        for d,w,h,r in [( .498,.457,.318,.03),(.51,.436,.297,.023),(.512,.4,.26,.018)]:
            rings.append([(s*d,y-.02,z+.36) for y,z in loop(w,h,r,2)])
        rings[-1][1]=(s*.504,.166,.482)
        shell(rings,['iron','edge'],['dark','vent'])
        for z in (.206,.51,1.55):
            turn((s*.499,-.27,z),(s,0,0),[(-.002,.012),(.004,.012),(.008,.009)],'steel',8)
        for y in (-.312,.31):
            turn((s*.374,y,0),Z,[(0,.063),(.012,.07),(.06,.069),(.088,.054)],
                 ['black','dark','iron'],10)
    plate(0,.37,.172,.892,.138,.074,'blue','kick',.009,.036,'edge')
    # Shelf, backplane and light box.
    plate(0,-.158,1.485,.894,.362,.06,'iron','bay',.006)
    plate(0,.13,1.68,.892,.034,.54,'iron',b=.005)
    plate(0,.014,1.317,.892,.032,.322,'steel',b=.004)
    plate(0,.371,1.79,.92,.208,.082,'blue',b=.014,c=.054,edge='edge')
    surround(0,1.79,[(.402,.888,.19,.049),(.425,.88,.184,.047),
            (.432,.857,.167,.04),(.429,.827,.142,.03),(.401,.822,.14,.029)],
            ['black','steel','trim','iron','black'])
    surround(0,1.49,[(.369,.905,.406,.045),(.408,.904,.405,.045),
        (.416,.886,.387,.038),(.413,.86,.362,.03),(.39,.852,.352,.024),
        (.369,.852,.352,.024)],['blue','steel','iron','black','iron','dark'],3)
    plate(0,.381,1.254,.898,.11,.061,'iron','rail',.006)
    for i,x in enumerate(SLOTS):
        turn((x,-.128,1.407),Y,[(-.01,.058),(.004,.058),(.009,.042)],'steel',12)
        plate(x,.416,1.254,.132,.08,.019,'black',b=.004,c=.017,edge='steel')
        plate(x,.427,1.254,.115,.066,.007,'dark',b=0)
    # Upper and lower jaw are part of the casting. The shutter swings behind them.
    plate(0,.374,1.17,.9,.071,.047,'blue',b=.005)
    plate(.157,.377,.856,.584,.137,.055,'blue',b=.006)
    for x,w in [(.427,.047),(-.176,.169)]:
        plate(x,.379,1.029,w,.253,.047,'blue',b=.006)
    surround(.157,1.026,[(.387,.587,.347,.062),(.414,.593,.35,.064),
        (.446,.569,.33,.06),(.46,.538,.296,.057),(.457,.501,.235,.047),
        (.437,.493,.213,.043),(.389,.491,.21,.041)],
        ['iron','edge','blue','orange','trim','black','iron'])
    for s in [-1,1]:
        for j in range(7):
            x=.157+(j-3)*.067
            z=1.026+s*.111
            length=.043 if j in (0,6) else .022
            casting((x,.427,z),[(0,.062,.032,.005),(-s*length,.038,.023,.004)],
                    'bone',['trim','trim'])
    plate(.157,.423,.819,.398,.058,.048,'black','insert',.004,.012,'iron')
    # Screen shroud, lever socket and return instruction.
    plate(-.298,.376,1.024,.314,.366,.064,'blue',b=.009)
    plate(-.297,.41,1.049,.276,.214,.016,'black',b=.004,c=.02)
    surround(-.297,1.049,[(.405,.284,.221,.028),(.43,.279,.214,.026),
            (.441,.25,.188,.022),(.431,.226,.159,.014),(.409,.224,.158,.014)],
            ['iron','steel','dark','black','black'],2)
    plate(-.297,.411,.909,.211,.047,.013,'blue','refund',.002)
    plate(0,.372,.705,.898,.271,.062,'blue','lower',.006,.021,'edge')
    plate(-.306,.413,.735,.147,.207,.037,'heavy','socket',.007,.03,'steel')
    plate(.126,.406,.689,.526,.161,.005,'bone','sticker',.001,.008,angle=-4)
    for x in (-.424,.423):
        for z in (.629,.794,1.254):
            rivet((x,.411 if z>1 else .402,z),.01,mat='steel')
    # Open retrieval bin. Floor runs out past the face and curls into a bumper.
    plate(0,.063,.425,.886,.411,.115,'dark','tray',.014)
    plate(0,.286,.232,.906,.049,.374,'iron',b=.009,edge='steel')
    for s in [-1,1]:
        plate(s*.434,.313,.383,.036,.321,.297,'iron',b=.009)
    surround(0,.385,[(.365,.92,.39,.067),(.409,.917,.384,.065),
             (.42,.899,.359,.057),(.425,.85,.311,.046),(.407,.825,.287,.038),
             (.365,.825,.287,.038)],['blue','edge','steel','heavy','black','iron'],3)
    plate(0,.456,.262,.912,.09,.062,'blue','lip',.011,.029,'edge')
    for j in range(-8,9):
        plate(j*.047,.275,.256,.013,.008,.28,'steel',b=.002)
    for x in (-.406,.406):
        for z in (.258,1.79):
            rivet((x,.486 if z<1 else .433,z),.009,mat='steel')


def controls():
    global node
    node='Header'
    plate(*MACHINE[node],.849,.16,.012,'white','sign',.002,.016)
    node='Glass'
    plate(*MACHINE[node],.874,.375,.004,'glass',b=0,c=.03)
    node='Screen'
    plate(*MACHINE[node],.244,.176,.006,'gray','monitor',.001)
    node='Flap'
    plate(.157,.37,1.026,.482,.191,.018,'heavy','shutter',.005,.023,'steel')
    node='Lever'
    turn(MACHINE[node],(1,0,0),[(-.052,.024),(-.046,.034),(.046,.034),(.052,.024)],
         ['steel','iron','steel'],14)
    turn((-.306,.469,.78),(0,.30,-1),[(.014,.016),(.1,.014)],'steel',10)
    turn((-.306,.496,.69),(1,0,0),[(-.066,.022),(-.058,.031),(-.045,.032),
         (-.039,.028),(.039,.028),(.045,.032),(.058,.031),(.066,.022)],
         ['trim','orange','red','orange','red','orange','trim'],12)
    for i,x in enumerate(SLOTS):
        node=f'Button{i}'
        plate(x,.444,1.254,.103,.057,.024,'amber',str(i+1),.005,.012,'trim')
        node=f'Coil{i}'
        turn(MACHINE[node],Y,[(-.003,.032),(.019,.032),(.024,.022)],'iron',10)
        turn(MACHINE[node],Y,[(.01,.014),(.146,.014),(.151,.01)],'steel',8)
        turn(MACHINE[node],Y,[(.145,.025),(.152,.031),(.159,.025)],['iron','steel'],12)
        rings=[]
        for j in range(55):
            t=tau*j/15
            r=min(.064,.021+j*.008)
            rings.append([(x+(r+.006*cos(a))*cos(t),-.104+.00254*j+.006*sin(a),
                          1.407+(r+.006*cos(a))*sin(t)) for a in [tau*k/6 for k in range(6)]])
        shell(rings,'spring')


def cans():
    global node
    node='Can'
    turn((0,0,0),Z,[(0,.044),(.005,.046),(.01,.045),(.018,.051),(.028,.052),
         (.153,.052),(.161,.051),(.176,.044),(.18,.046),(.185,.046),(.187,.042)],
         ['steel','dark','red','cream','heal','cream','red','steel','silver','steel'],18)
    turn((0,0,.187),Z,[(0,.039),(.001,.036)],'steel',16)
    casting((0,-.004,.189),[(-.001,.023,.044,.008),(.002,.021,.041,.007)],'silver',angle=.29)
    turn((.003,-.012,.191),Z,[(0,.007),(.0006,.007)],'dark',8)
    node='Foam'
    turn((0,0,0),Z,[(0,.041),(.006,.046),(.012,.046),(.016,.044),(.162,.044),
        (.166,.045),(.17,.045),(.177,.037),(.182,.023),(.191,.02),(.194,.018)],
        ['steel','silver','teal','foam','teal','silver','cream','cream','silver','steel'],14)
    turn((0,0,.194),Z,[(0,.011),(.01,.011),(.012,.017),(.036,.017),(.04,.014)],
         ['iron','red','red','cream'],12)
    turn((0,.009,.217),Y,[(0,.009),(.017,.009),(.019,.007)],'cream',10,['cream','dark'])
    node='Flare'
    turn((0,0,0),Z,[(0,.022),(.006,.028),(.014,.028),(.019,.026),(.095,.026),
         (.1,.029),(.109,.029),(.111,.025),(.203,.025),(.207,.03),(.22,.03),
         (.223,.027),(.228,.033),(.26,.033),(.264,.028)],
         ['iron','steel','dark','heavy','dark','steel','orange','fire','red',
          'cream','dark','red','orange','red'],14)
    for i in range(5):
        turn((0,0,.023+i*.014),Z,[(0,.026),(.002,.028),(.007,.028)],'dark',12)
    turn((0,0,.264),Z,[(0,.022),(.003,.019)],'heavy',12)
    node='Smoke'
    turn((0,0,0),Z,[(0,.048),(.007,.055),(.016,.055),(.02,.052),(.117,.052),
         (.121,.056),(.132,.056),(.14,.046),(.144,.025),(.161,.022)],
         ['dark','steel','heavy','fog','heavy','steel','heavy','olive','iron'],14)
    plate(.004,0,.165,.053,.029,.045,'olive',b=.003)
    # Bent spoon, keeper pin and wire pull ring.
    shell([[(x+dx,y,z+dz) for dx,y,dz in [(-.004,-.016,0),(-.004,.016,0),
          (.004,.016,0),(.004,-.016,0)]] for x,z in
          [(-.059,.028),(-.062,.121),(-.034,.177),(-.026,.182)]],'olive')
    plate(-.002,0,.18,.064,.009,.032,'olive',b=.002)
    turn((.019,0,.165),Y,[(-.028,.006),(.062,.006)],'silver',8)
    turn((.033,.059,.146),Y,[(-.003,.021),(0,.024),(.003,.021),(0,.017)],
         'silver',16,cycle=True)


def paper():
    global node
    node='Bar'
    casting((0,0,0),[(.012,.098,.005,.002),(.032,.086,.041,.009),
           (.16,.086,.041,.009),(.18,.098,.005,.002)],['gold','cocoa','gold'])
    parts[-1][2][12]='energy'
    for z in (.008,.184):
        for i in range(12):
            block(((i-5.5)*.008,0,z),.008,.009,.016,.001,0,'gold' if i%2 else 'orange')
    for key in ['Mystery','Change']:
        node=key
        # A stiff flat writing field, bent stubs, clipped corners and torn ends.
        w=.122
        rings=[]
        for z,y,width in [(0,-.009,.114),(.009,-.005,w),(.032,0,w),(.162,0,w),
                          (.182,.004,w),(.19,.008,.113)]:
            rings.append([(x,y+a,z) for x,a in octagon(width/2,.0016,.0007)])
        shell(rings,'cream' if key=='Change' else 'purple')
        for i in range(5):
            parts[-1][2][8*i+4]=key+str(i)


def duck():
    global node
    node='Duck'
    def form(rows,key,n=12):
        shell([[(rx*cos(a),y+ry*sin(a),z) for a in [tau*i/n for i in range(n)]]
               for z,y,rx,ry in rows],key)
    form([(0,0,.042,.042),(.009,0,.054,.054),(.032,-.002,.06,.062),
          (.052,-.003,.058,.061),(.069,-.002,.048,.052),(.078,.01,.03,.03)],'yellow')
    form([(.053,-.04,.024,.021),(.07,-.052,.023,.014),(.092,-.063,.008,.006)],'yellow',8)
    form([(.063,.014,.028,.027),(.076,.015,.045,.04),(.101,.014,.051,.048),
          (.127,.014,.048,.044),(.144,.014,.035,.034),(.153,.014,.016,.016)],'yellow')
    form([(.079,.058,.02,.012),(.087,.062,.032,.022),(.092,.066,.034,.022),
          (.098,.06,.026,.016),(.102,.054,.02,.013)],['orange','red','orange','gold'],10)
    for s in [-1,1]:
        turn((s*.03,.047,.118),(s*.62,.78,.08),[(-.005,.009),(.003,.009),(.006,.006)],'black',10)
        turn((s*.033,.053,.122),Y,[(-.002,.003),(.002,.002)],'white',7)
        shell([[(s*x,y+ry*cos(a),z+rz*sin(a)) for a in [tau*i/10 for i in range(10)]]
            for x,y,z,ry,rz in [(.037,-.015,.043,.039,.025),(.055,-.015,.043,.04,.021),
                                  (.066,-.01,.04,.029,.017),(.069,-.006,.038,.016,.01)]],'gold')


def build(prefix):
    global node
    parts.clear()
    node='Body'
    if prefix=='machine':
        case()
        controls()
    else:
        cans()
        paper()
        duck()
        for key in ITEMS:
            vertices=[v for name,me,_ in parts if name==key for v in me.vertices]
            offset=Vector([(min(v.co[i] for v in vertices)+max(v.co[i] for v in vertices))/2
                           for i in range(3)])
            for v in vertices:
                v.co-=offset
    for _,me,_ in parts:
        me.update()
        me.calc_loop_triangles()
    return parts

