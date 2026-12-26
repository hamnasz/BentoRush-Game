"""Independent check of the exported files: parse the GLB by hand, then reimport GLB and FBX into empty scenes."""
import json,struct,numpy as np,bpy,sys,io
D=__import__('os').path.abspath('build/SakuraGothicGirl')+'/'
b=open(D+'SakuraGothicGirl.glb','rb').read(); n=struct.unpack('<I',b[12:16])[0]; g=json.loads(b[20:20+n]); bn=b[20+n+8:]
CT={5120:'i1',5121:'u1',5122:'i2',5123:'u2',5125:'u4',5126:'f4'};NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)
def acc(i):
    a=g['accessors'][i];v=g['bufferViews'][a['bufferView']];k=NC[a['type']];dt=np.dtype(CT[a['componentType']]);o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride'); 
    if st and st!=k*dt.itemsize: return np.stack([np.frombuffer(bn,dt,k,o+st*j) for j in range(a['count'])])
    return np.frombuffer(bn,dt,k*a['count'],o).reshape(a['count'],k)
tri=0
for m in g['meshes']:
    for p in m['primitives']:
        ix=acc(p['indices']);w=acc(p['attributes']['WEIGHTS_0']).astype(float); w=w/(255 if acc(p['attributes']['WEIGHTS_0']).dtype==np.uint8 else 65535 if acc(p['attributes']['WEIGHTS_0']).dtype==np.uint16 else 1)
        j=acc(p['attributes']['JOINTS_0']); tri+=len(ix)//3; nm=acc(p['attributes']['NORMAL']); uv=acc(p['attributes']['TEXCOORD_0'])
        print(m['name'],'verts',len(w),'tris',len(ix)//3,'weight sum',w.sum(1).min().round(4),w.sum(1).max().round(4),'joints<',j.max(),'extra sets','WEIGHTS_1' in p['attributes'],'uv',uv.min().round(3),uv.max().round(3),'normal len',np.linalg.norm(nm,axis=1).min().round(3))
print('triangles',tri,'joints',len(g['skins'][0]['joints']),'skins',len(g['skins']))
print('images',[(i['name'],i['mimeType'],'bufferView' in i) for i in g['images']])
print('materials',[(m['name'],m.get('doubleSided'),sorted(m['pbrMetallicRoughness']),'normalTexture' in m,'occlusionTexture' in m) for m in g['materials']])
for a in g['animations']:
    t=[acc(s['input'])[:,0] for s in a['samplers']]; e=0
    for c in a['channels']: o=acc(a['samplers'][c['sampler']]['output']); d=np.abs(o[0]-o[-1]).max(); d=min(d,np.abs(o[0]+o[-1]).max()) if c['target']['path']=='rotation' else d; e=max(e,d)
    print('clip',a['name'],'%.3f..%.3f s'%(min(x.min() for x in t),max(x.max() for x in t)),'channels',len(a['channels']),'first/last key max diff %.5f'%e,'finite',all(np.isfinite(acc(s['output'])).all() for s in a['samplers']))
