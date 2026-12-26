import bpy,numpy as np,sys
from scipy.spatial import cKDTree
D=__import__('os').path.abspath('build/SakuraGothicGirl')+'/'; OUT=__import__('os').path.abspath('build/work')+'/'
S=[('Idle',40),('Idle',120),('Walk',5),('Run',4),('Jump',17),('BasicAttack',10)]
def pts():
    dg=bpy.context.evaluated_depsgraph_get(); V=[]
    for o in bpy.data.objects:
        if o.type=='MESH' and 'Sakura' in o.name:
            e=o.evaluated_get(dg);m=e.to_mesh();v=np.empty(len(m.vertices)*3);m.vertices.foreach_get('co',v);M=np.array(e.matrix_world);V.append(v.reshape(-1,3)@M[:3,:3].T+M[:3,3]);e.to_mesh_clear()
    return np.concatenate(V)
def setact(arm,A):
    arm.animation_data_create(); arm.animation_data.action=A
    if A.slots: arm.animation_data.action_slot=[s for s in A.slots][0]
def find(n):
    c=[a for a in bpy.data.actions if a.name==n or a.name.split('|')[-1]==n or n in a.name.split('|')]; return c[0]
def run(tag,ref=None):
    arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; r={}; sc=bpy.context.scene
    print(tag,'fps',sc.render.fps,'actions',sorted((a.name,round(a.frame_range[0],2),round(a.frame_range[1],2)) for a in bpy.data.actions),'bones',len(arm.data.bones),'scale',tuple(round(x,4) for x in arm.matrix_world.to_scale()))
    q=[len(p.vertices) for o in bpy.data.objects if o.type=='MESH' and 'Sakura' in o.name for p in o.data.polygons]; print('  faces',len(q),'quads',sum(x==4 for x in q),'images',len([i for i in bpy.data.images if i.size[0]]))
    if arm.animation_data:
        for t in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t)
    for n,f in S:
        A=find(n); setact(arm,A); off=A.frame_range[0] if tag!='src' else 0; sc.frame_set(0); sc.frame_set(int(f+off)); r[n,f]=pts()
        if ref:
            d=cKDTree(ref[n,f]).query(r[n,f])[0]; print('  %s frame %d: height %.3f m, max deviation from source %.5f m'%(n,f,np.ptp(r[n,f][:,2]),d.max()))
    return r
bpy.ops.wm.open_mainfile(filepath=OUT+'char.blend'); ref=run('src')
# foot slide in the source clips
arm=bpy.data.objects['Armature']
for n,v,N in(('Walk',.80,28),('Run',2.30,18)):
    setact(arm,find(n)); X=[]
    for f in range(N): bpy.context.scene.frame_set(f); X.append([np.array(arm.pose.bones[b].head) for b in('LeftToes','RightToes')])
    X=np.array(X); st=.60 if n=='Walk' else .36; k=[f for f in range(N) if .10<(f/N)/st<.98]; y=X[k,0,1]-v/30*np.array(k); print(n,'planted-foot drift against a ground moving at %.2f m/s: %.4f m'%(v,np.ptp(y)))
for tag,imp in(('GLB',lambda:bpy.ops.import_scene.gltf(filepath=D+'SakuraGothicGirl.glb')),('FBX',lambda:bpy.ops.import_scene.fbx(filepath=D+'SakuraGothicGirl.fbx'))):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps=30; imp(); run(tag,ref)
