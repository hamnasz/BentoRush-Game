"""renders from the exported GLB (not from the source scene), so what is checked is what ships"""
import sys,bpy,cv2,numpy as np; from scene import *
c,nm,lab,chin=sys.argv[1:5]; full='full' in sys.argv; z=float(chin); D=f'/home/claude/work/crew/dist/{nm}/'; O='/home/claude/work/crew/out/'+c+'/'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.scene.render.fps=30;bpy.ops.import_scene.gltf(filepath=D+nm+'.glb');arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
for o in bpy.data.objects:
    if o.type=='MESH' and nm not in o.name:o.hide_render=True
for t in list(arm.animation_data.nla_tracks):arm.animation_data.nla_tracks.remove(t)
light();print('CLIPS',sorted((a.name,tuple(round(x) for x in a.frame_range)) for a in bpy.data.actions))
def rest():
    arm.animation_data.action=None
    for p in arm.pose.bones:p.matrix_basis.identity()
    bpy.context.view_layer.update()
def act(n,f):a=bpy.data.actions[n];arm.animation_data.action=a;arm.animation_data.action_slot=a.slots[0];bpy.context.scene.frame_set(f)
def sheet(n,fr,az,tz=.86,scale=1.9):
    setup(300,400,10);a=np.radians(az);cam((5*np.sin(a),-5*np.cos(a),1.35),(0,0,tz),scale);im=[]
    for f in fr:act(n,f);shot(O+'_p.png');i=cv2.imread(O+'_p.png');cv2.putText(i,f'{n} {f}',(8,20),0,.5,(50,40,45),1,cv2.LINE_AA);im.append(i)
    return np.hstack(im)
R=[sheet('Idle',(0,39,80,120),-20),sheet('Walk',(0,7,14,21),-60),sheet('Run',(0,4,9,13),-60),sheet('Jump',(8,11,17,29),-45,.95,2.05),sheet('BasicAttack',(3,7,10,20),-40)]
cv2.imwrite((D+'previews/animation_poses.png') if full else O+'poses.png',np.vstack([np.hstack(R[:2]),np.hstack(R[2:4]),np.hstack([R[4],np.full_like(R[4],243)])]) if not full else np.vstack(R))
if full:
    setup(900,1350,20);rest()
    for n,l in dict(front=(0,-5,1.15),three_quarter=(-3,-4,1.5),back=(0,5,1.15),side=(5,0,1.)).items():cam(l,(0,0,.845),1.74);shot(D+f'previews/apose_{n}.png')
    act('Idle',20);setup(1000,1000,24);cam((-1.,-5,z+.45),(0,0,z+.16),.62);shot(D+'previews/closeup_face.png');cam((1.4,-5,1.9),(0,0,z-.28),.66);shot(D+'previews/closeup_outfit.png');cam((2.4,-3,1.0),(0,-.03,.17),.48);shot(D+'previews/closeup_shoes.png')
    bk=[v for v in('back',)][0];setup(600,900,20);act('Idle',0);im=[]
    for r_,l in(('front',(0,-5,1.4)),('back',(0,5,1.4))):im+= [cv2.resize(cv2.imread(f'../ref/{c}_{r_}.png'),(600,900),interpolation=cv2.INTER_AREA)];cam(l,(0,0,.845),1.70);shot(O+'_c.png');im.append(cv2.imread(O+'_c.png'))
    cv2.imwrite(D+'previews/compare_reference_vs_model.png',np.hstack(im))
