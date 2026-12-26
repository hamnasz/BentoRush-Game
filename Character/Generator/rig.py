"""Skeleton, skinning (max 4 influences) and Blender armature."""
import numpy as np, model
from core import *
from model import SH,UP,FO,armdir,LEGX,footmap,skirt_s,HS,side,CH_N,CH_X,HZ
def skeleton():
    B={} # name: (parent, head, tail)
    def b(n,p,h,t): B[n]=(p,np.asarray(h,float),np.asarray(t,float))
    b('Root',None,(0,0,0),(0,0,.12)); b('Hips','Root',(0,.004,.915),(0,.004,1.0)); b('Spine','Hips',(0,.004,1.0),(0,.004,1.09)); b('Chest','Spine',(0,.004,1.09),(0,.004,1.235)); b('Neck','Chest',(0,.004,1.235),(0,.004,1.285)); b('Head','Neck',(0,.004,1.285),(0,.004,1.60))
    for s in(1,-1):
        n=side(s); m=np.array([s,1,1]); d=armdir(s); S=SH*m; E=S+d*UP; Wr=S+d*(UP+FO); org=S+d*(UP+FO+.006)
        b(n+'Shoulder','Chest',(s*.025,.004,1.200),S); b(n+'UpperArm',n+'Shoulder',S,E); b(n+'LowerArm',n+'UpperArm',E,Wr); b(n+'Hand',n+'LowerArm',Wr,Wr+d*.05)
        fw=np.array([0,-1,0.]);dors=np.array([s*np.sin(model.ARM),0,np.cos(model.ARM)])
        for i,f in enumerate(('Little','Ring','Middle','Index')):
            o=org+(d*.041+fw*(-.0195+.00975*(i+.5)))*HS; b(f'{n}{f}1',n+'Hand',o,o+d*.017*HS); b(f'{n}{f}2',f'{n}{f}1',o+d*.017*HS,o+d*.032*HS)
        t0=org+(d*.016+fw*.018)*HS; t1=org+(d*.026+fw*.033)*HS; b(n+'Thumb1',n+'Hand',t0,t1); b(n+'Thumb2',n+'Thumb1',t1,t1+(d*.014+fw*.009)*HS)
        K=(s*LEGX,-.002,.49);A=(s*LEGX,.017,.165); ball=footmap(s,np.array(.062),np.array(0.),np.array(.045)); tip=footmap(s,np.array(.112),np.array(0.),np.array(.045))
        b(n+'UpperLeg','Hips',(s*LEGX,.004,.895),K); b(n+'LowerLeg',n+'UpperLeg',K,A); b(n+'Foot',n+'LowerLeg',A,ball); b(n+'Toes',n+'Foot',ball,tip)
    for k in range(8):
        P=[skirt_s(np.array(rad(45*k)),np.array(z)) for z in(.965,.80,.625)]; b(f'Skirt{k}_1','Hips',P[0],P[1]); b(f'Skirt{k}_2',f'Skirt{k}_1',P[1],P[2])
    Xc=curve([.86,1.0,1.1,1.2,1.3,1.38],[.215,.240,.238,.228,.205,.182]);Yc=curve([.86,1.0,1.1,1.2,1.3,1.38],[.082,.090,.100,.095,.054,.025]);Yr=curve([.86,1.0,1.1,1.2,1.3,1.38],[.096,.088,.078,.078,.100,.120])
    for n,be in zip(CH_N,CH_X):
        P=[(np.sin(rad(be))*Xc(z),Yc(z)+np.cos(rad(be))*Yr(z),z) for z in HZ]+[None]
        for k in range(4):
            h=P[k]; t=P[k+1] if k<3 else (P[3][0],P[3][1],P[3][2]) 
            if k==3: h=P[3]; t=(h[0]*.96,h[1],.90)
            b(f'{n}_{k+1}','Head' if k==0 else f'{n}_{k}',h,t)
    import core
    for s in(1,-1):
        n=side(s); b(n+'BowTail','Head',(s*.05,.150,1.565),(s*.075,.175,1.42)); pv=core.LID[s][0]; b(n+'EyeLid','Head',pv,pv+np.array([0,0,-.03])); o=np.array([s*.1190,-.0185,1.3375]); b(n+'Earring','Head',o,o-[0,0,.035])
    return B
def weights(p,V=None):
    V=p.V if V is None else V; W=p.W(V) if callable(p.W) else p.W; n=list(W); A=np.stack([np.broadcast_to(W[k],len(V)) for k in n],1).astype(float)
    if A.shape[1]>4: th=np.sort(A,1)[:,-4][:,None]; A=np.where(A>=th,A,0)
    A[A<.004]=0; A/=A.sum(1,keepdims=True); return n,A
def armature(B):
    import bpy
    from mathutils import Vector
    ad=bpy.data.armatures.new('SakuraRig'); ob=bpy.data.objects.new('Armature',ad); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; bpy.ops.object.mode_set(mode='EDIT')
    for n,(p,h,t) in B.items():
        e=ad.edit_bones.new(n); e.head=Vector(h);e.tail=Vector(t); 
        if p: e.parent=ad.edit_bones[p]
        lr=n.startswith(('Left','Right'))
        if any(k in n for k in('Arm','Hand','Little','Ring','Middle','Index','Thumb')): e.align_roll(Vector((0,-1,0)))
        elif any(k in n for k in('Leg','Foot','Toes')): e.align_roll(Vector((0,-1,0)) if 'Leg' in n else Vector((0,0,1)))
        else: e.align_roll(Vector((0,-1,0)))
        if n=='Root': e.use_deform=False
    bpy.ops.object.mode_set(mode='OBJECT'); return ob
