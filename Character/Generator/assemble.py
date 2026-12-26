"""parts -> 3 skinned quad meshes + armature + 5 actions, saved as .blend"""
import bpy,numpy as np,sys,time,pickle,os,model,textures,rig,anim,orient
from mathutils import Quaternion,Matrix,Vector
from scene import *
OUT=__import__('os').path.abspath('build/work')+'/'
def material(mat,tex):
    m=bpy.data.materials.new('M_Sakura_'+mat); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']
    def im(n,cs,x,y):
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f'{tex}/T_{mat}_{n}.png',check_existing=True); t.image.colorspace_settings.name=cs; t.location=(x,y); return t
    a=im('Albedo','sRGB',-700,300); nt.links.new(a.outputs[0],b.inputs['Base Color']); o=im('ORM','Non-Color',-900,0); s=nt.nodes.new('ShaderNodeSeparateColor'); s.location=(-500,0); nt.links.new(o.outputs[0],s.inputs[0]); nt.links.new(s.outputs[1],b.inputs['Roughness']); nt.links.new(s.outputs[2],b.inputs['Metallic'])
    n=im('Normal','Non-Color',-700,-300); nm=nt.nodes.new('ShaderNodeNormalMap'); nm.location=(-350,-300); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
    g=bpy.data.node_groups.get('glTF Material Output')
    if not g: g=bpy.data.node_groups.new('glTF Material Output','ShaderNodeTree'); g.interface.new_socket('Occlusion',in_out='INPUT',socket_type='NodeSocketFloat')
    q=nt.nodes.new('ShaderNodeGroup'); q.node_tree=g; q.location=(0,-300); nt.links.new(s.outputs[0],q.inputs['Occlusion']); m.use_backface_culling=False; return m
def build(tex=OUT+'tex',paint=True,out=OUT+'char.blend'):
    reset(); ps=model.build(); orient.fix(ps); lid=dict(model.core.LID)
    if paint: print(textures.bake(ps,tex)); pickle.dump([p.UV for p in ps]+[[p.key for p in ps]],open(OUT+'uv.pkl','wb'))
    else:
        u=pickle.load(open(OUT+'uv.pkl','rb')); assert len(u)-1==len(ps)
        for p,x in zip(ps,u): p.UV=x
    B=rig.skeleton(); arm=rig.armature(B); obs={}; stats={}; ranges={}
    for mat in('Skin','Hair','Outfit'):
        V=[];F=[];UV=[];WN=[];o=0; tmp=[]
        for p in ps:
            if p.mat!=mat: continue
            ob=make(p); me=ob.data; v=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',v); v=v.reshape(-1,3); f=[list(q.vertices) for q in me.polygons]; uv=np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv',uv)
            n,A=rig.weights(p,v if p.sub else p.V); ranges[p.name]=(mat,o,o+len(v)); V.append(v);F+=[[i+o for i in q] for q in f];UV.append(uv);WN.append((o,n,A));o+=len(v); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
        me=bpy.data.meshes.new('Sakura_'+mat); me.from_pydata(np.concatenate(V).tolist(),[],F); l=me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',np.concatenate(UV)); me.polygons.foreach_set('use_smooth',np.ones(len(F),bool)); me.materials.append(material(mat,tex)); me.validate(verbose=False)
        ob=bpy.data.objects.new('Sakura_'+mat,me); bpy.context.scene.collection.objects.link(ob); G={}
        for o0,n,A in WN:
            for j,k in enumerate(n):
                g=G.get(k) or ob.vertex_groups.new(name=k); G[k]=g; w=A[:,j]; nz=np.where(w>0)[0]; r=np.round(w[nz],4)
                for val in np.unique(r): g.add((o0+nz[r==val]).tolist(),float(val),'REPLACE')
        ob.parent=arm; md=ob.modifiers.new('Armature','ARMATURE'); md.object=arm; obs[mat]=ob
        q=sum(len(f)==4 for f in F); stats[mat]=dict(verts=o,faces=len(F),quads=q,tris=sum(len(f)-2 for f in F))
    pickle.dump(ranges,open(OUT+'ranges.pkl','wb')); print(stats); return arm,obs,B,stats
def actions(arm,B,clips):
    sc=bpy.context.scene; sc.render.fps=anim.FPS; arm.animation_data_create(); pb=arm.pose.bones; rest={n:np.array(arm.data.bones[n].matrix_local.to_3x3()) for n in B}
    for n in B: pb[n].rotation_mode='QUATERNION'
    for name,fr in clips.items():
        act=bpy.data.actions.new(name); act.use_fake_user=True; arm.animation_data.action=act; prev={}
        used=[n for n in B if n!='Root']
        for i,(D,loc) in enumerate(fr):
            for n in used:
                R=rest[n]; M=R.T@D.get(n,np.eye(3))@R; q=Matrix(M.tolist()).to_quaternion()
                if n in prev and prev[n].dot(q)<0: q.negate()
                prev[n]=q.copy(); pb[n].rotation_quaternion=q; pb[n].keyframe_insert('rotation_quaternion',frame=i)
                if n=='Hips': pb[n].location=Vector((R.T@np.asarray(loc.get(n,np.zeros(3)))).tolist()); pb[n].keyframe_insert('location',frame=i)
        # close loops: last key equals the first
        if name in('Idle','Walk','Run'):
            D,loc=fr[0]; i=len(fr)
            for n in used:
                R=rest[n]; q=Matrix((R.T@D.get(n,np.eye(3))@R).tolist()).to_quaternion()
                if prev[n].dot(q)<0: q.negate()
                pb[n].rotation_quaternion=q; pb[n].keyframe_insert('rotation_quaternion',frame=i)
                if n=='Hips': pb[n].location=Vector((R.T@np.asarray(loc.get(n,np.zeros(3)))).tolist()); pb[n].keyframe_insert('location',frame=i)
        act.frame_range  # evaluated range
        act.use_frame_range=True; act.frame_start=0; act.frame_end=len(fr) if name in('Idle','Walk','Run') else len(fr)-1; act.use_cyclic=name in('Idle','Walk','Run')
if __name__=='__main__':
    t=time.time(); arm,obs,B,st=build(paint='nopaint' not in sys.argv); print('built',time.time()-t)
    if 'cached' in sys.argv: C=pickle.load(open(OUT+'clips.pkl','rb'))
    else: C=anim.Clips(B).all(); pickle.dump(C,open(OUT+'clips.pkl','wb'))
    actions(arm,B,C); print('actions',time.time()-t); bpy.ops.wm.save_as_mainfile(filepath=OUT+'char.blend')
