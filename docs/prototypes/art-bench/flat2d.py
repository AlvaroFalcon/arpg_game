# Vía A: el mismo esqueleto dibujado a mano, píxel a píxel (media figura + espejo + parches), como draw_grid
from PIL import Image
from pal import R,OUT
L={'K':OUT}
for ch,(m,i) in {'1':('iron',0),'2':('iron',1),'3':('iron',2),'4':('iron',3),'5':('iron',4),'a':('bone',0),'b':('bone',1),'c':('bone',2),'d':('bone',3),'e':('bone',4),
 'w':('gold',0),'x':('gold',1),'y':('gold',2),'z':('gold',3),'Z':('gold',4),'q':('red',0),'r':('red',1),'s':('red',2),'t':('red',3),'u':('red',4),'m':('leather',0),'n':('leather',1),'o':('leather',2),'v':('leather',3),
 'E':('eye',1),'F':('eye',3),'g':('ember',1),'G':('ember',2),'R':('rust',1),'S':('rust',2),'T':('rust',3),'U':('rust',4),'h':('wood',1),'i':('wood',2),'j':('wood',3),'J':('wood',4)}.items(): L[ch]=R[m][i]
half='''
.KK.............
KdcK......KKKKKK
KedcK...KK334455
.KdcbK.K23344455
.KbcbKK233444555
..KabK2233444445
...KK22333444444
...KwxxyyyzzzzyG
...KwwxxxxyyyygG
....K1KKKKKKKKK1
....K23bcKKKKcK4
....K23cKKKKKKK4
....K23cKKEFKKK4
....K22cKKEEKKd3
....K12bcKKKKcdK
.....K1abccccdKK
......KKKbccddde
........KbKcKdKd
........KaKbKcKc
.....KKKKKKKKKKK
...KK3KrsttsssKr
..K3444KrrssttsK
..K23344KKrrrrsr
..Kwxyz1KcdKqqqK
..KKKKKKKKcddcKd
...KcdKKbKKKKKKc
...KbcKKKcdddcKd
....KdcKKKKKKKKb
....KcdK.KbccbKc
....KbcKKnnooooz
...KKddKmnnooozx
...KcdcKqrrssozx
...KKbKKrrssttrr
.......KrrsstsrK
.......KqrssrrsK
.......KqrsKrrK.
........KKKKqKK.
........KcdcKK..
........KbcbK...
........KddcK...
.......KKbcbK...
.......KnoonK...
......KnovonK...
......KnnoonK...
.......KKKKKK...
'''.strip('\n').split('\n')
def im():
    a=Image.new('RGBA',(32,48))
    for y,r in enumerate(half):
        r=r[:16].ljust(16,'.')
        for x,c in enumerate(r):
            if c!='.': 
                a.putpixel((x,y+1),(*L[c],255)); d=c
                # luz desde la izquierda: la mitad derecha baja un tono
                for fam in('12345','abcde','wxyzZ','qrstu','mnov'):
                    if c in fam: d=fam[max(0,fam.index(c)-(1 if x<11 else 0))]
                a.putpixel((31-x,y+1),(*L[d],255))
    def put(rows,x0,y0):
        for y,r in enumerate(rows):
            for x,c in enumerate(r):
                if c!='.': a.putpixel((x0+x,y0+y),(*L[c],255))
    put(['..KKKKKK..','.K344443K.','K34jJJj32K','K4jJiiij3K','K4JiyZxi3K','K4jiZyxh2K','K4iixxhh2K','K3jiihhi2K','.K3ihhi2K.','..K2222K..','...KKKK...'],20,25)
    put(['.KK','KUK','KTK','KUSK','KTSK','KUSK','KTRK','KUSK','KTSK','KTRK','KUSK','KTRK','KyxK'],0,17)
    return a
if __name__=='__main__': im().save('flat2d.png')
