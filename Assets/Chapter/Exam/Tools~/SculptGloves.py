"""Bake first-person glove meshes, no Python needed in the game.
Python 3.12, numpy, scipy, scikit-image, fast-simplification. Dimensions in millimetres.
The surface is a smooth union of the wrist, palm pads and five bent digits.
"""
from pathlib import Path
import struct
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates, label
from skimage.measure import marching_cubes
import fast_simplification

def unit(v):
    return v / np.maximum(1e-6,np.linalg.norm(v,axis=-1,keepdims=True))

def hand(support,width,base,offset):
    lo=np.array([-108,base-68,254] if support else [-51,-166,-63],np.float32)
    hi=np.array([65,base+64,423] if support else [117,6,160],np.float32)
    cells=np.ceil((hi-lo)/1.2).astype(int)
    p=[v*1.2+l for v,l in zip(np.ogrid[tuple(slice(0,x) for x in cells)],lo)]
    p=[w.astype(np.float32) for w in p]
    field=np.full(cells,100,np.float32)
    def blend(a,d,k):
        return np.minimum(a,d)-np.square(np.maximum(k-np.abs(a-d),0))/(4*k)
    def curve(k,*pts):
        nonlocal field
        part=100
        for a,b in zip(pts,pts[1:]):
            dx,dy,dz=np.subtract(b[:3],a[:3])
            x,y,z=[w-c for w,c in zip(p,a)]
            u=np.clip((x*dx+y*dy+z*dz)/max(1,dx*dx+dy*dy+dz*dz),0,1)
            d=np.sqrt((x-dx*u)**2+(y-dy*u)**2+(z-dz*u)**2)-(a[-1]+u*(b[-1]-a[-1]))
            part=blend(part,d,2.5)
        field=blend(field,part,k)
    if support:
        x,y=width,base
        # Thenar pad, hypothenar edge and the knuckles wrapping the underside.
        curve(10,(-72,y-33,291,22),(-59,y-24,309,23),(-x-14,y-8,340,18),(-x-10,y-7,369,14))
        curve(10,(-x-15,y-9,324,17),(-x+1,y-13,346,15),(-x+6,y-12,380,13),(-x+9,y-10,399,10))
        curve(8,(-x-6,y-10,372,13),(4,y-11,370,12),(8,y-10,394,10))
        curve(8,(-x-9,y-8,343,13),(2,y-10,349,12))
        for j,(z,r,rise) in enumerate([(333,8.1,14),(352,9.2,26),(372,9.5,31),(393,9,25)]):
            end=x+6+j*.38
            curve(4,(-13,y-12,z,r+2),(9,y-10,z+1,r+.9),(x-1,y-9,z+2,r+.2),
                  (end,y-1,z+3,r),(end+1,y+rise*.59,z+4,r-.45),
                  (end-1.5,y+rise,z+6,r-1.05),(end-5,y+rise+4,z+7,r-1.9))
        curve(10,(-x-16,y-7,326,15),(-x-11,y+11,337,14),(-x-10,y+25,357,11.8),
              (-x-10,y+35,378,10.4),(-x-8,y+38,390,9.6),(-x-7,y+37,399,8))
        # Avoid hard clipping across the wood. Leave a small contact patch.
        qx,qy=np.abs(p[0])-x+4,np.abs(p[1]-y-24)-20
        grip=np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-4.35
        field=-blend(-field,grip,2)
    else:
        d=offset
        curve(12,(68,-117,-16+d,22),(47,-100,-3+d,23),(34,-84,21+d,18),(32,-80,44+d,14))
        curve(9,(41,-116,1+d,17),(33,-117,35+d,15),(23,-119,47+d,12))
        curve(7,(30,-113,38+d,14),(32,-85,47+d,14),(30,-73,53+d,12))
        curve(9,(36,-84,6+d,17),(16,-66,0+d,13),(-10,-64,2+d,11),(-26,-68,19+d,10),(-27,-69,38+d,8.3))
        for j in range(3):
            y,z,r=-93-j*18,70+d-j*6,9.15-j*.5
            curve(4,(29,y,z-29,r+2),(22,y,z-5,r+1),(7,y,z,r),(-12,y,z-1,r-.2),(-22,y,z-9,r-.95),(-24,y,z-21,r-1.3))
        curve(6,(30,-76,43+d,11),(25,-67,67+d,9.4),(18,-63,89+d,8.6),(7,-62,100+d,8),(-2,-65,99+d,7.4))
    field=gaussian_filter(field,.94)
    assert label(field<0)[1]==1, "Every digit must connect to the palm"
    pts,tri,_,_=marching_cubes(field,0,gradient_direction='ascent',allow_degenerate=False)
    assert all(pts.min(0)>0) and all(pts.max(0)<cells-1), "Increase sculpt bounds"
    pts,tri=fast_simplification.simplify(pts,tri,target_count=8800,agg=5)
    def sample(vol,xyz):
        return map_coordinates(vol,xyz.T,order=1,mode='nearest')
    normal=unit(np.stack([sample(f,pts) for f in np.gradient(field)],-1))
    a,b,c=pts[tri].transpose(1,0,2)
    if np.mean(np.sum(np.cross(b-a,c-a)*normal[tri[:,0]],axis=1))<0: tri=tri[:,::-1]
    shadow=np.clip(sample(field,pts+normal*9)/9,.28,1)
    shade=(.67+.33*shadow)[:,None]
    xyz=(pts*1.2+lo)*.001
    v=np.column_stack((xyz,normal,shade)).astype('<f4')
    print("support" if support else "grip",width,len(pts),len(tri))
    return struct.pack('<II',len(v),tri.size)+v.tobytes()+tri.astype('<H').tobytes()

if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'Resources/Exam/Gloves.bytes'
    blocks=[hand(True,27,-27,0),hand(True,41,-73,0),hand(True,36,-41,0),
            hand(False,0,0,0),hand(False,0,0,7)]
    out.write_bytes(b'GV01'+b''.join(blocks))
