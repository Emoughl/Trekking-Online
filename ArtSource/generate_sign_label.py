"""Two-sided Vietnamese inlay over the original signboard's lettering."""
from math import hypot
from tempfile import mkdtemp
from pathlib import Path
from generate_scenery import Model

label = Model(47)
letters = {
    'L': [[(0,1),(0,0),(.65,0)]],
    'O': [[(.18,0),(0,.16),(0,.84),(.18,1),(.6,1),(.78,.84),(.78,.16),(.6,0),(.18,0)]],
    'I': [[(0,0),(0,1)]],
    'M': [[(0,0),(0,1),(.45,.36),(.9,1),(.9,0)]],
    'N': [[(0,0),(0,1),(.76,0),(.76,1)]],
}
letters['Ố'] = letters['O'] + [[(.15,1.15),(.39,1.32),(.63,1.15)],[(.61,1.32),(.79,1.53)]]
letters['Ò'] = letters['O'] + [[(.47,1.15),(.25,1.38)]]

for side in (1,-1):
    def panel(corners, depth, tint):
        a,b,c,d = [(-.03+side*x,y+1.756,side*depth) for x,y in corners]
        label.face(a,b,c,tint)
        label.face(a,c,d,tint)
    panel([(-.29,-.052),(.29,-.052),(.29,.069),(-.29,.069)],.068,(35,65,62))
    for glyph, offset in zip('LỐIMÒN', [-2.92,-1.96,-.89,-.1,1.1,2.16]):
        for path in letters[glyph]:
            for (x,y),(a,b) in zip(path,path[1:]):
                length=hypot(a-x,b-y)
                dx,dy=(a-x)*.066/length,(b-y)*.066/length
                panel([((u+offset)*.082,(v-.5)*.076) for u,v in
                       [(x-dx+dy,y-dy-dx),(a+dx+dy,b+dy-dx),(a+dx-dy,b+dy+dx),(x-dx-dy,y-dy+dx)]],
                      .070,(238,229,182))
if __name__=='__main__':
    dest = Path(mkdtemp(prefix='TrailLabel-'))
    print(dest)
    label.export('trail_label_vi',output=dest)
