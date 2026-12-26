"""Shared builders for the four shop assistants. Metres, Z up, facing -Y, character's left = +X. 1 reference pixel = 1.1 mm."""
import numpy as np, core, model
from core import *
from model import Frame, tube, bow as _bow, brooch as _brooch, rigid, norm, side
LOW=False;PX=.0011;LIDA=42
class NS(dict):
    __getattr__=dict.__getitem__; __setattr__=dict.__setitem__
P=NS()
def G(name,mat,key,A,hint='tube',**kw):
    p=grid(name,mat,key,A,**kw); p.hint=hint; return p
def raw(name,mat,key,B,W,hint='balls',size=(.02,.02)):
    V=np.concatenate([b[0] for b in B]);F=[];UV=[];o=0
    for b in B: F+=[[i+o for i in f] for f in b[1]];UV+=b[2];o+=len(b[0])
    p=rawpart(name,mat,key,V,F,UV,W,size=size); p.hint=hint; return p
def const(w): return lambda V,w=w:{k:np.full(len(V),x) for k,x in w.items()}
def at(wf,o):
    w=wf(np.atleast_2d(np.asarray(o,float))); return const({k:float(np.ravel(v)[0]) for k,v in w.items() if np.ravel(v)[0]>1e-4})
def bow(name,fr,*a,keys=('ribbon','ribbon_tail'),pearl='pearl',**k):
    n0=len(PARTS); _bow(name,fr,*a,**k); out=-fr.R[:,1]
    for p in PARTS[n0:]:
        p.hint='balls' if 'Pearls' in p.name else 'tube' if 'Knot' in p.name else out
        if p.key=='ribbon':p.key=keys[0]
        elif p.key=='ribbon_tail':p.key=keys[1]
        elif p.key=='pearl':p.key=pearl
def brooch(name,fr,size,n,stone,W,pk='pearl'):
    n0=len(PARTS); _brooch(name,fr,size,n,stone,W,pk=pk)
    for p in PARTS[n0:]: p.hint='balls' if 'Pearls' in p.name else -fr.R[:,1]
# ---------------------------------------------------------------- weights
def w_torso(V):
    z=V[:,2]; L=P.lv; sp=sm(L[0]-.03,L[0]+.03,z); ch=sm(L[1]-.04,L[1]+.04,z); nk=sm(L[2]-.015,L[2]+.025,z)
    W={'Hips':1-sp,'Spine':sp*(1-ch),'Chest':ch*(1-nk),'Neck':ch*nk}; X,Z=P.SH[0],P.SH[2]
    for s,n in((1,'Left'),(-1,'Right')):
        k=sm(X*.55,X*1.12,s*V[:,0])*sm(Z-.085,Z-.01,z)*.55*(1-nk)
        for q in('Hips','Spine','Chest'): W[q]=W[q]*(1-k)
        W[n+'Shoulder']=k*(1-nk)
    return norm(W)
def w_arm(V,s):
    d=(V-P.SH*[s,1,1])@model.armdir(s); n=side(s); U,F=P.UP,P.FO
    a=sm(-.05,.05,d); e=sm(U-.05,U+.05,d); h=sm(U+F-.012,U+F+.05,d)*.8
    return norm({n+'Shoulder':1-a,n+'UpperArm':a*(1-e),n+'LowerArm':e*(1-h),n+'Hand':e*h})
def w_leg(V,s):
    z=V[:,2]; n=side(s); hp=sm(P.hip-.10,P.hip+.02,z); kn=sm(P.knee+.055,P.knee-.055,z); an=sm(P.ank+.04,P.ank-.02,z)
    return norm({'Hips':hp,n+'UpperLeg':(1-hp)*(1-kn),n+'LowerLeg':kn*(1-an),n+'Foot':an})
def w_trouser(V,s): # never follows the shoe
    z=V[:,2]; n=side(s); hp=sm(P.hip-.10,P.hip+.02,z); kn=sm(P.knee+.055,P.knee-.055,z); return norm({'Hips':hp,n+'UpperLeg':(1-hp)*(1-kn),n+'LowerLeg':kn})
def w_foot(V,s):
    f=-(V[:,1]-P.fy); n=side(s); t=sm(P.ball-.020,P.ball+.025,f)*.9; return norm({n+'Foot':1-t,n+'Toes':t})
def w_hem(V,z0=None,z1=None):
    """body cloth that turns into free hem below z0"""
    z=V[:,2]; z0,z1=(z0 or P.hem[0]),(z1 or P.hem[1]); free=sm(z0,z1,z); W={k:v*(1-free) for k,v in w_torso(V).items()}
    th=np.degrees(np.arctan2(V[:,0],-V[:,1]))%360; i=np.floor(th/45).astype(int)%8; f=th/45-np.floor(th/45); f=f*f*(3-2*f); two=P.get('hem2')
    lo=sm(two[0],two[1],z) if two else 0*z
    for k in range(8):
        a=(np.where(i==k,1-f,0)+np.where((i+1)%8==k,f,0))*free; W[f'Skirt{k}_1']=a*(1-lo)
        if two: W[f'Skirt{k}_2']=a*lo
    return norm(W)
HEAD=rigid('Head')
# ---------------------------------------------------------------- head: the shared sculpt, stretched to each drawing
CH=1.2815
def cheek(z): return 1+P.get('cheek',0)*np.exp(-((np.asarray(z)-1.333)/.040)**2)*sm(1.262,1.302,z)
def hT(V,ck=None):
    V=np.asarray(V,float); return np.stack([V[...,0]*P.kx*(cheek(V[...,2]) if ck is None else ck),V[...,1]*P.ky+P.dy,(V[...,2]-CH)*P.kz+P.chin],-1)
def hy(x,z): zg=(np.asarray(z,float)-P.chin)/P.kz+CH; return model.surf_y(np.asarray(x,float)/P.kx/cheek(zg),zg)*P.ky+P.dy
def head():
    p=model.head(); p.V=hT(p.V); p.hint='bodyx'
    # neck stays a neck: narrower than a straight stretch would make it
    z=p.V[:,2]; k=1-(1-P.neck)*sm(P.chin+.004,P.chin-.02,z); p.V[:,0]*=k; k=k*(1-.40*sm(P.chin-.032,P.chin-.062,z)); p.V[:,0]*=k/np.maximum(1-(1-P.neck)*sm(P.chin+.004,P.chin-.02,z),1e-6); p.V[:,1]=(p.V[:,1]-P.dy)*k+P.dy
    for s in(1,-1):
        u=np.linspace(-1,1,13);v=np.linspace(0,1,7);U,Vv=np.meshgrid(u,v,indexing='ij'); e=np.sqrt(np.clip(1-U**2*.93,0,1)); E=P.eye
        Z=E.z+E.up*e+.001+(-(E.up+E.dn)*e-.002)*Vv; X=s*E.x+U*E.w; Y=hy(X,Z); Q=np.stack([X,Y-.0022,Z],-1)
        piv=np.array([s*E.x,Q[6,0,1]+.080,E.z+E.up]); a=rad(LIDA); q=Q-piv; R=np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]]); q=q@R.T+piv
        core.LID=getattr(core,'LID',{}); core.LID[s]=(piv,a); G('Lid'+side(s),'Skin','lid',q if s>0 else q[::-1],us=(u+1)/2,vs=1-v,W=rigid(side(s)+'EyeLid'),hint=np.array([0,-1.,.3]))
        if s<0: PARTS[-1].UV=[[(1-a_,b_) for a_,b_ in f] for f in PARTS[-1].UV]
    n0=len(PARTS); model.ears()
    for p,s in zip(PARTS[n0:],(1,-1)):
        p.V=eart(p.V,s); p.sub=0 if LOW else 1; p.hint=np.array([s*1.,-.6,0]); p.keepface=True
def eart(V,s):
    o=np.array([s*.098,.004,1.3745]); V=(V-o)*P.ear; a=rad(26*s); X=V[...,0]*np.cos(a)-V[...,1]*np.sin(a); Y=V[...,0]*np.sin(a)+V[...,1]*np.cos(a); return hT(np.stack([X,Y,V[...,2]],-1)+o+np.array([0,P.eary,P.earz]),1.03)
def earpoint(s): return eart(np.array([s*.1185,-.0165,1.347]),s)
def _old_earpoint(s): o=np.array([s*.098,.004,1.3745]); q=np.array([s*.1185,-.0165,1.347]); return hT((q-o)*P.ear+o+np.array([0,P.eary,P.earz]),1.03)
def hands():
    model.SH,model.UP,model.FO,model.HS=P.SH,P.UP,P.FO,P.hand; n0=len(PARTS); model.hands()
    for p in PARTS[n0:]: p.hint=None
# ---------------------------------------------------------------- lofts around the body
class Loft:
    """closed cross-sections: rows of z, half width, front depth, back depth, centre y"""
    def __init__(s,rows,px=.92,py=.9): r=np.array(rows,float); r=r if r.shape[1]==5 else np.c_[r,np.zeros(len(r))]; s.c=curve(r[:,0],r[:,1:]); s.z0,s.z1=r[:,0].min(),r[:,0].max(); s.px,s.py=px,py
    def base(s,th,z):
        zc=np.clip(z,s.z0,s.z1); sx,fy,by,cy=np.moveaxis(s.c(zc),-1,0); c,sn=np.cos(th),np.sin(th)
        return np.stack([sx*np.sign(sn)*abs(sn)**s.px,cy+np.where(c>0,-fy*abs(c)**s.py,by*abs(c)**s.py),np.broadcast_to(z,np.broadcast(th,z).shape)+0.],-1)
    def __call__(s,th,z,off=0):
        th,z=np.broadcast_arrays(np.asarray(th,float),np.asarray(z,float)); Q=s.base(th,z)
        if np.any(np.asarray(off)!=0):
            e=1e-3; n=np.cross(s.base(th+e,z)-s.base(th-e,z),s.base(th,np.minimum(z+e,s.z1))-s.base(th,np.maximum(z-e,s.z0))); Q=Q+unit(n)*np.asarray(off)[...,None]
        return Q
    def th(s,x,z):
        sx=s.c(np.clip(z,s.z0,s.z1))[...,0]; q=np.clip(np.asarray(x)/sx,-1,1); return np.arcsin(np.sign(q)*abs(q)**(1/s.px))
    def xz(s,x,z,off=0,back=False):
        t=s.th(np.asarray(x,float),np.asarray(z,float)); return s(np.pi-t if back else t,z,off)
    def frame(s,x,z,off=0,back=False,scale=1):
        o=s.xz(np.array(x),np.array(z),off,back); n=s.xz(np.array(x),np.array(z),off+.01,back)-o; return Frame(o,n,scale=scale)
def closed(name,key,L,z,n=40,off=0,W=w_torso,mat='Outfit',caps=False,wob=None):
    th=2*np.pi*(np.arange(n)+.5)/n; o=np.zeros((n,len(z)))+off
    if wob is not None:o=o+wob(th[:,None],np.asarray(z)[None])
    return G(name,mat,key,L(th[:,None],np.asarray(z)[None],o+1e-9),closed=True,W=W,hint='body',cap0=caps,cap1=caps)
def coat(name,key,L,z,xl,xr,n=44,W=w_hem,thick=.006,wob=None,lining='lining'):
    """open-fronted garment: xl/xr give the front edge x (positive distance from the centre) by height; edges and hem are turned in"""
    z=np.asarray(z,float); a=L.th(np.asarray(xl(z)),z); b=2*np.pi-L.th(np.asarray(xr(z)),z) # a: his left edge angle, going round the back to his right edge
    q=np.linspace(0,1,n); T=a[None]+(b-a)[None]*q[:,None]; o=np.zeros((n,len(z)))
    if wob is not None:o=o+wob(T,z[None])
    Q=L(T,z[None],o+1e-9); i0,i1=L(a,z,-thick)[None],L(b,z,-thick)[None]; Q=np.concatenate([i0,Q,i1]); us=np.r_[0,.004+q*.992,1]
    h=Q[:,:1]*1.; c=np.array([0,0,0]); r=np.hypot(h[...,0],h[...,1])[...,None]; inn=h-np.concatenate([h[...,:2]/r*thick,0*h[...,2:]],-1); Q=np.concatenate([inn+[0,0,.02],inn,Q],1)
    v=(z-z.min())/(z.max()-z.min()); return G(name,'Outfit',key,Q,us=us,vs=np.r_[0,.001,.004+v*.996],W=W,hint='body')
def patch(name,key,L,X,Z,off,W=w_torso,back=False,edge=.0035):
    """a cloth piece lying on a loft. X[nu,nv],Z[nu,nv] in front view; its rim is tucked down so it reads as thick cloth"""
    X,Z=(np.array(a) for a in np.broadcast_arrays(np.asarray(X,float),np.asarray(Z,float))); O=np.zeros(X.shape)+off; Q=L.xz(X,Z,O,back); lo=L.xz(X,Z,np.maximum(O-edge,.0002),back)
    A=np.concatenate([lo[:1],Q,lo[-1:]]); B=np.concatenate([lo[:1],lo,lo[-1:]]); A=np.concatenate([B[:,:1],A,B[:,-1:]],1); m=Q.reshape(-1,3).mean(0); n=L.xz(X,Z,O+.01,back).reshape(-1,3).mean(0)-m
    nu,nv=X.shape; return G(name,'Outfit',key,A,us=np.r_[0,.01+np.linspace(0,1,nu)*.98,1],vs=np.r_[0,.01+np.linspace(0,1,nv)*.98,1],W=W,hint=n)
def collar(name,key,L,zn,rim,off=(.004,.010),stand=.010,nu=23,nv=7,t_in=8,zr=None,W=w_torso,lift=None,W2=None):
    """folded collar. rim: rows (u, angle, z) of the outer edge from the front point round to the back"""
    r=np.array(rim,float); u=np.linspace(0,1,nu); ot=curve(r[:,0],r[:,1])(u); oz=curve(r[:,0],r[:,2])(u); vv=np.linspace(0,1,nv)
    zi=np.interp(u,np.linspace(0,1,len(zn)),zn) if np.ndim(zn) else np.full(nu,zn); t0=np.interp(u,[0,1],[t_in,179.6])
    for s in(1,-1):
        Vv=vv[None]; th=rad(t0[:,None]+(ot-t0)[:,None]*Vv**.9); z=zi[:,None]+(oz-zi)[:,None]*Vv; of1=np.interp(u,np.linspace(0,1,len(off[1])),off[1])[:,None] if np.ndim(off[1]) else off[1]; o=off[0]+(of1-off[0])*Vv+.003*np.sin(np.pi*Vv)
        Q=L(th,z,o); base=L(rad(t0),zi-.004,np.full(nu,.0004)); top=L(rad(t0),zi,np.full(nu,off[0]*.5+.001)); top=top+np.stack([0*u,0*u,np.full(nu,stand)],-1)
        under=L(th[:,-1],z[:,-1],np.maximum(.0015,np.ravel(np.zeros((nu,1))+of1)-.005)); Q=np.concatenate([base[:,None],top[:,None],Q,under[:,None]],1); Q[...,0]*=s
        G(name+side(s),'Outfit',key,Q,W=W,hint='body')
def sleeve(name,key,s,t,R,n=24,wob=None,W=None,cap=True,flat=.96,sag=None,end=None):
    """tube along the A-pose arm; t metres from the shoulder joint"""
    d=model.armdir(s); up=np.array([s*np.sin(model.ARM),0,np.cos(model.ARM)]); fw=np.array([0,-1.,0]); t=np.asarray(t,float); a=2*np.pi*(np.arange(n)+.5)/n; r=np.asarray(R(t) if callable(R) else R)
    w=0 if wob is None else wob(a[:,None],t[None]); C=P.SH*[s,1,1]+t[:,None]*d; rr=r[None]+w; Q=C[None]+(np.cos(a)[:,None]*rr)[...,None]*fw*flat+(np.sin(a)[:,None]*rr)[...,None]*up
    if sag is not None: Q=Q-np.asarray(sag(t))[None,:,None]*np.array([0,0,1.])
    return G(name+side(s),'Outfit',key,Q,closed=True,cap0=cap,W=W or (lambda V,s=s:w_arm(V,s)))
def armpoint(s,t,ang,r):
    """point on the arm: ang 0 = front, 90 = top/outside"""
    d=model.armdir(s); up=np.array([s*np.sin(model.ARM),0,np.cos(model.ARM)]); fw=np.array([0,-1.,0]); n=np.cos(rad(ang))*fw+np.sin(rad(ang))*up; return P.SH*[s,1,1]+t*d+n*r,n,d
# ---------------------------------------------------------------- legs and shoes
def legx(z): return np.interp(z,[P.ank,P.hip],[P.ax,P.hx])
def legy(z): return np.interp(z,[P.ank,P.knee,P.hip],[P.fy,P.fy*.3-.002,.002])
def legtube(name,mat,key,z,rx,ry,n=24,clampx=None,W=w_leg,wob=None,**kw):
    z=np.asarray(z,float); a=2*np.pi*(np.arange(n)+.5)/n-np.pi/2; rx=np.asarray(rx(z) if callable(rx) else rx);ry=np.asarray(ry(z) if callable(ry) else ry); w=0 if wob is None else wob(a[:,None],z[None])
    for s in(1,-1):
        X=legx(z)[None]+np.cos(a)[:,None]*(rx[None]+w); sn=np.sin(a)[:,None]; inn=(np.cos(a)<0)[:,None]; ex=1-(.80 if clampx is not None else 0)*sm(P.hip-.095,P.hip-.035,z)[None]*inn; Y=legy(z)[None]+np.sign(sn)*abs(sn)**ex*(ry[None]+w)
        if clampx is not None: X=np.maximum(X,clampx)
        G(name+side(s),mat,key,np.stack([s*X,Y,np.broadcast_to(z,X.shape)],-1),closed=True,W=lambda V,s=s:W(V,s),**kw)
def fm(s,f,l,z):
    a=rad(P.splay); f,l=np.broadcast_arrays(np.asarray(f,float),np.asarray(l,float)); return np.stack([s*(P.ax+l*np.cos(a)+f*np.sin(a)),P.fy-f*np.cos(a)+l*np.sin(a),np.broadcast_to(z,f.shape)+0.],-1)
def outline(n,front,back,wf,wb,sq=.80):
    a=2*np.pi*(np.arange(n)+.5)/n; c,s_=np.cos(a),np.sin(a); m=(front+back)/2; h=(front-back)/2; f=m+h*np.sign(c)*abs(c)**sq; t=(f-back)/(front-back); w=wb+(wf-wb)*sm(.05,.62,t); return a,f,w*np.sign(s_)*abs(s_)**sq
def shoe(S,key='shoe',solekey='sole'):
    """S: front, back, wf, wb (sole outline), st sole thickness, open=(front,back,wf,wb,z_front,z_back), heel=(gap start, gap end, lift), bulge"""
    n=36
    for s in(1,-1):
        W=lambda V,s=s:w_foot(V,s); nm=side(s); zt=S.st; a,f,l=outline(n,S.front-.006,S.back+.004,S.wf-.005,S.wb-.003); o=S.open; ao,fo,lo=outline(n,o[0],o[1],o[2],o[3],.88); t_=(fo-o[1])/(o[0]-o[1]); zo=o[5]+(o[4]-o[5])*sm(.1,.95,t_)+S.get('dip',0)*np.sin(np.pi*np.clip(t_,0,1))
        Q=[]
        for t in(0,.10,.22,.36,.50,.64,.78,.90,1.):
            h=1-np.cos(t*np.pi/2)**.95; k=np.sin(t*np.pi/2)**S.get('dome',.80); b=S.get('bulge',.005)*np.sin(t*np.pi); ff=f+(fo-f)*h; ll=l+(lo-l)*h; c=np.hypot(ff-.02,ll)+1e-6; Q.append(fm(s,ff+(ff-.02)/c*b,ll+ll/c*b,zt+(zo-zt)*k))
        if 'shaft' in S:
            for z,rx,ry,oy in S.shaft: aa=2*np.pi*(np.arange(n)+.5)/n; Q.append(fm(s,np.cos(aa)*ry+oy,np.sin(aa)*rx,z))
        P['sh%d'%s]=np.stack(Q,1)
        L=Q[-1]; c=L.mean(0); Q.append(c+(L-c)*.95+[0,0,-.004]); Q.append(c+(L-c)*.88+[0,0,-.016])
        G('Shoe'+nm,'Outfit',key,np.stack(Q,1),closed=True,W=W,cap1=True)
        def slab(name,fr,bk,wf,wb,z0,z1,sq=.80,lip=.0):
            a,f2,l2=outline(n,fr,bk,wf,wb,sq); m=(fr+bk)/2; R=[]
            for q,z in((.97,z1+.0015),(1.0,z1),(1.0+lip,z1-(z1-z0)*.15),(1.0+lip,z1-(z1-z0)*.30),(1.0,z1-(z1-z0)*.40),(1.0,z0+.002),(.985,z0)): R.append(fm(s,m+(f2-m)*q,l2*q,z))
            G(name+nm,'Outfit',solekey,np.stack(R,1),closed=True,cap0=True,cap1=True,W=W)
        g=S.get('gap')
        if g: slab('Sole',S.front,S.back,S.wf,S.wb,g[2],zt+.001,lip=.02); slab('Tread',S.front-.001,g[1],S.wf,S.wf*.97,0,g[2]+.002,.74); slab('Heel',g[0],S.back-.001,S.wb*1.01,S.wb,0,g[2]+.002,.66)
        else: slab('Sole',S.front,S.back,S.wf,S.wb,0,zt+.001,lip=.02)
def shoestrap(name,key,s,f0,h,off=.0032,bow=0.,rows=9,nu=19,zmin=0.,W=None):
    """band across the shoe: slice the upper at constant distance from the ankle and lift it a little"""
    A=P['sh%d'%s][:,:rows]; a=rad(P.splay); X=A[...,0]*s-P.ax; Y=A[...,1]-P.fy; f=X*np.sin(a)-Y*np.cos(a); l=X*np.cos(a)+Y*np.sin(a); z=A[...,2]; n=len(f); C=[]
    for q in(-1.04,-1,-.5,0,.5,1,1.04):
        ft=f0+q*h; Lf=[];Rt=[]
        for j in range(rows):
            for i in range(n):
                k=(i+1)%n; u,v=f[i,j]-ft,f[k,j]-ft
                if u*v<=0 and u!=v: t=u/(u-v); L=l[i,j]+(l[k,j]-l[i,j])*t; Z=z[i,j]+(z[k,j]-z[i,j])*t; (Lf if L<0 else Rt).append((L,Z))
        pts=np.array(Lf+Rt[::-1]); pts=pts[pts[:,1]>=zmin]; d=np.r_[0,np.cumsum(np.hypot(*np.diff(pts,axis=0).T)+1e-6)]; pp=curve(d,pts)(np.linspace(0,d[-1],nu)); T=np.gradient(pp,axis=0); N=np.stack([-T[:,1],T[:,0]],1); N/=np.linalg.norm(N,axis=1)[:,None]; pp=pp+N*(off if abs(q)<=1 else -.001); C.append(fm(s,np.full(nu,ft)+bow*(1-(pp[:,0]/abs(pp[:,0]).max())**2),pp[:,0],pp[:,1]))
    return G(name+side(s),'Outfit',key,np.stack(C,1),W=W or (lambda V,s=s:w_foot(V,s)),hint=np.array([0,-.3,1.]))
def shoetop(s,f0,l0=0.):
    A=P['sh%d'%s][:,:9]; a=rad(P.splay); X=A[...,0]*s-P.ax; Y=A[...,1]-P.fy; f=X*np.sin(a)-Y*np.cos(a); l=X*np.cos(a)+Y*np.sin(a); from scipy.interpolate import LinearNDInterpolator as I
    return float(I(np.stack([f.ravel(),l.ravel()],1),A[...,2].ravel())(f0,l0))
def shoeframe(s,S,f,l,z,n): return Frame(fm(s,np.array(f),np.array(l),np.array(z)),fm(s,np.array(n[0]),np.array(n[1]),np.array(0.))-fm(s,np.array(0.),np.array(0.),np.array(0.))+np.array([0,0,n[2]]))
# ---------------------------------------------------------------- small hard things
def disc(name,key,fr,r,h,W,n=12,rings=((1,0),(1,.55),(.86,1),(.62,.82),(.58,.62),(.30,.70))):
    a=2*np.pi*(np.arange(n)+.5)/n; Q=np.stack([np.stack([np.cos(a)*r*q,np.full(n,-h*y),np.sin(a)*r*q],-1) for q,y in rings],1); p=G(name,'Outfit',key,fr(Q),closed=True,cap1=True,W=W,hint=-fr.R[:,1])
    loc=lambda i:Q.reshape(-1,3)[i]; p.UV=[[(.5+.48*loc(i)[0]/r,.5+.48*loc(i)[2]/r) for i in f] for f in p.F]; p.grid=None;p.size=(r*2,r*2); return p
def star(name,key,fr,r,h,W,k=5,inner=.45,spike=None):
    """faceted star: flat quads from centre ridge to points"""
    m=2*k; a=np.pi/2+2*np.pi*np.arange(m)/m; rr=np.where(np.arange(m)%2==0,1.,inner)
    if spike is not None: rr[::2]=spike
    rim=np.stack([np.cos(a)*rr*r,np.zeros(m),np.sin(a)*rr*r],-1); back=rim*[1,1,1]+[0,h*.35,0]; c=np.array([[0,-h,0]]); V=np.concatenate([rim,back,c]); F=[];
    for i in range(0,m,2): F.append([i,(i+1)%m,2*m,(i-1)%m])
    for i in range(m): F.append([i,(i+1)%m,m+(i+1)%m,m+i])
    UV=[[(.5+.47*V[j][0]/r,.5+.47*V[j][2]/r) for j in f] for f in F]
    # split vertices per facet so the bevels stay crisp
    Vs=np.concatenate([V[f] for f in F]); F2=[[4*i+j for j in range(4)] for i in range(len(F))]; p=rawpart(name,'Outfit',key,fr(Vs),F2,UV,W,size=(r*2,r*2)); p.hint=-fr.R[:,1]; p.facefix=True; return p
def chain(name,key,pts,link,W,wire=None,n=8,k=4):
    """alternating oval links along a curve"""
    pts=np.asarray(pts,float); d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))]; c=curve(d,pts,'c'); m=max(2,int(round(d[-1]/(link*.72)))); wire=wire or link*.13; V=[];F=[];UV=[];o=0
    for i in range(m):
        x=(i+.5)/m*d[-1]; C=c(x); T=unit(c(min(d[-1],x+.002))-c(max(0,x-.002))); ref=np.array([0,-1.,.2]); N=unit(np.cross(T,ref)); B=np.cross(T,N); 
        if i%2: N,B=unit(N+B),unit(B-N)
        a=2*np.pi*np.arange(n)/n; cen=C+np.cos(a)[:,None]*T*link*.52+np.sin(a)[:,None]*N*link*.33; ou=unit(np.cos(a)[:,None]*T*.33+np.sin(a)[:,None]*N*.52); b=2*np.pi*np.arange(k)/k
        R=cen[:,None]+wire*(np.cos(b)[None,:,None]*ou[:,None]+np.sin(b)[None,:,None]*B); V.append(R.reshape(-1,3))
        for p_ in range(n):
            for q in range(k): F.append([o+p_*k+q,o+((p_+1)%n)*k+q,o+((p_+1)%n)*k+(q+1)%k,o+p_*k+(q+1)%k]); UV.append([(.1,q/k*.9),(.9,q/k*.9),(.9,(q+1)/k*.9),(.1,(q+1)/k*.9)])
        o+=n*k
    p=rawpart(name,'Outfit',key,np.concatenate(V),F,UV,W,size=(link,link)); p.hint=None; p.links=(n,k); return p
def ringband(name,key,C,ax,r,wire,W,n=14,k=6):
    """torus (bracelet, finger ring, hoop earring)"""
    ax=unit(ax); u=unit(np.cross(ax,[0,1.,.1])); v=np.cross(ax,u); a=2*np.pi*np.arange(n)/n; o=np.cos(a)[:,None]*u+np.sin(a)[:,None]*v; b=2*np.pi*np.arange(k+1)/k; R=np.asarray(C)+o[:,None]*r+wire*(np.cos(b)[None,:,None]*o[:,None]+np.sin(b)[None,:,None]*ax)
    p=G(name,'Outfit',key,R[:,:],closed=True,W=W,hint=('torus',np.asarray(C,float),o*r)); return p
def flower(name,fr,r,W,petal,centre,k=5):
    B=[];a=2*np.pi*np.arange(k)/k+np.pi/2
    for x in a: V,F,UV=sphere([0,0,0],1,6,4); V=V*[r*.42,r*.16,r*.30]; R=np.array([[np.cos(x),0,-np.sin(x)],[0,1,0],[np.sin(x),0,np.cos(x)]]); B.append((fr(V@R.T+[np.cos(x)*r*.56,-r*.10,np.sin(x)*r*.56]),F,UV))
    raw(name+'Petals','Outfit',petal,B,W,size=(r,r)); raw(name+'Centre','Outfit',centre,[(fr(q[0]),q[1],q[2]) for q in[sphere([0,-r*.18,0],r*.24)]],W,size=(r*.5,r*.5))
def pearls(name,key,C,r,W): return raw(name,'Outfit',key,[sphere(c,r) for c in C],W,size=(r*2,r*2))
# ---------------------------------------------------------------- short, full hair
class Mane:
    """envelope rows from crown to nape: z, half width, front depth, back depth. w runs 0..1 over the rows"""
    def __init__(s,rows,cy=0): r=np.array(rows,float); d=np.r_[0,np.cumsum(np.hypot(np.diff(r[:,0]),np.diff(r[:,1])))]; s.w=d/d[-1]; s.c=curve(s.w,r); s.cy=cy
    def wz(s,z): q=np.linspace(0,1,400); return np.interp(-np.asarray(z),-s.c(q)[:,0],q)
    def __call__(s,th,w,r=1.,dz=0.):
        th,w=np.broadcast_arrays(np.asarray(th,float),np.asarray(w,float)); z,X,Yf,Yb=np.moveaxis(s.c(np.clip(w,0,1)),-1,0); z=z-np.maximum(w-1,0)*.35; c,sn=np.cos(th),np.sin(th); zc=P.chin+.17
        return np.stack([X*sn*r,s.cy-np.where(c>0,Yf,Yb)*c*r,np.where(w<.35,zc+(z-zc)*(1+(r-1)*(1-w/.35)),z)+dz],-1)
    def out(s,Q): c=np.array([0,s.cy,P.chin+.15]); d=Q-c; d[...,2]*=.55; return unit(d)
_k=[0]
def lock(C,ref,w,thk=.36,W=HEAD,key=None,n=8,tip=.55,root=.45):
    m=len(C); q=np.linspace(0,1,m); ww=w*(root+(1-root)*sm(0,.30,q))*np.sqrt(np.clip(1-sm(tip,1.02,q)*.985,0,1)); ww=np.maximum(ww,.0010); _k[0]+=1
    G(f'Lock{_k[0]:03d}','Hair',key or 'hair_lock',tube(C,ref,ww,ww*thk+.0006,n,.9),closed=True,cap0=True,cap1=True,vs=np.linspace(1,0,m),W=W)
def shell(M,edge,r=.88,key='hair_cap',n=48,m=16,front_in=.62):
    """solid base under the locks; edge(deg)-> lower z by azimuth"""
    if LOW:n,m,r=30,9,r+.03
    th=np.linspace(-180,180,n+1)[:-1]; wl=M.wz(edge(abs(th))); q=np.linspace(0,1,m); A=M(rad(th)[:,None],.004+(wl[:,None]-.004)*q[None]**.85,r+.012*np.cos(rad(th)*18)[:,None]*np.sin(np.pi*q)[None]-.10*sm(.45,1.,q)[None])
    e=A[:,-1]; c=np.array([0,M.cy,0]); A=np.concatenate([A,(c*[0,1,0]+(e-c*[0,1,0])*[front_in,front_in,1]+[0,0,.012])[:,None]],1); return G('HairBase','Hair',key,A[:,::-1],closed=True,cap1=True,W=HEAD)
def floorz(a):
    """lowest a lock may reach by azimuth: clear of eyes in front and of ears at the side"""
    e=P.eye.z; return np.interp(abs(a),[0,48,62,72,112,124,180],[e+.085,e+.066,e+.012,e+.012,e+.010,P.chin-.02,P.chin-.02])
def curls(M,rows,rg):
    """rows: dict(n, w0, w1, th range, width, flick, up, swirl)"""
    for R in rows:
        a0,a1=R['th']; full=abs(a1-a0)>=359; T=np.linspace(a0,a1,max(4,int(np.ceil(R['n']*(.55 if LOW else 1)))),endpoint=not full)
        for i,a in enumerate(T):
            j=lambda k:rg.uniform(-k,k); sgn=(1 if a>=0 else -1) if R.get('part',True) else 1; sgn=sgn if rg.uniform()<R.get('same',.93) else -sgn
            m=8 if LOW else 17; t=np.linspace(0,1,m); w0=R['w0']+j(.03); w0=.015 if LOW and R['w0']<.08 else w0; w1=R['w1']+j(R.get('jw',.05)); w1=min(w1,float(M.wz(floorz(((a+R.get('swirl',14)*sgn*.7+180)%360)-180)))+j(.025)) if not R.get('free') else w1; sw=R.get('swirl',14)*sgn; th=a+j(5)+sw*t**1.4+R.get('wave',5)*np.sin(2*np.pi*(t*1.0)+j(1.2))*t; w=w0+(w1-w0)*t
            fl=R.get('flick',.10)*(1+j(.4)); r=R.get('r',.93)+R.get('puff',.06)*np.sin(np.pi*t)**.8+fl*sm(.45,1.05,t)**1.2; up=R.get('up',.03)*1.7*(1+j(.5))
            C=M(rad(th),w,r,up*sm(.50,1.05,t)**1.5); tl=sm(.45,1.05,t)**1.4*R.get('hook',.02)*1.5*sgn; C=C+np.stack([np.cos(rad(th)),np.sin(rad(th)),0*t],-1)*tl[:,None]
            lock(C,M.out(C),R['wd']*(1.75 if LOW else 1.15)*(1+j(.18)),R.get('thk',.36),n=4 if LOW else 6,tip=R.get('tip',.34))
def fringe(M,items):
    """items: (start azimuth, start w, end x, end z, width, side flick, mid azimuth)"""
    for a0,w0,xe,ze,wd,fl,am in items:
        we=M.wz(ze); p0=M(rad(a0),w0,.95); p1=M(rad(a0+(am-a0)*.6),w0+(we-w0)*.38,1.0); yf=hy(np.array([np.clip(xe,-.12,.12)]),np.array([ze]))[0]; p2=M(rad(am),w0+(we-w0)*.72,.93); y2=min(p2[1],yf-.030); p2=np.array([xe*.74+p2[0]*.04,y2,p2[2]]); p3=np.array([xe+fl*.6,yf-.015,ze])
        C=curve(np.array([0,.36,.72,1]),np.array([p0,p1,p2,p3]),'c')(np.linspace(0,1,8 if LOW else 16)); C[:,1]=np.minimum(C[:,1],np.where(C[:,2]<P.chin+.30,hy(np.clip(C[:,0],-.12,.12),np.minimum(C[:,2],P.chin+.29))-.010,9)); lock(C,M.out(C),wd*1.55,.24,tip=.24)
# ---------------------------------------------------------------- orientation
def fix():
    import scipy.sparse as sp; from scipy.sparse.csgraph import connected_components as cc
    for p in PARTS:
        h=getattr(p,'hint',None); V=p.V; q=np.array([V[f] for f in p.F]) if len({len(f) for f in p.F})==1 else np.array([V[(f+f[-1:])[:4]] for f in p.F]); N=np.cross(q[:,2]-q[:,0],q[:,3]-q[:,1]); C=q.mean(1); c=None
        if h is None:
            if hasattr(p,'links'): n,k=p.links; R=V.reshape(-1,n,k,3); c=np.repeat(R.mean(2).reshape(-1,3),k,0); nx=np.roll(R.mean(2),-1,1).reshape(-1,3); c=(c+np.repeat(nx,k,0))/2
            else: continue
        elif isinstance(h,np.ndarray):
            if getattr(p,'facefix',False):
                for i in np.where((N@h<0))[0]:
                    if i<len(p.F)//3: p.F[i]=p.F[i][::-1];p.UV[i]=p.UV[i][::-1]
                n=len(p.F)//3; m=V.mean(0)
                for i in range(n,len(p.F)):
                    if N[i]@(C[i]-m)<0:p.F[i]=p.F[i][::-1];p.UV[i]=p.UV[i][::-1]
                continue
            s=np.sum(N@h)
            if s<0:p.F=[f[::-1] for f in p.F];p.UV=[u[::-1] for u in p.UV]
            continue
        elif isinstance(h,tuple): m=h[1]+h[2]; c=m[np.argmin(((C[:,None]-m[None])**2).sum(-1),1)]
        elif h=='balls':
            E=np.array([(f[i],f[i-1]) for f in p.F for i in range(len(f))]); k,l=cc(sp.coo_matrix((np.ones(len(E)),E.T),(len(V),)*2)); m=np.array([V[l==i].mean(0) for i in range(k)]); c=m[l[[f[0] for f in p.F]]]
            d=np.sign((N*(C-c)).sum(-1))
            for i in np.where(d<0)[0]: p.F[i]=p.F[i][::-1];p.UV[i]=p.UV[i][::-1]
            continue
        elif h in('body','bodyx'): c=np.stack([0*C[:,0],0*C[:,1]+(P.dy if h=='bodyx' else 0),C[:,2]],1)
        else: g=p.grid[:-1] if getattr(p,'closed',False) else p.grid; m=g.mean(0); c=m[np.argmin(((C[:,None]-m[None])**2).sum(-1),1)]
        if np.sum(np.sign((N*(C-c)).sum(-1))*np.linalg.norm(N,axis=1))<0: p.F=[f[::-1] for f in p.F];p.UV=[u[::-1] for u in p.UV]
