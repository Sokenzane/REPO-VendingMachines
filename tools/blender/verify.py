"""Read the Unity streams independently and check the animated assembly."""
import gzip
import io
import struct
from math import radians
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, MACHINE, ITEMS


def load(prefix):
    size,pivots=(1024,MACHINE) if prefix=='machine' else (512,ITEMS)
    raw=gzip.decompress((ROOT/f'assets/{prefix}_atlas.bin.gz').read_bytes())
    assert raw[:8]==b'BMA1'+struct.pack('<i',size)
    rgb=np.frombuffer(raw[8:],'u1').reshape(size,size,3)
    f=io.BytesIO(gzip.decompress((ROOT/f'assets/{prefix}_mesh.bin.gz').read_bytes()))
    def num():
        return struct.unpack('<I',f.read(4))[0]
    assert f.read(4)==b'BMV1' and num()==len(pivots)
    meshes={}
    for expected in pivots:
        name=f.read(num()).decode()
        assert name==expected
        vc,ic=num(),num()
        assert 0<vc<65536 and ic%3==0
        data=np.frombuffer(f.read(vc*32),'<f4').reshape(vc,8)
        tri=np.frombuffer(f.read(ic*4),'<i4').reshape(-1,3)
        assert np.isfinite(data).all() and tri.min()>=0 and tri.max()<vc
        assert np.allclose(np.linalg.norm(data[:,3:6],axis=1),1)
        assert np.all((data[:,6:]>=0)&(data[:,6:]<=1))
        a,b,c=data[tri,:3].transpose(1,0,2)
        normals=np.cross(b-a,c-a)
        assert np.all((normals*data[tri[:,0],3:6]).sum(axis=1)>0),name
        assert np.allclose(data[tri,3:6],data[tri[:,0],None,3:6]),name
        meshes[name]=(data[:,[0,2,1]],data[:,6:],tri[:,[0,2,1]])
    assert not f.read() and sum(len(m[2]) for m in meshes.values())<14000
    return rgb,meshes



def check():
    rgb,machine=load('machine')
    paper,items=load('items')
    assert set(items)==set('Can Bar Smoke Foam Flare Mystery Change Duck'.split())
    assert set(machine)==set('Body Glass Header Screen Flap Lever'.split()+
                             [f'{k}{i}' for k in ('Button','Coil') for i in range(5)])
    total=sum(len(m[2]) for m in machine.values())
    print('Machine total',total)
    # Project the four corners and interior of the amount field onto the flat coupon.
    p,uv,_=items['Change']
    field=(np.abs(p[:,1]-.0021)<1e-6)&(np.abs(p[:,2])<.068)&(uv[:,0]*512>350)
    assert field.sum()>=4
    mapping=np.linalg.lstsq(np.c_[p[field][:,[0,2]],np.ones(field.sum())],uv[field],rcond=None)[0]
    sample=np.array([(x,z,1) for x in np.linspace(-.045,.045,41)
                              for z in np.linspace(-.025,.015,21)])@mapping
    x,y=(sample*512).astype(int).T
    assert paper[y,x,0].min()>180
    for key,(p,uv,t) in {**machine,**items}.items():
        v=p+MACHINE.get(key,(0,0,0))
        print(key,len(t),v.min(0).round(5),v.max(0).round(5))
        if key in items:
            assert len(t)<1200 and np.allclose(v.max(0),-v.min(0))
            assert .15<=np.ptp(p,axis=0).max()<=.28
    assert abs(machine['Body'][0][:,2].min())<1e-6
    for name in ['Screen','Header']:
        p,uv,t=machine[name]
        face=uv[t[np.isclose(p[t,1],p[:,1].max()).all(axis=1)].ravel()]
        assert len(face)
        x,y=(face*1024).astype(int).T
        tile=rgb[y.min():y.max()+1,x.min():x.max()+1]
        assert tile.size and not np.ptp(tile,axis=2).any()
    def collider(name,angle=0,axis='X',delta=(0,0,0)):
        v,_,t=machine[name]
        r=Matrix.Rotation(radians(angle),3,axis)
        offset=Vector(MACHINE[name])+Vector(delta)
        return BVHTree.FromPolygons([r@Vector(q)+offset for q in v],t.tolist(),all_triangles=True)
    body=collider('Body')
    failures=[]
    def sweep(name,poses):
        failed=[]
        for i,pose in enumerate(poses):
            hits=body.overlap(pose)
            if hits:
                failed.append(i)
                if len(failed)==1:
                    v,_,t=machine['Body']
                    print(name,'contact',np.round(v[t[[a for a,b in hits]]].mean(axis=1)[:4],4))
        if failed:
            failures.append((name,min(failed),max(failed)))
    sweep('Flap',(collider('Flap',-a) for a in range(83)))
    sweep('Lever',(collider('Lever',a) for a in range(31)))
    for i in range(5):
        k=f'Coil{i}'
        sweep(k,(collider(k,a,'Y') for a in range(0,360,5)))
        k=f'Button{i}'
        sweep(k,(collider(k,delta=(0,-a*.00025,0)) for a in range(5)))
    assert not failures,failures
    print('Moving nodes clear of cabinet.')
    # Sweep each item's entire bounding volume through all five vending paths.
    # Split the path into a level slide and a straight fall.
    def box(lo,hi):
        points=[(x,y,z) for x in (lo[0],hi[0]) for y in (lo[1],hi[1]) for z in (lo[2],hi[2])]
        return BVHTree.FromPolygons(points,[(0,1,3,2),(4,5,7,6),(0,1,5,4),(2,3,7,6),
                                             (0,2,6,4),(1,3,7,5)])
    opening=box((-.073,.380,.966),(.387,.520,1.086))
    assert not body.overlap(opening) and not collider('Flap').overlap(opening)
    for i in range(5):
        coil=f'Coil{i}'
        x=MACHINE[coil][0]
        front=machine[coil][0][:,1].max()+MACHINE[coil][1]
        for name,(v,_,_) in items.items():
            w,d,h=v.max(0)
            assert .126-d>front and w<.086
            for y,z in [(.126,1.3331),(.26,.2601)]:
                path=box((x-w,y-d,z),(x+w,.26+d,1.3331+2*h))
                assert not body.overlap(path),(name,i,y)
                for k in ('Glass','Flap','Lever','Screen'):
                    assert not collider(k).overlap(path),(name,i,y,k)
    print('Verified both BMV1/BMA1 pairs and 40 delivery paths.')


if __name__=='__main__':
    check()

