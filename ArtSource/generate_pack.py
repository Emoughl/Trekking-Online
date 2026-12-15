"""Expedition pack in chest-local metres, exported into a fresh directory."""
from math import cos, sin, tau, copysign
from pathlib import Path
from tempfile import mkdtemp
from generate_scenery import Model

pack = Model(174)
canvas = (174, 105, 54)
leather = (107, 70, 43)
webbing = (51, 52, 44)
metal = (172, 166, 142)


def section(center, size, color, roundness=.35, horizontal=False, sides=12):
    """Rounded canvas panels or cylindrical equipment."""
    x, y, z = center
    w, h, d = (v / 2 for v in size)
    def bend(v):
        return copysign(abs(v)**roundness, v)
    prev = None
    for t, scale in [(-1,.70),(-.84,1),(.72,1),(1,.76)]:
        ring = []
        for i in range(sides):
            a = tau * i / sides
            u, v = scale * bend(cos(a)), scale * bend(sin(a))
            ring.append((x + w*t, y - h*u, z + d*v) if horizontal
                        else (x + w*u, y + h*t, z + d*v))
        if prev:
            pack.join(prev, ring, color)
        else:
            for i in range(2, sides):
                pack.face(ring[0], ring[i-1], ring[i], color)
        prev = ring
    for i in range(2, sides):
        pack.face(prev[0], prev[i], prev[i-1], color)


section((0,.02,-.205),(.358,.59,.248),canvas)
section((0,.232,-.236),(.386,.17,.275),leather)
section((0,.255,-.244),(.39,.115,.276),canvas)
section((0,-.035,-.333),(.284,.27,.093),leather)
section((0,-.02,-.346),(.262,.224,.091),canvas)
section((0,-.218,-.227),(.374,.122,.25),webbing)
section((0,-.228,-.317),(.53,.144,.146),(100,125,102),1,True,20)
for side in (-1,1):
    section((side*.142,-.228,-.317),(.026,.15,.152),webbing,1,True,20)
    section((side*.098,.04,-.378),(.028,.44,.036),webbing)
    section((side*.098,.108,-.398),(.048,.061,.019),metal)
    section((side*.098,.108,-.41),(.03,.036,.01),webbing)
    section((side*.191,-.069,-.193),(.095,.23,.164),leather)
    section((side*.142,.197,-.068),(.054,.064,.27),webbing)
    section((side*.14,.04,.064),(.055,.36,.043),webbing)
section((.203,.067,-.208),(.082,.175,.082),(109,145,149),1)
section((.203,.16,-.208),(.068,.039,.068),webbing,1)
section((0,.235,-.389),(.074,.046,.009),(214,175,93))
if __name__ == "__main__":
    dest = Path(mkdtemp(prefix="TrailPack-"))
    print(dest)
    pack.export("expedition_pack", output=dest, budget=2600)
