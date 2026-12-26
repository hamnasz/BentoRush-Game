"""Skinning (max 4 influences) and armature. The skeleton itself is in cast.py."""
import numpy as np,model
from core import *
from cast import skeleton
def weights(p,V=None):
    V=p.V if V is None else V; W=p.W(V) if callable(p.W) else p.W; n=list(W); A=np.stack([np.broadcast_to(W[k],len(V)) for k in n],1).astype(float)
    if A.shape[1]>4: th=np.sort(A,1)[:,-4][:,None]; A=np.where(A>=th,A,0)
    A[A<.004]=0; A/=A.sum(1,keepdims=True); return n,A
def armature(B):
    import bpy
    from mathutils import Vector
    ad=bpy.data.armatures.new('CrewRig'); ob=bpy.data.objects.new('Armature',ad); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; bpy.ops.object.mode_set(mode='EDIT')
    for n,(p,h,t) in B.items():
        e=ad.edit_bones.new(n); e.head=Vector(h);e.tail=Vector(t); 
        if p: e.parent=ad.edit_bones[p]
        lr=n.startswith(('Left','Right'))
        if any(k in n for k in('Arm','Hand','Little','Ring','Middle','Index','Thumb')): e.align_roll(Vector((0,-1,0)))
        elif any(k in n for k in('Leg','Foot','Toes')): e.align_roll(Vector((0,-1,0)) if 'Leg' in n else Vector((0,0,1)))
        else: e.align_roll(Vector((0,-1,0)))
        if n=='Root': e.use_deform=False
    bpy.ops.object.mode_set(mode='OBJECT'); return ob
