"""Offline smoke tests for the checked-in meshes, footprints and menu bounds."""
from pathlib import Path
import json
import math
import re
import struct

ROOT = Path(__file__).resolve().parents[2] / "Assets/Chapter"
ART = ROOT / "Resources/AfterClass"


def require(condition, why):
    if not condition:
        raise ValueError(why)


def meshes():
    parts = []
    with (ART / "DeskKit.bytes").open("rb") as f:
        require(f.read(8) == b"DSK1\x04\0\0\0", "format or mesh count")
        for group in range(4):
            count, size = struct.unpack("<II", f.read(8))
            require(0 < count <= 65535 and 0 < size <= 400000 and size % 3 == 0, "index count")
            verts = list(struct.iter_unpack("<3f3bB2H3Bx", f.read(count*24)))
            require(len(verts) == count, "incomplete vertices")
            for v in verts:
                require(all(math.isfinite(c) and abs(c)<.2 for c in v[:3]), "model units")
                require(125 < math.hypot(*v[3:6]) < 129 and v[6] in range(6), "surface")
                if v[6] == 5:
                    require(0 < min(v[7:9]) and max(v[7:9]) < 65535, "label UV")
            if group < 3:
                require(-.00016 <= min(v[1] for v in verts) < .00025, "object off desk")
            triangles = list(struct.iter_unpack("<3H", f.read(size*2)))
            require(len(triangles)*3 == size, "incomplete faces")
            for face in triangles:
                require(max(face) < count, "vertex reference")
                a, b, c = (verts[k] for k in face)
                require(a[6] == b[6] == c[6], "mixed surface")
                u, v, w = (b[k]-a[k] for k in range(3))
                x, y, z = (c[k]-a[k] for k in range(3))
                normal = (v*z-w*y, w*x-u*z, u*y-v*x)
                require(sum(n*(a[i+3]+b[i+3]+c[i+3]) for i,n in enumerate(normal)) > 0,
                        "degenerate or reversed face")
            parts.append(verts)
            print("mesh", group, "vertices", count, "triangles", len(triangles))
        require(not f.read(1), "trailing bytes")
    with (ART / "September.png").open("rb") as f:
        header = f.read(24)
        require(header[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II",header[16:]) == (1536,1024), "print atlas")
    return parts


def desks(parts):
    source = (ROOT / "ChapterDesk.cs").read_text(encoding="utf-8-sig")
    rooms = [line for line in source.splitlines() if "new Spot(" in line]
    require(len(rooms) == 9,"missing room")
    data = json.loads((ART / "School.json").read_bytes())
    layouts = {row["id"]: row for row in data["sources"]}
    counts = []
    for number,line in enumerate(rooms,1):
        layout = layouts["desks" if number==1 else "Layout"+str(number)]
        used = set()
        for raw in re.findall(r"new Spot\(([^)]+)\)",line):
            index, kind, offset_x, offset_z, yaw = map(int,raw.split(","))
            require(index not in used and layout["nodes"][index].startswith("Desk_"), "invalid desk")
            require(0 <= kind < 3,"unexpected interactive prop")
            used.add(index)
            angle = math.radians(yaw)
            cs, sn = math.cos(angle), math.sin(angle)
            for v in parts[kind]:
                x = offset_x*.001 + cs*v[0] + sn*v[2]
                z = offset_z*.001 - sn*v[0] + cs*v[2]
                require(abs(x)<.3375 and abs(z)<.235, "desk overhang")
        counts.append(len(used))
    require(counts == [7,5,5,9,9,9,3,3,3], "classroom distribution")
    require(len(data["notes"]) == len({n["id"] for n in data["notes"]}) == 60,"item count")
    print("decorated desks",sum(counts),counts,"original interactions",len(data["notes"]))


def mist():
    # A numeric reference for the Unity Play mode checks. No engine dependency.
    source = (ROOT / "LocalMist.cs").read_text(encoding="utf-8-sig")
    def param(name):
        return float(re.search(name+r"=([0-9.]+)f",source).group(1))
    require(param("MaxOpacity")<=.16,"mist opacity")
    maximum = 0.
    for w,h in [(360,800),(800,600),(1366,768),(1920,1080),(2560,1440),(3440,1440),(5120,1440)]:
        for step in range(1001):
            t = step/1000
            factor = .42+.58*t*t*(3-2*t)
            width = min(w*param("MaxWidth"),h*.54)*factor
            height = min(h*param("MaxHeight"),w*.29)*factor
            maximum = max(maximum,width*height/(w*h))
    require(maximum<=.119001,"mist bounds")
    print("max normalized mist rectangle",round(maximum,4))


if __name__ == "__main__":
    desks(meshes())
    mist()
