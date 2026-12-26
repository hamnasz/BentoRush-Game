import bpy,os,cv2,numpy as np,shutil
OUT=__import__('os').path.abspath('build/work')+'/'; D=__import__('os').path.abspath('build/SakuraGothicGirl')+'/'; 
for k in('','textures','previews','source'): os.makedirs(D+k,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=OUT+'char.blend'); arm=bpy.data.objects['Armature']; sc=bpy.context.scene
arm.animation_data.action=None
for p in arm.pose.bones: p.matrix_basis.identity()
for m in('Skin','Outfit','Hair'):
    for n in('Albedo','Normal','ORM','Roughness'): shutil.copy(OUT+f'tex/T_{m}_{n}.png',D+f'textures/T_{m}_{n}.png')
    r=cv2.imread(OUT+f'tex/T_{m}_Roughness.png',0); z=np.zeros_like(r); cv2.imwrite(D+f'textures/T_{m}_UnityMetallicSmoothness.png',np.dstack([z,z,z,255-r]))
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.data.objects: o.select_set(o.type in('MESH','ARMATURE'))
bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.gltf(filepath=D+'SakuraGothicGirl.glb',export_format='GLB',use_selection=True,export_animations=True,export_animation_mode='ACTIONS',export_force_sampling=True,export_optimize_animation_size=True,export_skins=True,export_influence_nb=4,export_yup=True,export_image_format='AUTO',export_apply=False,export_rest_position_armature=True)
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=D+'source/SakuraGothicGirl.blend',compress=True)
# FBX: plain image -> socket links, which is what the exporter understands
for m in('Skin','Outfit','Hair'):
    nt=bpy.data.materials['M_Sakura_'+m].node_tree; b=nt.nodes['Principled BSDF']; 
    for l in list(nt.links):
        if l.to_node==b and l.to_socket.name in('Roughness','Metallic'): nt.links.remove(l)
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(D+f'textures/T_{m}_Roughness.png'); t.image.colorspace_settings.name='Non-Color'; nt.links.new(t.outputs[0],b.inputs['Roughness'])
bpy.ops.export_scene.fbx(filepath=D+'SakuraGothicGirl.fbx',use_selection=True,object_types={'MESH','ARMATURE'},apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,use_armature_deform_only=False,mesh_smooth_type='FACE',use_tspace=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0.,path_mode='COPY',embed_textures=True)
