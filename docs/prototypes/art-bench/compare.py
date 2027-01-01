from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import numpy as np
from concurrent.futures import ProcessPoolExecutor
import skel,war
A=str(Path(__file__).resolve().parents[3]/'assets/sprites')+'/'; bg=(58,56,66,255)
F=lambda s:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',s)
def op(p,b): return Image.open(A+p).convert('RGBA').crop(b)
def main():
    J=[(dict(ph=p*np.pi/2),y) for y in(0,90,180) for p in range(4)]; W=[(p*np.pi/2,True,y) for y in(0,90,180) for p in range(4)]
    with ProcessPoolExecutor(4) as ex: sk=list(ex.map(skel.job,J)); wa=list(ex.map(war.job,W))
    for n,fr in(('skeleton',sk),('warrior',wa)):
        sh=np.concatenate([np.concatenate(fr[r*4:r*4+4],1) for r in range(3)],0); Image.fromarray(sh).save(n+'_walk.png')
    a=Image.open(A+'player/player.png').convert('RGBA'); gif=[]
    for i in range(4):
        cv=Image.new('RGBA',(34*9,50),bg)
        for d in range(3):
            cv.alpha_composite(Image.fromarray(sk[d*4+i]),(d*34,1)); cv.alpha_composite(Image.fromarray(wa[d*4+i]),(102+d*34,1)); cv.alpha_composite(a.crop((d*256+(i+1)*32,0,d*256+(i+2)*32,48)),(204+d*34,1))
        gif.append(cv.resize((cv.width*4,200),0).convert('RGB'))
    gif[0].save('walk.gif',save_all=True,append_images=gif[1:],duration=140,loop=0)
    # comparativa
    k=6; cv=Image.new('RGBA',(1500,1060),bg); d=ImageDraw.Draw(cv)
    def P(im,x,y,s=k): im=im.resize((int(im.width*s),int(im.height*s)),0); cv.alpha_composite(im,(x,y))
    def T(x,y,t,s=17,c=(236,226,206)): d.text((x,y),t,font=F(s),fill=c)
    T(24,16,'Hoy en el juego',22); T(300,16,'Prueba: solo Claude, por código, con la paleta del Arcanista',22); T(1130,16,'Referencia: el nuevo Arcanista',22)
    P(op('enemies/skeleton.png',(0,0,12,15)),50,110,12); S=Image.open('skel_quick.png'); P(Image.open('flat2d.png'),300,60)
    for i in range(3): P(S.crop((i*32,0,i*32+32,48)),510+i*196,60)
    P(op('player/warrior.png',(0,0,32,48)),40,370); Wq=Image.open('war.png')
    for i in range(3): P(Wq.crop((i*32,0,i*32+32,48)),510+i*196,370)
    for i,x in enumerate((0,256)): P(a.crop((x,0,x+32,48)),1130+i*180,60)
    P(a.crop((512,0,544,48)),1220,370)
    P(op('bosses/ember_colossus.png',(0,0,32,28)),20,740,7); P(Image.open('col.png'),330,676,5.5); P(Image.open('col90.png'),650,676,5.5)
    P(op('props/stash_chest.png',(0,0,24,18)),1030,740,7); P(Image.open('chest.png'),1240,710)
    T(300,346,'dibujado en 2D',15,(170,162,150)); T(700,346,'modelado en 3D + cara a mano',15,(170,162,150)); T(700,656,'modelado en 3D + cara a mano',15,(170,162,150)); T(500,1032,'modelado en 3D + cara a mano',15,(170,162,150)); T(1262,930,'modelado en 3D',15,(170,162,150))
    pass
    cv.convert('RGB').save('comparison.png')
if __name__=='__main__': main()
