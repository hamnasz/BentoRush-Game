"""one assistant -> 3 skinned quad meshes + armature + 5 actions. python3 assemble.py <1-4>"""
import bpy,numpy as np,sys,time,pickle,os,cast,kit,textures,paintc,rig,anim,shutil,cv2
from mathutils import Matrix,Vector
from scene import *
ROOT='/home/claude/work/crew/'; OUT=ROOT+'out/'; DIST=ROOT+'dist/'
def material(mat,tex,nm):
    m=bpy.data.materials.new(f'M_{nm}_{mat}');m.use_nodes=True;nt=m.node_tree;b=nt.nodes['Principled BSDF']
    def im(n,cs,x,y):t=nt.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(f'{tex}/T_{mat}_{n}.png',check_existing=True);t.image.colorspace_settings.name=cs;t.location=(x,y);return t
    a=im('Albedo','sRGB',-700,300);nt.links.new(a.outputs[0],b.inputs['Base Color']);o=im('ORM','Non-Color',-900,0);s=nt.nodes.new('ShaderNodeSeparateColor');s.location=(-500,0);nt.links.new(o.outputs[0],s.inputs[0]);nt.links.new(s.outputs[1],b.inputs['Roughness']);nt.links.new(s.outputs[2],b.inputs['Metallic'])
    n=im('Normal','Non-Color',-700,-300);nm_=nt.nodes.new('ShaderNodeNormalMap');nm_.location=(-350,-300);nt.links.new(n.outputs[0],nm_.inputs['Color']);nt.links.new(nm_.outputs[0],b.inputs['Normal'])
    g=bpy.data.node_groups.get('glTF Material Output')
    if not g:g=bpy.data.node_groups.new('glTF Material Output','ShaderNodeTree');g.interface.new_socket('Occlusion',in_out='INPUT',socket_type='NodeSocketFloat')
    q=nt.nodes.new('ShaderNodeGroup');q.node_tree=g;q.location=(0,-300);nt.links.new(s.outputs[0],q.inputs['Occlusion']);m.use_backface_culling=False;return m
def build(cid,tex,ao=True,drop=None):
    reset();ps=cast.build(cid)
    if drop: ps[:]=[p for p in ps if not drop(p)]
    paintc.setup(cid,ps);print(textures.bake(ps,tex,ao));B=cast.skeleton();arm=rig.armature(B);nm=kit.P.name;obs={};stats={}
    for mat in('Skin','Hair','Outfit'):
        V=[];F=[];UV=[];WN=[];o=0
        for p in ps:
            if p.mat!=mat:continue
            ob=make(p);me=ob.data;v=np.empty(len(me.vertices)*3);me.vertices.foreach_get('co',v);v=v.reshape(-1,3);f=[list(q.vertices) for q in me.polygons];uv=np.empty(len(me.loops)*2);me.uv_layers[0].data.foreach_get('uv',uv);n,A=rig.weights(p,v if p.sub else p.V);V.append(v);F+=[[i+o for i in q] for q in f];UV.append(uv);WN.append((o,n,A));o+=len(v);bpy.data.objects.remove(ob);bpy.data.meshes.remove(me)
        me=bpy.data.meshes.new(f'{nm}_{mat}');me.from_pydata(np.concatenate(V).tolist(),[],F);l=me.uv_layers.new(name='UVMap');l.data.foreach_set('uv',np.concatenate(UV));me.polygons.foreach_set('use_smooth',np.ones(len(F),bool));me.materials.append(material(mat,tex,nm));me.validate(verbose=False);ob=bpy.data.objects.new(f'{nm}_{mat}',me);bpy.context.scene.collection.objects.link(ob);G={}
        for o0,n,A in WN:
            for j,k in enumerate(n):
                w=A[:,j];nz=np.where(w>0)[0]
                if not len(nz):continue
                assert k in B,k; g=G.get(k) or ob.vertex_groups.new(name=k);G[k]=g;r=np.round(w[nz],4)
                for val in np.unique(r):g.add((o0+nz[r==val]).tolist(),float(val),'REPLACE')
        ob.parent=arm;md=ob.modifiers.new('Armature','ARMATURE');md.object=arm;obs[mat]=ob;q=sum(len(f)==4 for f in F);stats[mat]=dict(verts=o,faces=len(F),quads=q,tris=sum(len(f)-2 for f in F))
    print('STATS',cid,nm,'bones',len(B),stats);return arm,obs,B,stats
def actions(arm,B,clips):
    sc=bpy.context.scene;sc.render.fps=anim.FPS;arm.animation_data_create();pb=arm.pose.bones;rest={n:np.array(arm.data.bones[n].matrix_local.to_3x3()) for n in B}
    for n in B:pb[n].rotation_mode='QUATERNION'
    for name,fr in clips.items():
        act=bpy.data.actions.new(name);act.use_fake_user=True;arm.animation_data.action=act;prev={};loop=name in('Idle','Walk','Run');seq=list(fr)+([fr[0]] if loop else [])
        for i,(D,loc) in enumerate(seq):
            for n in B:
                if n=='Root':continue
                R=rest[n];q=Matrix((R.T@D.get(n,np.eye(3))@R).tolist()).to_quaternion()
                if n in prev and prev[n].dot(q)<0:q.negate()
                prev[n]=q.copy();pb[n].rotation_quaternion=q;pb[n].keyframe_insert('rotation_quaternion',frame=i)
                if n=='Hips':pb[n].location=Vector((R.T@np.asarray(loc.get(n,np.zeros(3)))).tolist());pb[n].keyframe_insert('location',frame=i)
        act.use_frame_range=True;act.frame_start=0;act.frame_end=len(seq)-1;act.use_cyclic=loop
def export(cid,arm):
    nm=kit.P.name;D=DIST+nm+'/'
    for k in('textures','previews','source'):os.makedirs(D+k,exist_ok=True)
    tex=OUT+cid+'/tex';arm.animation_data.action=None
    for p in arm.pose.bones:p.matrix_basis.identity()
    for m in('Skin','Outfit','Hair'):
        for n in('Albedo','Normal','ORM','Roughness','Metallic'):shutil.copy(f'{tex}/T_{m}_{n}.png',D+f'textures/T_{m}_{n}.png')
        r=cv2.imread(f'{tex}/T_{m}_Roughness.png',0);me=cv2.imread(f'{tex}/T_{m}_Metallic.png',0);cv2.imwrite(D+f'textures/T_{m}_UnityMetallicSmoothness.png',np.dstack([me,me,me,255-r]))
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.objects:o.select_set(o.type in('MESH','ARMATURE'))
    bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.gltf(filepath=D+nm+'.glb',export_format='GLB',use_selection=True,export_animations=True,export_animation_mode='ACTIONS',export_force_sampling=True,export_optimize_animation_size=True,export_skins=True,export_influence_nb=4,export_yup=True,export_image_format='AUTO',export_apply=False,export_rest_position_armature=True)
    bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=D+f'source/{nm}.blend',compress=True)
    for m in('Skin','Outfit','Hair'):
        nt=bpy.data.materials[f'M_{nm}_{m}'].node_tree;b=nt.nodes['Principled BSDF']
        for l in list(nt.links):
            if l.to_node==b and l.to_socket.name in('Roughness','Metallic'):nt.links.remove(l)
        for k in('Roughness','Metallic'):t=nt.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(D+f'textures/T_{m}_{k}.png');t.image.colorspace_settings.name='Non-Color';nt.links.new(t.outputs[0],b.inputs[k])
    bpy.ops.export_scene.fbx(filepath=D+nm+'.fbx',use_selection=True,object_types={'MESH','ARMATURE'},apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,use_armature_deform_only=False,mesh_smooth_type='FACE',use_tspace=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.,path_mode='COPY',embed_textures=True)
if __name__=='__main__':
    c=sys.argv[1];t=time.time();arm,obs,B,st=build(c,OUT+c+'/tex');print('built %.0f'%(time.time()-t));C=anim.Clips(B).all();pickle.dump(C,open(OUT+c+'/clips.pkl','wb'));actions(arm,B,C);print('actions %.0f'%(time.time()-t));bpy.ops.wm.save_as_mainfile(filepath=OUT+c+'/char.blend');export(c,arm);print('DONE',c,'%.0f'%(time.time()-t))
