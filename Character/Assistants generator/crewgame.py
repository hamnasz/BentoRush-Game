"""Desktop-game version of one assistant: light mesh, 512 px textures, clips timed for the cafe. python3 crewgame.py <1-4> <out.bytes> [tris]"""
import sys,struct,io,os,numpy as np,bpy,cv2,core,model,kit
_s=core.sphere
def lowball(c,r,seg=6,rings=4,sq=(1,1,1)): return _s(c,r*1.12,4,2,sq) if r<.0065 else _s(c,r,6,4,sq)
core.sphere=lowball;model.sphere=lowball;kit.sphere=lowball
import cast,assemble,paintc
cast.sphere=lowball
from anim import *
import anim
from kit import P
from scipy.optimize import minimize
from scipy.spatial.transform import Rotation as Ro
CID,DEST=sys.argv[1:3];TRIS=int(sys.argv[3]) if len(sys.argv)>3 else 6400;SC=1.30;paintc.EYES=1.12;kit.LOW=True
drop=lambda p:p.name.startswith(('Lining','ShirtButton','ShoeBuckle','Ring','HairBack0','Pelvis' if False else '~'))
arm,obs,B,st=assemble.build(CID,assemble.OUT+CID+'/tex_low',True,drop);bn=list(B);idx={n:i for i,n in enumerate(bn)};M=np.array([[-1,0,0],[0,0,1],[0,-1,0.]])
share=dict(Skin=.18,Hair=.40,Outfit=.42) if CID!='4' else dict(Skin=.16,Hair=.38,Outfit=.46);V=[];N=[];UV=[];J=[];W=[];MAT=[];T=[]
for mi,mat in enumerate(('Skin','Hair','Outfit')):
    ob=obs[mat];ob.modifiers.clear();md=ob.modifiers.new('d','DECIMATE');md.ratio=min(1,TRIS*share[mat]/st[mat]['tris']);md.use_collapse_triangulate=True;dg=bpy.context.evaluated_depsgraph_get();me=bpy.data.meshes.new_from_object(ob.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg);me.calc_loop_triangles();gn=[g.name for g in ob.vertex_groups];key={};vn=np.array([v.normal for v in me.vertices]);uvl=me.uv_layers[0].data
    for t in me.loop_triangles:
        f=[]
        for l in t.loops:
            vi=me.loops[l].vertex_index;q=uvl[l].uv;k=(vi,round(q[0],4),round(q[1],4))
            if k not in key:
                key[k]=len(V);v=me.vertices[vi];V.append(M@np.array(v.co)*SC);N.append(M@vn[vi]);UV.append((q[0],1-q[1]));MAT.append(mi);g=sorted(((x.weight,idx[gn[x.group]]) for x in v.groups),reverse=True)[:4];s_=sum(a for a,_ in g) or 1;w=[int(round(a/s_*255)) for a,_ in g];w[0]+=255-sum(w);w+=[0]*(4-len(w));J.append([b for _,b in g]+[0]*(4-len(g)));W.append(w)
            f.append(key[k])
        T.append(f)
print('GAME',P.name,'verts',len(V),'tris',len(T))
C=anim.Clips(B);s=C.s;k=s.k;VW,VJ,VR=.80*k*SC,2.9,4.2
def jog():C.fr=.42;f=C.gait(14,VJ/SC,.335,4,30,.120,dict(sway=.006,yaw=8,roll=-2.5,z=-.052,fwd=-.01),.022,.43,8,True);return (*f,4.)
def runf():C.fr=.42;f=C.gait(12,VR/SC,.290,3,34,.165,dict(sway=.005,yaw=11,roll=-3,z=-.066,fwd=-.015),.030,.43,14,True);return (*f,6.)
clips={}
for n,f in(('Idle',C.idle),('Walk',C.walk),('Jog',jog),('Run',runf),('Jump',C.jump)):
    s.over=-9;F,loop,wind=f();ov=s.over;D=s.simulate(F,loop,wind);clips[n]=(loop,[(D[i],F[i][1].get('Hips',np.zeros(3))) for i in range(len(F))]);print('GAME',n,len(F),'over-reach %.4f'%ov)
def fit(tR,tL,lean=0,curl=.12,palm=None,warm=None,pw=2.2):
    D={'Spine':rx(lean*.6),'Chest':rx(lean*.4)};pr=[]
    for n,sg,t in(('Left',1,tL),('Right',-1,tR)):
        def pose(p):E=dict(D);s.arm(E,n,out=p[0],swing=p[1],elbow=p[2],twist=p[3],cross=p[4],turn=p[5],wrist=p[6],fist=curl);return E
        def cost(p):
            T_,P_=s.fk(pose(p),{});h=P_[n+'Hand']+T_[n+'Hand']@(np.array([sg*.707,0,-.707])*.055);c=((h-t)**2).sum()*4000
            if palm is not None:c+=(1-T_[n+'Hand']@np.array([-sg*.707,0,-.707])@unit(np.array(palm)))*pw
            el=P_[n+'LowerArm'];c+=max(0,P.SH[0]+.035-sg*el[0])**2*3000;return c+1e-5*((np.array(p)-[28,20,60,0,0,0,0])**2).sum()
        best=min((minimize(cost,x0,method='Powell',bounds=[(5,105),(-60,170),(0,140),(-80,80),(-30,45),(-85,85),(-35,45)],options=dict(maxiter=50)) for x0 in([warm[n]] if warm and n in warm else [[28,20,60,0,0,0,0],[35,60,40,40,10,40,0],[40,30,90,-40,10,-40,0]])),key=lambda r:r.fun);pr.append(best.fun)
        if warm is not None:warm[n]=list(best.x)
        D.update({a:b for a,b in pose(best.x).items() if a.startswith(n)})
    print('GAME fit',[round(x,2) for x in pr]);return D
A=lambda x,y,z:np.array([x,-y,z]);H=P.SH[2];x0=P.SH[0]
carry=fit(A(-.13,.335,H-.235),A(.13,.335,H-.235),lean=-3,palm=(0,0,1));reach=fit(A(-.10,.375,H-.13),A(.10,.375,H-.13),lean=8,palm=(0,-.3,-1));up_=fit(A(-x0-.20,.06,H+.30),A(x0+.20,.06,H+.30),lean=-4,palm=(0,-1,0));wipe=[];wm={}
for i in range(-12,12):
    a=2*np.pi*i/12;q=fit(A(-.07+.08*np.cos(a),.365+.05*np.sin(a),H-.27),A(.19,.29,H-.24),lean=17,palm=(0,0,-1),warm=wm,pw=.35)
    if i>=0:wipe.append(q)
z=np.zeros(3);clips['Carry']=(False,[(carry,z)]);clips['Reach']=(False,[(reach,z)]);clips['ArmsUp']=(False,[(up_,z)]);clips['Wipe']=(True,[(w,z) for w in wipe])
b=io.BytesIO();w=b.write;w(b'CREW');w(struct.pack('<8f',VW,VJ,VR,VW*28/30,VJ*14/30,VR*12/30,.53,(H-.235)*SC+.005));w(struct.pack('<i',len(bn)))
for n in bn:
    p,h,t=B[n];w(struct.pack('<h',-1 if p is None else idx[p]));w((M@h*SC).astype('<f4').tobytes());nb=n.encode();w(bytes([len(nb)])+nb)
w(struct.pack('<ii',len(V),len(T)))
for a,d in((V,'<f4'),(N,'<f4'),(UV,'<f4'),(MAT,'u1'),(J,'u1'),(W,'u1'),(T,'<u2')):w(np.array(a).astype(d).tobytes())
w(struct.pack('<i',len(clips)))
for n,(loop,fr) in clips.items():
    nb=n.encode();w(bytes([len(nb)])+nb+bytes([loop]));w(struct.pack('<i',len(fr)))
    for D,l in fr:w((M@np.asarray(l)*SC).astype('<f4').tobytes());q=np.array([Ro.from_matrix(M@D.get(x,np.eye(3))@M.T).as_quat() for x in bn]);q[q[:,3]<0]*=-1;w(np.round(q*32767).astype('<i2').tobytes())
EX={'1':(.84,.74),'2':(.90,.92),'3':(.84,.72),'4':(.92,.95)}[CID]
for m in('Skin','Hair','Outfit'):
    i=cv2.resize(cv2.imread(assemble.OUT+CID+f'/tex_low/T_{m}_Albedo.png'),(512,512),interpolation=cv2.INTER_AREA);lo=dict(Skin=(18,22,34),Hair=(4,8,14),Outfit=(7,5,6))[m];e_=dict(Skin=.96,Hair=EX[0],Outfit=EX[1])[m];i=cv2.GaussianBlur(i,(0,0),2.2) if m=='Hair' else i;i=(np.array(lo)*(1-i/255.)+255*(i/255.)**e_).clip(0,255).round().astype(np.uint8);e=cv2.imencode('.png',i)[1].tobytes();w(struct.pack('<i',len(e))+e)
open(DEST,'wb').write(b.getvalue());print('GAME bytes',len(b.getvalue()))
