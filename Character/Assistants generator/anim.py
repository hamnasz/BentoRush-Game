"""Clips built from a small FK/IK solver in armature axes, plus spring bones for hair, skirt, bow tails and earrings."""
import numpy as np
from core import *
import kit
FPS=30
def rx(a): c,s=np.cos(rad(a)),np.sin(rad(a)); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def ry(a): c,s=np.cos(rad(a)),np.sin(rad(a)); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def rz(a): c,s=np.cos(rad(a)),np.sin(rad(a)); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def ax(v,a):
    v=unit(v);a=rad(a);K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]);return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def between(a,b):
    a,b=unit(a),unit(b);c=np.cross(a,b);d=a@b
    if np.linalg.norm(c)<1e-9: return np.eye(3)
    return ax(c,np.degrees(np.arctan2(np.linalg.norm(c),d)))
FWD=np.array([0,-1.,0])
class Solver:
    def __init__(s,B):
        s.B=B; s.order=list(B); s.h={n:v[1] for n,v in B.items()}; s.t={n:v[2] for n,v in B.items()}; s.p={n:v[0] for n,v in B.items()}
        s.k=(s.h['LeftUpperLeg'][2]-s.h['LeftFoot'][2])/.73; s.do=kit.P.out-26.5; s.thigh=kit.P.thigh
        s.springs=[]; 
        for k in range(8): s.springs.append(dict(ch=[f'Skirt{k}_1',f'Skirt{k}_2'],st=(150,95),dr=.24,wind=.5,r=.048,kind='skirt'))
        for n in('HairRightSide','HairRightBack','HairBack','HairLeftBack','HairLeftSide'): s.springs.append(dict(ch=[f'{n}_{i}' for i in range(1,5)],st=(115,72,50,38),dr=.21,wind=1.,r=.03,kind='hair'))
        for n in('Left','Right'): s.springs.append(dict(ch=[n+'BowTail'],st=(120,),dr=.14,wind=.8,r=.0,kind='bow')); s.springs.append(dict(ch=[n+'Earring'],st=(160,),dr=.06,wind=.25,r=0,kind='ear'))
        for q in s.springs: q['ch']=[n for n in q['ch'] if n in B]
        s.springs=[q for q in s.springs if q['ch']]
        s.sp={n for q in s.springs for n in q['ch']}
    def fk(s,D,loc):
        T={};P={}
        for n in s.order:
            p=s.p[n]
            if p is None: T[n]=D.get(n,np.eye(3));P[n]=s.h[n]+loc.get(n,0)
            else: T[n]=T[p]@D.get(n,np.eye(3)); P[n]=P[p]+T[p]@(s.h[n]-s.h[p]+loc.get(n,0))
        return T,P
    def leg(s,D,loc,n,ankle,Rf,toe=0,knee_out=0):
        """two-bone IK; ankle world position, Rf world foot rotation"""
        T,P=s.fk(D,loc); hip=P[n+'UpperLeg']; Th=T['Hips']; a0,k0,h0=s.h[n+'Foot'],s.h[n+'LowerLeg'],s.h[n+'UpperLeg']; l1,l2=np.linalg.norm(k0-h0),np.linalg.norm(a0-k0)
        v=ankle-hip; d=np.linalg.norm(v); lim=(l1+l2)*.9985; s.over=max(getattr(s,'over',0),d-lim); d=min(d,lim); u=unit(v); sg=1 if n=='Left' else -1
        pole=unit(FWD+np.array([sg*knee_out,0,0])); pole=unit(pole-(pole@u)*u); c=(l1*l1+d*d-l2*l2)/(2*l1*d); k=hip+u*l1*c+pole*l1*np.sqrt(max(0,1-c*c)); an=hip+u*d
        def G(r0,r1,q0,q1):
            z0=unit(r1-r0);z1=unit(q1-q0);x0=unit(np.array([1,0,0])-z0[0]*z0);h=unit(np.cross(pole,u)); h=h if h[0]>0 else -h; x1=unit(h-(h@z1)*z1); return np.stack([z1,x1,np.cross(z1,x1)],1)@np.stack([z0,x0,np.cross(z0,x0)],1).T
        Gu=G(h0,k0,hip,k);Gl=G(k0,a0,k,an); D[n+'UpperLeg']=Th.T@Gu; D[n+'LowerLeg']=Gu.T@Gl; D[n+'Foot']=Gl.T@Rf; D[n+'Toes']=rx(toe)
    # --- controls -------------------------------------------------------------
    def arm(s,D,n,out=28,swing=0,elbow=14,twist=0,wrist=0,turn=0,shrug=0,fist=0,cross=0):
        sg=1 if n=='Left' else -1; out=out+s.do; d=np.array([sg*np.sqrt(.5),0,-np.sqrt(.5)]); D[n+'Shoulder']=ry(-sg*shrug)
        D[n+'UpperArm']=rz(sg*cross)@rx(-swing)@ry(sg*(45-out))@ax(d,-sg*twist); D[n+'LowerArm']=ax(np.cross(d,FWD),elbow)@ax(d,-sg*turn)
        D[n+'Hand']=ax(np.cross(d,FWD),wrist); pn=np.array([-sg*np.sqrt(.5),0,-np.sqrt(.5)]); f=np.cross(d,pn)
        for i,k in enumerate(('Little','Ring','Middle','Index')): D[f'{n}{k}1']=ax(f,4+(3-i)*2+fist*(62-(3-i)*2)); D[f'{n}{k}2']=ax(f,6+fist*78)
        D[n+'Thumb1']=ax(np.cross(unit(d+FWD),pn),6+fist*30)@ax(pn,-0*sg); D[n+'Thumb2']=ax(np.cross(unit(d+FWD),pn),4+fist*45)
    def foot(s,n,yflat,pitch,lift=0,xoff=0):
        """flat sole frame at world y offset; pitch>0 raises the heel around the ball, <0 raises the toe around the heel. never below ground"""
        sg=1 if n=='Left' else -1; A=s.h[n+'Foot']; by=s.h[n+'Toes'][1]; piv=np.array([A[0],by,s.h[n+'Toes'][2]]) if pitch>0 else np.array([A[0],A[1]+.052*min(1,s.k*1.15),0.]); R=rx(pitch) 
        q=piv+R@(A-piv); 
        return q+np.array([sg*xoff,yflat,lift]),R,(-pitch if pitch>0 else 0)
    # --- springs --------------------------------------------------------------
    def simulate(s,frames,loop,wind=0.,sub=6,warm=6):
        """frames: list of (D,loc). returns D dicts completed with spring rotations"""
        N=len(frames); FKs=[s.fk(D,l) for D,l in frames]; Dt=1/FPS/sub
        st=[]
        for sp in s.springs:
            for i,n in enumerate(sp['ch']): st.append(dict(n=n,k=sp['st'][i],dr=sp['dr'],w=sp['wind'],r=sp['r'],kind=sp['kind'],L=np.linalg.norm(s.t[n]-s.h[n]),d0=s.t[n]-s.h[n],x=None,v=np.zeros(3)))
        I_={n:np.eye(3) for n in s.h}
        for q in st:
            q['gap']={}
            if q['kind']=='skirt':
                for n in('Left','Right'):
                    x=s.t[q['n']];a=s.h[n+'UpperLeg'];b=s.h[n+'LowerLeg'];ab=b-a;c=a+ab*np.clip((x-a)@ab/(ab@ab),0,1);hc=s.h['Hips'];rd=unit(np.array([x[0],x[1]-.004,0.]));q['gap'][n]=max(0,(c-hc)@rd+s.thigh+q['r']-(x-hc)@rd+.004)
        out=[dict(D) for D,_ in frames]; total=(N*warm if loop else N+45); 
        def lerpT(a,b,f):
            from scipy.spatial.transform import Rotation as Ro
            r=Ro.from_matrix(a.T@b).as_rotvec(); return a@Ro.from_rotvec(r*f).as_matrix()
        base=['Hips','Head','Chest','LeftUpperLeg','RightUpperLeg','LeftLowerLeg','RightLowerLeg','LeftUpperArm','RightUpperArm','LeftLowerArm','RightLowerArm','LeftHand','RightHand']
        lenlim=1.
        for F in range(total):
            if loop: i1=F%N;i0=(F-1)%N; rec=F>=N*(warm-1)
            else: i1=max(0,F-45);i0=max(0,F-46); rec=F>=45
            T0,P0=FKs[i0];T1,P1=FKs[i1]
            for u in range(sub):
                f=(u+1)/sub; T={};P={}
                for n in base: T[n]=lerpT(T0[n],T1[n],f) if u<sub-1 else T1[n]; P[n]=P0[n]*(1-f)+P1[n]*f
                for q in st:
                    n=q['n'];p=s.p[n]; Tp,Pp=T[p],P[p]; h=Pp+Tp@(s.h[n]-s.h[p]); tgt=h+Tp@q['d0']
                    if q['x'] is None: q['x']=tgt.copy()
                    acc=q['k']*3.2*(tgt-q['x'])+q['w']*wind*np.array([0,1.,.10])*(1+.12*np.sin(2*np.pi*2*(F*sub+u)/(N*sub)+s.h[n][0]*9))
                    q['v']=(q['v']+acc*Dt)*(1-q['dr']*60*Dt*1.05); x=q['x']+q['v']*Dt
                    # keep within a believable cone, then resolve collisions
                    dv=unit(x-h);d0=unit(tgt-h);a=np.degrees(np.arccos(np.clip(dv@d0,-1,1))); mx=(12,15,18,20)[int(n[-1])-1] if q['kind']=='hair' else (30 if (dv-d0)@(Tp@(q['d0']*[1,1,0]))>0 else 9) if q['kind']=='skirt' else 25
                    if a>mx: x=h+ax(np.cross(d0,dv),mx)@d0*q['L']
                    x=s.collide(q,x,T,P); x=h+unit(x-h)*q['L']
                    q['v']=(x-q['x'])/Dt; q['x']=x; G=between(Tp@q['d0'],x-h)@Tp; T[n]=G;P[n]=h
                    if rec and u==sub-1: out[i1][n]=Tp.T@G
        return out
    def collide(s,q,x,T,P):
        def capsule(x,a,b,r):
            ab=b-a;t=np.clip((x-a)@ab/(ab@ab),0,1);c=a+ab*t;d=x-c;L=np.linalg.norm(d); return x if L>=r or L<1e-6 else c+d/L*r
        if q['kind']=='skirt':
            for n in('Left','Right'):
                a=P[n+'UpperLeg'];b=P[n+'LowerLeg']; ab=b-a;t=np.clip((x-a)@ab/(ab@ab),0,1);c=a+ab*t; hc=P['Hips']; rd=T['Hips']@np.array([s.t[q['n']][0],s.t[q['n']][1]-.004,0.]); rd=unit(rd)
                # keep the cloth outside the thigh along the panel's own outward direction
                need=(c-hc)@rd+s.thigh+q['r']-q['gap'].get(n,0); lat=np.linalg.norm((x-c)-((x-c)@rd)*rd); have=(x-hc)@rd
                if lat<.10 and have<need: x=x+rd*(need-have)*(1-sm(.05,.10,lat))
        elif q['kind']=='hair':
            for n in('Left','Right'):
                c0=s.t[q['n']]; r=min(.098,.96*np.linalg.norm(np.cross(c0-s.h[n+'UpperArm'],unit(s.h[n+'LowerArm']-s.h[n+'UpperArm'])))); x=capsule(x,P[n+'UpperArm'],P[n+'LowerArm'],r); x=capsule(x,P[n+'LowerArm'],P[n+'Hand'],min(r,.09))
            # hair may swing back and out, never through the back or over the shoulders
            c=P['Chest']; Tc=T['Chest']; p0=s.t[q['n']]-s.h['Chest']; d=Tc.T@(x-c); u0=unit(p0*[1,1,0]); k=.93*np.linalg.norm(p0[:2])-d@u0
            if k>0: d=d+u0*k
            d[1]=max(d[1],p0[1]-.012); x=c+Tc@d
        return x

def cyc(t,ph=0): return np.sin(2*np.pi*(t+ph))
def ease(a,b,x): return float(sm(a,b,x))
class Clips:
    def __init__(c,B): c.s=Solver(B)
    def stand(c,D,loc,w=0.):
        for n in('Left','Right'):
            a,R,t=c.s.foot(n,0,0); c.s.leg(D,loc,n,a,R,t,.12)
    def lids(c,D,v,B=None):
        for n in('Left','Right'): D[n+'EyeLid']=rx(-kit.LIDA*v)
    def idle(c):
        N=160; F=[]
        for i in range(N):
            t=i/N; b=cyc(2*t,-.25)*.5+.5; w=cyc(t); D={};loc={}
            loc['Hips']=np.array([.006*w,.002*cyc(t,.1),-.010-.0022*b])*c.s.k; D['Hips']=ry(.9*w)@rz(1.2*w); D['Spine']=ry(-1.0*w)@rx(.6-1.1*b); D['Chest']=rx(1.0-2.6*b)@ry(-.6*w)
            D['Neck']=rx(.2+1.7*b); D['Head']=rx(.6+.9*b+.8*cyc(t,.3))@ry(3.2*cyc(t,.08))@rz(3.0*cyc(t,-.12))
            for n,g in(('Left',1),('Right',-1)): c.s.arm(D,n,out=26.5+1.1*b+.4*g*w,swing=4+1.0*b,elbow=17+1.8*b,shrug=-1+4.2*b,wrist=5+1.5*b,turn=8)
            c.stand(D,loc); f=i; bl=0
            for k in(38,112,119): bl=max(bl,{0:.55,1:1,2:1,3:.6,4:.25}.get(f-k,0))
            c.lids(D,bl); F.append((D,loc))
        return F,True,0.
    def gait(c,N,v,stance,a1,a2,lift,hip,bob,bobph,lean,run):
        k_=c.s.k; lift*=k_; bob*=k_; hip={a:(b*k_ if a in('sway','z','fwd') else b) for a,b in hip.items()}
        T=N/FPS; travel=v*T*stance; F=[]
        def foot(ph):
            ph=ph%1
            if ph<stance:
                s_=ph/stance; p=-a1*(1-ease(0,.22,s_))+a2*ease(.52,1.05,s_)**1.3; return c0(-travel*c.fr+travel*s_,p,0.)
            s_=(ph-stance)/(1-stance); return ('sw',s_)
        def c0(y,p,l): return (y,p,l)
        ps=a2*ease(.52,1.05,1)**1.3
        for i in range(N):
            t=i/N; D={};loc={}
            loc['Hips']=np.array([hip['sway']*np.cos(2*np.pi*(t-stance/2)),hip.get('fwd',0),hip['z']+bob*np.cos(4*np.pi*(t-bobph))]) # left stance first: weight over the left foot
            yaw=hip['yaw']*np.cos(2*np.pi*t); D['Hips']=rz(-yaw)@ry(hip['roll']*np.cos(2*np.pi*(t-stance/2)))@rx(lean*.35)
            D['Spine']=rz(yaw*.7)@rx(lean*.35)@ry(-hip['roll']*.6*np.cos(2*np.pi*(t-stance/2))); D['Chest']=rz(yaw*.95)@rx(lean*.3); D['Neck']=rx(-lean*.4)@rz(-yaw*.3); D['Head']=rx(-lean*.42+1.2*np.cos(4*np.pi*(t-bobph-.08)))@rz(-yaw*.30)@ry(1.4*np.cos(2*np.pi*t))
            for n,ph in(('Left',t),('Right',t+.5)):
                g=foot(ph)
                if g[0]=='sw':
                    q=g[1]; y0,y1=travel*(1-c.fr),-travel*c.fr; k=1/(1-stance); m0=v*T*(1-stance); m1=m0; h=q; H0=2*h**3-3*h*h+1;H1=h**3-2*h*h+h;H2=-2*h**3+3*h*h;H3=h**3-h*h
                    a0,_,_=c.s.foot(n,y0,ps); a1_,_,_=c.s.foot(n,y1,-a1); y=H0*a0[1]+H1*m0*.9+H2*a1_[1]+H3*m1*.75; z=a0[2]*(1-ease(0,1,q))+a1_[2]*ease(0,1,q)+lift*np.sin(np.pi*q**.80)**1.25
                    pk=ps+(a2*(.55 if not run else .75))*np.sin(np.pi*min(1,q/.55))*(q<.55); p=pk*(1-ease(.22,.80,q))-a1*ease(.45,.97,q); R=rx(p); A=np.array([a0[0],y,z])
                    # sole clearance
                    H=c.s.h[n+'Foot']; low=min((R@(np.array([H[0],yy,0.])-H))[2] for yy in(H[1]+kit.P.shoe.back*-.95,H[1]-kit.P.shoe.front*.95)); A[2]=max(A[2],-low+.004*np.sin(np.pi*q)); toe=-ps*(1-ease(0,.35,q))
                else: A,R,toe=c.s.foot(n,g[0],g[1])
                c.s.leg(D,loc,n,A,R,toe,.10)
            for n,sg,ph in(('Left',1,0),('Right',-1,.5)):
                sw=-np.cos(2*np.pi*(t+ph-.03))
                if run: c.s.arm(D,n,out=30+3*abs(sw),swing=13+25*sw,elbow=82+12*sw,shrug=2,fist=.62,wrist=4,cross=8*max(sw,0),turn=15)
                else: c.s.arm(D,n,out=28.5,swing=5+19*sw,elbow=20+9*sw,shrug=0,wrist=5,turn=8)
            c.lids(D,0); F.append((D,loc))
        return F,True
    def walk(c): c.fr=.5; f=c.gait(28,.80*c.s.k,.60,15,24,.050,dict(sway=.010,yaw=5,roll=-2.0,z=-.017),.011,.30,2.5,False); return (*f,1.0)
    def run(c): c.fr=.44; f=c.gait(18,2.30*c.s.k,.36,8,32,.130,dict(sway=.006,yaw=8,roll=-2.5,z=-.036,fwd=-.01),.024,.43,10,True); return (*f,4.5)
    def pose0(c): F,_,_=c.idle(); return F[0]
    def blend_arm(c,D,n,a,b,k): c.s.arm(D,n,**{q:a.get(q,0)*(1-k)+b.get(q,0)*k for q in set(a)|set(b)})
    IDLE=dict(out=26.5,swing=4,elbow=17,shrug=-1,wrist=5,turn=8,fist=0,cross=0)
    def key(c,keys,t):
        ks=sorted(keys); 
        if t<=ks[0]: return dict(keys[ks[0]])
        for a,b in zip(ks,ks[1:]):
            if t<=b: k=ease(a,b,t); A,B=keys[a],keys[b]; return {q:np.asarray(A.get(q,0))*(1-k)+np.asarray(B.get(q,0))*k for q in set(A)|set(B)}
        return dict(keys[ks[-1]])
    def finish(c,D0,l0,i,N,D,loc):
        """match the idle's first frame exactly at both ends"""
        from scipy.spatial.transform import Rotation as Ro
        e=max(1-ease(0,3,i),ease(N-7,N-1,i))
        if e<=0: return D,loc
        o={}
        for n in set(D)|set(D0): a,b=D.get(n,np.eye(3)),D0.get(n,np.eye(3)); o[n]=a@Ro.from_rotvec(Ro.from_matrix(a.T@b).as_rotvec()*e).as_matrix()
        l={n:np.asarray(loc.get(n,np.zeros(3)))*(1-e)+np.asarray(l0.get(n,np.zeros(3)))*e for n in set(loc)|set(l0)}; return o,l
    def jump(c):
        N=42; tk,ld=11,25; g=9.81; ta=(ld-tk)/FPS; c.apex=g*ta*ta/8; D0,l0=c.pose0(); F=[]; I=c.IDLE
        body={0:dict(z=-.010,y=0,sp=.3,ch=0,hd=.8),6:dict(z=-.135,y=.028,sp=13,ch=8,hd=-12),8:dict(z=-.140,y=.028,sp=14,ch=8,hd=-13),11:dict(z=-.002,y=-.004,sp=-3,ch=-4,hd=-3),17:dict(z=.0,y=0,sp=4,ch=2,hd=4),24:dict(z=-.004,y=0,sp=5,ch=2,hd=5),25:dict(z=-.012,y=.002,sp=5,ch=3,hd=5),29:dict(z=-.118,y=.024,sp=12,ch=7,hd=-9),36:dict(z=-.022,y=.004,sp=1,ch=0,hd=0),41:dict(z=-.010,y=0,sp=.3,ch=0,hd=.8)}
        arms={0:I,3:dict(I,swing=-4,elbow=22,out=38,fist=.15),6:dict(I,swing=-17,elbow=30,out=43,fist=.3),8:dict(I,swing=-18,elbow=30,out=43,fist=.35),12:dict(I,swing=40,elbow=48,out=58,shrug=5,turn=0),17:dict(I,swing=26,elbow=36,out=74,shrug=6,wrist=-8,turn=0),23:dict(I,swing=12,elbow=30,out=62,shrug=3,wrist=-6,turn=0),29:dict(I,swing=16,elbow=34,out=44,fist=.1),41:I}
        for i in range(N):
            b=c.key(body,i); a=c.key(arms,i); D={};loc={}; air=0
            if tk<=i<=ld: t=(i-tk)/FPS; air=g*t*(ta-t)/2
            loc['Hips']=np.array([0,b['y']*c.s.k,b['z']*c.s.k+air]); D['Hips']=rx(b['sp']*.45); D['Spine']=rx(b['sp']*.55);D['Chest']=rx(b['ch']);D['Neck']=rx(b['hd']*.4);D['Head']=rx(b['hd']*.6)
            for n,sg in(('Left',1),('Right',-1)):
                q={k:float(v) for k,v in a.items()}; c.s.arm(D,n,**q)
                if i<=tk: A,R,toe=c.s.foot(n,0,34*ease(8,11,i)); 
                elif i<ld:
                    k=(i-tk)/(ld-tk); tuck=c.s.k*np.sin(np.pi*k)**1.1*(.155 if n=='Left' else .095); p=34*(1-ease(0,.5,k))+16*ease(.0,.5,k); p=p*(1-ease(.80,1.,k))+14*ease(.8,1.,k)
                    A,R,toe=c.s.foot(n,0,p); A=A+[0,c.s.k*(.050 if n=='Left' else .085)*np.sin(np.pi*k),air+tuck]; toe=toe*(1-ease(0,.3,k))
                else: A,R,toe=c.s.foot(n,0,14*(1-ease(25,27.5,i)))
                c.s.leg(D,loc,n,A,R,toe,.14)
            c.lids(D,{26:.6,27:1,28:.6}.get(i,0)); F.append(c.finish(D0,l0,i,N,D,loc))
        return F,False,0.
    def attack(c):
        N=28; D0,l0=c.pose0(); F=[]; I=c.IDLE
        # an open-handed ready stance, right straight punch, contact on frame 10
        body={0:dict(tw=0,z=-.010,y=0,sp=.3,hd=.6),6:dict(tw=-30,z=-.046,y=.020,sp=3,hd=2),7:dict(tw=-32,z=-.048,y=.020,sp=3,hd=2),10:dict(tw=36,z=-.052,y=-.040,sp=9,hd=-3),13:dict(tw=34,z=-.050,y=-.038,sp=9,hd=-3),21:dict(tw=5,z=-.018,y=-.006,sp=2,hd=0),27:dict(tw=0,z=-.010,y=0,sp=.3,hd=.6)}
        R_={0:I,6:dict(out=40,swing=-8,elbow=112,shrug=2,fist=1,turn=0,wrist=0,cross=0),7:dict(out=40,swing=-9,elbow=114,shrug=2,fist=1,turn=0,wrist=0,cross=0),10:dict(out=12,swing=84,elbow=6,shrug=6,fist=1,turn=0,wrist=0,cross=26),13:dict(out=12,swing=82,elbow=9,shrug=6,fist=1,turn=0,wrist=0,cross=25),21:dict(I,swing=22,elbow=52,fist=.3),27:I}
        L_={0:I,6:dict(out=26,swing=38,elbow=96,shrug=2,fist=.9,turn=10,wrist=0,cross=14),7:dict(out=26,swing=38,elbow=96,shrug=2,fist=.9,turn=10,wrist=0,cross=14),10:dict(out=38,swing=-4,elbow=104,shrug=2,fist=1,turn=10,wrist=0,cross=0),13:dict(out=38,swing=-4,elbow=102,shrug=2,fist=1,turn=10,wrist=0,cross=0),21:dict(I,swing=2,elbow=40,fist=.3),27:I}
        for i in range(N):
            b=c.key(body,i);D={};loc={}; tw=float(b['tw']); loc['Hips']=np.array([0,b['y'],b['z']])*c.s.k; D['Hips']=rz(tw*.24)@rx(b['sp']*.3); D['Spine']=rz(tw*.30)@rx(b['sp']*.4); D['Chest']=rz(tw*.46)@rx(b['sp']*.3); D['Neck']=rz(-tw*.42)@rx(b['hd']*.4); D['Head']=rz(-tw*.50)@rx(b['hd']*.6)
            for n,K in(('Right',R_),('Left',L_)): c.s.arm(D,n,**{k:float(v) for k,v in c.key(K,i).items()})
            for n in('Left','Right'):
                p=16*ease(7,10,i)*(1-ease(13,21,i)) if n=='Right' else 0; A,R,toe=c.s.foot(n,0,p); c.s.leg(D,loc,n,A,R,toe,.14)
            c.lids(D,0); F.append(c.finish(D0,l0,i,N,D,loc))
        return F,False,0.
    def all(c):
        o={}
        for name,f in(('Idle',c.idle),('Walk',c.walk),('Run',c.run),('Jump',c.jump),('BasicAttack',c.attack)):
            c.s.over=-9; F,loop,wind=f(); ov=c.s.over
            if not loop: # let one-shots begin and end on the idle's settled secondary pose
                D=c.s.simulate(F,False,wind); base=o['Idle'][0][0]; N=len(F)
                from scipy.spatial.transform import Rotation as Ro
                for i in range(N):
                    e=max(1-ease(0,3,i),ease(N-9,N-1,i))
                    for n in c.s.sp: a=D[i][n]; D[i][n]=a@Ro.from_rotvec(Ro.from_matrix(a.T@base[n]).as_rotvec()*e).as_matrix()
            else: D=c.s.simulate(F,True,wind)
            o[name]=[(D[i],F[i][1]) for i in range(len(F))]; print(name,len(F),'leg over-reach %.4f m'%ov)
        return o
