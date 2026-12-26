"""Small quad-surface toolkit: every part is a parametric grid, so UVs, painting and weights share one parameterisation."""
import numpy as np
from scipy.interpolate import PchipInterpolator, CubicSpline
rad=np.radians
def sm(a,b,x):
    t=np.clip((np.asarray(x,float)-a)/(b-a),0,1); return t*t*(3-2*t)
def curve(xs,ys,kind='p'):
    xs=np.asarray(xs,float);ys=np.asarray(ys,float);o=np.argsort(xs)
    return (PchipInterpolator if kind=='p' else CubicSpline)(xs[o],ys[o],axis=0)
def unit(v): v=np.asarray(v,float); return v/(np.linalg.norm(v,axis=-1,keepdims=True)+1e-12)

class Part:
    def __init__(s,name,mat,key,V,F,UV,W=None,grid=None,us=None,vs=None,size=None,avg=None):
        s.name,s.mat,s.key,s.V,s.F,s.UV,s.W=name,mat,key,np.asarray(V,float),F,UV,W
        s.grid,s.us,s.vs,s.size,s.gidx,s.sub=grid,us,vs,size,None,0
PARTS=[]
def arc(P,ax):
    d=np.linalg.norm(np.diff(P,axis=ax),axis=2).mean(axis=1-ax); L=d.sum(); return np.r_[0,np.cumsum(d)]/max(L,1e-9),L

def grid(name,mat,key,P,closed=False,us=None,vs=None,cap0=False,cap1=False,flip=False,W=None,add=True):
    """P[nu,nv,3]. closed: wraps in u (do not repeat the first column). caps are quad ladders over a mirrored outline."""
    P=np.asarray(P,float); nu,nv=P.shape[:2]
    Pc=np.concatenate([P,P[:1]],0) if closed else P
    a_u,Lu=arc(Pc,0); a_v,Lv=arc(Pc,1)
    if us is None: us=a_u
    if vs is None: vs=a_v
    V=P.reshape(-1,3); idx=np.arange(nu*nv).reshape(nu,nv); F=[];UV=[]
    for i in range(nu if closed else nu-1):
        i2=(i+1)%nu
        for j in range(nv-1):
            f=[idx[i,j],idx[i2,j],idx[i2,j+1],idx[i,j+1]]
            uv=[(us[i],vs[j]),(us[i+1],vs[j]),(us[i+1],vs[j+1]),(us[i],vs[j+1])]
            F.append(f);UV.append(uv)
    for on,j,rev in((cap0,0,True),(cap1,nv-1,False)):
        if on:
            for i in range(nu//2-1):
                f=[idx[i,j],idx[i+1,j],idx[nu-2-i,j],idx[nu-1-i,j]]
                uv=[(.5,vs[j])]*4
                uv=[(us[i],vs[j]),(us[i+1],vs[j]),(us[i+1],vs[j]-.02*(1 if j else -1)),(us[i],vs[j]-.02*(1 if j else -1))]
                F.append(f[::-1] if rev else f);UV.append(uv[::-1] if rev else uv)
    if flip: F=[f[::-1] for f in F];UV=[u[::-1] for u in UV]
    p=Part(name,mat,key,V,F,UV,W,grid=Pc,us=np.asarray(us),vs=np.asarray(vs),size=(Lu,Lv)); p.gidx=idx; p.closed=closed
    if add: PARTS.append(p)
    return p

def rawpart(name,mat,key,V,F,UV,W=None,size=(.03,.03),add=True):
    p=Part(name,mat,key,V,F,UV,W,size=size)
    if add: PARTS.append(p)
    return p

def join(ps):
    V=[];F=[];UV=[];o=0
    for p in ps:
        V.append(p.V);F+= [[i+o for i in f] for f in p.F];UV+=p.UV;o+=len(p.V)
    return np.concatenate(V),F,UV

def sphere(c,r,seg=6,rings=4,sq=(1,1,1)):
    """All-quad ball: pole quads span two segments."""
    V=[[0,0,1]];F=[];UV=[]
    for k in range(1,rings):
        a=np.pi*k/rings
        for i in range(seg): b=2*np.pi*i/seg; V.append([np.sin(a)*np.cos(b),np.sin(a)*np.sin(b),np.cos(a)])
    V.append([0,0,-1]); q=lambda k,i:1+(k-1)*seg+i%seg; last=len(V)-1
    for i in range(0,seg,2):
        F.append([0,q(1,i),q(1,i+1),q(1,i+2)])
        F.append([last,q(rings-1,i+2),q(rings-1,i+1),q(rings-1,i)])
    for k in range(1,rings-1):
        for i in range(seg): F.append([q(k,i),q(k+1,i),q(k+1,i+1),q(k,i+1)])
    V=np.array(V); 
    UV=[[(.5+.45*V[i][0],.5+.45*V[i][2]) for i in f] for f in F]
    return np.asarray(c)+V*r*np.asarray(sq),F,UV

def heart(t):
    x=16*np.sin(t)**3; y=13*np.cos(t)-5*np.cos(2*t)-2*np.cos(3*t)-np.cos(4*t)
    return np.stack([x/32,(y+2.5)/32],-1)
def heart_even(n):
    t=np.linspace(0,2*np.pi,721); h=heart(t); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(h,axis=0),axis=1))]
    return np.stack([np.interp(np.arange(n)/n*s[-1],s,h[:,k]) for k in(0,1)],-1)

class Frame:
    """Local X right, Y inward, Z up."""
    def __init__(s,o,n=(0,-1,0),up=(0,0,1),scale=1):
        s.o=np.asarray(o,float); y=-unit(n); z=unit(np.asarray(up,float)-np.dot(up,y)*y); x=np.cross(y,z); s.R=np.stack([x,y,z],1)*scale
    def __call__(s,P): return np.asarray(P,float)@s.R.T+s.o

def tube(C,ref,wid,thk,n=8,pw=1.0,phase=0):
    """Sweep an ellipse. C[m,3], ref[m,3] = thickness direction."""
    C=np.asarray(C,float);T=unit(np.gradient(C,axis=0)); N=unit(ref-(ref*T).sum(1,keepdims=True)*T); B=np.cross(T,N)
    a=2*np.pi*np.arange(n)/n+phase; c=np.sign(np.cos(a))*abs(np.cos(a))**pw; s=np.sign(np.sin(a))*abs(np.sin(a))**pw
    wid=np.broadcast_to(wid,len(C));thk=np.broadcast_to(thk,len(C))
    return C[None]+B[None]*(c[:,None]*wid[None])[...,None]+N[None]*(s[:,None]*thk[None])[...,None]
