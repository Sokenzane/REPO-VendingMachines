"""Seeded enamel wear, letterpress art and shared shadow ramps. RGB in sRGB."""
import sys
from pathlib import Path
from math import sin, cos, pi
import numpy as np
try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    sys.path.append(str(Path(sys.base_prefix)/'Lib/site-packages'))
    from PIL import Image, ImageDraw, ImageFont

NAVY='#111e32'
BLUE='#234b96'
BONE='#f8e6ba'
GOLD='#ffb123'
RED='#d62e16'
BLACK='#15161a'
WHITE='#fafafa'
WRAP={'heal','fire','fog','foam'}
common=dict(white='ffffff',dark='222637',black='11121a',iron='424853',steel='909196',
            heavy='353843',red='a92017',orange='ff6017')
machine=dict(common,blue='2450a5',edge='5178bb',trim='e4d1aa',bone='ffe1aa',gray='868686',
             glass='c3d6e2',spring='e7daba',amber='ffa020')
items=dict(common,cream='ffeacb',teal='09aaac',silver='e3ded2',cocoa='742819',gold='ffa71e',
           olive='626439',yellow='ffce15',purple='7427be')


def layout(prefix):
    if prefix=='machine':
        tiles=dict(sign=(0,0,752,142),sticker=(0,142,608,222),side=(752,0,272,742),
                   insert=(0,364,442,90),shutter=(0,454,434,174),refund=(442,364,260,65),
                   lower=(0,628,556,156),vent=(434,454,310,174),monitor=(608,142,144,122),
                   socket=(608,264,95,100),kick=(0,784,520,82),lip=(0,866,520,56),
                   rail=(0,922,520,56),bay=(520,784,254,111),tray=(520,895,254,116))
        tiles.update({str(i+1):(556+(i%2)*92,628+i//2*50,92,50) for i in range(5)})
        tiles.update({k:(776+i%5*49,748+i//5*65,49,65) for i,k in enumerate(machine)})
        return 1024,5,tiles,machine
    tiles=dict(heal=(0,0,344,128),foam=(0,128,344,158),fire=(0,286,180,118),
               fog=(0,404,350,108),energy=(180,286,92,118),
               Change=(350,0,162,242),Mystery=(350,242,162,242))
    tiles.update({k:(273+i%3*25,286+i//3*18,25,18) for i,k in enumerate(items)})
    return 512,3,tiles,items


def text(im,rect,msg,color,font='impact.ttf',tilt=0):
    x,y,w,h=rect
    f=ImageFont.truetype(font,130)
    l,t,r,b=f.getbbox(msg)
    mask=Image.new('L',(r-l,b-t))
    ImageDraw.Draw(mask).text((-l,-t),msg,255,font=f)
    if tilt:
        mask=mask.transform(mask.size,Image.Transform.AFFINE,(1.13,.14,-.12*mask.width,0,1,0))
    im.paste(color,(x,y,x+w,y+h),mask.resize((w,h),Image.Resampling.LANCZOS))


def chomper(d,x,y,r,bg,ink):
    # Saw-tooth smile and a rolling coin eye.
    def disc(a,b,c,k):
        d.ellipse((x+(a-c)*r,y+(b-c)*r,x+(a+c)*r,y+(b+c)*r),k)
    disc(0,0,1,ink)
    disc(0,0,.92,bg)
    disc(0,0,.81,ink)
    disc(-.27,-.32,.19,bg)
    disc(.27,-.32,.19,bg)
    disc(-.21,-.31,.087,ink)
    disc(.33,-.31,.087,ink)
    for i in range(-2,3):
        a,b=x+i*r*.232,y+r*(.14-.045*i*i)
        d.polygon([(a-r*.107,b),(a+r*.107,b),(a,b+r*(.33-.024*i*i))],bg)


def graphics(k,w,h):
    bg=dict(side=BLUE,vent='#324769',rail=NAVY,lower=BLUE,lip=BLUE,kick=NAVY,
            bay='#27334a',socket=BLACK,tray='#232932',shutter='#303640',
            sticker='#f7c745',sign='#252525',insert=GOLD,refund=NAVY,monitor='#717171',
            heal='#de1830',foam='#08aba8',fog='#626b43',fire='#e5280a',energy='#532019',
            Change='#ffebba',Mystery='#521e95')
    im=Image.new('RGB',(w,h),bg.get(k,GOLD))
    d=ImageDraw.Draw(im)
    if k=='sign':
        for s in (-1,1):
            for i in range(3):
                x=62 if s<0 else w-62
                d.line((x,33+i*25,x+s*(65-i*9),26+i*25),WHITE,9)
        chomper(d,120,65,57,WHITE,BLACK)
        text(im,(200,24,454,96),'CHOMP-O!','#828282','seguibli.ttf',1)
        text(im,(197,18,454,96),'CHOMP-O!',WHITE,'seguibli.ttf',1)
    if k=='side':
        for y,c in [(30,BONE),(48,GOLD),(81,RED),(89,NAVY),(112,BONE)]:
            d.polygon([(0,y+268),(w,y+140),(w,y+173),(0,y+301)],c)
        chomper(d,w/2,305,97,BONE,NAVY)
        text(im,(21,425,w-42,46),'CHOMP-O!',BONE,'seguibli.ttf')
        text(im,(45,485,w-90,12),'AUTOMATIC  •  SERIES 7',BONE,'arialbd.ttf')
        for y in (28,44,60):
            for x in (20,138):
                d.rounded_rectangle((x,y,x+94,y+9),4,NAVY)
                d.line((x+3,y+9,x+92,y+9),'#5f81b0',2)
    if k=='sticker':
        d.rounded_rectangle((5,5,w-6,h-6),13,outline=BLACK,width=6)
        d.rectangle((19,19,w-20,86),BLACK)
        text(im,(42,29,w-84,45),'THIS MACHINE DOES NOT','#ffe39b')
        text(im,(33,98,w-66,78),'GIVE CHANGE',BLACK)
        d.polygon([(w-52,h),(w,h-42),(w,h)],'#ae7636')
        d.polygon([(w-52,h-2),(w-2,h-42),(w-45,h-41)],BONE)
    if k=='shutter':
        for y in range(12,h-8,16):
            d.line((8,y,w-8,y),'#171c26',6)
            d.line((8,y-4,w-8,y-4),'#606067',2)
        for i in range(-2,3):
            x=w//2+66*i
            d.polygon([(x-24,98),(x,70),(x+24,98),(x+14,98),(x,84),(x-14,98)],GOLD)
    if k=='insert':
        text(im,(65,12,w-130,h-24),'INSERT LOOT',BLACK)
        for x in (32,w-33):
            d.polygon([(x-19,38),(x,14),(x+19,38),(x+8,38),(x+8,62),(x-8,62),(x-8,38)],BLACK)
    if k=='refund':
        text(im,(20,8,w-40,h-16),'RETURN',BONE,'arialbd.ttf')
    if k=='socket':
        d.rounded_rectangle((35,8,50,82),6,'#090809',outline='#695955',width=3)
    if k.isdigit():
        text(im,(29,4,24,h-8),k,NAVY,'arialbd.ttf')
    if k in ('kick','vent'):
        for i in range(7 if k=='vent' else 3):
            for j in range(3):
                x,y=12+j*(w-20)//3,10+i*19
                d.rounded_rectangle((x,y,x+w//3-22,y+12),5,BLACK)
                d.line((x+2,y+12,x+w//3-23,y+12),'#64738b',2)
    if k=='lower':
        for y in [10,h-12]:
            d.line((6,y,w-8,y),NAVY,2)
        for i in range(5):
            d.rounded_rectangle((330,40+i*14,402,46+i*14),3,NAVY)
    if k=='lip':
        for x in range(-24,w,40):
            d.polygon([(x,0),(x+20,0),(x+42,h),(x+22,h)],NAVY)
        d.rectangle((w//2-82,0,w//2+82,h),NAVY)
        text(im,(w//2-68,7,136,h-14),'PICK UP',BONE)
    if k=='monitor':
        for y in range(0,h,3):
            d.line((0,y,w,y),'#5a5a5a')
    if k=='heal':
        for x in range(-70,w,64):
            d.polygon([(x,h),(x+28,h),(x+96,0),(x+68,0)],'#ba0c2e')
        for x in [30,w//2,w-30]:
            d.ellipse((x-41,9,x+41,91),BONE)
            d.ellipse((x-29,24,x+1,54),RED)
            d.ellipse((x-1,24,x+29,54),RED)
            d.polygon([(x-26,47),(x+26,47),(x,80)],RED)
        text(im,(132,96,74,19),'HEAL',WHITE,'arialbd.ttf')
    if k=='foam':
        for i in range(52):
            x=i*37%w
            y=h-(i*11%41)
            d.ellipse((x-12,y-11,x+11,y+12),'#9ee3da')
        d.polygon([(169,10),(207,23),(202,64),(169,90),(136,64),(131,23)],BONE)
        d.polygon([(169,19),(197,29),(194,58),(169,79),(144,58),(141,29)],NAVY)
        text(im,(155,33,28,25),'+',BONE,'arialbd.ttf')
        text(im,(124,93,90,25),'FOAM',WHITE)
    if k=='fog':
        for y in (6,h-14):
            d.rectangle((0,y,w,y+8),GOLD)
        for x in (153,170,187):
            d.ellipse((x-14,23+(x!=170)*9,x+14,53),BONE)
        text(im,(125,58,92,24),'SMOKE',BONE)
    if k=='fire':
        for y in [8,25,86]:
            d.rectangle((0,y,w,y+10),BONE)
        text(im,(63,46,48,30),'SOS',WHITE)
    if k=='energy':
        d.polygon([(0,23),(w,2),(w,83),(0,106)],RED)
        d.polygon([(44,4),(77,4),(46,41),(70,41),(15,93),(32,53),(10,53)],GOLD)
        text(im,(5,85,w-10,22),'ZAP!',BONE,'seguibli.ttf')
    if k in ('Change','Mystery'):
        c=NAVY if k=='Change' else GOLD
        d.rectangle((5,5,w-6,h-6),outline=c,width=3)
        for x in range(6,w-9,11):
            for y in [31,h-38]:
                d.line((x,y,x+6,y),c,2)
        text(im,(20,12,w-40,12),'NO.  007328',c,'consolab.ttf')
        for x in range(24,w-23,4):
            d.line((x,h-29,x,h-11),c,1+(x*7%3))
        if k=='Change':
            text(im,(16,47,w-32,32),'CHANGE',c)
            d.rectangle((12,91,w-12,156),BONE,outline=c,width=2)
            text(im,(19,170,w-38,16),'CHOMP-O!',NAVY,'seguibli.ttf')
        else:
            d.ellipse((22,44,w-22,159),GOLD)
            text(im,(47,54,62,94),'?','#531788')
            text(im,(16,167,w-32,23),'MYSTERY',BONE)
    return im


def atlas(prefix):
    size,pad,tiles,colors=layout(prefix)
    rng=np.random.default_rng(814)
    rgb=np.zeros((size,size,3),dtype='u1')
    occupied=np.zeros((size,size),bool)
    for k,(x,y,tw,th) in tiles.items():
        w,h=tw-2*pad,th-2*pad
        def noise(s):
            m=rng.normal(size=(max(h//s,2),max(w//s,2))).astype('f')
            return np.asarray(Image.fromarray(m).resize((w,h),Image.Resampling.BICUBIC))
        j,i=np.mgrid[:h,:w]
        grain=noise(1)
        if k in colors:
            a=np.array(Image.new('RGB',(w,h),'#'+colors[k]),dtype=float)
            a*=1.02-.57*(j/(h-1))[:,:,None]
            a+=(grain*3+noise(4)*6)[:,:,None]
        else:
            a=np.array(graphics(k,w,h),dtype=float)
            edge=np.minimum.reduce([j,i,w-1-i,h-1-j])
            grime=noise(14)
            if prefix=='machine':
                if k!='sign':
                    a*=(1-.31*np.exp(-edge/6)-.16*(j/h)**4)[:,:,None]
                if k in ('sticker','side','lower','rail','vent','kick','lip','shutter','insert'):
                    marks=Image.new('L',(w,h))
                    pen=ImageDraw.Draw(marks)
                    for _ in range(w//3):
                        u,v=rng.integers(w),rng.integers(h)
                        pen.line((u,v,u+rng.integers(-19,18),v+rng.integers(1,8)),155)
                    wear=.49*grain+.72*noise(4)+.43*grime+2.55*np.exp(-edge/6)+np.array(marks)/70
                    a[wear>2.42]*=.48
                    a[wear>2.9]=[110,60,35]
                    a[wear>3.64]=[196,161,111]
                    if k=='sticker':
                        a[wear>3.4]=[54,71,99]
                if k=='side':
                    a*=(1-.5*(j/h)**6)[:,:,None]
                if k in ('monitor','sign'):
                    a[:]=a.mean(2)[:,:,None]
            a+=(grain*5+grime*6+noise(4)*4)[:,:,None]
        assert not occupied[y:y+th,x:x+tw].any(),k
        occupied[y:y+th,x:x+tw]=True
        rgb[y:y+th,x:x+tw]=np.pad(a.clip(0,255).astype('u1'),((pad,pad),(pad,pad),(0,0)),mode='edge')
    return rgb

