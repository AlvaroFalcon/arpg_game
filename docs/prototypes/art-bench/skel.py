import numpy as np, sys
from PIL import Image
from concurrent.futures import ProcessPoolExecutor
from sculpt import *
def skeleton(ph=0.0,atk=0.0,walk=True):
    s=np.sin(ph) if walk else 0; c=abs(np.cos(ph)) if walk else 0; bob=0.7*c-0.3
    P=[]; A=lambda f,m,g,b=0:P.append((f,m,g,b)); b=bob
    # piernas (huesos)
    for sd,k in((-1,1),(1,-1)):
        st=k*s*3.4; up=max(0,-k*np.cos(ph))*1.6*(1 if walk else 0)
        hip=(sd*2.3,12.5+b,0); knee=(sd*2.7,7+b*.5+up,st*.55+.8); an=(sd*2.7,2+up,st)
        A(cap(hip,knee,1.15,1.0),'bone','leg%d'%sd); A(ell(knee,(1.5,1.4,1.5)),'bone','leg%d'%sd); A(cap(knee,an,.95,.9),'bone','leg%d'%sd)
        A(cap((sd*2.8,1.1+up,st-.6),(sd*3.0,.9+up,st+2.4),1.45,1.2),'leather','boot%d'%sd); A(tor((sd*2.75,3.1+up,st),1.35,.65),'leather','boot%d'%sd,.12)
    # pelvis, faldón, cinturón
    A(cone((0,14.6+b,0),6.0,3.2,5.2,.55,1.5,5,.6,.8),'red','skirt'); A(tor((0,14.5+b,0),3.3,.95,1,.8),'leather','belt'); A(ell((0,14.4+b,3.4),(1.35,1.35,.8)),'gold','buckle',.15)
    # columna y costillas
    A(cap((0,14+b,-.5),(0,24+b,-.5),1.1),'bone','spine')
    A(ell((0,19.6+b,-.3),(3.2,3.6,2.0)),'void','inner')
    for i,(y,r) in enumerate(((17.2,3.1),(19.2,3.9),(21.2,4.2))): A(tor((0,y+b,.2),r,.62,1,.78),'bone','rib%d'%i,.14)
    A(cap((0,17+b,2.9),(0,22+b,3.1),.75),'bone','stern',.05)
    # brazos; der. (x-) espada, izq. (x+) escudo
    sh1=(-5.3,22.3+b,0); sh2=(5.3,22.3+b,0)
    if atk>0:
        a=np.radians(-150+190*(atk-.5)*1.3); el=(-7.4,21+b,2); ha=(-7.6,21+b+4*np.cos(a+3.14),2+4.5*max(0,np.sin(a+2.2)))
        tip=(ha[0]-1+0, ha[1]+13*np.cos(a+2.6), ha[2]+13*np.sin(a+2.6))
    else:
        el=(-7.4,17.8+b,-1.0-s*1.2); ha=(-8.2,13.6+b,1.4-s*2.2); tip=(-11.8,24.5+b,4.8-s*2.2)
    A(cap(sh1,el,1.0,.9),'bone','armR'); A(cap(el,ha,.9,.85),'bone','armR'); A(ell(ha,(1.3,1.3,1.3)),'bone','handR',.08)
    d=V(*tip)-V(*ha); d/=np.linalg.norm(d); h0=V(*ha)
    A(cap(h0-d*2.2,h0+d*1.4,.65),'leather','grip'); A(ell(h0-d*2.6,(.95,.95,.95)),'gold','grip')
    side=np.cross(d,V(0,0,1)); side/=np.linalg.norm(side); A(cap(h0+d*1.7-side*2.3,h0+d*1.7+side*2.3,.7),'gold','guard'); A(cap(h0+d*2.2,V(*tip),1.25,.45),'rust','blade',.08)
    el=(7.0,18+b,.6+s*.8); ha=(6.9,15.8+b,3.4+s*1.4)
    A(cap(sh2,el,1.0,.9),'bone','armL'); A(cap(el,ha,.9),'bone','armL')
    c0=V(7.2,16.6+b,4.6+s*1.4); 
    def disc(cn,r,th): 
        return lambda p: np.maximum(np.hypot(p[...,0]-cn[0],p[...,1]-cn[1])-r,np.abs(p[...,2]-cn[2]+((p[...,0]-cn[0])**2+(p[...,1]-cn[1])**2)*.03)-th)*.8
    A(disc(c0,5.0,.7),'iron','shield',.1); A(disc(c0+V(0,0,.25),3.9,.75),'wood','shieldw'); A(ell(c0+V(0,0,1),(1.5,1.5,1.0)),'gold','boss',.1)
    # hombreras + bufanda rota
    for sd,sh in((-1,sh1),(1,sh2)): A(ell((sh[0]+sd*.2,sh[1]+.5,0),(2.6,2.0,2.5)),'iron','pau%d'%sd,.02); A(tor((sh[0]+sd*.2,sh[1]-.5,0),2.3,.55),'gold','pau%d'%sd)
    A(tor((0,24.6+b,.2),3.5,1.6,1,.85),'red','scarf',.1); A(cone((0,24.6+b,-2.0),14.5,3.4,6.2+.6*s,.6,1.7,5,ph*.5,.55,lambda q:q[...,2]+.4),'red','cape')
    # cráneo grande (proporción del Arcanista)
    hy=31.5+b*1.15
    sk=ell((0,hy+.4,0),(6.5,5.9,6.0)); 
    for sd in(-1,1): sk=sub(sk,ell((sd*2.7,hy-.7,5.4),(1.95,1.9,2.4)))
    sk=sub(sk,ell((0,hy-3.1,6),(.75,1.0,1.8)))
    A(sk,'bone','skull',.06)
    for sd in(-1,1): A(ell((sd*2.7,hy-.7,3.4),(2.3,2.3,1.2)),'void','sock'); A(ell((sd*2.6,hy-.7,4.75),(1.15,1.2,.6)),'eye','eye',-.12)
    A(ell((0,hy-3.1,4.2),(1,1.2,.7)),'void','sock')
    A(box((0,hy-5.2,2.6),(3.3,1.35,2.4),1.0),'bone','jaw',.0)
    for i in range(-2,3): A(box((i*1.25,hy-4.7,5.0),(.26,1.0,.4),.1),'void','teeth')
    # casco abierto con banda dorada, cresta y muesca
    he=sub(ell((0,hy+1.4,-.5),(7.5,6.6,7.1)),box((0,hy-4.6,6),(5.9,5.9,7),1.0)); he=sub(he,lambda p:p[...,1]-(hy-4.2)) if False else (lambda f:(lambda p:np.maximum(f(p),(hy-4.4)-p[...,1])))(he)
    A(he,'iron','helm',.02); A(tor((0,hy+2.2,-.4),7.35,.8,1,.96),'gold','band',-.06); A(ell((0,hy+2.3,7.0),(1.3,1.4,.8)),'ember','gem',-.3)
    for sd in(-1,1): A(cap((sd*6.8,hy+4.0,-.5),(sd*9.8,hy+7.6,.4),1.5,.45),'bone','horn%d'%sd,.02)
    
    return P,hy
LEG={'K':OUT,'a':R['bone'][0],'b':R['bone'][1],'c':R['bone'][2],'d':R['bone'][3],'e':R['bone'][4],'E':R['eye'][0],'F':R['eye'][2],'W':R['eye'][3]}
FRONT=['.cdeeeeeddcb.','.dKKKdedKKKc.','.dKEFKdKEFKb.','.cKFWKKKFWKb.','.bcKKdKdKKca.','..bcdddddcb..','..aKdKdKcKa..','...bKcKcKb...']
SIDE=['cddeed.','dKKKde.','dKEFWK.','cKKFFd.','bcKKdK.','abcddd.','.aKdKd.','..bcKb.']
def job(a):
    kw,yaw=a; P,hy=skeleton(**kw)
    st=[(FRONT,(0,hy+1.6,0),-6,2,LEG)] if yaw==0 else [(SIDE,(0,hy+1.6,0),1,2,LEG)] if yaw==90 else []
    return render(P,yaw=yaw,stamps=st)
if __name__=='__main__':
    q=sys.argv[1] if len(sys.argv)>1 else 'quick'
    if q=='quick': J=[(dict(walk=False),y) for y in(0,90,180)]
    else: J=[(dict(ph=p*np.pi/2),y) for y in(0,90,180) for p in range(4)]
    with ProcessPoolExecutor(4) as ex: fr=list(ex.map(job,J))
    n=3 if q=='quick' else 4
    sh=np.zeros((48*(len(fr)//n),32*n,4),np.uint8)
    for i,f in enumerate(fr): sh[(i//n)*48:(i//n)*48+48,(i%n)*32:(i%n)*32+32]=f
    Image.fromarray(sh).save('skel_%s.png'%q)
