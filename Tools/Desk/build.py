"""Build the four school props, in millimetres. Pure Python, no Unity import plug-in."""
from math import cos, sin, pi, tau, sqrt
from pathlib import Path
from struct import pack

ROOT = Path(__file__).resolve().parents[2] / "Assets/Chapter/Resources/AfterClass"
ATLAS = [(0, 0, 716, 1024), (756, 12, 764, 453), (756, 495, 757, 330), (756, 852, 598, 160)]
PAPER, CLOTH, METAL, PAINT, RUBBER, PRINT = range(6)
silver, brass, paper, indigo = "abbac1", "ccb17e", "e9e2d0", "234256"


def add(a, b):
    return tuple(i+j for i, j in zip(a, b))


def sub(a, b):
    return tuple(i-j for i, j in zip(a, b))


def cross(a, b):
    x, y, z = a
    u, v, w = b
    return (y*w-z*v, z*u-x*w, x*v-y*u)


def unit(a):
    n = sqrt(sum(x*x for x in a))
    return tuple(x/n for x in a) if n > 1e-9 else (0., 0., 0.)


class Model:
    def __init__(self):
        self.verts, self.tris = [], []
        self.offset = (0, 0, 0)
        self.angle = 0
        self.slope = 0

    def place(self, x=0, y=0, z=0, angle=0):
        self.offset = (x, y, z)
        self.angle = angle*pi/180
        self.slope = 0

    def vertex(self, xyz, normal, color, kind, uv=(0, 0)):
        def rot(v):
            x, y, z = v
            if self.slope:
                y,z=y*cos(self.slope)-z*sin(self.slope),y*sin(self.slope)+z*cos(self.slope)
            c, s = cos(self.angle), sin(self.angle)
            return (c*x-s*y, x*s+c*y, z)
        x, y, z = add(rot(xyz), self.offset)
        nx, ny, nz = rot(unit(normal))
        # Swapping y and z reverses parity. Reverse triangle winding at export.
        self.verts.append(pack("<3f3bB2H3Bx", x*.001, z*.001, y*.001, *[round(i*127) for i in (nx,nz,ny)],
                               kind, *[round(i*65535) for i in uv], *bytes.fromhex(color)))
        return len(self.verts)-1

    def join(self, a, b):
        for j, k in enumerate(a):
            self.tris += [(a[j-1], k, b[j]), (a[j-1], b[j], b[j-1])]

    def cap(self, ring, n, color, kind):
        ids = [self.vertex(v, n, color, kind) for v in ring]
        for i in range(2, len(ids)):
            self.tris.append((ids[0], ids[i-1], ids[i]))

    def shell(self, rings, color, kind):
        """Skin stacked counter-clockwise profiles. Split cap normals at flat seams."""
        last = None
        for r, row in enumerate(rings):
            ids = []
            for j, v in enumerate(row):
                a, b = unit(sub(v, row[j-1])), unit(sub(row[(j+1)%len(row)], v))
                t = sub(rings[min(r+1, len(rings)-1)][j], rings[max(0, r-1)][j])
                n = cross(add(a,b), t)
                ids.append(self.vertex(v, n, color, kind))
            if last:
                self.join(last, ids)
            last = ids
        for i in [0,-1]:
            row = rings[i] if i else rings[i][::-1]
            self.cap(row, cross(sub(row[1],row[0]),sub(row[2],row[1])), color, kind)

    def block(self, x, y, z, w, d, h, r, color, kind=PAPER, bevel=0, cuts=3):
        def section(height, off):
            outline = []
            for i, (a,b) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
                for j in range(cuts+1):
                    t = (i+j/cuts)*pi/2
                    outline.append((x+a*(w/2-r)+(r-off)*cos(t), y+b*(d/2-r)+(r-off)*sin(t), z+height))
            return outline
        levels = [(0,0), (h,0)]
        if bevel:
            levels = [(0,bevel), (bevel,0), (h-bevel,0), (h,bevel)]
        self.shell([section(v,off) for v,off in levels],color,kind)

    def tube(self, path, radius, color=silver, kind=METAL, n=6, close=False):
        last = first = None
        up = (0, 0, 1)
        for j, center in enumerate(path):
            t = unit(sub(path[(j+1)%len(path) if close else min(len(path)-1,j+1)],
                         path[j-1 if close else max(0,j-1)]))
            if abs(sum(x*y for x,y in zip(t,up))) > .94:
                up = (0,1,0) if abs(t[1]) < .85 else (1,0,0)
            side = unit(cross(t,up))
            up = cross(side,t)
            ids = []
            for i in range(n):
                angle = i*tau/n
                normal = tuple(a*cos(angle)+b*sin(angle) for a,b in zip(up,side))
                ids.append(self.vertex(add(center,[radius*u for u in normal]),normal,color,kind))
            if last:
                self.join(last,ids)
            else:
                first = ids
            last = ids
        if close:
            self.join(last,first)

    def lathe(self, profile, color, kind=PAINT, n=20):
        self.shell([[(x,r*cos(j*tau/n),r*sin(j*tau/n)) for j in range(n)] for x,r in profile],color,kind)

    def label(self, x, y, z, width, depth, slot):
        left, top, w, h = ATLAS[slot]
        ids = []
        for i,j in [(0,0),(1,0),(1,1),(0,1)]:
            uv = ((left+2+i*(w-4))/1536,1-(top+2+(1-j)*(h-4))/1024)
            ids.append(self.vertex((x+width*(i-.5),y+depth*(j-.5),z),(0,0,1),"ffffff",PRINT,uv))
        self.tris.extend([tuple(ids[:3]), (ids[0],ids[2],ids[3])])

    def binary(self):
        return (pack("<II",len(self.verts),3*len(self.tris))+b"".join(self.verts)
                +b"".join(pack("<3H",a,c,b) for a,b,c in self.tris))


def journal():
    m=Model()
    m.block(0,0,0,148,210,1,3,indigo)
    m.block(.3,0,1,144.1,208,9.8,2,"e0d7bf")
    for i in range(3):
        m.block(.6,0,2.8+i*2.54,144.6,208.35,.39,2,"f6f1dd")
    for i,c in enumerate(["be735d","c3a16a","819c96"]):
        m.block(71,68-i*22,3.4+i*2.41,20,15,.36,1.8,c)
    m.block(0,0,10.8,148,210,1,3,indigo)
    m.label(.5,0,11.88,145.6,207.2,0)
    for y in range(-94,99,12):
        m.block(-68,y,11.9,4.7,3,.08,1.3,"132432",RUBBER,cuts=1)
        m.tube([(-74.3+7.4*cos(t*tau/18), y, 7.59+7.1*sin(t*tau/18)) for t in range(18)],.66,brass,n=6,close=True)
    return m


def pouch():
    m=Model()
    # Offset profiles produce a slumped canvas gusset and a raised zipper ridge.
    sections=[]
    for h,w,d,xoff in [(0,179,56,0),(3,194,66,.7),(12,200,74,0),(22,196,67,-.9),
                        (31,184,49,-1.1),(35,175,31,-.6),(36,170,16,0)]:
        row=[]
        for j in range(40):
            a=j*tau/40
            x=(1 if cos(a)>0 else -1)*abs(cos(a))**.46
            y=(1 if sin(a)>0 else -1)*abs(sin(a))**.57
            row.append((xoff+w*.5*x,y*d*.5+.61*sin(7*a+h*.09),h+.68*sin(8*a+h*.04) if 1<h<33 else h))
        sections.append(row)
    m.shell(sections,"385163",CLOTH)
    m.tube(sections[2],.88,"233748",CLOTH,close=True)
    m.block(0,0,35.74,167,9.6,1,4,"192e39",CLOTH)
    for sign in [-1,1]:
        m.tube([(-83,sign*4,36.2),(-29,sign*4.4,36.7),(79,sign*4,36.4)],.79,"99a8a7",CLOTH)
        for i in range(42):
            m.block(-79+i*3.8+sign*.9,sign*1.02,36.7,2.17,2.3,1,.58,"928575",METAL,cuts=1)
    m.block(55,0,37.2,13,8.9,3.7,3,brass,METAL,.71)
    m.tube([(54,0,39),(54,0,43),(59,0,43),(64,0,40)],1.45,brass,n=9)
    m.place(50,0,41,18)
    m.tube([(5,0,0),(2,-3,0),(-22,-4,-1),(-26,-2,-1),(-26,2,-1),(-22,4,-1),(2,3,0)],1.37,brass,n=8,close=True)
    # The patch sits on the sloped front panel, above the highest cloth fold.
    m.place(-1,-23,31.81)
    m.slope=.475
    m.block(0,0,0,46,12,.9,1,"cec9aa",CLOTH)
    m.label(0,0,.99,45.6,11.7,3)
    return m


def revision():
    m=Model()
    m.block(0,0,0,141,84,.92,1.8,"c3beae")
    m.place(2,1,.94,-3)
    m.block(0,0,0,141,84,.46,1.8,paper)
    m.label(0,0,.52,140,83,1)
    m.tube([(-61,-26,1),(-48,-26,1),(-46,-24,1),(-46,-22,1),(-48,-20,1),(-71,-20,1),
            (-73,-22,.12),(-73,-24,0),(-71,-24,-.26),(-51,-24,-.26)],.49,silver)
    m.place(6,-65,4.23,4)
    m.lathe([(-66,4),(70,4)],"bb7756",n=6)
    m.lathe([(-80,1),(-66,4)],"d7b58c",n=6)
    m.lathe([(-84,.12),(-80,1.07)],"303535",n=8)
    m.lathe([(70,4.1),(80,4.1)],silver,METAL,12)
    for x in [71,74,78]:
        m.lathe([(x,4.23),(x+.71,4.23)],"839797",METAL,12)
    m.lathe([(80,3.8),(86,3.8),(87,3.35)],"c5857a",RUBBER,12)
    m.place(37,57,0,-8)
    m.block(0,0,0,48,19,10,2.1,"d1d3c8",RUBBER,1)
    m.block(3,0,.06,33.5,19.4,10.5,1.6,indigo,PAPER,.44)
    m.label(3,0,10.64,32.8,18.6,2)
    return m


def pen():
    m=Model()
    m.lathe([(-69,1.8),(-68,4),(-66,5.15),(-60,5.8),(-25,6.26),(10,6.3)],"1d4277",PAINT,32)
    # Two sets of shallow tooth marks correspond to the writing on P24 and P42.
    barrel=[(9,6.46),(10.2,7.2),(12,7.47),(38,7.47)]
    barrel.extend((x*.5,7.47) for x in range(83,120))
    barrel.extend([(61,7.47),(66,7.21),(68.4,5.9),(69,3.82)])
    def enamel(x,r,a):
        loss=0
        for center,phase,depth in [(46,.28,.63),(55,-.32,.44)]:
            for tooth in (-1,1):
                ds=((x-center-tooth*1.48)/1.24)**2
                da=(sin(a-phase)*5.3)**2
                loss+=depth*max(0,1-ds-da)**2
        return (x,(r-loss)*cos(a),(r-loss)*sin(a))
    m.shell([[enamel(x,r,j*tau/48) for j in range(48)] for x,r in barrel],"183666",PAINT)
    for x,w,r in [(-65,2,5.58),(9.5,2.95,7.55),(13.9,.7,7.64),(63,3,7.61),(66.6,.85,6.94)]:
        m.lathe([(x,r-.26),(x+.23,r),(x+w-.23,r),(x+w,r-.28)],silver,METAL,32)
    for j in range(5):
        x=16+j*1.26
        m.lathe([(x,7.51),(x+.51,7.51)],"112846",RUBBER,28)
    m.lathe([(68.6,4.55),(69.5,3.6),(70,.86)],"6f8e9b",METAL,28)
    # Curved, tapered clip with folded edges and a rounded contact toe.
    profiles=[]
    for x,h,w in [(19,9.2,1),(20,9.42,1.47),(22,9.1,1.66),(29,9.4,1.8),
                  (49,9.84,2),(59,10.2,2.14),(63,10.1,2.26),(64,8.7,2.06),(65,7.35,1.9)]:
        profiles.append([(x,w*cos(t*tau/12),h+.59*sin(t*tau/12)) for t in range(12)])
    m.shell(profiles,"c5cdd2",METAL)
    m.block(22,0,7.37,4.1,2.86,1.83,1.23,silver,METAL,.44)
    return m


if __name__=="__main__":
    items=[journal(), pouch(), revision(), pen()]
    for part in items:
        print(len(part.verts),"vertices",len(part.tris),"triangles")
    (ROOT/"DeskKit.bytes").write_bytes(b"DSK1"+pack("<I",len(items))+b"".join(m.binary() for m in items))
