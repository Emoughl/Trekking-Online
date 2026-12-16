"""ValleyWrist: original first-person left hand for ValleyTrail (GDD 0.3, §11).

Run with Python 3, no dependencies; output always goes into a new temp folder.
Author in camera-local millimetres (+Z away from the eye); glTFast reflects X.
The root and ScreenAnchor share the centre of the 44 mm display, UV +Y up
in Unity. Use identity rotation under a 54-degree vertical FOV camera with
local position (-.0023, -.014, .125) metres for the raised pose.
Keep the dial blank: navigation and time belong to the game.
"""
from collections import defaultdict
from math import cos, sin, tau, sqrt, pi, exp
from pathlib import Path
from random import Random
from struct import pack
from tempfile import mkdtemp
import json
import zlib


def minus(a, b):
    return tuple(x - y for x, y in zip(a, b))


def cross(a, b):
    x, y, z = a
    u, v, w = b
    return y*w-z*v, z*u-x*w, x*v-y*u


def unit(a):
    d = sqrt(sum(x*x for x in a))
    assert d > 1e-10
    return tuple(x/d for x in a)


def tint(c, f):
    return tuple(min(255, max(0, round(x*f))) for x in c)


def tile(kind):
    """Tiny repeating monochrome detail in each surface's local UVs."""
    rng = Random(124)
    buf = bytearray()
    n = 128
    for y in range(n):
        buf.append(0)
        for x in range(n):
            s = 241 + rng.uniform(-8, 8)
            if kind == 'ripstop':
                s -= (x % 16 < 1 or y % 16 < 1) * 15 + ((x+y) % 4 == 0) * 10
            elif kind == 'nylon':
                s -= 40*(1+cos(tau*y/8)) + 17*(1+cos(tau*x/4+pi*(y//4)))
            elif kind == 'skin':
                s -= rng.random()**10 * 34
            v = round(s)
            buf.extend((v, v, v))

    def chunk(tag, data):
        return pack('>I', len(data)) + tag + data + pack('>I', zlib.crc32(tag+data))

    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', pack('>IIBBBBB', n, n, 8, 2, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(buf, 9)) + chunk(b'IEND', b''))


class Part:
    def __init__(self, name, rough=.75, metal=0, texture=None):
        self.name = name
        self.rough = rough
        self.metal = metal
        self.texture = texture
        self.positions, self.uv, self.colors, self.indices = [], [], [], []
        self.normals = defaultdict(lambda: [0., 0., 0.])

    def vertex(self, pos, color, uv):
        self.positions.append(pos)
        self.colors.append(tuple(round(255*(v/255)**2.2) for v in color))
        self.uv.append(uv)
        return len(self.positions)-1

    def face(self, *ids):
        p, q, r = (self.positions[i] for i in ids[:3])
        n = unit(cross(minus(q, p), minus(r, p)))
        for i in ids:
            for k in range(3):
                self.normals[i][k] += n[k]
        for j in range(2, len(ids)):
            self.indices.extend((ids[0], ids[j-1], ids[j]))

    def skin(self, rows, closed=False, caps=True):
        """Loft periodic rings; the first and last rim can be joined."""
        n = len(rows[0])
        for a, b in zip(rows, rows[1:] + (rows[:1] if closed else [])):
            for j in range(n):
                self.face(a[j-1], a[j], b[j], b[j-1])
        if not closed and caps:
            self.face(*reversed(rows[0]))
            self.face(*rows[-1])


hand = Part('LeftHand', .68, texture='skin')
shell = Part('RainShell', .78, texture='ripstop')
web = Part('WovenBand', .86, texture='nylon')
case = Part('ShockCase', .52)
metal = Part('Bezel', .38, .64)
screen = Part('ScreenAnchor', .62)
parts = (hand, shell, web, case, metal, screen)

skin = (206, 129, 84)
amber = (255, 166, 19)
rubber = (45, 49, 47)
edge = (123, 126, 118)
orange = (255, 132, 12)


def along(part, points, color, n=24, warp=None):
    """Each section is x, y, z, width radius, depth radius, bend°, tint."""
    rows = []
    for i, (x, y, z, a, b, angle, value) in enumerate(points):
        row = []
        for j in range(n):
            t = tau*j/n
            u, v, f = (0, 1, 1) if warp is None else warp(i, t)
            q = angle*pi/180
            h = v*b*sin(t)
            p = x+u-h*sin(q), y+v*a*cos(t), z+h*cos(q)
            row.append(part.vertex(p, tint(color, f*value), (p[0]/20, (p[1]+p[2]*.36)/20)))
        rows.append(row)
    part.skin(rows, caps=part is not shell)


def arm():
    """Blend the curved fingers into a single seamless hand with surface nets."""
    step = 3.17
    field = {}

    def bone(a, b, blend, width=1):
        # Smooth union of tapered elliptical capsules (depth scaled by width).
        x, y, z, r = a
        dx, dy, dz, dr = minus(b, a)
        dz /= width
        length = dx*dx+dy*dy+dz*dz
        pad = max(r, b[3])*max(1, width)+blend+step
        ranges = [range(int((min(u,v)-pad)//step), int((max(u,v)+pad)//step)+2)
                  for u,v in zip(a[:3], b)]
        for i in ranges[0]:
            xx = i*step-x
            for j in ranges[1]:
                yy = j*step-y
                dot = xx*dx + yy*dy
                for k in ranges[2]:
                    zz = (k*step-z)/width
                    t = max(0, min(1, (dot + zz*dz)/length))
                    d = sqrt((xx-dx*t)**2+(yy-dy*t)**2+(zz-dz*t)**2)-r-dr*t
                    old = field.get((i,j,k),100.)
                    field[i,j,k] = min(old,d)-max(0,blend-abs(d-old))**2/(4*blend)

    bone((-29,-10,39,28), (38,3,39,25), 5, .79)
    bone((32,4,39,24), (66,2,44,29), 10, .72)
    bone((72,-12,45,18), (76,15,43,16), 12, 1.19)
    for y, x, z, r in [(-19,134,45,10.8),(-1,132,41,10.3),(16,119,40,9.3),(29,100,45,8.5)]:
        # The knuckles roll away from the camera toward the fingertips.
        knuckle = (x-36,y,z-8,r+1.45)
        middle = (x-3,y-3,z+5,r)
        end = (x,y-4,z+14,r*.94)
        tip = (x-14,y-6,z+31,r*.78)
        bone((49, y*.66, 32, 9), knuckle, 7)
        bone(knuckle, middle, 2.2)
        bone(middle, end, 3.1)
        bone(end, tip, 5)
    bone((116,-16,56,14), (95,18,56,13), 7)
    # Thumb below the index, with daylight in the gap.
    bone((49,-11,48,18),(69,-32,42,14),10)
    bone((68,-31,42,14),(85,-45,44,11),7)
    bone((84,-45,44,11),(101,-51,43,10),4)
    bone((100,-51,43,10),(119,-44,42,8),5)

    # One quad around each edge crossing; each cell shares one vertex.
    cells = defaultdict(list)
    faces = []
    for p, a in field.items():
        for axis in range(3):
            q = list(p)
            q[axis] += 1
            b = field.get(tuple(q),100.)
            if (a < 0) == (b < 0): continue
            assert b != 100.
            v = list(p)
            v[axis] += a/(a-b)
            quad = []
            for du,dv in [(-1,-1),(0,-1),(0,0),(-1,0)]:
                corner = list(p)
                corner[(axis+1)%3] += du
                corner[(axis+2)%3] += dv
                key = tuple(corner)
                cells[key].append(v)
                quad.append(key)
            faces.append(quad if a < 0 else quad[::-1])

    ids = {}
    for key, pts in cells.items():
        x,y,z = (step*sum(v)/len(pts) for v in zip(*pts))
        f = 1-.19*exp(-(x/23)**4)-.18*exp(-((x+42)/7)**2)
        # Shallow longitudinal tendons and warmer knuckles.
        ridge = max(0,cos((y+1.0)*tau/17))**2
        relief = exp(-((x-75)/32)**2 - ((z-20)/10)**2)
        z -= relief*ridge*1.4
        blush = exp(-((x-99)/25)**2)
        c = tint((skin[0]+blush*6,skin[1]-blush*9,skin[2]-blush*4),f*(1+.04*relief*ridge))
        if ((x-115)/6)**2 + ((y+45-.39*(x-114))/4.8)**2 < 1 and z < 40:
            c = (231,163,138)
        ids[key] = hand.vertex((x,y,z), c, (x/17, (y+.42*z)/17))
    for face in faces:
        hand.face(*(ids[k] for k in face))

    # Bake a very small cavity term into finger folds rather than needing a shader.
    neighbours = defaultdict(set)
    for face in faces:
        for k in range(4):
            neighbours[ids[face[k]]].add(ids[face[k-1]])
            neighbours[ids[face[k-1]]].add(ids[face[k]])
    for i, ring in neighbours.items():
        pos = hand.positions[i]
        normal = unit(hand.normals[i])
        mean = (sum(v)/len(ring) for v in zip(*(hand.positions[j] for j in ring)))
        valley = sum(n*(v-p) for n,p,v in zip(normal, pos, mean))
        hand.colors[i] = tint(hand.colors[i], 1-.52*max(0,min(1,valley)))


def jacket():
    def folds(i, t):
        phase = sin(7*t+i*.65)+.58*sin(13*t-i*.43)+.35*sin(4*t+i)
        return phase*1.9 - 12*cos(t), 1+.059*phase, 1+.09*phase

    along(shell, [(x,x*.48,39-x*.08,r,r*.85,0,f) for x,r,f in [
        (-246,65,.9),(-170,58,1),(-153,61,1),(-137,54,.85),(-129,51,.79),
        (-120,55,.99),(-112,58,1),(-106,54,.91),(-90,47,.76),(-84,46,.78),
        (-74,51,1),(-66,50,.98),(-59,47,.91),(-54,41,.83),(-51,39,.74),
        (-46,38,.86),(-39,35,.8)]], amber, 56, folds)

    def cuff(i, t):
        a = sin(17*t)+.42*cos(31*t)
        return .48*a - 11*cos(t), 1+.018*a, 1+.05*a

    along(shell, [(x,.46*x,38,r,r*.84,-3,f) for x,r,f in [
        (-57,41,.76),(-55,42,1),(-54,42,1),(-53.4,41,.64),(-53,41,.78),(-51,41,.98),
        (-35,39,.93),(-34.5,38.7,.61),(-34,38,.76),(-33,39,1),(-32,39,1),(-31,37,.9),
        (-31,28,.59),(-37,26,.54)]], amber, 72, cuff)
    # Woven hook-and-loop tab and its binding.
    along(web, [(-58,-1,9,8.7,1,0,.75),(-56,-1,8,9,1.5,0,1),
                (-46,4,9,9,1.5,0,1),(-45,4,10,8.7,1,0,.8)], (74,70,63), 16)


def band():
    # Strap around the wrist, including keeper and sewn edge stripes.
    def wrap(lo, hi, c, lift=0):
        along(web, [(x,-5,36,42+lift+h,22+lift+h,0,f) for x,h,f in
                    [(lo,0,.62),(lo+.2,.32,1),(hi-.2,.32,1),(hi,0,.62)]], c, 44)

    wrap(-13, 13, (68,65,57))
    for k in (-1,1):
        wrap(k*11.3-.56,k*11.3+.56,(235,157,43),.24)
    for k in (-1,1):
        along(web,[(-14,k*31-4,15,5,3,0,.73),(-13,k*31-4,15,6,4,0,1),
                   (13,k*31-4,15,6,4,0,1),(14,k*31-4,15,5,3,0,.79)], (67,66,59), 20)
        for s in (-1,1):
            along(web, [(s*11+dx,k*31-4,15,6.3,4.25,0,1) for dx in (-.7,.7)], amber, 20)


def spin(part, profile, c, transform=lambda x,y,z: (x,y,z), n=64, tube=False):
    rows = []
    for r,z,f in profile:
        row = []
        for j in range(n):
            t = tau*j/n
            x,y = r*cos(t), r*sin(t)
            row.append(part.vertex(transform(x,y,z), tint(c,f), (.5+x/44,.5-y/44)))
        rows.append(row)
    part.skin(rows, closed=tube)


def slab(part, center, size, color, angle=0):
    """Soft-edged radial button or inset detail, oriented about the dial."""
    x, y, z = center
    a, b, d = (s*.5 for s in size)
    rows = []
    small = min(a,b,d) < .22
    curve = [(-1,1,1),(1,1,.72)] if small else [(-1,.84,1),(-.7,1,.95),(.74,1,.78),(1,.82,.6)]
    for level, scale, f in curve:
        row = []
        n = 4 if small else 8
        for j in range(n):
            t = tau*(j+.5)/n
            def bend(v):
                return abs(v)**.42*(1 if v>0 else -1)
            u, v = x+a*scale*bend(cos(t)), y+b*scale*bend(sin(t))
            row.append(part.vertex((u*cos(angle)-v*sin(angle),u*sin(angle)+v*cos(angle),z+level*d),
                                   tint(color,f), (0,0)))
        rows.append(row)
    part.skin(rows)


def watch():
    spin(case, [(23,1.1,.81),(26,2,1),(27,4,1),(27,12,.8),(25,15,.72)],rubber, n=80)
    # Lugs and strap pins.
    for s in (-1,1):
        for k in (-1,1):
            slab(case,(s*16.8,k*23.8-1,9.3),(5.6,17,13),rubber,s*k*.115)
            slab(metal,(s*16.9,k*24.5-1,3.2),(4,12,1.7),edge,s*k*.115)
    # Button axes point outwards. Radial X cross Y = Z after the rotation.
    for a in (-2.62,pi,2.62,-.54,.54):
        def crown(u,v,w):
            return w*cos(a)-v*sin(a), w*sin(a)+v*cos(a), 7.7-u
        spin(case, [(4.4,25,.8),(4.4,27,1),(3.9,27.6,.78)],rubber,crown,24)
        spin(metal, [(3.4,27.2,.65),(3.8,27.7,1),(3.8,28.8,.96),(3.2,29.3,.87)],
             edge,crown,24)
        for i in range(7):
            slab(case,(28.1,(i-3)*.84,7.7-sqrt(3.8**2-((i-3)*.84)**2)),
                 (1.18,.34,.28),rubber,a)
    slab(case,(26,.5,7),(5.1,13,9),rubber)
    slab(case,(27,.5,6.9),(4.2,10.5,7.4),orange)
    for y in (-3,-1,1,3):
        slab(case,(27.6,.5+y,3.2),(1.85,.36,.37),tint(orange,.77))
    # Bevels, recessed black gasket, and the bare glass.
    spin(metal,[(22.6,1.8,.56),(22.8,-.22,.57),(23.2,-.87,1.16),(23.6,-.93,.79),
                (25.8,-.93,.87),(26.6,-.16,1.14),(26.9,.6,.76),(26.9,2.1,.65),
                (26.6,3.2,.56)],edge,n=96,tube=True)
    spin(case,[(22.07,.58,.74),(22.1,-.08,1.22),(22.8,-.36,.8),(23.2,.84,.72)],
         rubber,n=112,tube=True)
    screen.face(*(screen.vertex((22*cos(t),22*sin(t),0),(25,39,34),
                                (.5+.5*cos(t),.5-.5*sin(t)))
                  for t in (-tau*i/112 for i in range(112))))
    for i in range(60):
        a = tau*i/60
        if i % 15 in (5,6,9,10): continue
        if i == 15:
            slab(case,(23.98,0,-1.06),(2.55,.93,.3),amber,a)
        elif i%5 == 0:
            slab(case,(24.3,0,-1.04),(1.84,.7,.22),(183,180,145),a)
        else:
            slab(metal,(23.84,0,-1.01),(.68,.24,.17),tint(edge,.5),a)
    for s in (-1,1):
        for k in (-1,1):
            def fastener(x,y,z):
                return s*15.1+x,k*19.7+y,z
            spin(case,[(1.77,-1.16,1),(1.98,-.82,.76),(1.98,-.66,1)],rubber,fastener,24)
            spin(metal,[(.67,-1.16,.42),(.78,-1.53,1.2),(1.23,-1.54,1.44),
                        (1.59,-1.12,.84),(1.59,-.87,.78)],edge,fastener,18,True)
            spin(case,[(.58,-1.24,.8),(.67,-1.1,.67)],rubber,fastener,6)


def export():
    data = bytearray()
    views, accs, nodes, meshes, materials, images, textures = [], [], [], [], [], [], []

    def add(blob, target=None):
        data.extend(b'\0'*(-len(data)%4))
        view = dict(buffer=0, byteLength=len(blob), byteOffset=len(data))
        if target:
            view['target'] = target
        views.append(view)
        data.extend(blob)
        return len(views)-1

    def attr(rows, kind, type_id, fmt, bounds=False):
        raw = b''.join(pack('<'+fmt, *v) for v in rows)
        view = add(raw, 34963 if kind == 'SCALAR' else 34962)
        info = dict(bufferView=view, componentType=type_id, count=len(rows), type=kind)
        if type_id == 5121:
            info['normalized'] = True
        if bounds:
            info['min'] = list(map(min, zip(*rows)))
            info['max'] = list(map(max, zip(*rows)))
        accs.append(info)
        return len(accs)-1

    for i, part in enumerate(parts):
        pbr = dict(metallicFactor=part.metal, roughnessFactor=part.rough)
        if part.texture:
            index = len(textures)
            view = add(tile(part.texture))
            pbr['baseColorTexture'] = dict(index=index)
            images.append(dict(name=part.texture, mimeType='image/png', bufferView=view))
            textures.append(dict(source=index))
        materials.append(dict(name=part.name, pbrMetallicRoughness=pbr))
        # glTF is right-handed; flip X and winding for Unity's importer.
        points = [(-x*.001,y*.001,z*.001) for x,y,z in part.positions]
        normals = [unit((-x,y,z)) for x,y,z in (part.normals[j] for j in range(len(points)))]
        colors = [(*c,255) for c in part.colors]
        ids = [(part.indices[j+k],) for j in range(0,len(part.indices),3) for k in (0,2,1)]
        attrs = dict(POSITION=attr(points,'VEC3',5126,'3f',True),
                     NORMAL=attr(normals,'VEC3',5126,'3f'),
                     TEXCOORD_0=attr(part.uv,'VEC2',5126,'2f'),
                     COLOR_0=attr(colors,'VEC4',5121,'4B'))
        prim = dict(attributes=attrs, material=i, indices=attr(ids,'SCALAR',5123,'H'))
        meshes.append(dict(name=part.name, primitives=[prim]))
        nodes.append(dict(name=part.name, mesh=i))
    data.extend(b'\0'*(-len(data)%4))
    doc = dict(asset=dict(version='2.0',generator='Trekking Online / generate_wrist.py'),
               scene=0, scenes=[dict(name='ValleyWrist', nodes=list(range(len(parts))))],
               nodes=nodes,meshes=meshes,materials=materials,images=images,textures=textures,
               accessors=accs,bufferViews=views,buffers=[dict(byteLength=len(data))])
    header = json.dumps(doc, separators=(',',':')).encode()
    header += b' '*(-len(header)%4)
    return (pack('<4sIIII',b'glTF',2,28+len(header)+len(data),len(header),0x4E4F534A)
            +header+pack('<II',len(data),0x004E4942)+data)


if __name__ == '__main__':
    arm()
    jacket()
    band()
    watch()
    path = Path(mkdtemp(prefix='ValleyWrist-'))/'ValleyWrist.glb'
    path.write_bytes(export())
    print(path, sum(len(p.indices)//3 for p in parts), 'triangles')
