"""Geometry. Units: metres, Z up, facing -Y, character's left = +X. 1 reference pixel = 1.1 mm, sole line y=1528."""
import numpy as np
from core import *
import core
rng=np.random.default_rng(17)
ARM=rad(45); SH=np.array([.108,.004,1.205]); UP,FO=.205,.200
def armdir(s): return np.array([s*np.cos(ARM),0,-np.sin(ARM)])
# ---------------------------------------------------------------- weights
SK_A=np.arange(8)*45.
def norm(W):
    t=sum(W.values()); return {k:v/np.maximum(t,1e-9) for k,v in W.items()}
def w_torso(V):
    z=V[:,2]; sp=sm(.985,1.035,z); ch=sm(1.05,1.12,z); nk=sm(1.225,1.262,z)
    W={'Hips':1-sp,'Spine':sp*(1-ch),'Chest':ch*(1-nk),'Neck':ch*nk}
    for s,n in((1,'Left'),(-1,'Right')):
        k=sm(.06,.125,s*V[:,0])*sm(1.13,1.2,z)*.55*(1-nk)
        for q in('Hips','Spine','Chest'): W[q]=W[q]*(1-k)
        W[n+'Shoulder']=k*(1-nk)
    return norm(W)
def side(s): return 'Left' if s>0 else 'Right'
def w_arm(V,s):
    d=(V-SH*[s,1,1])@armdir(s); n=side(s)
    a=sm(-.045,.045,d); e=sm(UP-.05,UP+.05,d); h=sm(UP+FO-.012,UP+FO+.05,d)*.8
    return norm({n+'Shoulder':1-a,n+'UpperArm':a*(1-e),n+'LowerArm':e*(1-h),n+'Hand':e*h})
def w_leg(V,s):
    z=V[:,2]; n=side(s); hp=sm(.80,.92,z); kn=sm(.55,.43,z); an=sm(.205,.145,z)
    return norm({'Hips':hp,n+'UpperLeg':(1-hp)*(1-kn),n+'LowerLeg':kn*(1-an),n+'Foot':an})
def w_foot(V,s,f):
    n=side(s); t=sm(.045,.085,f)*.9; return norm({n+'Foot':1-t,n+'Toes':t})
def w_skirt(V,th=None):
    z=V[:,2]
    if th is None: th=np.degrees(np.arctan2(V[:,0],-V[:,1]))
    th=np.broadcast_to(th,z.shape)%360
    h=1-sm(.975,.915,z); lo=sm(.86,.74,z); W={'Hips':h.copy()}
    i=np.floor(th/45).astype(int)%8; f=th/45-np.floor(th/45); f=f*f*(3-2*f)
    for k in range(8):
        a=np.where(i==k,1-f,0)+np.where((i+1)%8==k,f,0)
        W[f'Skirt{k}_1']=(1-h)*(1-lo)*a; W[f'Skirt{k}_2']=(1-h)*lo*a
    return norm(W)
CH_X=np.array([-90,-42,0,42,90.]); CH_N=['HairRightSide','HairRightBack','HairBack','HairLeftBack','HairLeftSide']
HZ=[1.36,1.235,1.11,.995,.88]
def w_hair(V,beta,lift=0):
    z=V[:,2]; b=np.clip(np.broadcast_to(beta,z.shape),-90,90); W={}
    top=1-sm(1.42,1.31,z); seg=[]
    g=[np.ones_like(z)]+[sm(HZ[k]+.045,HZ[k]-.045,z) for k in(1,2,3)]+[np.zeros_like(z)]
    for k in range(4): seg.append(g[k]*(1-g[k+1]) if k<3 else g[3])
    W['Head']=top
    for c in range(5):
        a=np.interp(b,CH_X,np.eye(5)[c])
        for k in range(4): W[f'{CH_N[c]}_{k+1}']=(1-top)*seg[k]*a
    return norm(W)
def rigid(n): return lambda V:{n:np.ones(len(V))}

# ---------------------------------------------------------------- head
Hk=np.array([ # fz, fy, sz, sx, bz, by
[1.612,.0,1.612,.0,1.612,.0],[1.603,.040,1.603,.044,1.603,.045],[1.570,.079,1.570,.083,1.570,.090],
[1.520,.100,1.520,.105,1.520,.114],[1.465,.1065,1.465,.1125,1.465,.122],[1.425,.1070,1.425,.1115,1.425,.120],
[1.390,.1040,1.392,.1055,1.390,.112],[1.355,.1030,1.363,.0965,1.358,.098],[1.328,.1010,1.340,.0860,1.334,.080],
[1.305,.0965,1.318,.0700,1.312,.066],[1.288,.0860,1.302,.0520,1.297,.056],[1.2815,.0680,1.291,.0425,1.286,.050],
[1.279,.0480,1.282,.0385,1.275,.046],[1.268,.0370,1.268,.0370,1.262,.044],[1.245,.0350,1.245,.0380,1.245,.043],[1.215,.0450,1.215,.0560,1.215,.050]])
_hk=curve(np.arange(len(Hk)),Hk,'p')
def head_surf(th,k):
    """th: azimuth from the front toward +X (radians); k: profile row."""
    r=_hk(k); fz,fy,sz,sx,bz,by=np.moveaxis(r,-1,0); c,s=np.cos(th),np.sin(th); c2=c*c
    x=sx*np.sign(s)*abs(s)**.93; fr=c>0
    y=np.where(fr,-fy*abs(c)**.80,by*abs(c)**.95); z=np.where(fr,fz,bz)*c2+sz*(1-c2)
    P=np.stack([x,y,z],-1)
    g=lambda x0,z0,a,b:np.exp(-((abs(x)-x0)/a)**2-((z-z0)/b)**2)*fr*(c>.1)
    d=.0120*g(0,1.3535,.0078,.0075)+.0050*g(0,1.372,.0055,.020)+.0040*g(0,1.3245,.017,.0075)+.0028*g(.048,1.345,.024,.020)\
      -.0042*g(.052,1.398,.026,.020)+.0030*g(0,1.296,.016,.010)-.0018*g(0,1.339,.012,.004)-.0014*g(0,1.311,.013,.004)
    P[...,1]-=d; return P
def head():
    f=np.linspace(-78,78,41); b=np.linspace(78,282,19)[1:-1]; th=rad(np.r_[f,b])
    k=np.r_[.12,.5,1,1.6,2.2,2.8,3.4,3.9,4.3,4.65,5,5.3,5.6,5.9,6.2,6.45,6.7,6.95,7.15,7.35,7.55,7.8,8.1,8.4,8.7,9,9.35,9.7,10.1,10.6,11.2,12,12.8,13.6,14.3,15]
    P=head_surf(th[:,None],k[None,:]); us=np.r_[np.linspace(.0,.76,41),np.linspace(.76,1,19)[1:]]
    kk=[0,2,2.8,11.2,13,15]; vs=np.interp(k,kk,[0,.05,.12,.86,.95,1.])
    p=grid('Head','Skin','head',P[:,::-1],closed=True,us=us,vs=1-vs[::-1],cap1=False,flip=False)
    # quad cap over the crown (58 columns, mirrored ladder is hidden under the hair)
    n=P.shape[0]; top=[p.gidx[i,-1] for i in range(n)]; 
    c=len(p.V); p.V=np.vstack([p.V,[0,0,1.6125]])
    for i in range(0,n,2): p.F.append([c,top[i],top[(i+1)%n],top[(i+2)%n]]);p.UV.append([(us[i],1)]*4)
    z=p.V[:,2]; h=sm(1.255,1.285,z); c_=1-sm(1.205,1.24,z)
    p.W=norm({'Head':h,'Neck':(1-h)*(1-c_*.8),'Chest':(1-h)*c_*.8}); p.k=k
    return p
def surf_y(x,z):
    """front head surface point at (x,z) by lookup"""
    from scipy.interpolate import griddata
    global _LUT
    try:_LUT
    except NameError:
        t,k=np.meshgrid(rad(np.linspace(-85,85,171)),np.linspace(.8,10.5,195),indexing='ij');Q=head_surf(t,k).reshape(-1,3)
        from scipy.interpolate import LinearNDInterpolator,NearestNDInterpolator
        _LUT=(LinearNDInterpolator(Q[:,[0,2]],Q[:,1]),NearestNDInterpolator(Q[:,[0,2]],Q[:,1]))
    q=np.stack([x,z],-1); a=_LUT[0](q); return np.where(np.isfinite(a),a,_LUT[1](q))
EYE=dict(x=.0515,z=1.394,w=.0262,h=.0208)
def lids():
    for s in(1,-1):
        u=np.linspace(-1,1,13); v=np.linspace(0,1,7); U,Vv=np.meshgrid(u,v,indexing='ij')
        e=np.sqrt(np.clip(1-U**2*.93,0,1)); top=.0235*e+.001; bot=-.0195*e-.001
        X=s*EYE['x']+U*.0300; Z=EYE['z']+top+(bot-top)*Vv
        Y=surf_y(X,Z); P=np.stack([X,Y-.0016,Z],-1)
        piv=np.array([s*EYE['x'],P[6,0,1]+.062,EYE['z']+.0235]); a=rad(27) # stored folded inside the head
        Q=P-piv; R=np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]]); Q=Q@R.T+piv
        core.LID=getattr(core,'LID',{}); core.LID[s]=(piv,a)
        grid('Lid'+side(s),'Skin','lid',Q if s>0 else Q[::-1],us=(u+1)/2,vs=1-v,flip=s<0,W=rigid(side(s)+'EyeLid'))
        if s<0: PARTS[-1].UV=[[(1-a_,b_) for a_,b_ in q] for q in PARTS[-1].UV]
def ears():
    for s in(1,-1):
        n=14; rings=[(0,.0),(0,.55),(0,.85),(.0025,1.0),(.0065,.96),(.0078,.80),(.0045,.58),(.0040,.30)]
        a=2*np.pi*(np.arange(n)+.5)/n; P=[]
        for d,r in rings:
            y=.0165*np.cos(a)*r; z=.0290*np.sin(a)*r*(1-.18*np.cos(a)); 
            P.append(np.stack([np.full(n,d),y+.004*np.sin(a)*r,z],-1))
        P=np.stack(P,1); P[:,:,1]*=np.where(P[:,:,2]<0,.80,1)
        al=rad(46); R=np.array([[np.cos(al),-np.sin(al),0],[np.sin(al),np.cos(al),0],[0,0,1]])
        Q=P@R.T; Q[...,0]*=s; Q+=np.array([s*.1065,-.006,1.3745])
        grid('Ear'+side(s),'Skin','ear',Q[:,1:],closed=True,flip=s<0,cap1=True,W=rigid('Head'))

# ---------------------------------------------------------------- hands (box modelled, one Catmull-Clark level applied in Blender)
HS=1.22
def hands():
    A=np.array([0,.013,.027,.041]); B=np.array([-.0195,-.0098,0,.0098,.0195]); wB=np.array([.72,.92,1.02,1.0]); 
    Cc=np.array([.0085,.0100,.0100,.0085])
    for s in(1,-1):
        V=[];ix={}
        def v(p): V.append(p); return len(V)-1
        for i in range(4):
            for j in range(5):
                for k in(0,1): ix[i,j,k]=v([A[i]+(.004*(1-(B[j]/.02)**2) if i==3 else 0),B[j]*wB[i],(Cc[i]*(1-.18*(j in(0,4))))*(1 if k else -1)])
        F=[]
        for i in range(3):
            for j in range(4):
                F.append([ix[i,j,1],ix[i+1,j,1],ix[i+1,j+1,1],ix[i,j+1,1]]);F.append([ix[i,j,0],ix[i,j+1,0],ix[i+1,j+1,0],ix[i+1,j,0]])
            F.append([ix[i,0,0],ix[i+1,0,0],ix[i+1,0,1],ix[i,0,1]])
            if i!=1: F.append([ix[i,4,1],ix[i+1,4,1],ix[i+1,4,0],ix[i,4,0]])
        def ext(base,steps):
            cur=base
            for c,ax,sc in steps:
                q=np.array([V[i] for i in cur]);m=q.mean(0); nw=[v(list(np.asarray(c)+(p-m)@ax.T*sc)) for p in q]
                for a in range(4): F.append([cur[a],cur[(a+1)%4],nw[(a+1)%4],nw[a]])
                cur=nw
            F.append(cur)
        def ry(a): c,s_=np.cos(a),np.sin(a); return np.array([[c,0,s_],[0,1,0],[-s_,0,c]])
        L=[.0250,.0300,.0315,.0275] # little..index, b rises toward the thumb
        for j in range(4):
            b=[ix[3,j,1],ix[3,j,0],ix[3,j+1,0],ix[3,j+1,1]]; m=np.array([V[i] for i in b]).mean(0); st=[];p=m.copy();an=0
            for t,(da,sc) in zip((.12,.33,.30,.25),((4,.90),(12,1.0),(16,.97),(12,.90))):
                an+=rad(da); p=p+L[j]*t*np.array([np.cos(an),(j-1.5)*.05,-np.sin(an)]); st.append((p.copy(),ry(an),sc if t>.2 else .92))
            ext(b,st)
        b=[ix[1,4,1],ix[2,4,1],ix[2,4,0],ix[1,4,0]]; m=np.array([V[i] for i in b]).mean(0); st=[];p=m.copy()
        for t,d,sc in((.009,(.45,.88,-.15),.95),(.011,(.72,.66,-.2),.92),(.010,(.86,.46,-.2),.85)):
            p=p+t*unit(d); a=np.arctan2(d[0],d[1]); R=np.array([[np.cos(a),np.sin(a),0],[-np.sin(a),np.cos(a),0],[0,0,1]]); st.append((p.copy(),R,sc))
        ext(b,st)
        V_=np.array(V); d=armdir(s); dors=np.array([s*np.sin(ARM),0,np.cos(ARM)]); fw=np.array([0,-1,0.])
        M=np.stack([d,fw,dors],1)*HS; org=SH*[s,1,1]+d*(UP+FO+.006)
        W3=V_@M.T+org
        UV=[]
        for f in F:
            q=V_[f]; n=np.cross(q[1]-q[0],q[2]-q[0]) ; up=n[2]>=0
            UV.append([((.01+(p[0])/.085*.96), (.25+p[1]/.075*.40)+(.5 if up else 0)) for p in q])
        det=np.linalg.det(M); 
        if det<0: F=[f[::-1] for f in F];UV=[u[::-1] for u in UV]
        p=rawpart('Hand'+side(s),'Skin','hand',W3,F,UV,size=(.085,.15)); p.sub=1; p.local=(M,org); n=side(s)
        def wf(V,M=M,org=org,n=n):
            q=(V-org)@M/HS**2; a,b=q[:,0],q[:,1]; W={n+'Hand':np.ones(len(V))}
            th=(b>.0195*1.02)&(a>.006); f1=sm(.038,.050,a); f2=sm(.054,.064,a); 
            W={}; thb=np.where(th|((b>.0175)&(a<.04)),sm(.0165,.026,b),0); t2=sm(.030,.037,b)
            fz=np.where(thb>0,0,1.)
            names=['Little','Ring','Middle','Index']; j=np.clip(np.floor((b+.0195)/.00975),0,3).astype(int)
            for i,nm in enumerate(names):
                m=(j==i)*fz; W[f'{n}{nm}1']=m*f1*(1-f2); W[f'{n}{nm}2']=m*f1*f2
            W[n+'Thumb1']=thb*(1-t2);W[n+'Thumb2']=thb*t2; W[n+'Hand']=1-sum(W.values()); return norm(W)
        p.W=wf

# ---------------------------------------------------------------- legs, socks, shoes
LEGX=.061
_leg=curve([.12,.165,.20,.24,.30,.36,.42,.46,.50,.56,.64,.74,.84,.93],
 [[.0315,.034],[.0305,.033],[.0305,.0330],[.0325,.0355],[.0385,.0420],[.0405,.0445],[.0405,.0430],[.0415,.0420],[.0430,.0430],[.0480,.0480],[.0530,.0540],[.0555,.0590],[.0560,.0620],[.0550,.0640]])
def legc(z): return np.stack([np.full_like(z,LEGX),np.interp(z,[.165,.33,.49,.9],[.017,.014,-.002,.004]),z],-1)
def ring(z,n,grow=0,rip=None):
    a=2*np.pi*(np.arange(n)+.5)/n-np.pi/2; r=_leg(z); C=legc(z)
    X=C[None,:,0]+np.cos(a)[:,None]*(r[None,:,0]+grow); Y=C[None,:,1]+np.sin(a)[:,None]*(r[None,:,1]+grow)
    return a,np.stack([X,Y,np.broadcast_to(z,X.shape)],-1)
def legs():
    for s in(1,-1):
        z=np.r_[.385,.42,.44,.46,.475,.49,.505,.52,.545,.58,.63,.69,.76,.83,.90]
        a,P=ring(z,20); 
        kn=np.exp(-((z-.492)/.022)**2)*.0035; P[...,1]-=kn[None]*np.clip(-np.sin(a),0,1)[:,None]**3
        P[...,0]*=s; grid('Leg'+side(s),'Skin','leg',P,closed=True,flip=s<0,W=lambda V,s=s:w_leg(V,s))
        # sock with foot
        z=np.r_[.424,.412,.40,.38,.36,.33,.30,.27,.24,.215,.19]; _,P=ring(z,24,.0022)
        cs=[(.017,.170,.0325,.036,0),(.012,.150,.0325,.040,18),(.000,.130,.0335,.040,38),(-.018,.114,.0370,.034,58),(-.042,.100,.0385,.026,75),(-.068,.085,.036,.020,85)]
        ex=[]
        for cy,cz,rx,ry,tl in cs:
            t=rad(tl); ex.append(np.stack([LEGX+np.cos(a24:=2*np.pi*(np.arange(24)+.5)/24-np.pi/2)*rx,cy+np.sin(a24)*ry*np.cos(t),cz-np.sin(a24)*ry*-np.sin(t)],-1))
        P=np.concatenate([P,np.stack(ex,1)],1)[:,::-1]
        P[...,0]*=s; f=-(P[...,1]-.017)
        pw=lambda V,s=s:norm({**{k:v*(1-sm(.15,.115,V[:,2])*sm(-.02,-.05,V[:,1])) for k,v in w_leg(V,s).items()},side(s)+'Toes':sm(.15,.115,V[:,2])*sm(-.03,-.06,V[:,1])*.9})
        grid('Sock'+side(s),'Outfit','sock',P,closed=True,flip=s<0,W=pw)
        # turned band + frill
        zz=np.r_[.4215,.4265,.4255,.420,.411,.405]; g=np.r_[.0005,.0022,.0045,.0052,.0050,.0046]
        a,P=ring(zz,24,0); a,P2=ring(zz,24,1.); P=P+(P2-P)*g[None,:,None]; P[...,0]*=s
        grid('SockBand'+side(s),'Outfit','sockband',P[:,::-1],closed=True,flip=s<0,W=lambda V,s=s:w_leg(V,s))
        frill('SockFrill'+side(s),s,.407,.381,80,20,.0044,.0125,.0040)
        # small bow just below the cuff, front/outer
        ang=rad(-90+12); r=_leg(.372); o=legc(np.array([.374]))[0]+[np.cos(ang)*(r[0]+.004),np.sin(ang)*(r[1]+.0055),0]; o[0]*=s
        nr=np.array([np.cos(ang)*s,np.sin(ang),0])
        w=w_leg(o[None],s); w={k:float(v[0]) for k,v in w.items()}
        bow('SockBow'+side(s),Frame(o,nr),.030,.0135,.052,.0082,20,heartsize=.0175,pearls=12,stone='heart_silver',W=lambda V,w=w:{k:np.full(len(V),x) for k,x in w.items()},res=0)
        shoe(s)
def frill(name,s,z0,z1,n,waves,g0,g1,amp):
    a=2*np.pi*(np.arange(n)+.5)/n-np.pi/2; vv=np.linspace(0,1,4); z=z0+(z1-z0)*vv; r=_leg(z); C=legc(z)
    g=g0+(g1-g0)*vv**.8; w=np.sin(a*waves)[:,None]*amp*vv[None]**.9+np.sin(a*7+1)[:,None]*.0008*vv
    X=C[None,:,0]+np.cos(a)[:,None]*(r[None,:,0]+g+w); Y=C[None,:,1]+np.sin(a)[:,None]*(r[None,:,1]+g+w); Z=z[None]+w*.25
    P=np.stack([X,Y,Z],-1);P[...,0]*=s
    grid(name,'Outfit','frill',P[:,::-1],closed=True,flip=s<0,W=lambda V:w_leg(V,s))

FY=.017; SPL=rad(5)
def footmap(s,f,l,z):
    """f forward from the ankle, l lateral (outer +)."""
    f0=.0; x=LEGX+l*np.cos(SPL)+(f-f0)*np.sin(SPL); y=FY-(f-f0)*np.cos(SPL)+l*np.sin(SPL)
    return np.stack([s*x,y,np.broadcast_to(z,x.shape)],-1)
def outline(n,front,back,wf,wb,sq=.80):
    a=2*np.pi*(np.arange(n)+.5)/n; c,s_=np.cos(a),np.sin(a); m=(front+back)/2; h=(front-back)/2
    f=m+h*np.sign(c)*abs(c)**sq; t=(f-back)/(front-back); w=wb+(wf-wb)*sm(.05,.62,t)
    l=w*np.sign(s_)*abs(s_)**sq; l=l+np.where(t>.5,.004*sm(.5,1,t)*0,0)
    return a,f,l
def soletop(f): return .050+.038*sm(.050,-.018,f)
def shoe(s):
    nm=side(s); n=32
    W=lambda V,s=s:w_foot(V,s,-(V[:,1]-FY))
    a,f,l=outline(n,.116,-.050,.0530,.0405); zt=soletop(f)
    ao,fo,lo=outline(n,.054,-.0475,.0365,.0345,.86); co=(1+np.cos(ao))/2; zo=.100+.022*(1-co)+.036*sm(.75,.0,co)
    v=np.array([0,.12,.26,.42,.58,.74,.88,1.]); P=[]
    for t in v:
        h=1-np.cos(t*np.pi/2)**.95; k=np.sin(t*np.pi/2)**.92; bul=.0035*np.sin(t*np.pi)
        ff=f+(fo-f)*h; ll=l+(lo-l)*h; c_=np.hypot(ff-.03,ll)+1e-6; ff=ff+(ff-.03)/c_*bul; ll=ll+ll/c_*bul
        P.append(footmap(s,ff,ll,zt+(zo-zt)*k))
    for d,q in((.004,.96),(.016,.93)): P.append(footmap(s,(fo-.003)*q+.0001,lo*q,zo-d))
    grid('Shoe'+nm,'Outfit','shoe',np.stack(P,1),closed=True,flip=s<0,W=W)
    # rolled topline
    C=footmap(s,fo,lo,zo); C2=np.vstack([C,C[:1]]); T=unit(np.roll(C,-1,0)-np.roll(C,1,0)); up=np.tile([0,0,1.],(n,1)); N=unit(np.cross(T,up)); U=np.cross(N,T)
    aa=2*np.pi*np.arange(6)/6; R=C[:,None]+.0030*(np.cos(aa)[None,:,None]*N[:,None]+np.sin(aa)[None,:,None]*U[:,None])
    R=np.concatenate([R,R[:,:1]],1); weld_grid('ShoeTrim'+nm,'Outfit','shoetrim',R,s>0,W)
    # midsole band
    rows=[(.965,.003),(1.05,.0035),(1.075,0),(1.08,-.008),(1.075,-.018)]
    P=[footmap(s,.033+(f-.033)*q,l*(1+(q-1)*1.9),zt+d) for q,d in rows]
    grid('Midsole'+nm,'Outfit','sole',np.stack(P,1),closed=True,flip=s>0,cap1=True,W=W)
    # platform and heel blocks with cut treads
    for nme,fr,bk,wf,wb,nn in(('Platform',.1215,.012,.0575,.0520,48),('Heel',.002,-.0565,.0480,.0465,32)):
        a,f2,l2=outline(nn,fr,bk,wf,wb,.62 if nme=='Heel' else .74); m=(fr+bk)/2; tz=soletop(f2)-.012
        tooth=np.where((np.arange(nn)//2)%2==0,1.0,.93)
        P=[];
        for q,zf,tt in((1.0,1.,0),(1.012,.62,0),(1.02,.34,0),(1.02,.30,1),(1.015,.05,1),(.985,0,1)):
            k=np.where(tt,tooth,1)*q; P.append(footmap(s,m+(f2-m)*k,l2*k,tz*zf))
        grid(nme+nm,'Outfit','sole',np.stack(P,1),closed=True,flip=s>0,cap0=True,cap1=True,W=W)
    # strap + heart buckle
    t=np.linspace(rad(-14),rad(194),17); hh=np.linspace(-1,1,5); bmp=np.array([0,1,1.1,1,0])*.0016
    C=[]
    for h,b in zip(hh,bmp):
        rr=1+b/.04; C.append(footmap(s,.002+.0430*np.sin(t)*rr,.0405*np.cos(t)*rr,.1200+.0150*np.sin(t)+h*.0078))
    grid('Strap'+nm,'Outfit','strap',np.stack(C,1),flip=s<0,W=W)
    b=rad(24); o=footmap(s,.002+.0455*np.sin(b),.0432*np.cos(b),np.array(.1255)); nrm=footmap(s,.0475*np.sin(b)*2,.0405*np.cos(b)*2,np.array(0.))-footmap(s,.0,.0,np.array(0.))
    brooch('Buckle'+nm,Frame(o,nrm),.023,13,'heart_black',W,pk='pearl_gold')
def weld_grid(name,mat,key,R,flip,W):
    """closed in u and v"""
    p=grid(name,mat,key,R,closed=True,flip=flip,W=W); nu,nv=R.shape[:2]; 
    m={}
    for i in range(nu): m[p.gidx[i,nv-1]]=p.gidx[i,0]
    p.F=[[m.get(i,i) for i in f] for f in p.F]; keep=np.setdiff1d(np.arange(len(p.V)),list(m)); r=-np.ones(len(p.V),int); r[keep]=np.arange(len(keep))
    p.V=p.V[keep]; p.F=[[int(r[i]) for i in f] for f in p.F]; p.gidx=None; return p

# ---------------------------------------------------------------- bows and brooches
def brooch(name,fr,size,pearls,stone,W,pk='pearl',depth=.30):
    n=16; h=heart_even(n)*size*.80; P=[]
    for q,d in((1.0,.02),(.96,-.10),(.80,-.20),(.45,-.27)): P.append(np.stack([h[:,0]*q,np.full(n,d*size),h[:,1]*q],-1))
    P=np.stack(P,1); p=grid(name+'Stone','Outfit',stone,fr(P),closed=True,flip=True,add=False,W=W)
    c=len(p.V); p.V=np.vstack([p.V,fr([[0,-.29*size,0]])]); top=p.gidx[:,-1]
    for i in range(0,n,2): p.F.append([c,top[(i+2)%n],top[(i+1)%n],top[i]]);p.UV.append([(0,0)]*4)
    uvp=lambda v:(float(.5+.95*v[0]/(size*.8)),float(.52+.95*v[2]/(size*.8)))
    loc=np.vstack([P.reshape(-1,3),[[0,0,0]]]); p.UV=[[uvp(loc[i]) for i in f] for f in p.F]; p.grid=None; p.size=(size*.8,size*.8); PARTS.append(p)
    hp=heart_even(pearls)*size; r=size*.80/pearls*1.72; B=[]
    for x,z in hp: B.append(sphere([x,-.08*size,z],r,6,4))
    V=np.concatenate([fr(b[0]) for b in B]); F=[];UV=[];o=0
    for b in B: F+=[[i+o for i in f] for f in b[1]];UV+=b[2];o+=len(b[0])
    rawpart(name+'Pearls','Outfit',pk,V,F,UV,W,size=(r*2,r*2))
def bow(name,fr,lw,lh,tl,tw,ta,heartsize=None,pearls=14,stone='heart_black',W=None,res=1,droop=8,tailW=None,tailsurf=None,back=False,tails=True,depth=.34,cut=.35):
    nl,nh={0:(9,5),1:(13,7),2:(19,11)}[res]
    for s in(1,-1):
        t=np.linspace(0,1,nl); h=np.linspace(-1,1,nh)
        x=lw*np.sin(np.pi*np.clip(t,0,1))**.62*1.0; x=np.where(t<.5,lw*(np.sin(np.pi*t))**.75,lw*.97*(np.sin(np.pi*t))**.75)
        y=-lw*depth*(np.sin(np.pi*t*1.0)**1.0)*np.cos(np.pi*t)*.9-.004*np.cos(np.pi*t)
        H=lh*(.26+.74*sm(0,.85,x/lw)); X,Hh=np.meshgrid(x,h,indexing='ij'); Y=np.broadcast_to(y[:,None],X.shape).copy()
        cr=np.cos(Hh*np.pi*1.5)*(1-X/lw)*lw*.050*np.where(t<.5,1,-1)[:,None]; Y+=cr
        X=X*(1-.13*Hh**2*(X/lw)**2)*(1+.03*Hh); Z=H[:,None]*Hh+.05*lw*np.sin(X/lw*np.pi)*0
        d=rad(droop); Xr=X*np.cos(d)+Z*np.sin(d); Zr=-X*np.sin(d)+Z*np.cos(d)
        P=np.stack([s*Xr,Y,Zr],-1); 
        grid(f'{name}Loop{side(s)}','Outfit','ribbon',fr(P),flip=s>0,W=W)
        if tails:
            nt,nw=(6,4) if res==0 else (9,5); t=np.linspace(0,1,nt); q=np.linspace(-1,1,nw); a=rad(ta)
            T,Q=np.meshgrid(t,q,indexing='ij'); wd=tw*(.42+.58*T**.6); L=tl*(T+cut*T*(.5*Q*1.0+.0))*1.0
            L=tl*T*(1+cut*.35*Q)
            X=np.sin(a)*L+np.cos(a)*Q*wd; Z=-np.cos(a)*L+np.sin(a)*Q*wd; Y=-.0015-.05*tl*np.sin(T*np.pi*1.3)+.10*tw*np.cos(Q*np.pi)*(1-T*.6)
            P=np.stack([s*X,Y,Z],-1); P=fr(P)
            if tailsurf is not None: P=tailsurf(P,T,Q)
            grid(f'{name}Tail{side(s)}','Outfit','ribbon_tail',P,flip=s<0,W=tailW or W)
    # knot
    kn=.24*lh+.006*(res>0); a=2*np.pi*np.arange(8)/8; zz=np.linspace(-1,1,5)
    P=np.stack([np.stack([np.cos(a)*kn*(.9+.15*z*z),np.sin(a)*kn*.8-.002,np.full(8,z*lh*.42)],-1) for z in zz],1)
    grid(name+'Knot','Outfit','ribbon',fr(P),closed=True,W=W)
    if heartsize:
        o=fr([[0,-kn*.8-.002,0]])[0]; f2=Frame(o); f2.R=fr.R.copy(); brooch(name+'Heart',f2,heartsize,pearls,stone,W)
        if back:
            o=fr([[0,kn*.8,0]])[0]; f3=Frame(o); f3.R=fr.R@np.diag([-1,-1,1]); brooch(name+'HeartBack',f3,heartsize,pearls,stone,W)

# ---------------------------------------------------------------- blouse
_to=np.array([[1.020,.0890,.0690,.0680],[1.030,.0940,.0740,.0720],[1.042,.1060,.0850,.0790],[1.065,.1100,.0890,.0810],[1.10,.1085,.0880,.0815],[1.14,.1080,.0850,.0815],
 [1.175,.1110,.0770,.0790],[1.200,.1140,.0670,.0730],[1.212,.1040,.0560,.0650],[1.222,.0820,.0480,.0560],[1.232,.0600,.0430,.0500],[1.243,.0470,.0395,.0465]])
_tw=np.linspace(0,1,len(_to)); _tc=curve(_tw,_to); _zz=np.linspace(0,1,400); _zv=_tc(_zz)[:,0]
def z2w(z): return np.interp(z,_zv,_zz)
def torso(th,w,off=0):
    def base(th,w):
        z,sx,fy,by=np.moveaxis(_tc(w),-1,0); c,s=np.cos(th),np.sin(th)
        return np.stack([sx*np.sign(s)*abs(s)**.92,np.where(c>0,-fy*abs(c)**.9,by*abs(c)**.9),np.broadcast_to(z,np.broadcast(th,w).shape)],-1)
    th,w=np.broadcast_arrays(np.asarray(th,float),np.asarray(w,float)); P=base(th,w)
    if np.any(np.asarray(off)!=0):
        e=1e-3; n=np.cross(base(th+e,w)-base(th-e,w),base(th,np.clip(w+e,0,1))-base(th,np.clip(w-e,0,1))); P=P+unit(n)*np.asarray(off)[...,None]
    return P
def blouse():
    n=40; th=2*np.pi*(np.arange(n)+.5)/n; w=np.r_[np.linspace(0,1,17)]
    pl=.0016*np.cos(th*20)[:,None]*np.exp(-((_tc(w)[:,0]-1.047)/.016)**2)[None]
    grid('Blouse','Outfit','torso',torso(th[:,None],w[None],pl+1e-9),closed=True,W=w_torso)
    # front placket
    x=np.linspace(-.0095,.0095,5); z=np.linspace(1.034,1.222,12); P=[]
    for xi in x:
        r=_tc(z2w(z)); th_=np.arcsin(np.clip(abs(xi)/r[:,1],0,1)**(1/.92))*np.sign(xi); P.append(torso(th_,z2w(z),np.full(len(z),.0022 if abs(xi)<.009 else .0004)))
    grid('Placket','Outfit','placket',np.stack(P,0),W=w_torso)
    # sleeves
    for s in(1,-1):
        d=armdir(s); L=UP+FO; t=np.r_[-.052,-.040,-.018,.0,.022,.05,.085,.12,.155,.18,.205,.23,.255,.285,.315,.342,.365,.382,.392,.398]
        R=curve([-.052,-.04,0,.03,.08,.16,.205,.26,.31,.345,.37,.39,.398],[.012,.026,.0420,.0465,.0460,.0435,.0445,.0505,.0570,.0565,.0480,.0325,.0290])(t)
        n=24; a=2*np.pi*(np.arange(n)+.5)/n; up=np.array([s*np.sin(ARM),0,np.cos(ARM)]); fw=np.array([0,-1.,0])
        def tub(t,R,a,wob=0,sag=None):
            C=SH*[s,1,1]+t[:,None]*d; sag=0 if sag is None else sag
            rr=R[None]+wob; return C[None]+(np.cos(a)[:,None]*rr)[...,None]*fw*.96+(np.sin(a)[:,None]*rr)[...,None]*up-(np.asarray(sag)[None,:,None] if np.ndim(sag) else 0)*np.array([0,0,1.])
        wob=.0022*np.cos(a*12)[:,None]*(np.exp(-((t-.383)/.022)**2)+.6*np.exp(-((t-.03)/.02)**2))[None]+.0016*np.sin(a*3)[:,None]*sm(.05,.3,t)[None]
        sag=.008*np.exp(-((t-.33)/.05)**2)+.026*sm(.035,-.052,t)
        grid('Sleeve'+side(s),'Outfit','sleeve',tub(t,R,a,wob,sag),closed=True,cap0=True,flip=s>0,W=lambda V,s=s:w_arm(V,s))
        t2=np.r_[.397,.401,.408,.4135,.417]; grid('Cuff'+side(s),'Outfit','cuff',tub(t2,np.r_[.0290,.0305,.0308,.0305,.0288],a),closed=True,flip=s>0,W=lambda V,s=s:w_arm(V,s))
        n=64; a=2*np.pi*(np.arange(n)+.5)/n; vv=np.linspace(0,1,5); t3=.415+.031*vv; amp=.0050*vv**.8
        ww=np.sin(a*16)[:,None]*amp[None]+np.sin(a*5+1)[:,None]*.0010*vv[None]
        P=tub(t3,.0286+.0165*vv**.85,a,ww); P=P+(ww*.35)[...,None]*d; grid('CuffFrill'+side(s),'Outfit','frill',P,closed=True,flip=s>0,vs=1-vv,W=lambda V,s=s:w_arm(V,s))
    # collar: two pointed halves with a lace edge
    cu=np.array([0,.10,.22,.38,.55,.75,1.]); oz=curve(cu,[1.148,1.156,1.173,1.194,1.200,1.186,1.172]); ot=curve(cu,[30,42,58,80,102,135,179.6])
    for s in(1,-1):
        u=np.linspace(0,1,21); vv=np.linspace(0,1,7); U,Vv=np.meshgrid(u,vv,indexing='ij')
        t0=np.interp(u,[0,1],[9,179.6]); w0=z2w(1.243); w1=z2w(oz(u)); th=rad(t0[:,None]+(ot(u)-t0)[:,None]*Vv**.9); w=w0+(w1[:,None]-w0)*Vv
        off=.0045+.0030*np.sin(np.pi*Vv)**.6+.0035*Vv; off[:,0]=.0035
        P=torso(th,w,off); 
        stand=torso(rad(t0),np.full(21,1.),np.full(21,.0005)); 
        roll=torso(rad(t0),np.full(21,1.),np.full(21,.0022))+[0,0,.0085]; P=np.concatenate([stand[:,None],roll[:,None],P],1); P[...,0]*=s
        grid('Collar'+side(s),'Outfit','collar',P,flip=s>0,W=w_torso)
        # lace: along the front edge then the outer edge
        nL=96; q=np.linspace(0,1,nL); 
        e1=q*1.0; inner=[]; 
        for k,vo in enumerate(np.linspace(0,1,4)):
            uu=e1; th_=rad(ot(uu)); wv=z2w(oz(uu)); off_=.0085+.0010*np.sin(uu*2*np.pi*24+k)*vo; B=torso(th_,wv,off_)
            dv=np.stack([torso(rad(np.interp(uu,[0,1],[3,179.6])+(ot(uu)-np.interp(uu,[0,1],[3,179.6]))*1.02),z2w(oz(uu))-0.0,off_),],0)[0]
            n_=torso(th_,wv,off_+.01)-B; tn=unit(np.gradient(B,axis=0)); out=np.cross(tn,unit(n_)); 
            wd=.0102*vo*(1+.16*abs(np.sin(uu*np.pi*24))*(vo>.9)); rf=.0014*np.sin(uu*2*np.pi*24)*vo; inner.append(B+out*(wd-.002)[:,None]*1.0+unit(n_)*rf[:,None])
        P=np.stack(inner,1); P[...,0]*=s; grid('Lace'+side(s),'Outfit','lace',P,flip=s>0,us=q,W=w_torso)
    # suspenders over the shoulder
    for s in(1,-1):
        zs=np.r_[1.026,1.05,1.08,1.11,1.14,1.165,1.185,1.202,1.214]; xs=curve([1.026,1.10,1.17,1.214],[.066,.082,.095,.1005])(zs)
        C=[]
        for zi,xi in zip(zs,xs): r=_tc(z2w(zi)); C.append((np.arcsin(min(1,xi/r[1])**(1/.92)) if xi<r[1] else np.pi/2,z2w(zi)))
        F_=np.array([torso(np.array(t),np.array(w),np.array(.0075)) for t,w in C]); Bk=F_.copy()
        for i,(zi,xi) in enumerate(zip(zs,np.interp(zs,[1.026,1.214],[.058,.0985]))): r=_tc(z2w(zi)); Bk[i]=torso(np.pi-np.arcsin(min(1,xi/r[1])**(1/.92)),np.array(z2w(zi)),np.array(.0075))
        topp=np.array([[.1005,-.022,1.2215],[.1010,.004,1.2262],[.1005,.030,1.2215]]); C=np.vstack([F_,topp,Bk[::-1]])
        tt=np.r_[0,np.cumsum(np.linalg.norm(np.diff(C,axis=0),axis=1))]; from scipy.ndimage import gaussian_filter1d
        C=curve(tt,C)(np.linspace(0,tt[-1],30)); C=np.vstack([C[:1],gaussian_filter1d(C,1.0,axis=0)[1:-1],C[-1:]])
        T=unit(np.gradient(C,axis=0)); ax=np.array([1,0,0.]); cen=np.array([.045,0,1.12]); out=unit(np.where(abs(C-cen)>0,C-cen,1)*[.55,1,.0]+np.stack([np.zeros(30),np.zeros(30),sm(1.19,1.225,C[:,2])*.12],1)); 
        N=unit(out-(out*T).sum(1,keepdims=True)*T); B=np.cross(T,N); P=[]
        for q,o in((-1,-.0035),(-.96,.0),(-.5,.0008),(0,.0010),(.5,.0008),(.96,0),(1,-.0035)): P.append(C+B*q*.0118+N*o)
        P=np.stack(P,0); P[...,0]*=s; grid('Suspender'+side(s),'Outfit','strapcloth',P,flip=s<0,W=w_torso)
    # chest bow
    o=torso(np.array(0.),np.array(z2w(1.205)),np.array(.012)); bow('ChestBow',Frame(o+[0,-.004,0],(0,-1,.10)),.068,.0265,.094,.0175,23,heartsize=.034,pearls=16,stone='heart_silver',W=lambda V:{'Chest':np.ones(len(V))},droop=10,cut=.9,
        tailsurf=lambda P,T,Q:np.stack([P[...,0],np.minimum(P[...,1],torso(np.arctan2(P[...,0],.09),z2w(P[...,2]),np.full(P.shape[:2],.0065))[...,1]),P[...,2]],-1))

# ---------------------------------------------------------------- skirt
_sk=curve([1.034,1.0,.977,.95,.91,.845,.76,.69,.655,.62],[[.0965,.0745],[.0985,.0765],[.1035,.0830],[.120,.101],[.153,.134],[.203,.183],[.271,.248],[.316,.292],[.334,.310],[.346,.322]])
def fold(th,z): 
    k=sm(.95,.66,z); return k*(.0165*np.cos(th*12+np.pi+.35*np.sin(th*12+np.pi))+.0055*np.cos(th*7+.6)+.0060*np.cos(th*24+.9))
def skirt_s(th,z,off=0):
    r=_sk(z); c,s=np.cos(th),np.sin(th); R=fold(th,z)+off
    return np.stack([(r[...,0]+R)*s,-(r[...,1]+R)*c+.004*sm(.97,.7,z),np.broadcast_to(z,np.broadcast(th,z).shape)+0.],-1)
BOWS=[0,52,128,180,232,308]
def hem(deg):
    d=np.asarray(deg)%360; h=.690+0*d
    for b in BOWS: x=abs((d-b+180)%360-180); h=h+.080*np.exp(-(x/11.)**1.35)
    return h
def skirt():
    n=36; th=2*np.pi*(np.arange(n)+.5)/n; z=np.r_[1.035,1.0365,1.034,1.02,1.0,.985,.975,.974]; r=_sk(np.clip(z,.977,1.034)); g=np.r_[-.004,-.001,.0015,.0018,.0018,.0018,.0015,-.002]
    P=np.stack([np.stack([(r[:,0]+g)*np.sin(t),-(r[:,1]+g)*np.cos(t),z],-1) for t in th],0); grid('Waistband','Outfit','waist',P[:,::-1],closed=True,W=w_torso)
    # plaid layer with turned hem
    n=108; th=2*np.pi*(np.arange(n)+.5)/n; z=np.r_[.978,.955,.925,.89,.85,.81,.77,.73,.695,.668,.655]
    P=skirt_s(th[:,None],z[None],0.); h2=skirt_s(th[:,None],np.r_[.6545,.670][None],np.r_[-.0035,-.0050][None]); P=np.concatenate([P,h2],1)
    vs=np.r_[1-(.978-z)/(.978-.655)*.97,.015,.0]
    grid('PlaidSkirt','Outfit','plaid',P[:,::-1],closed=True,us=np.arange(n+1)/n,vs=vs[::-1],W=w_skirt)
    # black panels
    pn=[('Front',-1,360),('SideLeft',0,0),('Back',1,180),('SideRight',2,0)]
    def panel(name,e0,e1,nc,tex):
        """e0,e1: (angle at waist, angle at hem) in degrees"""
        q=np.linspace(0,1,nc); vv=np.r_[0,.05,.13,.24,.36,.48,.60,.72,.84,.93,1.]; P=[]
        for qi in q:
            ah=e0[1]+(e1[1]-e0[1])*qi; at=e0[0]+(e1[0]-e0[0])*qi; zh=hem(ah); zz=.9785+(zh-.9785)*vv; an=at+(ah-at)*sm(0,1,vv)**.75*1.0
            edge=min(qi,1-qi)*nc; o=np.where(edge<.5,.0030,.0068)+.0035*vv; col=skirt_s(rad(an),zz,o)
            tuck=skirt_s(rad(ah),np.r_[zh+.0005,zh+.014],np.r_[.0062,.0040]); P.append(np.vstack([col,tuck]))
        P=np.stack(P,0); grid('Panel'+name,'Outfit',tex,P[:,::-1],us=q,vs=np.r_[1-vv*.96,.02,0][::-1],W=w_skirt)
    panel('Front',(-22,-27),(22,27),31,'panel'); panel('Back',(158,153),(202,207),31,'panel')
    panel('Left',(35,37),(145,143),57,'panel_side'); panel('Right',(215,217),(325,323),57,'panel_side')
    # petticoat frill and lining
    n=192; th=2*np.pi*(np.arange(n)+.5)/n; vv=np.r_[0,.18,.42,.7,1.]; z=.700+(.607-.700)*vv
    P=skirt_s(th[:,None],z[None],-.0175+.0085*vv[None]+np.sin(th*36)[:,None]*.0095*vv[None]**.8)
    P[...,2]+=np.sin(th*36+.8)[:,None]*.0022*vv[None]; grid('Petticoat','Outfit','petticoat',P[:,::-1],closed=True,us=np.arange(n+1)/n,vs=vv,W=w_skirt)
    n=48; th=2*np.pi*(np.arange(n)+.5)/n; z=np.r_[.972,.93,.87,.80,.74,.698]; P=skirt_s(th[:,None],z[None],-.012-.006*sm(.97,.7,z)[None]); grid('Lining','Outfit','lining',P[:,::-1],closed=True,us=np.arange(n+1)/n,W=w_skirt)
    # modest shorts (extrapolated)
    for s in(1,-1):
        z=np.r_[.700,.703,.72,.76,.80,.85,.90,.935]; a,P=ring(z,20,.007); a,P2=ring(z,20,.011); P[:,2:5]=P2[:,2:5]; P[...,0]=np.maximum(P[...,0],.0015); P[...,0]*=s
        grid('Shorts'+side(s),'Outfit','lining',P,closed=True,flip=s<0,cap1=True,W=lambda V,s=s:w_leg(V,s))
    # hem bows
    for i,b in enumerate(BOWS):
        zc=hem(b)-.004; o=skirt_s(np.array(rad(b)),np.array(zc),.0165); e=1e-2; n_=unit(np.cross(skirt_s(np.array(rad(b)+e),np.array(zc))-skirt_s(np.array(rad(b)-e),np.array(zc)),skirt_s(np.array(rad(b)),np.array(zc+e))-skirt_s(np.array(rad(b)),np.array(zc-e))))
        w=w_skirt(o[None],np.array([b])); w={k:float(v[0]) for k,v in w.items() if v[0]>1e-4}
        surf=lambda P,T,Q:lay(P,.0135)
        bow(f'HemBow{i}',Frame(o,n_),.054,.0235,.070,.0150,31,heartsize=.0245,pearls=14,stone='heart_silver' if b==308 else 'heart_black',W=lambda V,w=w:{k:np.full(len(V),x) for k,x in w.items()},tailW=w_skirt,tailsurf=surf,res=0,droop=6,cut=.7)
    # waist bows, front and back
    for nme,sg,tl,lw,tw_,ta_ in(('WaistBow',-1,.120,.090,.026,25),('BackBow',1,.170,.088,.037,21)):
        o=np.array([0,sg*(.0765+.010),.988 if sg<0 else .985]); 
        bow(nme,Frame(o,(0,sg,.12)),lw,.036,tl,tw_,ta_,heartsize=.045 if sg<0 else None,pearls=18,W=lambda V:{'Hips':np.ones(len(V))},tailW=w_skirt,tailsurf=lambda P,T,Q:lay(P,.0145,keep=True),droop=9,cut=.55)
def lay(P,off,keep=False):
    """press ribbon tails onto the outside of the skirt"""
    th=np.arctan2(P[...,0],-P[...,1]); z=np.clip(P[...,2],.60,1.03)
    if keep: th=np.arcsin(np.clip(P[...,0]/(_sk(z)[...,0]+off),-.98,.98)); th=np.where(P[...,1]>0,np.pi-th,th)
    S=skirt_s(th,z,off)
    if keep: return S
    # flatten: carry the ribbon's own wave as a small extra offset
    r0=np.hypot(S[...,0],S[...,1]); r1=np.hypot(P[...,0],P[...,1]); k=np.maximum(r1,r0) if keep else np.maximum(np.minimum(r1,r0+.006),r0)
    k=np.where(keep,np.minimum(k,r0+.010),k); return np.stack([np.sin(th)*k,-np.cos(th)*k,P[...,2]],-1)

# ---------------------------------------------------------------- hair
HC=np.array([0,.010,1.472]); HR=np.array([.1500,.1450,.1530])
def on_cap(D,off=0): 
    D=unit(D); r=1/np.sqrt(((D/HR)**2).sum(-1,keepdims=True)); return HC+D*(r+np.asarray(off)[...,None] if np.ndim(off) else D*0+r+off)
def cap_path(sv,t,s):
    """strand direction: sv 0 front..1 nape; t 0 at the parting..1 at the lower edge"""
    ph=rad(np.interp(sv,[0,.12,.3,.55,.8,1],[27,42,72,112,150,176])); D0=np.stack([0*ph+.012,-np.cos(ph),np.sin(ph)],-1)
    E=curve([0,.12,.3,.5,.75,1],[[.86,-.44,-.50],[.93,-.26,-.56],[.93,.05,-.62],[.80,.42,-.66],[.46,.74,-.70],[.03,.80,-.72]])(sv); E=unit(E)
    M=unit(curve([0,.12,.3,.5,.75,1],[[.70,-.62,.36],[.82,-.42,.42],[.92,.0,.40],[.78,.52,.30],[.45,.86,.12],[.03,.98,-.02]])(sv))
    a=(1-t)**2;b=2*t*(1-t);c=t*t; D=unit(a[...,None]*unit(D0)+b[...,None]*M*1.0+c[...,None]*E); D=D*[s,1,1]; return D
def lock(name,C,ref,w,th,beta=None,W=None,key='hair_lock',n=8,pw=.9):
    P=tube(C,ref,w,th,n,pw); L=len(C)
    grid(name,'Hair',key,P,closed=True,cap0=True,cap1=True,vs=np.linspace(1,0,L),W=W or (lambda V:w_hair(V,beta)))
def hair():
    for s in(1,-1):
        sv=np.linspace(0,1,25); t=np.linspace(0,1,15); S,T=np.meshgrid(sv,t,indexing='ij'); D=cap_path(S,T,s)
        off=.0022*np.cos(S*2*np.pi*9+T*3)*np.sin(np.pi*T)**.7-.007*np.exp(-(T/.05)**2)+.004*np.sin(np.pi*T); off=off-.013*np.exp(-(S/.035)**2)*np.sin(np.pi*np.clip(T,.0,1))**.5
        P=on_cap(D,off); grid('HairCap'+side(s),'Hair','hair_cap',P,flip=s>0,us=sv,vs=1-t,W=rigid('Head'))
        # curtain fringe: broad swept sections that leave the parting, clear the brow and flick outward
        for i,(s0,wd,ln,fl) in enumerate(((.015,.020,1.02,.010),(.06,.022,1.10,.018),(.115,.024,1.18,.024),(.18,.026,1.22,.026),(.26,.028,1.18,.022),(.36,.028,1.12,.018))):
            t=np.linspace(.035,1.0,18); d=cap_path(np.full(18,s0),t,s); C=on_cap(d,.0045+.0060*np.sin(np.pi*t)); 
            tail=np.linspace(0,1,9)[1:]; e=C[-1]; dr=unit(C[-1]-C[-2]); L=.062*ln
            ext=e+np.stack([s*(dr[0]*s*.3*tail+(.62*tail**1.5)*1.0),dr[1]*.4*tail+.55*tail**1.3,-.85*tail+.50*tail**2.4],-1)*L
            C=np.vstack([C,ext]); m=len(C); q=np.linspace(0,1,m); ref=unit(C-HC); w=wd*np.sin(np.pi*np.clip(q*.86+.10,0,1))**.7*(1-sm(.72,1.02,q)*.93); w=np.maximum(w,.0012)
            lock(f'Fringe{side(s)}{i}',C,ref,w,w*.36+.0006,W=rigid('Head'),key='hair_lock')
        # curtain bangs: cross the temple in front of the face, then flick out over the ear
        CB=[[(.008,.012,1.553),(.052,.016,1.530),(.089,.018,1.482),(.108,.020,1.430),(.130,.032,1.396),(.160,.052,1.382),(.192,.070,1.362),(.204,.082,1.328)],
            [(.010,.018,1.572),(.062,.022,1.549),(.104,.026,1.495),(.124,.032,1.438),(.150,.047,1.405),(.180,.066,1.394),(.209,.084,1.360),(.212,.095,1.312)],
            [(.012,.022,1.592),(.066,.026,1.574),(.114,.030,1.518),(.139,.036,1.455),(.162,.052,1.420),(.190,.074,1.404),(.217,.092,1.358),(.209,.104,1.300)],
            [(.006,.009,1.538),(.037,.011,1.521),(.068,.012,1.482),(.090,.013,1.438),(.108,.016,1.410),(.126,.024,1.396),(.144,.034,1.392),(.156,.042,1.402)]]
        for i,(pts,w0) in enumerate(zip(CB,(.0175,.0205,.0210,.0095))):
            Q=[]
            for x,o,z in pts:
                xf=min(x,.092); yb=float(np.ravel(surf_y(np.array([xf]),np.array([min(z,1.56)])))[0]); yb+= max(0,x-.092)*.85+max(0,z-1.56)*.55; Q.append((s*x,yb-o+max(0,x-.12)*.9,z))
            q=np.linspace(0,1,20); C=curve(np.linspace(0,1,len(Q)),Q,'c')(q); w=np.maximum(w0*np.sin(np.pi*np.clip(q*.80+.16,0,1))**.8*np.sqrt(np.clip(1-sm(.60,1.03,q)*.985,0,1)),.0009)
            lock(f'Bang{side(s)}{i}',C,unit(C-HC),w,w*.34+.0005,W=rigid('Head'))
        for i,pts in enumerate((((.020,1.522),(.036,1.490),(.043,1.455),(.053,1.425),(.071,1.404)),((.026,1.523),(.050,1.495),(.062,1.462),(.069,1.432),(.086,1.408)))):
            q=np.linspace(0,1,14); XZ=curve(np.linspace(0,1,5),pts,'c')(q); Y=surf_y(XZ[:,0],XZ[:,1])-.0035-.004*np.sin(np.pi*q)
            C=np.stack([s*XZ[:,0],Y,XZ[:,1]],-1); w=(.0021-.0005*i)*np.sin(np.pi*(q*.9+.08))**.6+.0003; lock(f'Wisp{side(s)}{i}',C,unit(C-HC),w,w*.6,W=rigid('Head'),key='hair_wisp',n=6)
    X=curve([.86,.95,1.0,1.1,1.2,1.3,1.38,1.46,1.55,1.60],[.215,.232,.240,.238,.228,.205,.182,.158,.120,.084]); 
    Yc=curve([.86,1.0,1.1,1.2,1.3,1.38,1.46,1.55,1.60],[.082,.090,.100,.095,.054,.025,.012,.010,.010]); Yr=curve([.86,1.0,1.1,1.2,1.3,1.38,1.46,1.55,1.60],[.096,.088,.078,.078,.100,.122,.136,.119,.082])
    def strand(name,b,z0,z1,rad_,turn,amp,ph,w,thk,n=8,m=30,key='hair_lock',wav=1.0):
        q=np.linspace(0,1,m); z=z0+(z1-z0)*q; br=rad(b); r=.87+(rad_-.87)*sm(0,.27,q)
        ax=np.stack([np.sin(br)*X(z)*r,Yc(z)+np.cos(br)*Yr(z)*r,z],-1); out=unit(np.stack([np.sin(br)*np.ones(m),np.cos(br)*np.ones(m)+.15,0*z],-1)); lat=np.cross(out,[0,0,1.])
        A=amp*sm(.10,.55,q)*(1+.25*q); fz=2*np.pi*turn*(q**1.08)+ph
        C=ax+lat*(A*np.sin(fz))[:,None]+out*(A*.62*np.cos(fz))[:,None]+[0,0,1]*(A*.28*np.sin(2*fz))[:,None]
        # the last centimetres curl up
        cu=sm(.66,1.05,q); C+=lat*(np.sign(np.cos(fz[-1]))*cu*.022)[:,None]+[0,0,1]*(cu**2*.020)[:,None]
        ww=w*(.50+.50*sm(0,.30,q))*np.sqrt(np.clip(1-sm(.50,1.03,q)*.985,0,1)); ww=np.maximum(ww,.0010)
        # face the wave: thickness direction leans with the curl
        ref=unit(out+lat*(.45*np.cos(fz))[:,None]); lock(name,C,ref,ww,ww*thk,beta=b,n=n,key=key)
    bs=np.linspace(-101,101,25)
    for i,b in enumerate(bs):
        e=abs(b)/90; strand(f'Curl{i:02d}',b,1.590-.090*e**1.6,.905+.075*e**1.6+rng.uniform(-.018,.018),1.03+.02*(i%2),2.95+rng.uniform(-.12,.12),.0285+rng.uniform(-.003,.004),(1.9*(1 if b>=0 else -1)+b*.010+(i%3)*.30+rng.uniform(-.22,.22)+(1-sm(45,85,abs(b)))*((i%2)*.9+b*.022+rng.uniform(-.5,.5))),.0275,.55,m=38)
    for i,b in enumerate(np.linspace(-96,96,15)):
        e=abs(b)/90; strand(f'Under{i:02d}',b,1.47,.925+.075*e**1.6+rng.uniform(-.02,.02),.88,2.6+rng.uniform(-.2,.2),.022,1.2*(1 if b>=0 else -1)+b*.010+rng.uniform(-.3,.3),.0400,.40,m=20,n=6,key='hair_under')
    for i,b in enumerate((-101,-94,-82,-62,-35,-12,20,44,68,84,95,101)):
        e=abs(b)/90; strand(f'Loose{i:02d}',b,1.44,.955+.06*e+rng.uniform(-.03,.04),1.10,3.4+rng.uniform(-.4,.4),.026,rng.uniform(0,6.28),.0105,.6,n=6,m=30)
    # backing sheet closes gaps between curls
    b=rad(np.linspace(-88,88,25)); z=np.linspace(0,1,14); B,Z=np.meshgrid(b,z,indexing='ij'); Z=1.50-Z*(.455-.035*np.cos(B*2)*0+.03*np.sin(B*11)); r=.74+.02*np.cos(B*14+Z*20)
    P=np.stack([np.sin(B)*X(Z)*r,Yc(Z)+np.cos(B)*Yr(Z)*r,Z],-1); grid('HairBack','Hair','hair_under_sheet',P[:,::-1],flip=False,W=lambda V:w_hair(V,np.degrees(np.arctan2(V[:,0]/.2,np.maximum(V[:,1]-.03,.001)/.1))))
    # hair bow sits on the crown; brooch on both faces because both views show it
    o=np.array([0,.040,1.640]); fr=Frame(o,(0,-1,.10)); H=rigid('Head')
    bow('HairBow',fr,.186,.050,.1,.03,20,heartsize=.043,pearls=18,W=H,tails=False,droop=7,back=True,depth=.30,res=2)
    for s in(1,-1):
        for j,(a,L,w,cut) in enumerate(((17,.215,.034,.5),(52,.165,.027,-.5))):
            t=np.linspace(0,1,10);q=np.linspace(-1,1,5);T,Q=np.meshgrid(t,q,indexing='ij'); an=rad(a); wd=w*(.40+.60*T**.6); l=L*T*(1+cut*.22*Q)
            Xx=np.sin(an)*l+np.cos(an)*Q*wd; Zz=1.630-np.cos(an)*l*.985+np.sin(an)*Q*wd; Dd=np.stack([Xx,np.sqrt(np.clip(.0215-Xx**2*.55,.0004,1)),Zz-1.472],-1)
            Yy=HC[1]+HR[1]*np.sqrt(np.clip(1-(Xx/(HR[0]*1.28))**2-(np.clip(Zz-1.472,0,1)/(HR[2]*1.02))**2,.02,1))+.030-.012*j+.004*np.cos(Q*np.pi)
            Yy=Yy*(sm(0,.22,T))+(.046)*(1-sm(0,.22,T)); P=np.stack([s*Xx,Yy,Zz],-1)
            nb=side(s)+'BowTail'; grid(f'HairBowTail{side(s)}{j}','Outfit','ribbon_tail',P,flip=s>0,W=lambda V,nb=nb:norm({'Head':1-sm(1.60,1.50,V[:,2]),nb:sm(1.60,1.50,V[:,2])}))
    # earrings
    for s in(1,-1):
        o=np.array([s*.1190,-.0185,1.3375]); b=rigid(side(s)+'Earring'); B=[sphere(o+[0,-.002,0],.0032),sphere(o+[0,-.002,-.0365],.0066,8,6)]
        pass
        V=np.concatenate([x[0] for x in B]); F=[];UV=[];k0=0
        for x in B: F+=[[a+k0 for a in f] for f in x[1]];UV+=x[2];k0+=len(x[0])
        rawpart('EarPearls'+side(s),'Outfit','pearl',V,F,UV,W=b,size=(.012,.012))
        aa=2*np.pi*np.arange(6)/6; grid('EarWire'+side(s),'Outfit','pearl_gold',np.stack([np.stack([o[0]+.0009*np.cos(aa),o[1]-.002+.0009*np.sin(aa),np.full(6,o[2]+k)],-1) for k in(-.031,-.017,-.002)],1),closed=True,W=b)
        bow('EarBow'+side(s),Frame(o+[0,-.004,-.0155]),.0135,.0078,.01,.004,20,W=b,res=0,tails=False)
        for p in PARTS[-3:]: p.key='pearlbow'
def build():
    PARTS.clear(); head(); lids(); ears(); hands(); legs(); blouse(); skirt(); hair(); return PARTS
if __name__=='__main__':
    ps=build(); print(len(ps),sum(len(p.F) for p in ps)); 
    for p in ps:
        if not np.isfinite(p.V).all(): print('NaN',p.name)
    from collections import Counter; c=Counter()
    for p in ps: c[p.mat]+=len(p.F)
    print(c)
