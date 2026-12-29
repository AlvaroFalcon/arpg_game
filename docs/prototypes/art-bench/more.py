from sculpt import *; from PIL import Image; import sys
from concurrent.futures import ProcessPoolExecutor
def colossus():
    P=[];A=lambda f,m,g,b=0,alt=None:P.append((f,m,g,b,alt)); ck=lambda s,w=.17,k=.24:('ember',cracks(k,w,s))
    A(rock((0,30,0),12.5,3,(1.12,1.0,.8)),'stone','torso',0,ck(1)); A(rock((0,18.5,0),7.8,5,(1.05,.8,.85)),'stone','waist',-.05,ck(2))
    A(ell((0,28.5,8.8),(4.4,4.8,2.6)),'ember','core',.1); A(tor((0,0,0),1,.1),'stone','x')
    for i in range(7):
        a=i*2*np.pi/7+.3; A(rock((5.6*np.cos(a),28.5+6.0*np.sin(a),9.0),2.5,20+i,n=12),'stone','rim%d'%i,.06)
    for sd in(-1,1):
        A(rock((sd*14.5,36.5,0),7.8,30+sd,(1.05,.95,.95)),'stone','sh%d'%sd,.05,ck(3+sd)); 
        for j,(dx,h_) in enumerate(((0,6.5),(3.4,4.8),(-3.2,4.6))): A(cap((sd*14.5+dx,41,-1),(sd*(15.2)+dx*1.5,41+h_,-1.5),1.9,.35),'void' if 0 else 'stone','sp%d%d'%(sd,j),-.12)
        A(rock((sd*18.8,25.5,2),5.2,40+sd,(.9,1.25,.9)),'stone','ar%d'%sd,0,ck(6+sd,.2)); A(rock((sd*20,14.5,4.0),7.0,50+sd,(.95,.95,1)),'stone','fist%d'%sd,.04,ck(8+sd,.3,.26))
        for j in range(3): A(rock((sd*(17.2+j*2.9),10.3,8.0),2.3,60+j,n=12),'stone','fg%d%d'%(sd,j),.03)
        A(rock((sd*7,9.5,0),5.2,70+sd,(.95,1.15,1)),'stone','leg%d'%sd,-.03,ck(10+sd,.15)); A(rock((sd*7.6,3.0,2.2),5.6,80+sd,(1.05,.62,1.2)),'stone','ft%d'%sd,.02)
        A(cap((sd*5.2,47.5,2),(sd*10.5,50.5,3),2.3,1.7),'bone','horn%d'%sd,-.05); A(cap((sd*10.5,50.5,3),(sd*12.2,57,4.5),1.7,.35),'bone','horn%d'%sd,-.02)
    A(rock((0,43.5,4),7.2,91,(1.05,.92,.95)),'stone','head',.03,None); A(rock((0,46.3,8.6),4.6,92,(1.35,.45,.8)),'stone','brow',.08); A(rock((0,38.9,8.0),4.4,93,(1.15,.55,.9)),'stone','jaw',.05)
    return P
EY={'K':OUT,'g':R['ember'][1],'G':R['ember'][2],'Y':R['ember'][3],'W':R['ember'][4],'s':R['stone'][1],'S':R['stone'][3]}
FACE=['KKK......KKK','KGYK....KYGK','KKGWK..KWGKK','.KKKK..KKKK.','.KgYGgYgGYgK','.KKgKGKGKgKK']
def chest():
    P=[];A=lambda f,m,g,b=0,alt=None:P.append((f,m,g,b,alt)); pl=lambda ax,s,o=0:('leather',lambda p:(np.abs(((p[:,ax]+o)%s)-s/2)<.33))
    A(box((0,7,0),(15,6.6,8.5),.8),'wood','body',0,pl(1,3.3)); 
    lid=lambda p:np.maximum(np.maximum(np.hypot((p[...,1]-13.8)*1.05,p[...,2]*.96)-8.6,13.8-p[...,1]),np.abs(p[...,0])-15.4)
    A(lid,'wood','lid',-.08,pl(2,3.4,.4))
    for x in(-10.2,10.2):
        A(lambda p,x=x:np.maximum(np.maximum(np.hypot((p[...,1]-13.8)*1.05,p[...,2]*.96)-9.5,13.6-p[...,1]),np.abs(p[...,0]-x)-1.35),'iron','b%d'%x,-.16); A(box((x,7,0),(1.35,7,9.3),.3),'iron','bb%d'%x,-.04)
        for y in(3,10): A(ell((x,y,9.5),(.75,.75,.5)),'gold','r%d%d'%(x,y),.1)
    A(box((0,13.6,0),(15.9,.95,9.4),.3),'gold','rim',.02); A(box((0,1.0,0),(15.9,1.0,9.3),.3),'iron','base',0)
    A(box((0,12.2,9.8),(2.8,3.3,.9),.6),'gold','lock',.08); A(ell((0,12.8,10.9),(.95,.95,.6)),'void','key'); A(cap((0,12.4,10.8),(0,10.6,10.8),.5),'void','key')
    for sd in(-1,1): A(ell((sd*15.4,1.9,8.6),(1.7,1.9,1.7)),'gold','c%d'%sd,.02)
    return P
def job(n):
    if n=='col': return render(colossus(),W=64,H=64,pitch=14,foot=4,stamps=[(FACE,(0,44.8,10),-6,0,EY)])
    if n=='col90': return render(colossus(),yaw=90,W=64,H=64,pitch=14,foot=4)
    if n=='chest': return render(chest(),W=40,H=36,pitch=28,foot=8)
if __name__=='__main__':
    with ProcessPoolExecutor(3) as ex:
        for n,f in zip(('col','col90','chest'),ex.map(job,('col','col90','chest'))): Image.fromarray(f).save(n+'.png')
