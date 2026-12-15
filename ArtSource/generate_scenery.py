"""Generate original ValleyTrail GLBs using only the Python standard library."""
import json
import random
import struct
import zlib
from tempfile import mkdtemp
from math import cos, sin, sqrt, tau
from pathlib import Path




def texture(seed, pine):
    """Tileable grain at several scales, with fine striations for the needles."""
    rng = random.Random(seed)
    size = 256
    pixels = [0.] * (size * size)
    for n, strength in [(4, 21), (16, 19), (32, 16), (64, 16), (128, 17), (256, 22)]:
        values = [rng.uniform(-strength, strength) for _ in range(n * n)]
        for y in range(size):
            row, fy = divmod(y * n / size, 1)
            a, b = int(row) * n, (int(row) + 1) % n * n
            for x in range(size):
                col, fx = divmod((x + y // 2 if pine else x) * n / size, 1)
                i, j = int(col) % n, (int(col) + 1) % n
                pixels[y * size + x] += (
                    (values[a+i] * (1-fx) + values[a+j] * fx) * (1-fy)
                    + (values[b+i] * (1-fx) + values[b+j] * fx) * fy)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    raw = bytearray()
    for i, p in enumerate(pixels):
        if i % size == 0:
            raw.append(0)
        v = min(255, max(0, round(211 + p)))
        raw.extend((v, v, v))
    header = struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b"")


class Model:
    def __init__(self, seed):
        self.seed = seed
        self.rng = random.Random(seed)
        self.points = []
        self.data = bytearray()

    def face(self, a, b, c, color):
        u, v = ([q-p for p, q in zip(a, end)] for end in (b, c))
        n = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])
        length = sqrt(sum(x*x for x in n))
        normal = [x/length for x in n]
        axes = sorted(range(3), key=lambda i: abs(n[i]))[:2]
        light = self.rng.uniform(.87, 1.1)
        rgb = [light * (x/255)**2.2 for x in color]
        for p in (a, b, c):
            self.points.append(p)
            self.data.extend(struct.pack("<11f", *p, *normal, *(p[i] for i in axes), *rgb))

    def join(self, lower, upper, color):
        for i in range(len(lower)):
            self.face(lower[i-1], upper[i-1], lower[i], color)
            self.face(lower[i], upper[i-1], upper[i], color)

    def export(self, name, *, output=None, budget=800):
        count = len(self.points)
        assert count % 3 == 0 and count // 3 <= (1200 if name.startswith("pine") else budget)
        lo, hi = ([f(axis) for axis in zip(*self.points)] for f in (min, max))
        print(name, count // 3, "tris", [round(b-a, 2) for a,b in zip(lo,hi)])
        png = texture(self.seed, name.startswith("pine"))
        data = self.data + png
        attrs = ["POSITION", "NORMAL", "TEXCOORD_0", "COLOR_0"]
        accessors = [dict(bufferView=0, componentType=5126, count=count, byteOffset=o, type=t)
                     for o,t in [(0,"VEC3"),(12,"VEC3"),(24,"VEC2"),(32,"VEC3")]]
        accessors[0].update(min=lo, max=hi)
        doc = dict(asset=dict(version="2.0", generator="ValleyTrail"), scene=0,
                   scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=name)],
                   meshes=[dict(name=name, primitives=[dict(attributes=dict(zip(attrs,range(4))), material=0)])],
                   materials=[dict(name=name, pbrMetallicRoughness=dict(
                       baseColorTexture=dict(index=0), metallicFactor=0, roughnessFactor=.94))],
                   textures=[dict(source=0)], images=[dict(bufferView=1, mimeType="image/png", name=name+"_grain")],
                   buffers=[dict(byteLength=len(data))], accessors=accessors,
                   bufferViews=[dict(buffer=0,byteLength=len(self.data),byteStride=44,target=34962),
                                dict(buffer=0,byteOffset=len(self.data),byteLength=len(png))])
        header = json.dumps(doc, separators=(",",":")).encode()
        header += b" " * (-len(header) % 4)
        data += bytes(-len(data) % 4)
        with ((output or OUTPUT) / (name + ".glb")).open("wb") as out:
            out.write(struct.pack("<4s4I", b"glTF", 2, 28+len(header)+len(data), len(header), 0x4e4f534a))
            out.write(header + struct.pack("<I4s",len(data),b"BIN\0") + data)


def pine(index, height, width, tiers, green):
    model = Model(110+index)
    rand = model.rng.uniform
    trunk = None
    for y, r in [(0,.19),(.36,.12),(height*.48,.078),(height*.96,.012)]:
        ring = [(r*cos(i*tau/9),y,r*sin(i*tau/9)) for i in range(9)]
        if trunk:
            model.join(trunk, ring, (116,79,53))
        trunk = ring
    # Each whorl has drooping, forked boughs with a shaded underside.
    for k in range(tiers):
        t = k/tiers
        y = height * (.19 + t*.78)
        radius = width*.5 * (1-t)**.74
        branches = 8 - int(4*t)
        for j in range(branches):
            angle = tau*(j+rand(-.16,.16))/branches + 2.4*k
            r = radius * rand(.8,1.06)
            base = y + rand(-.08,.08)
            def point(d, side, rise):
                return (r*(d*cos(angle)-side*sin(angle)), base+rise, r*(d*sin(angle)+side*cos(angle)))
            top = point(0,0,min(height-base, height*.19))
            bottom = point(0,0,-.13)
            spread = 3.2/branches
            edge = [point(d,s*spread,r*h) for d,s,h in [
                (.23,-.9,.13),(.74,-.94,-.18),(.65,-.39,-.07),(1,0,-.23),
                (.69,.43,-.09),(.84,.78,-.19),(.26,1,.12)]]
            tint = rand(.83,1.09) * (.84+.37*t)
            for i in range(len(edge)):
                model.face(edge[i-1],top,edge[i],[v*tint for v in green])
                model.face(edge[i-1],edge[i],bottom,[v*tint*.68 for v in green])
    model.export(f"pine_tree_{index:02}")


def stone(model, origin, size, color, sides=16):
    rand = model.rng.uniform
    ox,oy,oz = origin
    sx,sy,sz = size
    angles = [(i+rand(-.21,.21))*tau/sides for i in range(sides)]
    radii = [rand(.84,1) for _ in angles]
    tilt = rand(-.18,.18)
    lower = None
    for level, radius in [(0,.64),(.14,.91),(.39,1),(.64,.95),(.84,.79),(.96,.51),(.99,.28)]:
        ring = []
        for a, scale in zip(angles,radii):
            r = scale*radius*rand(.94,1.06)
            h = level + min(level,1-level)*rand(-.18,.18)
            ring.append((ox+sx*(r*cos(a)+tilt*level),oy+sy*h,oz+sz*r*sin(a)))
        if lower:
            model.join(lower,ring,[v*(.65+.38*level) for v in color])
        else:
            for i in range(sides):
                model.face(ring[i-1],ring[i],origin,color)
        lower = ring
    for i in range(sides):
        model.face(lower[i-1],(ox+sx*tilt,oy+sy,oz),lower[i],color)


if __name__ == "__main__":
    OUTPUT = Path(mkdtemp(prefix="ValleyScenery-"))
    print(OUTPUT)
    pine(1,5.1,2.65,10,(61,116,80))
    pine(2,6.3,2.32,12,(48,101,84))
    pine(3,3.9,2.48,8,(82,128,76))
    for idx, (size, color) in enumerate([
        ((.83,1.06,.69),(155,154,141)), ((.62,.65,.51),(143,148,148)),
        ((.78,.54,.49),(170,157,137))],1):
        rock = Model(220+idx)
        stone(rock,(0,0,0),size,color)
        rock.export(f"boulder_{idx:02}")
    cairn = Model(321)
    y = 0
    for i,(r,h) in enumerate([(.45,.29),(.35,.18),(.25,.18),(.19,.16),(.112,.17)]):
        stone(cairn,(.025*(-1)**i,y,0),(r,h,r*.83),
              [(178,164,140),(130,136,137),(196,185,155)][i%3],10)
        y += h*.97
    cairn.export("trail_cairn")
