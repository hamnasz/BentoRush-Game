"""Desktop-game version: light mesh, small textures, clips made for the cafe's speeds. Writes HeroGirl.bytes"""
import sys,struct,io,os; import numpy as np, bpy, cv2
import core, model
_s=core.sphere
def lowball(c,r,seg=6,rings=4,sq=(1,1,1)): return _s(c,r*1.12,4,2,sq) if r<.005 else _s(c,r,6,4,sq)
core.sphere=lowball; model.sphere=lowball
import assemble, rig, anim
from anim import *
from scipy.optimize import minimize
from scipy.spatial.transform import Rotation as Ro
SC=1.30; OUT=__import__('os').path.abspath('build/work')+'/'; DEST=sys.argv[1]; TRIS=int(sys.argv[2]) if len(sys.argv)>2 else 8500
_mk=model.build
def build():
    p=_mk(); q=[x for x in p if not x.name.startswith(('Lining','Shorts','Wisp','Loose')) and not x.name.endswith('HeartBackPearls0')]; p[:]=q; return p
model.build=build
# ---- mesh. UV layout must match the baked atlases, so take UVs from the full build by part name
import pickle,textures
textures.EYE_SCALE=1.17
core.PARTS.clear()
arm,obs,B,st=assemble.build(tex=OUT+'tex_low',paint=True,out=None)
bn=[n for n in B]; idx={n:i for i,n in enumerate(bn)}
M=np.array([[-1,0,0],[0,0,1],[0,-1,0.]])
tot=sum(s['tris'] for s in st.values()); share=dict(Skin=.17,Hair=.38,Outfit=.45); V=[];N=[];UV=[];J=[];W=[];MAT=[];T=[];o=0
for mi,mat in enumerate(('Skin','Hair','Outfit')):
    ob=obs[mat]; ob.modifiers.clear(); md=ob.modifiers.new('d','DECIMATE'); md.ratio=min(1,TRIS*share[mat]/st[mat]['tris']); md.use_collapse_triangulate=True
    dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(ob.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); me.calc_loop_triangles()
    gn=[g.name for g in ob.vertex_groups]; key={}
    vn=np.array([v.normal for v in me.vertices]); uvl=me.uv_layers[0].data
    for t in me.loop_triangles:
        f=[]
        for l in t.loops:
            vi=me.loops[l].vertex_index; q=uvl[l].uv; k=(vi,round(q[0],4),round(q[1],4))
            if k not in key:
                key[k]=len(V); v=me.vertices[vi]; V.append(M@np.array(v.co)*SC); N.append(M@vn[vi]); UV.append((q[0],1-q[1])); MAT.append(mi)
                g=sorted(((x.weight,idx[gn[x.group]]) for x in v.groups),reverse=True)[:4]; s=sum(a for a,_ in g) or 1; w=[int(round(a/s*255)) for a,_ in g]; w[0]+=255-sum(w); w+=[0]*(4-len(w)); J.append([b for _,b in g]+[0]*(4-len(g))); W.append(w)
            f.append(key[k])
        T.append(f)
print('verts',len(V),'tris',len(T))
# ---- clips
C=anim.Clips(B); s=C.s
def jog(): C.fr=.42; f=C.gait(15,3.7/SC,.335,4,30,.120,dict(sway=.006,yaw=8,roll=-2.5,z=-.052,fwd=-.01),.022,.43,9,True); return (*f,5.)
def runf(): C.fr=.42; f=C.gait(13,5.1/SC,.285,3,34,.165,dict(sway=.005,yaw=11,roll=-3,z=-.060,fwd=-.015),.030,.43,15,True); return (*f,7.)
clips={}; idle=None
for n,f in(('Idle',C.idle),('Walk',C.walk),('Jog',jog),('Run',runf),('Jump',C.jump)):
    s.over=-9; F,loop,wind=f(); ov=s.over; D=s.simulate(F,loop,wind); 
    if n=='Idle': idle=D[0]
    clips[n]=(loop,[(D[i],F[i][1].get('Hips',np.zeros(3))) for i in range(len(F))]); print(n,len(F),'over-reach %.4f'%ov)
# ---- upper-body poses found by fitting the hands to a target (metres, armature axes, unscaled)
def fit(tR,tL,lean=0,curl=.12,palm=None,warm=None,pw=2.2):
    D={'Spine':rx(lean*.6),'Chest':rx(lean*.4)}; pr=[]
    for n,sg,t in(('Left',1,tL),('Right',-1,tR)):
        def pose(p):
            E=dict(D); s.arm(E,n,out=p[0],swing=p[1],elbow=p[2],twist=p[3],cross=p[4],turn=p[5],wrist=p[6],fist=curl); return E
        def cost(p):
            T,P=s.fk(pose(p),{}); h=P[n+'Hand']+T[n+'Hand']@(np.array([sg*.707,0,-.707])*.055); c=((h-t)**2).sum()*4000
            if palm is not None: pn=T[n+'Hand']@np.array([-sg*.707,0,-.707]); c+=(1-pn@unit(np.array(palm)))*pw
            el=P[n+'LowerArm']; c+=max(0,.155-sg*el[0])**2*3000; return c+1e-5*((np.array(p)-[28,20,60,0,0,0,0])**2).sum()
        best=min((minimize(cost,x0,method='Powell',bounds=[(5,95),(-60,170),(0,140),(-80,80),(-30,45),(-85,85),(-35,45)],options=dict(maxiter=60)) for x0 in([warm[n]] if warm and n in warm else [[28,20,60,0,0,0,0],[35,60,40,40,10,40,0],[40,30,90,-40,10,-40,0]])),key=lambda r:r.fun); pr.append(best.fun)
        if warm is not None: warm[n]=list(best.x)
        D.update({k:v for k,v in pose(best.x).items() if k.startswith(n)})
    print('  fit cost',[round(x,3) for x in pr]); return D
A=lambda x,y,z:np.array([x,-y,z])
print('Carry'); carry=fit(A(-.125,.355,.905),A(.125,.355,.905),lean=-3,palm=(0,0,1))
print('Reach'); reach=fit(A(-.100,.415,1.02),A(.100,.415,1.02),lean=8,palm=(0,-.3,-1))
print('Up'); up_=fit(A(-.30,.06,1.545),A(.30,.06,1.545),lean=-4,palm=(0,-1,0))
wipe=[]; wm={}
for i in range(-12,12):
    a=2*np.pi*i/12; wipe.append(fit(A(-.07+.085*np.cos(a),.385+.055*np.sin(a),.900),A(.20,.30,.935),lean=17,palm=(0,0,-1),warm=wm,pw=.35)) if i>=0 else fit(A(-.07+.085*np.cos(a),.385+.055*np.sin(a),.900),A(.20,.30,.935),lean=17,palm=(0,0,-1),warm=wm,pw=.35)
z=np.zeros(3); clips['Carry']=(False,[(carry,z)]);clips['Reach']=(False,[(reach,z)]);clips['ArmsUp']=(False,[(up_,z)]);clips['Wipe']=(True,[(w,z) for w in wipe])
# ---- write
b=io.BytesIO(); w=b.write; w(b'HERO'); w(struct.pack('<i',len(bn)))
for n in bn:
    p,h,t=B[n]; w(struct.pack('<h',-1 if p is None else idx[p])); w((M@h*SC).astype('<f4').tobytes()); nb=n.encode(); w(bytes([len(nb)])+nb)
w(struct.pack('<ii',len(V),len(T))); 
for a,d in((V,'<f4'),(N,'<f4'),(UV,'<f4'),(MAT,'u1'),(J,'u1'),(W,'u1'),(T,'<u2')): w(np.array(a).astype(d).tobytes())
w(struct.pack('<i',len(clips)))
for n,(loop,fr) in clips.items():
    nb=n.encode(); w(bytes([len(nb)])+nb+bytes([loop])); w(struct.pack('<i',len(fr)))
    for D,l in fr:
        w((M@np.asarray(l)*SC).astype('<f4').tobytes()); q=np.array([Ro.from_matrix(M@D.get(k,np.eye(3))@M.T).as_quat() for k in bn]); q[q[:,3]<0]*=-1; w(np.round(q*32767).astype('<i2').tobytes())
for m in('Skin','Hair','Outfit'):
    i=cv2.imread(OUT+f'tex_low/T_{m}_Albedo.png'); i=cv2.resize(i,(512,512),interpolation=cv2.INTER_AREA); i=(np.array(dict(Skin=(18,22,34),Hair=(4,8,14),Outfit=(7,5,6))[m])*(1-i/255.)+255*(i/255.)**dict(Skin=.96,Hair=.84,Outfit=.72)[m]).clip(0,255).round().astype(np.uint8); e=cv2.imencode('.png',i)[1].tobytes(); w(struct.pack('<i',len(e))+e)
os.makedirs(os.path.dirname(DEST),exist_ok=True); open(DEST,'wb').write(b.getvalue()); print('bytes',len(b.getvalue()))
