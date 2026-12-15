"""Bake seamless linear RG water slopes and B breakup noise in a fresh directory."""
from math import cos, sin, tau
from pathlib import Path
from random import Random
from statistics import mean, pstdev
from struct import pack
from tempfile import mkdtemp
from zlib import compress, crc32

SIZE = 256


def waves(rng, count, low, high, amplitude):
    # Integer frequencies guarantee exact wrapping in both directions.
    for i in range(count):
        angle = tau * (i + rng.random()) / count
        frequency = rng.uniform(low, high)
        yield (round(frequency * cos(angle)), round(frequency * sin(angle)),
               tau * rng.random(), amplitude)


def sample(spectrum, u, v):
    return sum(amp * sin(tau * (kx * u + ky * v) + phase)
               for kx, ky, phase, amp in spectrum)


def quantize(values, sigma):
    midpoint, gain = mean(values), sigma / pstdev(values)
    return bytes(max(0, min(255, round(255 * (.5 + gain * (x - midpoint)))))
                 for x in values)


def bake():
    rng = Random(7541)
    water = [*waves(rng, 70, 10, 21, 1), *waves(rng, 46, 24, 43, .23)]
    flecks = [*waves(rng, 33, 3, 10, 1), *waves(rng, 36, 12, 32, .54)]
    height, noise = [], []
    for y in range(SIZE):
        for x in range(SIZE):
            u, v = x / SIZE, y / SIZE
            a = u + .012 * sin(tau * (2 * u + 3 * v)) + .004 * sin(tau * (5 * u - 6 * v))
            b = v + .010 * cos(tau * (3 * u - v)) + .005 * sin(tau * (7 * v + 4 * u))
            height.append(sample(water, a, b))
            noise.append(sample(flecks, a, b))

    def h(x, y):
        return height[(y % SIZE) * SIZE + (x % SIZE)]

    # Central differences in Unity UV space. PNG stores the top row first.
    du, dv, blue = [], [], []
    for y in reversed(range(SIZE)):
        for x in range(SIZE):
            du.append(h(x + 1, y) - h(x - 1, y))
            dv.append(h(x, y + 1) - h(x, y - 1))
            blue.append(noise[y * SIZE + x])
    return quantize(du, .18), quantize(dv, .18), quantize(blue, .16)


def png(channels):
    def chunk(tag, data):
        return pack('>I', len(data)) + tag + data + pack('>I', crc32(tag + data))

    header = pack('>IIBBBBB', SIZE, SIZE, 8, 2, 0, 0, 0)
    rows = bytearray()
    for start in range(0, SIZE * SIZE, SIZE):
        rows.append(0)
        for i in range(start, start + SIZE):
            rows.extend(channel[i] for channel in channels)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header)
            + chunk(b'IDAT', compress(rows, 9)) + chunk(b'IEND', b''))


if __name__ == '__main__':
    output = Path(mkdtemp(prefix='TrekkingCreek-'))
    (output / 'CreekFlow.png').write_bytes(png(bake()))
    print(output)
