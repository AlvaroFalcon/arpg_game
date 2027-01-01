"""Escultor SDF: modela por código, orto, y lo pasa a píxeles con rampas de paleta + contorno. Solo numpy."""
import numpy as np
from pal import R,OUT
def V(*a): return np.array(a,float)
def ell(c,r):
    c,r=V(*c),V(*r)
    def f(p):
        q=(p-c)/r; k0=np.linalg.norm(q,axis=-1); k1=np.linalg.norm(q/r,axis=-1)+1e-9
        return k0*(k0-1)/k1
    return f
def cap(a,b,ra,rb=None):
    a,b=V(*a),V(*b); rb=ra if rb is None else rb; d=b-a; L=max(d@d,1e-9)
    def f(p):
        t=np.clip(((p-a)@d)/L,0,1); return np.linalg.norm(p-a-t[...,None]*d,axis=-1)-(ra+(rb-ra)*t)
    return f
def box(c,s,r=0.3,rot=None):
    c,s=V(*c),V(*s)
    def f(p):
        q=p-c
        if rot is not None: q=q@rot
        q=np.abs(q)-s+r
        return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
    return f
def tor(c,Rr,r,sy=1.0,sz=1.0):  # toro horizontal
    c=V(*c)
    def f(p):
        q=(p-c)/V(1,sy,sz); return np.hypot(np.hypot(q[...,0],q[...,2])-Rr,q[...,1])*min(sy,sz,1)-r
    return f
def cone(c,h_,r0,r1,th=0.7,wav=0,n=7,ph=0,sz=1.0,cut=None): # faldón/capa: cono hueco, borde rasgado
    c=V(*c)
    def f(p):
        q=(p-c)/V(1,1,sz); a=np.arctan2(q[...,0],q[...,2]); t=np.clip(-q[...,1]/h_,0,1)
        rr=r0+(r1-r0)*t+wav*0.35*t*np.sin(n*a+ph); d=np.abs(np.hypot(q[...,0],q[...,2])-rr)-th
        low=-(q[...,1]+h_+wav*(np.sin(n*a+ph)+0.6*np.sin(2.3*n*a)))
        d=np.maximum(np.maximum(d,q[...,1]),low)
        if cut: d=np.maximum(d,cut(q))
        return d*0.7
    return f
def sub(f,g): return lambda p: np.maximum(f(p),-g(p))
def rot(ax,deg):
    a=np.radians(deg); c,s=np.cos(a),np.sin(a)
    return {'x':np.array([[1,0,0],[0,c,-s],[0,s,c]]),'y':np.array([[c,0,s],[0,1,0],[-s,0,c]]),'z':np.array([[c,-s,0],[s,c,0],[0,0,1]])}[ax]
def render(parts,yaw=0,pitch=18,W=32,H=48,ss=5,foot=3,light=(-0.5,0.75,0.6),inner=True,span=40,cx=None,stamps=()):
    """parts: (sdf, material, grupo[, sesgo de luz]). 1 unidad = 1 píxel."""
    Rm=rot('y',-yaw); Pm=rot('x',-pitch); M=Rm@Pm  # cámara -> mundo
    M=(rot('x',pitch)@rot('y',yaw)).T
    xs=(np.arange(W*ss)+.5)/ss-(W/2 if cx is None else cx); ys=H-foot-(np.arange(H*ss)+.5)/ss
    X,Y=np.meshgrid(xs,ys); n=X.size
    o=np.stack([X.ravel(),Y.ravel()*1.0,np.full(n,span)],-1)@M.T; d=V(0,0,-1)@M.T
    t=np.zeros(n); act=np.arange(n); hit=np.full(n,-1)
    for _ in range(70):
        p=o[act]+t[act,None]*d; D=np.stack([f[0](p) for f in parts]); i=D.argmin(0); m=D[i,np.arange(len(act))]
        t[act]+=m*0.85; h_=m<0.03; hit[act[h_]]=i[h_]; act=act[(~h_)&(t[act]<2*span)]
        if not len(act): break
    ok=hit>=0; P=o+t[:,None]*d; N=np.zeros((n,3)); e=0.05
    idx=np.where(ok)[0]; sc=lambda p: np.min(np.stack([f[0](p) for f in parts]),0)
    for a in range(3):
        dv=np.zeros(3); dv[a]=e; N[idx,a]=sc(P[idx]+dv)-sc(P[idx]-dv)
    N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
    L=V(*light); L/=np.linalg.norm(L); Lw=M@L; lam=N@Lw
    ao=np.ones(n); 
    for s_ in (1.0,2.5): ao[idx]-=0.28*np.clip(1-sc(P[idx]+N[idx]*s_)/s_,0,1)
    sh=np.zeros(n); q=P[idx]+N[idx]*0.4; tt=np.full(len(idx),0.3); occ=np.zeros(len(idx),bool)
    for _ in range(14): 
        dd=sc(q+tt[:,None]*Lw); occ|=dd<0.05; tt+=np.maximum(dd,0.25)
    sh[idx]=occ
    lum=np.clip(0.42+0.58*lam,0,1)*ao*np.where(sh>0,0.68,1)
    sm=np.array([p_[1] for p_ in parts]+['-'],object)[hit]
    for i,f in enumerate(parts):
        if len(f)>4 and f[4]:
            j=np.where(hit==i)[0]
            if len(j): w=f[4][1](P[j]); sm[j[w]]=f[4][0]; lum[j[w]]=.18+.42*lum[j[w]] if f[4][0]=='ember' else lum[j[w]]
    # --- a píxeles
    smr=sm.reshape(H*ss,W*ss)
    out=np.zeros((H,W,4),np.uint8); G=np.full((H,W),-1); Z=np.full((H,W),1e9); T=np.zeros((H,W),int); mat=np.empty((H,W),object)
    hr=hit.reshape(H*ss,W*ss); lr=lum.reshape(H*ss,W*ss); tr=t.reshape(H*ss,W*ss)
    gid={}
    for p_ in parts: gid.setdefault(p_[2],len(gid))
    for y in range(H):
        for x in range(W):
            b=hr[y*ss:(y+1)*ss,x*ss:(x+1)*ss]; v=b>=0
            if v.sum()<ss*ss*0.45: continue
            ii=b[v]; mm=smr[y*ss:(y+1)*ss,x*ss:(x+1)*ss]; keys={}
            for i,mt in zip(ii,mm[v]):
                k=(mt,parts[i][2]); keys[k]=keys.get(k,0)+(2.2 if mt in('eye','void','ember') else 1)
            k=max(keys,key=keys.get); grp=np.array([p_[2]==k[1] for p_ in parts]+[False]); sel=v&(mm==k[0])&grp[b]
            l=lr[y*ss:(y+1)*ss,x*ss:(x+1)*ss][sel].mean(); bias=np.mean([parts[i][3] if len(parts[i])>3 else 0 for i in b[sel]])
            T[y,x]=int(np.clip(np.floor((l+bias)*5.3-0.45),0,4)); mat[y,x]=k[0]; G[y,x]=gid[k[1]]; Z[y,x]=tr[y*ss:(y+1)*ss,x*ss:(x+1)*ss][sel].mean()
    op=G>=0
    for y in range(H):
        for x in range(W):
            if not op[y,x]: continue
            tn=T[y,x]; col=None
            for dy,dx in((0,1),(1,0),(0,-1),(-1,0)):
                yy,xx=y+dy,x+dx
                if 0<=yy<H and 0<=xx<W and op[yy,xx] and inner and G[yy,xx]!=G[y,x] and Z[y,x]-Z[yy,xx]>0.9 and mat[y,x] not in('eye','ember'): col=0
            c=R[mat[y,x]][0 if col==0 else tn]; out[y,x]=(*c,255)
    for rows,anchor,dx,dy,leg in stamps:
        q=V(*anchor)@M; x0=int(round(q[0]+(W/2 if cx is None else cx)))+dx; y0=int(round(H-foot-q[1]))+dy
        for yy,r in enumerate(rows):
            for xx,c in enumerate(r):
                if c!='.' and 0<=y0+yy<H and 0<=x0+xx<W: out[y0+yy,x0+xx]=(*leg[c],255); op[y0+yy,x0+xx]=True
    for y in range(H):
        for x in range(W):
            if op[y,x]: continue
            if any(0<=y+a<H and 0<=x+b<W and op[y+a,x+b] for a,b in((0,1),(1,0),(0,-1),(-1,0))): out[y,x]=(*OUT,255)
    return out

def rock(c,r,seed,sq=(1,1,1),n=16):
    g=np.random.default_rng(seed); N=g.normal(size=(n,3)); N/=np.linalg.norm(N,axis=1,keepdims=True); d=r*g.uniform(.82,1.0,n); c=V(*c); sq=V(*sq)
    return lambda p: np.maximum((((p-c)/sq)@N.T-d).max(-1),np.linalg.norm((p-c)/sq,axis=-1)-r*1.06)*.8*min(sq)
def cracks(scale,w,seed):
    g=np.random.default_rng(seed); A=g.normal(size=(5,3))*scale; ph=g.uniform(0,6.3,5)
    return lambda p: np.abs(np.sin(p@A.T+ph).sum(-1))<w
