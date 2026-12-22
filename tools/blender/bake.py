"""Bake per-corner occlusion into ramp UVs and serialize the two Unity streams."""
import gzip
import struct
from math import sin, cos, pi, tau, sqrt, atan2, radians
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, MACHINE, ITEMS, build
from paint import atlas, layout, WRAP


def tree(parts,group):
    points,triangles=[],[]
    for name,me,_ in parts:
        if name!=group:
            continue
        off=len(points)
        triangles.extend(tuple(off+j for j in t.vertices) for t in me.loop_triangles)
        points.extend(v.co.copy() for v in me.vertices)
    return BVHTree.FromPolygons(points,triangles,all_triangles=True)


def occlusion(bvh,p,n,radius):
    x=n.orthogonal().normalized()
    y=n.cross(x)
    total=0
    for i in range(20):
        a=i*pi*(3-sqrt(5))
        r=sqrt((i+.5)/20)
        v=(x*cos(a)+y*sin(a))*r+n*sqrt(1-r*r)
        d=bvh.ray_cast(p,v,radius)[3]
        if d is not None:
            total+=1-d/radius
    return total/20


def unity(v):
    return v.x,v.z,v.y


def artwork(key,pts,n):
    if key=='side':
        return key,[(.5+(p.y+.0245)*(1 if n.x>0 else -1)/.641,(1.803-p.z)/1.654) for p in pts]
    if key in WRAP:
        u=[.5-atan2(p.x,p.y)/tau for p in pts]
        if max(u)-min(u)>.5:
            u=[a+1 if a<.5 else a for a in u]
        v=[-p.z for p in pts]
    else:
        angle=radians(-4) if key=='sticker' else 0
        right=Vector((-cos(angle),0,-sin(angle))) if abs(n.y)>.5 else Vector((0,n.x,0))
        down=Vector((sin(angle),0,-cos(angle)))
        u=[p.dot(right) for p in pts]
        v=[p.dot(down) for p in pts]
        u=[(a-min(u))/(max(u)-min(u)) for a in u]
    v=[(a-min(v))/(max(v)-min(v)) for a in v]
    if key.startswith(('Change','Mystery')):
        i=int(key[-1])
        stops=[0,9,32,162,182,190]
        v=[1-(stops[i+1]*(1-a)+stops[i]*a)/190 for a in v]
        key=key[:-1]
    return key,list(zip(u,v))


def bake(prefix,pivots):
    parts=build(prefix)
    size,pad,tiles,colors=layout(prefix)
    def uv(key,u,v):
        x,y,w,h=tiles[key]
        return ((x+pad+.5+min(1,max(0,u))*(w-2*pad-1))/size,
                1-(y+pad+.5+min(1,max(0,v))*(h-2*pad-1))/size)
    blob=bytearray(b'BMV1'+struct.pack('<i',len(pivots)))
    count=0
    for name,pivot in pivots.items():
        bvh=tree(parts,name)
        indices,vertices,lookup=[],[],{}
        for group,me,paint in parts:
            if group!=name:
                continue
            faces={}
            for f in me.polygons:
                key=paint[f.index]
                pts=[me.vertices[i].co for i in f.vertices]
                n=f.normal
                if key in colors:
                    coords=[]
                    for p in pts:
                        moving=name.startswith(('Button','Coil'))
                        ao=occlusion(bvh,p.lerp(f.center,.06)+n*.00025,n,.085 if name=='Body' else .032)
                        u=.5+.46*sin(p.x*37+p.y*63+p.z*47)
                        v=.05+.93*ao+(.14*max(0,1-p.z) if name=='Body' else 0)
                        if moving:
                            v*=.65
                        coords.append((u,v))
                else:
                    key,coords=artwork(key,pts,n)
                faces[f.index]={i:uv(key,*q) for i,q in zip(f.vertices,coords)}
            for t in me.loop_triangles:
                ids=[]
                for i in t.vertices:
                    p=me.vertices[i].co-Vector(pivot)
                    data=struct.pack('<8f',*unity(p),*unity(t.normal),*faces[t.polygon_index][i])
                    if data not in lookup:
                        lookup[data]=len(vertices)
                        vertices.append(data)
                    ids.append(lookup[data])
                indices.extend([ids[0],ids[2],ids[1]])
        count+=len(indices)//3
        blob+=struct.pack('<i',len(name))+name.encode()+struct.pack('<ii',len(vertices),len(indices))
        blob+=b''.join(vertices)+np.asarray(indices,dtype='<i4').tobytes()
    rgb=atlas(prefix)
    out=ROOT/'assets'
    out.mkdir(exist_ok=True)
    for kind,buf in [('atlas',b'BMA1'+struct.pack('<i',size)+rgb[::-1].tobytes()),('mesh',blob)]:
        (out/(prefix+'_'+kind+'.bin.gz')).write_bytes(gzip.compress(buf,mtime=0))
    print(prefix,count,'triangles')


if __name__=='__main__':
    bake('machine',MACHINE)
    bake('items',ITEMS)

