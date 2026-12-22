"""Preview the decoded BMV1/BMA1. No source geometry is used in the shots."""
import sys
import bpy
import numpy as np
from math import radians, pi
from mathutils import Vector
from model import ROOT,MACHINE,ITEMS,SLOTS
from verify import load

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=6 if '--draft' in sys.argv else 16
sc.cycles.use_denoising=True
sc.cycles.max_bounces=4
sc.render.resolution_percentage=50 if '--draft' in sys.argv else 100
sc.render.image_settings.color_mode='RGB'
sc.world=bpy.data.worlds.new('Studio')
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.use_stamp=False
out=ROOT/('_tmp' if '--draft' in sys.argv else 'docs/preview')
out.mkdir(exist_ok=True,parents=True)


def material(name,color,rough=.7,texture=0):
    m=bpy.data.materials.new(name)
    nt=m.node_tree
    bs=nt.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    if texture:
        noise=nt.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=texture
        noise.inputs['Detail'].default_value=6
        nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['Object'],noise.inputs['Vector'])
        ramp=nt.nodes.new('ShaderNodeValToRGB')
        for e,p,f in zip(ramp.color_ramp.elements,[.31,.69],[.35,1.3]):
            e.position=p
            e.color=(*[c*f for c in color],1)
        nt.links.new(noise.outputs[0],ramp.inputs[0])
        nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.007
        nt.links.new(noise.outputs[0],bump.inputs['Height'])
        nt.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    return m


def obj(name,data,p):
    o=bpy.data.objects.new(name,data)
    sc.collection.objects.link(o)
    o.location=p
    return o


def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()


def light(p,w,col,size,target,angle=0):
    d=bpy.data.lights.new('Light','SPOT' if angle else 'AREA')
    d.energy=w
    d.color=col
    if angle:
        d.spot_size=radians(angle)
        d.spot_blend=.81
        d.shadow_soft_size=size
    else: d.size=size
    o=obj('Light',d,p)
    if size in (.6,.32):
        o.visible_camera=False
        o.visible_glossy=False
        o.visible_transmission=False
    aim(o,target)


def render(name,p,target,lens,w,h,ortho=0):
    cam=bpy.data.cameras.new(name)
    sc.camera=obj(name,cam,p)
    aim(sc.camera,target)
    cam.lens=lens
    cam.clip_start=.015
    if ortho:
        cam.type='ORTHO'
        cam.ortho_scale=ortho
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    from paint import Image
    with Image.open(sc.render.filepath) as img:
        rgb=img.convert('RGB')
    rgb.info.clear()
    rgb.save(sc.render.filepath)


def cube(p,d,m,b=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    for v in o.data.vertices:
        v.co=Vector([a*s for a,s in zip(v.co,d)])
    o.data.materials.append(m)
    if b:
        bevel=o.modifiers.new('Corner','BEVEL')
        bevel.width=b
    return o


def studio():
    floor=material('Slate',(.061,.074,.09),.85,3)
    cube((0,0,-.04),(140,140,.08),floor)
    light((1.68,1.56,2.52),240,(1,.79,.55),1.25,(0,0,.54))
    light((-1.5,1.3,1.6),140,(.65,.78,1),1.7,(0,0,.6))
    light((-.4,-1.7,1.99),117,(.65,.86,1),1.7,(0,0,.74))


def silhouette():
    # Orthographic profile, 1.80 m from boot sole to crown.
    pts=[(-.15,0),(-.17,.025),(-.16,.051),(-.064,.095),(-.075,.157),
         (-.074,.34),(-.081,.49),(-.105,.535),(-.085,.76),(-.104,.87),
         (-.102,.98),(-.116,1.06),(-.11,1.17),(-.14,1.31),(-.119,1.41),
         (-.073,1.475),(-.067,1.531),(-.128,1.542),(-.145,1.56),(-.142,1.594),
         (-.161,1.613),(-.141,1.65),(-.145,1.676),(-.133,1.74),(-.09,1.783),
         (-.032,1.80),(.028,1.792),(.07,1.753),(.08,1.68),(.07,1.622),
         (.044,1.566),(.053,1.51),(.135,1.444),(.164,1.30),(.139,1.09),
         (.146,.976),(.151,.88),(.108,.696),(.082,.532),(.11,.345),
         (.083,.214),(.08,.123),(.098,.045),(.094,0),(.025,0),(.02,.012),(-.047,0)]
    # Show the far boot and the bent arm in profile.
    ink=material('Silhouette',(.003,.004,.006))
    ink.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value=0
    arm=[(-.058,1.405),(.072,1.39),(.039,1.14),(-.066,.925),(-.08,.82),
         (-.12,.793),(-.152,.811),(-.159,.879),(-.14,.91),(-.165,.88),
         (-.175,.913),(-.149,.957),(-.074,1.15)]
    leg=[(-.027,.894),(.114,.889),(.065,.561),(-.016,.366),(-.089,.1),
         (-.104,.018),(-.182,.008),(-.197,0),(-.302,0),(-.308,.034),
         (-.286,.062),(-.189,.109),(-.154,.26),(-.155,.374),(-.118,.515)]
    for outline in [arm,leg]:
        detail=bpy.data.meshes.new('Outline')
        detail.from_pydata([(.012,y,z) for y,z in outline],[],[list(range(len(outline)))])
        detail.materials.append(ink)
        obj('Profile',detail,(0,1.01,0))
    me=bpy.data.meshes.new('Scale')
    me.from_pydata([(0,y,z) for y,z in pts],[],[list(range(len(pts)))])
    me.materials.append(ink)
    obj('1.80 m',me,(0,1.01,0))
    rule=ink
    cube((.02,1.34,.9),(.006,.006,1.8),rule)
    for i in range(19):
        cube((.02,1.34,.10*i),(.008,.064 if i%5==0 or i==18 else .026,.005),rule)
    label=bpy.data.curves.new('Height','FONT')
    label.body='1.80 m'
    label.size=.075
    label.align_x='CENTER'
    label.materials.append(rule)
    obj('Height',label,(.02,1.29,1.845)).rotation_euler=(pi/2,0,pi/2)


def corridor():
    sc.world.color=(.003,.005,.009)
    brick=material('Stone',(.16,.155,.14),.88,7)
    wall=material('Plaster',(.19,.178,.14),.9,3)
    trim=material('Wainscot',(.048,.067,.067),.76,16)
    pipe=material('Pipe',(.14,.059,.038),.56,9)
    for x in range(-4,5):
        for y in range(-1,7):
            cube((x*.50,y*.5,-.047),(.498,.498,.094),brick,.003)
    cube((0,-.57,1.8),(6,.18,3.8),wall)
    cube((0,-.46,.425),(6,.07,.85),trim)
    for z in (.07,.86):
        cube((0,-.425,z),(6,.082,.062),trim,.009)
    for x in (-1.35,-1.10,-.94,.76,.93,1.42):
        r=.064 if x in (-1.1,.76) else .042
        for z,h,mult in [(1.52,3.04,1),(.28,.067,1.24),(1.24,.09,1.32),(1.35,.033,1.15)]:
            bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r*mult,depth=h,location=(x,-.30,z))
            bpy.context.object.data.materials.append(pipe)
    cube((-1.64,1.9,1.4),(.2,5,3),wall)
    light((1.75,.77,2.19),29,(.26,.49,.79),1.05,(0,0,.84))
    light((-.94,.18,2.48),11,(.56,.81,.94),.84,(-.60,0,1))
    light((.38,2.77,1.44),310,(1,.78,.49),.056,(0,.38,1.08),48)


def wanted(k):
    return '--only' not in sys.argv or k in sys.argv[sys.argv.index('--only')+1:]



models={}
for prefix in ['machine','items']:
    rgb,meshes=load(prefix)
    size=rgb.shape[0]
    im=bpy.data.images.new(prefix,size,size,alpha=False)
    pixels=np.ones((size,size,4),dtype='f')
    pixels[:,:,:3]=rgb/255
    im.pixels.foreach_set(pixels.ravel())
    im.update()
    for name,(v,uv,f) in meshes.items():
        m=material(name,(.1,.1,.1),.54)
        nt=m.node_tree
        bs=nt.nodes['Principled BSDF']
        tx=nt.nodes.new('ShaderNodeTexImage')
        tx.image=im
        nt.links.new(tx.outputs[0],bs.inputs['Base Color'])
        if name=='Glass':
            bs.inputs['Alpha'].default_value=.013
            bs.inputs['Roughness'].default_value=.19
        if name in ('Header','Screen') or name.startswith('Button'):
            tint=nt.nodes.new('ShaderNodeMixRGB')
            tint.blend_type='MULTIPLY'
            tint.inputs[0].default_value=1
            tint.inputs[2].default_value=(.24,.54,1,1) if name=='Header' else (
                (.07,.58,1,1) if name=='Screen' else (1,.87,.55,1))
            nt.links.new(tx.outputs[0],tint.inputs[1])
            nt.links.new(tint.outputs[0],bs.inputs['Emission Color'])
            bs.inputs['Emission Strength'].default_value=2.3 if name=='Header' else 1.15
        me=bpy.data.meshes.new(name)
        me.from_pydata(v.tolist(),[],f.tolist())
        me.materials.append(m)
        me.uv_layers.new().data.foreach_set('uv',uv[f.ravel()].ravel().tolist())
        me.update()
        models[name]=me


def place(name,x,y):
    low=min(v.co.z for v in models[name].vertices)
    return obj(name,models[name],(x,y,-low))


def stage(products=False,delivered=False):
    for o in list(sc.objects):
        bpy.data.objects.remove(o,do_unlink=True)
    sc.world.color=(.082,.10,.135)
    if products:
        for x,k in zip([.66,.48,.30,.13,-.023,-.18,-.38,-.612],ITEMS):
            o=place(k,x,0)
            o.rotation_euler.z=radians(27 if k=='Duck' else 8)
            if k in ('Change','Mystery'):
                o.rotation_euler.x=radians(12)
                o.location.z=-min((o.rotation_euler.to_matrix()@v.co).z for v in o.data.vertices)
        return
    for k,p in MACHINE.items():
        obj(k,models[k],p)
    stock=['Can','Bar','Smoke','Foam','Mystery']
    if delivered:
        stock[0],stock[4]=stock[4],stock[0]
    for x,k in zip(SLOTS,stock):
        if delivered and k=='Can':
            # Show the vacant lane and the corresponding sale in the pickup bin.
            can=obj(k,models[k],(.09,.351,.312))
            can.rotation_euler.y=pi/2
            ticket=obj('Change',models['Change'],(-.142,.329,.2701))
            ticket.rotation_euler.x=pi/2
        else:
            place(k,x,.126).location.z+=1.333
    light((0,.318,1.654),6,(.67,.82,1),.6,(0,.02,1.36))
    light((0,.408,.555),1.2,(.41,.63,1),.32,(0,.23,.27))


if wanted('front'):
    stage()
    studio()
    render('front',(0,2.41,1.22),(0,.38,.953),34,1080,1440)
if wanted('products'):
    stage(True)
    studio()
    render('products',(.09,3,.54),(.02,0,.123),65,2160,614,1.61)
if wanted('three-quarter'):
    stage(delivered=True)
    studio()
    render('three-quarter',(2.34,3.55,1.64),(0,.03,.934),62,1300,1440)
if wanted('sticker'):
    stage()
    studio()
    render('sticker',(.055,1.54,.795),(.119,.408,.691),56,1440,770)
if wanted('intake'):
    stage()
    studio()
    render('intake',(.322,1.68,1.19),(.018,.403,1.008),45,1540,862)
if wanted('scale'):
    stage()
    studio()
    board=material('Board',(.018,.021,.027))
    bs=board.node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value=(.24,.28,.32,1)
    bs.inputs['Emission Strength'].default_value=1
    cube((-2.2,0,1.1),(.03,6,2.2),board)
    cube((0,0,-.52),(8,8,1.04),material('Baseline',(.032,.036,.048)))
    guide=board.copy()
    guide.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=.67
    for i in range(1,19):
        cube((-2.16,.5,.1*i),(.008,2.22,.0025 if i%5==0 or i==18 else .0012),guide)
    silhouette()
    render('scale',(4,.49,.935),(0,.49,.935),50,1280,1280,2.2)
if wanted('flashlight'):
    stage()
    corridor()
    render('flashlight',(.75,3.36,1.47),(0,.16,.96),33,1600,1200)

