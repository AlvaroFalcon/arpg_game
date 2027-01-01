from sculpt import *; from PIL import Image; from concurrent.futures import ProcessPoolExecutor
def warrior(ph=0,walk=False):
    s=np.sin(ph) if walk else 0; c=abs(np.cos(ph)) if walk else 0; b=.7*c-.3
    P=[];A=lambda f,m,g,bi=0,alt=None:P.append((f,m,g,bi,alt))
    for sd,k in((-1,1),(1,-1)):
        st=k*s*3.4; up=max(0,-k*np.cos(ph))*1.6*(1 if walk else 0); hip=(sd*2.1,12+b,0); kn=(sd*2.5,7+b*.5+up,st*.55+.7); an=(sd*2.6,2+up,st)
        A(cap(hip,kn,1.9,1.7),'leather','leg%d'%sd,-.05); A(cap(kn,an,1.7,1.5),'iron','gre%d'%sd,-.08); A(ell((kn[0],kn[1],kn[2]+.9),(1.5,1.4,1.2)),'gold','gre%d'%sd,-.05)
        A(cap((sd*2.7,1.2+up,st-.6),(sd*2.9,1.0+up,st+2.3),1.6,1.35),'leather','boot%d'%sd)
    A(ell((0,18.5+b,0),(4.6,5.6,3.4)),'iron','chest',-.1,('gold',lambda p:np.abs(p[:,1]-(20.2+b)+np.abs(p[:,0])*.55)<.45)); 
    A(cone((0,14.8+b,0),5.6,4.0,5.6,.7,.7,6,.3,.8),'red','tab',.02,('gold',lambda p:p[:,1]<10.3+b)); A(tor((0,14.8+b,0),3.9,1.0,1,.82),'leather','belt'); A(ell((0,14.8+b,4.0),(1.5,1.4,.8)),'gold','bk',.1)
    A(cone((0,24.3+b,-1.6),18.0,3.6,6.8+.5*s,.6,1.0,4,ph*.5,.6,lambda q:q[...,2]+.6),'red','cape',.02)
    A(tor((0,24.0+b,.1),3.3,1.4,1,.9),'red','collar',.06)
    for sd in(-1,1):
        sh=(sd*5.4,21.8+b,0); sw=-sd*s*2; el=(sd*7.0,17.6+b,.3+sw*.5); ha=(sd*7.2,13.9+b,1.6+sw)
        A(cap(sh,el,1.5,1.35),'red','up%d'%sd,-.05); A(cap(el,ha,1.5,1.35),'iron','fo%d'%sd,-.08); A(ell(ha,(1.4,1.4,1.4)),'skin','ha%d'%sd,-.05)
        A(ell((sd*5.8,22.7+b,0),(3.0,2.4,2.9)),'iron','pa%d'%sd,-.08); A(tor((sd*5.8,21.6+b,0),2.6,.6),'gold','pa%d'%sd,-.03)
        if sd<0:
            h0=V(*ha); d=V(-.30,.88,.36); d/=np.linalg.norm(d); si=V(.95,.33,0)
            A(cap(h0-d*2.4,h0+d*1.2,.65),'leather','gr'); A(ell(h0-d*2.9,(1,1,1)),'gold','gr'); A(cap(h0+d*1.6-si*2.6,h0+d*1.6+si*2.6,.75),'gold','gu')
            A(cap(h0+d*2.2,h0+d*15,1.45,.5),'iron','bl',.1)
    hy=31+b*1.15
    A(ell((0,hy,0),(6.0,5.8,5.6)),'skin','head',-.04)
    hr=ell((0,hy+1.9,-1.0),(6.9,6.0,6.3)); fc=box((0,hy-3.6,5.5),(5.0,5.2,5),1.5); A(sub(hr,fc),'hair','hair',-.03)
    for i,(x,y,z,dx,dy,dz,r) in enumerate(((-4,5,1,-4.0,2.6,-.5,2.0),(-1.5,6.4,1,-1.6,4.0,0,2.1),(2,6.3,1,1.6,3.8,-.4,2.1),(4.3,4.8,0,4.2,2.2,-.4,2.0),(-5.6,1,-1,-3.0,-1.6,-.5,2.0),(5.6,1,-1,3.0,-1.6,-.5,2.0),(0,4,-5,0,1.4,-4.0,2.2),(-2.5,0,-5.4,-1.2,-3.0,-2.0,2.2),(2.5,0,-5.4,1.2,-3.0,-2.0,2.2))):
        A(cap((x,hy+y,z),(x+dx,hy+y+dy,z+dz),r,.35),'hair','sp%d'%(i%4),.0)
    for i,(x,dx) in enumerate(((-3.6,-.8),(-1.2,-.9),(1.4,.4),(3.8,.6))): A(cap((x,hy+4.6,4.8),(x+dx,hy+1.7,6.0),1.7,.4),'hair','fr%d'%(i%2),.03)
    A(tor((0,hy+3.0,-.6),6.75,.75,1,.95),'red','hb',.1); A(box((0,hy+3.2,6.0),(1.7,1.0,.6),.3),'iron','hp',.12)
    A(cap((0,hy+2.8,-7),(1.5+s,hy-1.5,-9.5),.9,.6),'red','hb2',.1)
    return P,hy
S=R['skin'];LEG={'K':OUT,'b':S[1],'c':S[2],'d':S[3],'e':S[4],'h':R['hair'][1],'w':(244,236,226),'o':R['hair'][3],'i':R['hair'][1],'m':(142,72,62),'r':(222,150,134)}
F=['.hhd....dhh.','.KKKdeedKKK.','.wiKdeedKiw.','.woKdeedKow.','.rwdeeeedwr.','.cddemmeddc.']
SD=['hhd...','eKKKd.','ewiKd.','ewoKde','erwddd','cddmmc']
def job(a):
    ph,w,yaw=a; P,hy=warrior(ph,w); st=[(F,(0,hy+.6,0),-6,0,LEG)] if yaw==0 else [(SD,(0,hy+.6,0),0,0,LEG)] if yaw==90 else []
    return render(P,yaw=yaw,stamps=st)
if __name__=='__main__':
    J=[(0,False,y) for y in(0,90,180)]
    with ProcessPoolExecutor(3) as ex: fr=list(ex.map(job,J))
    Image.fromarray(np.concatenate(fr,1)).save('war.png')
