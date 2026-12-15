"""Bake seamless scree/pebble and snow terrain textures (diffuse + OpenGL normal) in a fresh directory.

Everything is generated from code: no photos, scans or third-party images. Output files:
alpine_scree_Diffuse.png, alpine_scree_nor_gl.png, alpine_snow_Diffuse.png, alpine_snow_nor_gl.png.
"""
from math import cos, floor, sin, sqrt, tau
from pathlib import Path
from random import Random
from struct import pack
from tempfile import mkdtemp
from zlib import compress, crc32

SIZE = 512


def lattice_noise(seed, cells):
    """Periodic value noise: a `cells` x `cells` lattice that wraps exactly at the tile edge."""
    rng = Random(seed)
    grid = [[rng.random() for _ in range(cells)] for _ in range(cells)]

    def sample(u, v):
        x, y = u * cells, v * cells
        x0, y0 = int(floor(x)), int(floor(y))
        fx, fy = x - x0, y - y0
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        a = grid[y0 % cells][x0 % cells]
        b = grid[y0 % cells][(x0 + 1) % cells]
        c = grid[(y0 + 1) % cells][x0 % cells]
        d = grid[(y0 + 1) % cells][(x0 + 1) % cells]
        return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy
    return sample


def fbm(seed, base, octaves):
    layers = [(lattice_noise(seed + i, base * 2 ** i), .5 ** i) for i in range(octaves)]
    total = sum(w for _, w in layers)
    return lambda u, v: sum(n(u, v) * w for n, w in layers) / total


def scree():
    rng = Random(2207)
    cells = 30  # stones per tile edge, jittered on a wrapped grid
    points = {}
    # Mostly grey granite and schist, a few weathered ochre pebbles.
    palette = [(.46, .46, .44)] * 5 + [(.39, .39, .38)] * 4 + [(.54, .53, .50)] * 3 + [
        (.34, .33, .31), (.50, .44, .37), (.47, .40, .33)]
    for gy in range(cells):
        for gx in range(cells):
            jitter = (rng.uniform(.2, .8), rng.uniform(.2, .8))
            colour = palette[rng.randrange(len(palette))]
            shade = rng.uniform(.84, 1.1)
            # Some cells hold only grit; others small or larger stones.
            size = 0.0 if rng.random() < .22 else rng.uniform(.32, .82)
            points[(gx, gy)] = (jitter, tuple(c * shade for c in colour), size)
    grit = fbm(31, 32, 3)
    stain = fbm(57, 4, 3)
    height, albedo = [], []
    for y in range(SIZE):
        for x in range(SIZE):
            u, v = x / SIZE, y / SIZE
            px, py = u * cells, v * cells
            cx, cy = int(floor(px)), int(floor(py))
            best = second = 9.0
            best_cell = None
            for oy in (-1, 0, 1):
                for ox in (-1, 0, 1):
                    gx, gy = cx + ox, cy + oy
                    (jx, jy), colour, size = points[(gx % cells, gy % cells)]
                    if size <= 0:
                        continue
                    d = sqrt((gx + jx - px) ** 2 + (gy + jy - py) ** 2) / size
                    if d < best:
                        second, best, best_cell = best, d, colour
                    elif d < second:
                        second = d
            # Stone where the scaled distance is under 1; grit everywhere else.
            edge = max(0.0, min(second - best, 1.0 - best))
            dome = min(1.0, edge * 2.2)
            dome = sqrt(dome) if dome > 0 else 0.0
            g = grit(u, v)
            gravel = .2 + .25 * g  # sandy grit between stones
            h = .25 + dome * .75 + g * .1 if edge > .03 else gravel
            height.append(h)
            s = stain(u, v)
            if edge > .03:
                r, gg, b = best_cell
                light = .72 + .38 * dome + .12 * (g - .5)
                col = (r * light, gg * light, b * light)
            else:
                col = (.40 + .1 * g, .37 + .09 * g, .32 + .07 * g)
            # Faint iron staining and lichen breakup, as on alpine moraine.
            col = (col[0] * (1 + .10 * (s - .5)), col[1] * (1 + .04 * (s - .5)), col[2] * (1 - .08 * (s - .5)))
            albedo.append(col)
    return albedo, height


def snow():
    grain = fbm(91, 64, 2)
    drift = fbm(113, 3, 4)
    ripples = [(3, 7, .8, .25), (5, 11, 2.1, .12), (-4, 9, 4.0, .08)]
    height, albedo = [], []
    for y in range(SIZE):
        for x in range(SIZE):
            u, v = x / SIZE, y / SIZE
            d = drift(u, v)
            wave = sum(a * sin(tau * (kx * u + ky * v) + p) for kx, ky, p, a in ripples)
            g = grain(u, v)
            h = .5 * d + .35 * wave + .15 * g
            height.append(h)
            base = .86 + .08 * d + .05 * (g - .5)
            sparkle = .06 if g > .83 else 0.0
            blue = .03 * (1 - d)  # shaded hollows read slightly blue
            albedo.append((base - blue + sparkle, base - blue * .5 + sparkle, base + .02 + sparkle))
    return albedo, height


def normals(height, strength):
    out = []
    for y in range(SIZE):
        for x in range(SIZE):
            def h(ix, iy):
                return height[(iy % SIZE) * SIZE + (ix % SIZE)]
            dx = (h(x + 1, y) - h(x - 1, y)) * strength
            dy = (h(x, y + 1) - h(x, y - 1)) * strength
            n = (-dx, -dy, 1.0)
            length = sqrt(n[0] ** 2 + n[1] ** 2 + 1.0)
            out.append(tuple(.5 + .5 * c / length for c in n))
    return out


def png(pixels):
    def chunk(tag, data):
        return pack('>I', len(data)) + tag + data + pack('>I', crc32(tag + data))

    header = pack('>IIBBBBB', SIZE, SIZE, 8, 2, 0, 0, 0)
    rows = bytearray()
    # Image rows were generated bottom-up (Unity UV); PNG stores the top row first.
    for y in reversed(range(SIZE)):
        rows.append(0)
        for x in range(SIZE):
            rows.extend(max(0, min(255, round(255 * c))) for c in pixels[y * SIZE + x])
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header)
            + chunk(b'IDAT', compress(bytes(rows), 9)) + chunk(b'IEND', b''))


if __name__ == '__main__':
    output = Path(mkdtemp(prefix='TrekkingAlpineGround-'))
    for name, bake, strength in (('alpine_scree', scree, 9.0), ('alpine_snow', snow, 3.0)):
        albedo, height = bake()
        (output / f'{name}_Diffuse.png').write_bytes(png(albedo))
        (output / f'{name}_nor_gl.png').write_bytes(png(normals(height, strength)))
    print(output)
