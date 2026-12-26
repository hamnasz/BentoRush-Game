import bpy,numpy as np,pickle,sys
from mathutils.bvhtree import BVHTree; from mathutils import Vector
OUT=__import__('os').path.abspath('build/work')+'/'; bpy.ops.wm.open_mainfile(filepath=OUT+'char.blend'); rg=pickle.load(open(OUT+'ranges.pkl','rb')); arm=bpy.data.objects['Armature']
G=dict(hand=('Hand','CuffFrill'),sleeve=('Sleeve','Cuff'),skirt=('Panel','PlaidSkirt'),petti=('Petticoat',),leg=('Leg','Sock'),hair=('Curl','Under','Loose'),shoeL=('ShoeLeft','MidsoleLeft','PlatformLeft','HeelLeft'),shoeR=('ShoeRight','MidsoleRight','PlatformRight','HeelRight'),torso=('Blouse','Suspender'))
sel={g:{} for g in G}; polys={}
for mat in('Skin','Hair','Outfit'):
    me=bpy.data.objects['Sakura_'+mat].data; lab=np.empty(len(me.vertices),object)
    for n,(m,a,b) in rg.items():
        if m==mat: lab[a:b]=n
    F=[list(p.vertices) for p in me.polygons]
    for g,pre in G.items():
        f=[q for q in F if lab[q[0]].startswith(pre) and not(g=='sleeve' and lab[q[0]].startswith('CuffFrill')) and not(g=='leg' and 'Bow' in lab[q[0]])]
        if f: sel[g][mat]=f
def groups():
    dg=bpy.context.evaluated_depsgraph_get(); V={}
    for mat in('Skin','Hair','Outfit'):
        ob=bpy.data.objects['Sakura_'+mat].evaluated_get(dg); me=ob.to_mesh(); v=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',v); V[mat]=v.reshape(-1,3).copy(); ob.to_mesh_clear()
    o={}
    for g,d in sel.items():
        vs=[];fs=[];k=0
        for mat,f in d.items(): vs.append(V[mat]);fs+=[[i+k for i in q] for q in f];k+=len(V[mat])
        o[g]=(np.concatenate(vs),fs,BVHTree.FromPolygons([Vector(x) for x in np.concatenate(vs)],fs))
    return o
def depth(o,a,b,cap=.03):
    """how far verts of a poke past the crossed surface b (max, metres), among faces that intersect"""
    pr=o[a][2].overlap(o[b][2]); 
    if not pr: return 0,0.
    vs={i for p,_ in pr for i in o[a][1][p]}; d=0
    for i in vs:
        r=o[b][2].find_nearest(Vector(o[a][0][i]),cap)
        if r[0] is not None: d=max(d,r[3])
    return len({p for p,_ in pr}),d
PAIR=[('hand','skirt'),('sleeve','skirt'),('leg','skirt'),('leg','petti'),('hair','sleeve'),('hair','torso'),('hair','skirt'),('shoeL','shoeR')]
if __name__=='__main__':
    arm.animation_data.action=None
    for pb in arm.pose.bones: pb.matrix_basis.identity()
    bpy.context.view_layer.update(); o=groups(); print('REST',{f'{a}/{b}':depth(o,a,b) for a,b in PAIR})
    for act in ('Idle','Walk','Run','Jump','BasicAttack'):
        A=bpy.data.actions[act]; arm.animation_data.action=A
        if not arm.animation_data.action_slot: arm.animation_data.action_slot=A.slots[0]
        W={}; low=9
        for f in range(0,int(A.frame_end)+1,16 if act=='Idle' else 1):
            bpy.context.scene.frame_set(f); o=groups()
            for a,b in PAIR:
                n,d=depth(o,a,b); k=f'{a}/{b}'
                if n and (k not in W or n>W[k][0]): W[k]=(n,round(d,4),f)
            z=np.concatenate([o['shoeL'][0][np.unique(np.concatenate(o['shoeL'][1]))],o['shoeR'][0][np.unique(np.concatenate(o['shoeR'][1]))]])[:,2].min(); low=min(low,z)
        print(act,'lowest sole %.4f'%low,W)
