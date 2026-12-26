import bpy,sys,json,struct,numpy as np
from scipy.spatial import cKDTree
D='/home/claude/work/crew/dist/'
S=[('Idle',40),('Walk',5),('Run',4),('Jump',17),('BasicAttack',10)]
def pts(nm):
    dg=bpy.context.evaluated_depsgraph_get();V=[]
    for o in bpy.data.objects:
        if o.type=='MESH' and nm in o.name:
            e=o.evaluated_get(dg);m=e.to_mesh();v=np.empty(len(m.vertices)*3);m.vertices.foreach_get('co',v);M=np.array(e.matrix_world);V.append(v.reshape(-1,3)@M[:3,:3].T+M[:3,3]);e.to_mesh_clear()
    return np.concatenate(V)
for nm in(sys.argv[1:] or('BlackSuitBoy','CableKnitBoy','AstralPrince','PastelLolitaGirl')):
    b=open(D+f'{nm}/{nm}.glb','rb').read();n,=struct.unpack_from('<I',b,12);j=json.loads(b[20:20+n]);bn=b[28+n:]
    def acc(i):a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];t={5126:'<f4',5121:'u1',5123:'<u2',5125:'<u4'}[a['componentType']];c=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)[a['type']];return np.frombuffer(bn,t,a['count']*c,v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,c)
    ws=[];tr=0
    for m in j['meshes']:
        if nm not in m['name']:continue
        for p in m['primitives']:w=acc(p['attributes']['WEIGHTS_0']);ws+= [w.sum(1).min(),w.sum(1).max()];tr+=len(acc(p['indices']))//3
    print('CHECK',nm,'tris',tr,'weights',round(float(min(ws)),4),round(float(max(ws)),4),'clips',[a['name'] for a in j['animations']],'joints',len(j['skins'][0]['joints']),'images',len(j['images']))
    P={}
    for ext in('blend','glb','fbx'):
        if ext=='blend':bpy.ops.wm.open_mainfile(filepath=D+f'{nm}/source/{nm}.blend')
        else:
            bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.scene.render.fps=30
            (bpy.ops.import_scene.gltf if ext=='glb' else bpy.ops.import_scene.fbx)(filepath=D+f'{nm}/{nm}.{ext}')
        arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];arm.animation_data_create()
        for t in list(arm.animation_data.nla_tracks):arm.animation_data.nla_tracks.remove(t)
        for a,f in S:
            A=[x for x in bpy.data.actions if a in x.name.replace('|','.').split('.') or x.name==a or x.name.endswith('|'+a)][0];arm.animation_data.action=A;arm.animation_data.action_slot=A.slots[0];off=0 if ext!='fbx' else int(round(A.frame_range[0]));bpy.context.scene.frame_set(f+off);q=pts(nm)
            if ext=='blend':P[a]=q
            else:d=cKDTree(P[a]).query(q)[0];r=(P[a]);print('  CHECK',ext,a,'max %.2f mm'%(d.max()*1000),'floor %.1f mm'%(q[:,2].min()*1000))
