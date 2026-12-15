"""Author close-range conifer branch cards for the Poly Haven Fir Tree 01 twig atlas."""
from math import sin, cos, tau
from pathlib import Path
from random import Random
from tempfile import mkdtemp


def tree(path, seed, height, radius, levels):
    rng = Random(seed)
    rand = rng.uniform
    lines = []
    count = 0

    def quad(points, uv):
        nonlocal count
        for p in points:
            lines.append('v %.5f %.5f %.5f' % p)
        for t in uv:
            lines.append('vt %.5f %.5f' % t)
        lines.append('f ' + ' '.join(f'{i}/{i}' for i in range(count+1, count+5)))
        count += 4

    # Bark occupies a separate UV range. No copy of the source tree mesh is used.
    for i in range(9):
        a, b = tau*i/9, tau*(i+1)/9
        quad([(cos(t)*r, h, sin(t)*r) for t,h,r in [
            (a,-.13,.124),(b,-.13,.124),(b,height-.12,.018),(a,height-.12,.018)]],
            [(2+i/9,0),(2+(i+1)/9,0),(2+(i+1)/9,2),(2+i/9,2)])

    def frond(base, angle, length, rise, roll):
        x,y,z = base
        c,s = cos(angle),sin(angle)
        span = .53 * length
        def pos(t, side):
            offset = side * span * cos(roll)
            return (x+c*length*t-s*offset, y+t*rise+side*span*sin(roll), z+s*length*t+c*offset)
        quad([pos(0,-1),pos(0,1),pos(1,1),pos(1,-1)],
             [(.63,.168),(.996,.168),(.996,.565),(.63,.565)])

    for i in range(levels):
        t = i/levels
        y = height*(.14+.82*t)
        r = radius*(1-t)**.67
        n = 9-int(t*4)
        for j in range(n):
            angle = (j+rand(-.18,.18))*tau/n+2.4*i
            length = r*rand(.71,1.08)
            h = y+rand(-.09,.09)
            rise = length*rand(-.38,-.12)+t*.25
            for roll in (-.75,.58):
                frond((0,h,0),angle,length,rise,roll)
            for sign in (-1,1):
                for start in (.13,.42):
                    base = (cos(angle)*length*start,h+rise*start,sin(angle)*length*start)
                    frond(base,angle+sign*rand(.24,.62),length*(.95-start),
                          rise*(1-start)+rand(-.08,.18),sign*rand(.2,1.35))
    for j in range(6):
        frond((0,height-.54,0),tau*j/6,.26,.54,1.3)
    path.write_text('\n'.join(lines)+'\n')
    print(path.name, count//2, 'tris')


if __name__ == '__main__':
    out = Path(mkdtemp(prefix='TrailBranches-'))
    print(out)
    for i, args in enumerate([(5.1,1.28,11),(6.3,1.1,12),(3.9,1.19,9)],1):
        tree(out/f'Branches0{i}.obj', 501+i, *args)
