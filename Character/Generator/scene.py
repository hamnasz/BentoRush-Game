"""Turn the numpy parts into Blender objects."""
import bpy,numpy as np
from core import *
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def make(p,mat=None,coll=None):
    me=bpy.data.meshes.new(p.name); me.from_pydata(p.V.tolist(),[],p.F); 
    uv=me.uv_layers.new(name='UVMap'); fl=np.array([c for f in p.UV for c in f],float).ravel(); uv.data.foreach_set('uv',fl)
    me.polygons.foreach_set('use_smooth',np.ones(len(p.F),bool)); ob=bpy.data.objects.new(p.name,me); (coll or bpy.context.scene.collection).objects.link(ob)
    if p.sub:
        m=ob.modifiers.new('s','SUBSURF');m.levels=m.render_levels=p.sub
        dg=bpy.context.evaluated_depsgraph_get(); dg.update(); me2=bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); ob.modifiers.clear(); ob.data=me2; bpy.data.meshes.remove(me); me=me2
    if mat: me.materials.append(mat)
    return ob
def cam(loc,tgt,ortho=None,lens=70):
    from mathutils import Vector
    c=bpy.data.objects.get('Cam')
    if not c: c=bpy.data.objects.new('Cam',bpy.data.cameras.new('Cam')); bpy.context.scene.collection.objects.link(c)
    c.location=loc; c.rotation_euler=(Vector(tgt)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); c.data.clip_start=.01
    if ortho: c.data.type='ORTHO'; c.data.ortho_scale=ortho
    else: c.data.type='PERSP'; c.data.lens=lens
    bpy.context.scene.camera=c; return c
def light(strength=1.):
    sc=bpy.context.scene; w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground')
    if not any(n.type=='OUTPUT_WORLD' for n in w.node_tree.nodes): o=w.node_tree.nodes.new('ShaderNodeOutputWorld'); w.node_tree.links.new(bg.outputs[0],o.inputs[0])
    bg.inputs[0].default_value=(1,.97,.96,1);bg.inputs[1].default_value=.50*strength
    from mathutils import Vector
    for n,loc,e,sz in(('Key',(-1.6,-2.4,2.9),82,1.4),('Fill',(2.2,-1.8,1.5),18,2.),('Rim',(1.2,2.4,2.6),48,1.2),('RimL',(-1.8,1.8,1.6),20,1.2)):
        l=bpy.data.lights.new(n,'AREA');l.energy=e*strength;l.size=sz;o=bpy.data.objects.new(n,l);o.location=loc;o.rotation_euler=(Vector((0,0,1))-Vector(loc)).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o)
def setup(w,h,spp=16):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.max_bounces=4
    try: sc.cycles.denoiser='OPENIMAGEDENOISE'
    except Exception as e: print(e)
    sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.film_transparent=True; sc.view_settings.view_transform='Standard'; sc.render.use_persistent_data=True; sc.render.image_settings.file_format='PNG'
def shot(path,bg=(243,239,246)):
    import cv2
    bpy.context.scene.render.filepath=path; bpy.ops.render.render(write_still=True); i=cv2.imread(path,-1)
    if i.ndim==3 and i.shape[2]==4: a=i[...,3:]/255.; cv2.imwrite(path,(i[...,:3]*a+np.array(bg)*(1-a)).round().astype(np.uint8)) # Blender PNG alpha is straight
