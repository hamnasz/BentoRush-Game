"""Albedo, height, roughness and metal for each assistant's materials."""
import numpy as np,cv2,cairocffi as cairo,textures as T
from textures import C,mix,uv,noise,twill,flat,posmap
from kit import *
R=np.random.default_rng(5); _old=T.paint
NAVY=C(17,22,60)
SPEC={
'1':dict(skin=(252,221,208),skin2=(238,176,160),hair=((38,26,25),(78,55,50),(140,108,100)),
  face=dict(ex=58.6,es=1.08,zs=1,slant=0,wing=.55,iris=((26,17,16),(52,33,28),(98,62,45),(150,100,72),(186,136,100)),brow=(62,43,40),bz=12,bt=1.20,bs=0,lip=((.93,.47,.45),(.96,.62,.58)),thin=.62,blush=.38,lash=1.),
  jacket='wool:44,41,43',sleeve='wool:44,41,43',lapel='woolp:50,46,48',flap='woolp:50,46,48',trouser='wool:40,37,39',waistband='woolp:48,44,46',ribbon='satin:30,27,30',ribbon_tail='satin:30,27,30',shoe='patent:20,17,19',strap='leather:24,20,22',sole='rubber:42,38,40',steel='disc:206,200,200',steelsmooth='metal:200,195,196',button='disc:225,220,220'),
'2':dict(skin=(254,220,204),skin2=(242,172,152),hair=((112,90,76),(172,148,130),(224,206,188)),
  face=dict(ex=57.7,es=1.12,zs=1,slant=0,wing=.55,iris=((34,40,26),(66,78,44),(110,126,70),(158,172,104),(198,206,142)),brow=(132,102,84),bz=6,bt=.92,bs=0,lip=((.93,.47,.45),(.97,.63,.58)),thin=.62,blush=.62,lash=.95),
  knit='knit',knitsleeve='knit',rib='rib',ribcuff='ribcuff',shorts='tweed:172,146,116',shortscuff='tweed:178,152,122',waistband='tweedp:170,144,114',ribbon='satin:140,148,102',ribbon_tail='satin:140,148,102',sock='sock',shoe='leather:84,46,34',strap='leather:94,54,40',sole='rubber:66,40,34',gold='disc:222,168,70',goldsmooth='metal:222,168,70',button='disc:240,234,222'),
'3':dict(skin=(247,226,221),skin2=(222,166,164),hair=((38,37,44),(98,96,108),(206,202,216)),
  face=dict(ex=63.7,es=1.18,zs=.50,slant=.13,wing=.42,iris=((14,22,66),(24,48,140),(48,92,206),(120,150,226),(190,198,238)),brow=(52,48,56),bz=-15,bt=1.20,bs=.20,lip=((.86,.42,.42),(.93,.58,.56)),thin=.62,blush=.16,lash=1.05,socket=(.70,.40,.48)),
  velvet='velvet',vsleeve='velvet',vlapel='velvet',vcollar='velvet',vcuff='velvet',vepaulette='velvet',vflap='velvet',vest='woolp:38,36,40',tie='satin:26,25,28',trouser='wool:38,35,38',belt='leather:26,24,26',boot='patent:20,20,23',strap='leather:26,25,28',sole='rubber:34,32,34',steel='disc:206,204,208',steelsmooth='metal:204,202,208',silvergold='metal:226,212,170',gem='gem:96,140,224',button='disc:220,220,224'),
'4':dict(skin=(254,221,206),skin2=(243,175,157),hair=((160,100,74),(222,156,124),(255,214,180)),
  face=dict(ex=60.5,es=1.17,zs=1,slant=0,wing=.45,iris=((28,30,54),(52,60,102),(92,108,166),(146,166,216),(204,206,232)),brow=(176,120,92),bz=5,bt=.85,bs=0,lip=((.92,.38,.42),(.97,.56,.58)),thin=.88,blush=.60,lash=1.15),
  shirt='cream',sleeve='cream',cuff='cream',placket='placket',pcollar='pcollar',lace='lace:252,240,230',lacefrill='lace:253,243,234',creamlace='lace:252,240,232',pinklace='lace:248,184,198',pinkcloth='pinkp:236,150,172',sash='pinkp:234,146,168',skirt='skirt',bluefloral='bluefloral',blueband='satin:158,184,234',bribbon='satin:150,182,238',bribbon_tail='satin:150,182,238',ribbon='satin:240,146,170',ribbon_tail='satin:240,146,170',velvetribbon='plush:226,124,156',velvet_tail='plush:226,124,156',rose='satin:232,98,126',shoe='patent:240,150,172',shoebow='patent:240,150,172',strap='patent:240,150,172',sole='wood:182,130,96',sock='sockw',petalpink='petal:246,158,180',petalblue='petal:136,178,236',petalwhite='petal:255,246,240',goldpearl='metal:236,188,96',gold='disc:228,178,84',pearl='pearl',heart_pearl='pearlflat',heart_blue='satin:176,200,244',lining='cream',cream='cream')}
DENS=dict(jacket=.9,velvet=1.5,knit=1.35,knitsleeve=1.35,skirt=1.2,vlapel=1.9,vcuff=1.6,vcollar=1.5,trouser=.8,sock=1.0,lining=.3,pcollar=1.8,lace=1.3,lacefrill=1.2,creamlace=1.0,pinklace=.9,bluefloral=1.0,placket=1.5,collar=1.2,steel=5,gold=5,silvergold=4,gem=4,steelsmooth=6,goldsmooth=6,button=5,pearl=6,goldpearl=6,heart_black=5,heart_pearl=4,heart_blue=4,petalpink=6,petalblue=6,petalwhite=6,rose=4,hand=2.,ear=2.6,leg=1.5,arm=1.6,lid=3.)
CID='1';EYES=1.
def setup(cid,ps):
    global CID; CID=cid; S=SPEC[cid]; T.SK=C(*S['skin']);T.SKS=C(*S['skin2']);T.HAIRC=tuple(C(*x) for x in S['hair']);T.face_canvas=face; T.paint=paint
    size={}; 
    for p in ps:
        d=1500*DENS.get(p.key,1.); a,b=max(24,p.size[0]*d),max(24,p.size[1]*d)
        if p.key=='head':a,b=2032,1330
        elif p.key.startswith('hair_lock'):a,b=400,1240
        elif p.key=='hair_cap':a,b=1240,700
        elif p.key.startswith('hair'):a,b=300,640
        a,b=min(a,2000),min(b,1300); o=size.setdefault(p.mat,{}).get(p.key,(0,0)); size[p.mat][p.key]=(int(max(a,o[0])),int(max(b,o[1])))
    if 'Hair' in size:
        for i in(2,3,4): size['Hair'].setdefault(f'hair_lock{i}',(400,1240))
    T.SIZE=size
# ---------------------------------------------------------------- face
def face():
    F=SPEC[CID]['face']; S=9000; x0,x1,z0,z1=-.132,.132,1.262,1.532; W,H=int((x1-x0)*S),int((z1-z0)*S); sf=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H); c=cairo.Context(sf); c.translate(-x0*S,z1*S); c.scale(S/1000,-S/1000)
    def soft(fn,blur):
        s2=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H);k=cairo.Context(s2);k.translate(-x0*S,z1*S);k.scale(S/1000,-S/1000);fn(k); a=np.frombuffer(s2.get_data(),np.uint8).reshape(H,W,4).copy(); q=4; m=cv2.resize(a,(W//q,H//q),interpolation=cv2.INTER_AREA); m=cv2.GaussianBlur(m,(0,0),blur*S/1000/q); m=cv2.resize(m,(W,H)); s3=cairo.ImageSurface.create_for_data(bytearray(m.tobytes()),cairo.FORMAT_ARGB32,W,H); c.save();c.identity_matrix();c.set_source_surface(s3);c.paint();c.restore()
    def ell(k,x,y,a,b,col): k.save();k.translate(x,y);k.scale(a,b);k.arc(0,0,1,0,7);k.restore();k.set_source_rgba(*[v/255 for v in col[:3]],col[3]);k.fill()
    def path(k,pts,close=True):
        A=np.array(pts,float);n=len(A);k.move_to(*A[0])
        for i in range(n if close else n-1): p0=A[(i-1)%n] if close or i>0 else A[i];p1=A[i];p2=A[(i+1)%n];p3=A[(i+2)%n] if close or i+2<n else p2; k.curve_to(*(p1+(p2-p0)/6),*(p2-(p3-p1)/6),*p2)
    Z=1398.5; ex=F['ex'];es=F['es']*EYES; ck=1+P.cheek
    soft(lambda k:[(ell(k,s*(ex+6),1361,25,15,(246,140,132,F['blush'])),ell(k,s*(ex+3),1362,13,8,(248,132,124,F['blush']*.35))) for s in(1,-1)]+[ell(k,0,1353,8,6,(244,160,146,.38)),ell(k,0,1311,12,2.6,(238,160,146,.35))],5.5)
    so=F.get('socket',(.94,.62,.56)); sc=[v*255 for v in so]
    soft(lambda k:[(ell(k,s*(ex+2),Z+8,34*es,25*es,(*sc,.40)),ell(k,s*(ex+2),Z-16*es,28*es,15*es,(*sc,.30))) for s in(1,-1)],4)
    zs,sl,wg=F['zs'],F['slant'],F['wing']
    def q(p,cut=True):
        x,z=p; x=x if x<30 else 30+(x-30)*wg; return (x,(z*zs if z>0 and cut else z)+x*sl)
    Q=lambda L:[q(p) for p in L]; LC=(.10,.055,.055) if CID!='3' else (.055,.05,.065)
    for s in(1,-1):
        c.save();c.translate(s*ex,Z);c.scale(s*es,es); eye=Q([(-21.5,-2),(-18.5,9.5),(-10,18.5),(2,21.6),(14,19.6),(24,13.0),(30.5,3.5),(28,-8.5),(19,-17.5),(8,-21.7),(-4,-22),(-14.5,-16)])
        c.set_line_cap(cairo.LINE_CAP_ROUND); path(c,Q([(-20,9),(-12,23),(2,28.5),(17,27),(30,18.5),(37,10)]),False); c.set_source_rgba(so[0]*.80,so[1]*.72,so[2]*.72,.60);c.set_line_width(1.0);c.stroke()
        c.save();path(c,eye);c.clip();g=cairo.LinearGradient(0,22,0,-22);g.add_color_stop_rgb(0,.80,.74,.75);g.add_color_stop_rgb(.35,.975,.955,.955);g.add_color_stop_rgb(1,.99,.975,.97);c.set_source(g);c.paint()
        ir=21.;c.save();c.translate(0,-.4-(1-zs)*5);c.scale(1,1.02);c.arc(0,0,ir,0,7);c.clip();g=cairo.LinearGradient(0,ir,0,-ir)
        for t,col in zip((0,.34,.58,.82,1),F['iris']): g.add_color_stop_rgb(t,*[v/255 for v in col])
        c.set_source(g);c.paint(); lt=np.array(F['iris'][4])/255; dk=np.array(F['iris'][0])/255
        for i in range(96):
            a=i/96*2*np.pi+R.uniform(-.02,.02);r0,r1=R.uniform(9,12),R.uniform(15,19.4);low=np.sin(a)<.25;c.move_to(r0*np.cos(a),r0*np.sin(a));c.line_to(r1*np.cos(a),r1*np.sin(a));c.set_line_width(R.uniform(.25,.65));c.set_source_rgba(*((*np.minimum(lt*1.08,1),.42) if low else (*dk*.8,.32)));c.stroke()
        g=cairo.RadialGradient(0,-15,1,0,-13,13);g.add_color_stop_rgba(0,*np.minimum(lt*1.1,1),.55);g.add_color_stop_rgba(1,*lt,0);c.set_source(g);c.paint(); c.arc(0,0,ir,0,7);c.set_source_rgba(*(dk*.55),1);c.set_line_width(2.4);c.stroke(); c.arc(0,.8,10.2,0,7);c.set_source_rgb(*(dk*.32));c.fill();c.restore()
        path(c,Q([(-24,8),(-10,14.5),(2,16.6),(14,14.6),(25,8.5),(34,3),(34,60),(-30,60)]));c.set_source_rgba(.08,.05,.06,.40);c.fill();c.restore()
        c.scale(s,1);y=8.6*zs+(-2 if zs<1 else 0);ell(c,-4.4,y,3.9,4.3*(zs*.4+.6),(255,255,255,1));ell(c,9.6,y-2,1.7,1.4,(255,250,248,.88));ell(c,-12.5,y-2,1.5,1.1,(255,248,246,.8));ell(c,8.4,-10.5,2.3,1.9,(255,246,240,.80));ell(c,-8.5,-13.6,1.2,1.0,(255,246,240,.7));c.scale(s,1)
        path(c,Q([(32,1.5),(28.5,-9),(19.3,-18),(8,-22.3),(-4,-22.6),(-15,-16.6)]),False);c.set_source_rgba(so[0]*.62,so[1]*.50,so[2]*.50,.78);c.set_line_width(1.1);c.stroke()
        for (x,z),(dx,dz) in zip([(30,-6.5),(26.5,-11.5),(22,-16),(16.5,-19.6),(10.5,-22),(4,-23),(-2.5,-22.9)],[(4.6,-2.6),(4.4,-3.6),(3.6,-4.2),(2.6,-4.2),(1.6,-3.8),(.8,-3.2),(0,-2.6)]): x,z=q((x,z));c.move_to(x-.7,z+.2);c.curve_to(x+dx*.4,z+dz*.35,x+dx*.8,z+dz*.7,x+dx,z+dz);c.curve_to(x+dx*.6,z+dz*.75,x+dx*.3,z+dz*.5,x+.7,z+.5);c.set_source_rgba(.40,.22,.20,.75);c.fill()
        path(c,Q([(-23,-3.2),(-20.3,9.8),(-11.5,20.2),(2,24.6),(16,23.4),(27.5,17.2),(37,11.2),(47,8.6),(40,4.4),(33.2,1.6),(30.5,5.2),(23.5,11.5),(13.5,17.8),(2,20.0),(-9.6,17.0),(-18.0,8.2),(-21.6,-2.4)]));c.set_source_rgb(*LC);c.fill(); lk=F['lash']
        for (x,z,dx,dz,w) in[(37,9.5,12,3.6,2.2),(32,14,11,8.2,2.1),(26,18.2,8.8,10.2,1.9),(18.5,21.8,6,10,1.6),(10,23.6,3.2,8.6,1.35),(1.5,24,.6,7.2,1.15),(-7,21.5,-1.8,6,1.0),(-14,16.5,-3.6,4.8,.8)]:
            x,z=q((x,z));dx*=lk*(wg*.5+.5);dz*=lk*(zs*.6+.4);n=np.array([-dz,dx])/np.hypot(dx,dz)*w;c.move_to(x+n[0],z+n[1]);c.curve_to(x+dx*.5+n[0]*.5,z+dz*.30+n[1]*.5,x+dx*.85,z+dz*.7,x+dx,z+dz);c.curve_to(x+dx*.7-n[0]*.2,z+dz*.45-n[1]*.3,x+dx*.4-n[0]*.8,z+dz*.15-n[1]*.8,x-n[0],z-n[1]);c.set_source_rgb(*LC);c.fill()
        c.restore()
        b=np.array([(24,1441.5),(33,1446.8),(46,1450.2),(60,1448.8),(74,1442.0),(80,1437.0),(71,1439.6),(59,1443.2),(46,1443.4),(34,1441.0)]);m=1445.;b[:,1]=m+(b[:,1]-m)*F['bt']+F['bz']+(b[:,0]-52)*F['bs'];b[:,0]+=ex-49;bc=[v/255 for v in F['brow']]
        def br(k): k.save();k.scale(s,1);path(k,b);k.set_source_rgba(*bc,.95);k.fill();k.restore()
        soft(br,.9)
        for i in range(34): t=i/33;x=26+t*50;z=1442+7*np.sin(np.pi*(t*.72+.12))-3*t;z=m+(z-m)*F['bt']+F['bz']+(x-52)*F['bs'];x+=ex-49;c.move_to(s*x,z-1.5);c.line_to(s*(x+4.5),z+2-3.2*t);c.set_line_width(.5);c.set_source_rgba(*[v*.85 for v in bc],.45);c.stroke()
    soft(lambda k:[ell(k,s*6.0,1347.3,2.3,1.3,(200,104,94,.70)) for s in(1,-1)]+[ell(k,0,1345.6,6.4,1.2,(226,140,126,.42))],.8);soft(lambda k:ell(k,-1.,1357.5,2.4,2.2,(255,248,244,.9)),1.1)
    M=1325.;t=F['thin'];k_=1/ck*1.02;X=lambda L:[(x*k_,M+z*(t if abs(x)<24 else 1)) for x,z in L]; l1,l2=F['lip']
    path(c,X([(-23,1.2),(-14,-.8),(-5,-1.3),(0,-2.3),(5,-1.3),(14,-.8),(23,1.2),(14,-8.4),(6,-12.2),(-6,-12.2),(-14,-8.4)]));g=cairo.LinearGradient(0,M,0,M-12*t);g.add_color_stop_rgb(0,*l1);g.add_color_stop_rgb(1,*l2);c.set_source(g);c.fill()
    path(c,X([(-28,3.2),(-17,4.4),(-7,7.4),(0,5.6),(7,7.4),(17,4.4),(28,3.2),(15,-.6),(5,-1.2),(0,-2.2),(-5,-1.2),(-15,-.6)]));g=cairo.LinearGradient(0,M+7*t,0,M-2);g.add_color_stop_rgb(0,*l2);g.add_color_stop_rgb(1,*[v*.93 for v in l1]);c.set_source(g);c.fill()
    path(c,[(x*k_,M+z) for x,z in((-31,5.4),(-21,1.8),(-12,-.4),(-5,-1.2),(0,-1.9),(5,-1.2),(12,-.4),(21,1.8),(31,5.4))],False);c.set_line_width(1.05);c.set_source_rgba(.50,.18,.19,.95);c.stroke()
    soft(lambda k:(ell(k,-4,M-6.2*t,6,1.,(255,238,234,.7)),ell(k,7,M-6*t,2,.8,(255,238,234,.55))),.55)
    a=np.frombuffer(sf.get_data(),np.uint8).reshape(H,W,4).astype(np.float32)/255; return a,(x0,z1,S)
# ---------------------------------------------------------------- drawing helpers in metres
def canvas(Lw,Lh,ppm,x0=0,z0=0):
    W,H=int(Lw*ppm),int(Lh*ppm); s=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H);c=cairo.Context(s);c.scale(ppm,-ppm);c.translate(-x0,-z0-Lh);c.set_line_cap(cairo.LINE_CAP_ROUND);c.set_line_join(cairo.LINE_JOIN_ROUND);return s,c
def alpha(s): return np.frombuffer(s.get_data(),np.uint8).reshape(s.get_height(),s.get_stride()//4,4)[:,:s.get_width()].astype(np.float32)/255
def spiral(c,x,y,a,r,sg,w): # curl that leaves (x,y) heading a and rolls up
    t=np.linspace(0,1,26);th=a+sg*t*5.2;rr=r*(1-t*.82);X=x+np.cumsum(np.cos(th)*rr)*.33;Y=y+np.cumsum(np.sin(th)*rr)*.33;c.set_line_width(w);c.move_to(x,y)
    for i,j in zip(X,Y):c.line_to(i,j)
    c.stroke();c.arc(X[-1],Y[-1],w*.95,0,7);c.fill()
def leaf(c,x,y,a,l): c.save();c.translate(x,y);c.rotate(a);c.move_to(0,0);c.curve_to(l*.3,l*.34,l*.8,l*.22,l,0);c.curve_to(l*.8,-l*.22,l*.3,-l*.34,0,0);c.fill();c.restore()
def vine(c,pts,w=.0013,step=.016,r=.0062,seed=0):
    """scrolling stem with curls, leaves and beads"""
    g=np.random.default_rng(seed);A=np.array(pts,float);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(A,axis=0),axis=1))];f=curve(d,A,'c');n=int(d[-1]/.002);q=f(np.linspace(0,d[-1],n));tn=unit(np.gradient(q,axis=0));nr=np.stack([-tn[:,1],tn[:,0]],1);q=q+nr*(.0022*np.sin(np.linspace(0,d[-1]/step*np.pi,n)))[:,None];c.set_line_width(w);c.move_to(*q[0])
    for p in q:c.line_to(*p)
    c.stroke();k=int(d[-1]/step)
    for i in range(k):
        j=int((i+.5)/k*n);sg=1 if i%2 else -1;a=np.arctan2(tn[j,1],tn[j,0]);p=q[j];spiral(c,*p,a+sg*.7,r*g.uniform(.75,1.1),sg,w*.8);j2=min(n-1,j+int(n/k*.35));a=np.arctan2(tn[j2,1],tn[j2,0]);leaf(c,*q[j2],a-sg*.9,r*.95);leaf(c,*q[j2],a+sg*.4,r*.7);p=q[j2]-nr[j2]*sg*r*1.25;c.arc(*p,w*.9,0,7);c.fill()
def rope(c,pts,w=.0024):
    A=np.array(pts,float);c.set_line_width(w);c.move_to(*A[0])
    for p in A[1:]:c.line_to(*p)
    c.stroke()
def tstar(c,x,y,r,k=8):
    a=np.pi/2+np.pi*np.arange(2*k)/k;rr=np.where(np.arange(2*k)%2==0,1,.28)*r;rr[2::4]*=.62
    for i,(b,q) in enumerate(zip(a,rr)):(c.move_to if i==0 else c.line_to)(x+np.cos(b)*q,y+np.sin(b)*q)
    c.close_path();c.fill()
def tflower(c,x,y,r,col,k=5,mid=(.98,.80,.35)):
    for i in range(k):a=2*np.pi*i/k+x*90;c.arc(x+np.cos(a)*r*.55,y+np.sin(a)*r*.55,r*.42,0,7);c.set_source_rgba(*col,1);c.fill()
    c.arc(x,y,r*.28,0,7);c.set_source_rgba(*mid,1);c.fill()
# ---------------------------------------------------------------- cloth
def folds(w,h,s,k=.10): return k*noise(w,h,4,3,s,True)+k*.6*noise(w,h,9,2.5,s+1,True)
def border(U,V,Lu,Lv,d,wd): e=np.minimum(np.minimum(U,1-U)*Lu,np.minimum(V,1-V)*Lv);return np.exp(-((e-d)/wd)**2)
def paint(key,w,h,p):
    U,V=uv(w,h);U=U.astype(np.float32);V=V.astype(np.float32);Lu,Lv=p.size;ro=np.full((h,w),.6,np.float32);sp=SPEC[CID].get(key)
    if key in('head','lid','ear','hand') or key.startswith('hair'):
        k=key; a,ht,ro=_old(key,w,h,p)
        if key.startswith('hair_lock') and CID!='1': ro=ro*0+.52
        return a,ht,ro
    if key in('leg','arm'):
        a=flat(w,h,T.SK);return mix(a,T.SKS,.22*noise(w,h,3,3,3)+.10*(1-V)*0+.12*np.exp(-((V-.5)/.25)**2)*(key=='leg')),0*ro,ro*0+.52
    if key in('shirt','collar','cuff','placket') and sp is None: sp='placket' if key=='placket' else 'white'
    if key=='heart_black' or(key=='pearl' and sp is None): return _old('heart_black' if key=='heart_black' else 'pearl',w,h,p)
    kind,_,col=sp.partition(':');col=C(*map(int,col.split(','))) if col else C(255,255,255); ht=np.zeros((h,w),np.float32); f=folds(w,h,sum(map(ord,key)))
    if kind in('wool','woolp'):
        a=flat(w,h,col)*(1+f*1.3)[...,None];ht=twill(w,h,Lu,Lv,.0015,.00005)+f*.004;ro=ro*0+.86
        if kind=='woolp':b=border(U,V,Lu,Lv,.0052,.0007);a=mix(a,col*2.1+.02,.38*b);ht-=.0003*border(U,V,Lu,Lv,.0052,.0011);a=mix(a,col*1.9+.02,.45*border(U,V,Lu,Lv,.0008,.0010))
        if key=='trouser':e=np.minimum(U,1-U)*Lu;a=mix(a,col*1.9+.02,.45*np.exp(-(e/.0010)**2));a=mix(a,col*.45,.35*np.exp(-((e-.004)/.002)**2));e=abs(U-.25)*Lu;a=mix(a,col*.4,.5*np.exp(-(e/.0012)**2))
        if key=='jacket':e=abs(U-.5)*Lu;a=mix(a,col*.35,.7*np.exp(-(e/.0010)**2));a=mix(a,col*1.8,.25*np.exp(-((e-.003)/.001)**2));ht-=.0006*np.exp(-(e/.0014)**2);b=np.minimum(U,1-U)*Lu;a=mix(a,col*2.0+.02,.35*np.exp(-((b-.013)/.0007)**2));a=mix(a,col*1.9+.02,.35*np.exp(-((V*Lv-.030)/.0007)**2))
        return a,ht,ro
    if kind in('white','cream','placket','pcollar'):
        base=C(250,246,245) if CID!='4' else C(253,246,234);sh=C(222,214,220) if CID!='4' else C(236,216,196);n=noise(w,h,6,3,8,True);a=mix(flat(w,h,base),sh,np.clip(.20-n*.32,0,.6));ht=twill(w,h,Lu,Lv,.0011,.00003)+n*.0010;ro=ro*0+.68
        if key=='sleeve':g=np.exp(-((V-.03)/.09)**2)+np.exp(-((V-.97)/.09)**2);n2=noise(w,h,30,2,9,True);a=mix(a,sh,np.clip((.5-n2*.7)*g,0,.8));ht+=n2*.0012*g;br=noise(w,h,14,18,5,True);a=a*(1+.018*br)[...,None];ro=ro*0+.48
        if key=='collar':b=border(U,V,Lu,Lv,.0060,.0007);a=mix(a,sh*.9,.5*b);ht-=.0003*b
        if key=='cuff':a=mix(a,sh,.35*np.exp(-((V-.55)/.03)**2))
        if key=='placket':a=mix(a,sh*.86,.7*(np.exp(-((U-.12)/.03)**2)+np.exp(-((U-.88)/.03)**2)))
        if key=='pcollar':
            s,c=canvas(Lu,Lv,w/Lu);g=np.random.default_rng(2);cols=[(.96,.60,.70),(.55,.70,.92),(.96,.72,.80),(.66,.78,.95),(.98,.86,.70)]
            c.set_source_rgba(.62,.76,.62,1)
            for i in range(26):x=Lu*(.05+i*.029);y=Lv*(.60+.07*np.sin(i*1.7));leaf(c,x,y,g.uniform(0,6.28),.0075);leaf(c,x,y,g.uniform(0,6.28),.0060)
            for i in range(26):x=Lu*(.05+i*.029);y=Lv*(.60+.07*np.sin(i*1.7));tflower(c,x,y,.0066 if i%2 else .0052,cols[i%5])
            q=alpha(s);q=cv2.resize(q,(w,h));a=q[...,2::-1]+a*(1-q[...,3:]);ht+=q[...,3]*.0009;b=np.exp(-((V-.90)/.008)**2);a=mix(a,sh*.9,.4*b)
        return np.clip(a,0,1),ht.astype(np.float32),ro
    if kind=='satin' or kind=='plush':
        a=flat(w,h,col);c1=abs(U-.5)*2;fo=noise(w,h,2.4,9,15);n=noise(w,h,5,4,3);lum=float(col.mean());amp=.30 if lum>.3 else .55
        if 'tail' in key or key in('tie','blueband','heart_blue'):e=np.minimum(np.minimum(U,1-U)*Lu,np.minimum(V,1-V)*Lv);a=a*(1+amp*(.25*n+.18*np.sin(V*7+n)))[...,None];a=mix(a,np.minimum(col*1.35+.05,1),.45*np.exp(-(e/.0016)**2));a=mix(a,col*.6,.35*np.exp(-((e-.0032)/.0008)**2));ht=.0008*n
        else:k=sm(.40,1.,c1);a=a*(1+amp*(.45*fo*k+.12*n))[...,None];a=mix(a,np.minimum(col*1.5+.08,1),.42*np.exp(-((c1-.42)/.17)**2)*np.exp(-((V-.60)/.22)**2));a=mix(a,col*.50,.45*sm(.72,1.,c1)*np.clip(.6-fo,0,1));e=np.minimum(V,1-V);a=mix(a,np.minimum(col*1.3+.04,1),.45*(e<.022));ht=.0014*fo*k
        ro=ro*0+(.36 if kind=='satin' else .78)
        if kind=='plush':a=a*(1+.03*noise(w,h,90,90,4,oct=2))[...,None];a=mix(a,np.minimum(col*1.3+.06,1),np.clip(.25*noise(w,h,3,3,9),0,.35))
        return np.clip(a,0,1),ht.astype(np.float32),ro
    if kind=='patent' or kind=='leather':
        a=flat(w,h,col);n=noise(w,h,5,4,3,True);a=a*(1+.10*n)[...,None];ro=ro*0+(.13 if kind=='patent' else .34)+.03*noise(w,h,20,10,18)
        if key in('shoe','boot'):
            hl=np.exp(-((V-.50)/.09)**2)*(np.exp(-((np.minimum(U,1-U)-.05)/.03)**2)+.4*np.exp(-((np.minimum(U,1-U)-.16)/.03)**2));a=mix(a,np.minimum(col*1.6+.16,1),.50*hl);a=mix(a,col*.5,.45*np.exp(-(V/.05)**2))
            if CID in'23':a=mix(a,np.minimum(col*1.7+.05,1),.4*(abs(V-.90)<.006)*(np.sin(U*Lu/.0022*np.pi)>0));ht=noise(w,h,70,40,17,True)*.00008
            if CID=='3':b=np.exp(-((V-.36)/.006)**2)*(np.minimum(U,1-U)<.20);a=mix(a,col*.3,.8*b);ht=ht-.0005*b
        else:e=np.minimum(U*Lu,(1-U)*Lu);a=mix(a,np.minimum(col*1.7+.06,1),.40*np.exp(-((e-.0022)/.0006)**2));ht-=.0004*np.exp(-((e-.0022)/.001)**2)
        return a,ht.astype(np.float32),ro
    if kind in('rubber','wood'):
        a=flat(w,h,col);t=1-abs(V-.5)*0;b=np.exp(-((V-.72)/.02)**2);a=mix(a,col*.5,.6*b);st=(abs(V-.86)<.012)*(np.sin(U*Lu/.004*np.pi)>0);a=mix(a,np.minimum(col*1.7+.05,1),.45*st);ht=-.0005*b
        if kind=='wood':a=a*(1+.10*noise(w,h,60,3,3,True))[...,None]
        return a,ht.astype(np.float32),ro*0+(.55 if CID!='1' else .7)
    if kind=='metal':
        n=.5+.5*np.sin(V*6.283+.6);a=flat(w,h,col)*(.70+.45*n)[...,None];a=mix(a,np.ones(3),.35*np.exp(-((V-.30)/.08)**2));return np.clip(a,0,1),ht,ro*0+.24,ro*0+.92
    if kind=='disc':
        d=np.hypot(U-.5,V-.5)*2;t=np.arctan2(V-.5,U-.5);r=.5+.5*np.cos(t*8);a=flat(w,h,col)*(.78+.26*np.exp(-((d-.80)/.10)**2)-.34*np.exp(-((d-.62)/.05)**2)+.16*r*(d<.55))[...,None];a=mix(a,np.ones(3),.55*np.exp(-(((U-.38)/.10)**2+((V-.64)/.08)**2)));ht=(.0006*r*(d<.5)-.0006*np.exp(-((d-.62)/.05)**2)).astype(np.float32);m=0 if key=='button' else .92;return np.clip(a,0,1),ht,ro*0+.27,ro*0+m
    if kind=='gem':d=np.hypot(U-.5,V-.5)*2;a=mix(flat(w,h,np.minimum(col*1.5+.1,1)),col*.5,np.clip(d*1.1,0,1));a=mix(a,np.ones(3),.8*np.exp(-(((U-.40)/.08)**2+((V-.62)/.08)**2)));return a,ht,ro*0+.10
    if kind=='pearl' or kind=='pearlflat':
        d=np.hypot(U-.5,V-.5)*2;a=mix(flat(w,h,C(255,250,244)),C(214,188,176),.55*sm(.35,1.05,d));a=mix(a,C(255,218,220),.20*np.exp(-((V-.35)/.14)**2));a=mix(a,np.ones(3),.9*np.exp(-(((U-.38)/.09)**2+((V-.66)/.08)**2)));return a,ht,ro*0+.18
    if kind=='petal':d=np.hypot(U-.5,V-.5)*2;a=mix(flat(w,h,np.minimum(col*1.06,1)),col*.80,.5*sm(.3,1.,d));return a,ht,ro*0+.5
    if kind=='tweed' or kind=='tweedp':
        x,y=U*Lu,V*Lv;pt=.0030;zz=abs(((x/.012)%1)-.5)*.012;hb=np.sin(2*np.pi*(y+zz*1.6)/max(pt,3*Lv/h));a=flat(w,h,col)*(1+.055*hb+f*.9+.05*noise(w,h,120,120,3,oct=2))[...,None];ht=.00012*hb+f*.003;ro=ro*0+.88
        if key=='shortscuff':
            P_=posmap(p,w,h);a=mix(a,col*.62,.6*np.exp(-((P_[...,2]-.4745)/.0016)**2))
        if key=='shorts' and Lv<.3:
            e=np.minimum(U,1-U)*Lu
            for c0 in(.004,.030):a=mix(a,col*.60,.55*np.exp(-((e-c0-.004)/.0016)**2));a=mix(a,np.minimum(col*1.2,1),.35*np.exp(-((e-c0)/.0014)**2))
        if kind=='tweedp':a=mix(a,col*.65,.5*border(U,V,Lu,Lv,.0045,.0008))
        return np.clip(a,0,1),ht.astype(np.float32),ro
    KN=C(238,224,202);KD=C(196,172,142);GR=C(104,118,66)
    if kind=='knit':
        P_=posmap(p,w,h);x,y=U*Lu,V*Lv;per=Lu/round(Lu/.066);xx=(x%per)-per/2;L=.046;H=np.zeros((h,w),np.float32)
        ph=2*np.pi*y/L
        for k in range(2):
            c0=.0085*np.sin(ph+np.pi*k);front=.5+.5*np.cos(ph+np.pi*k);b=np.clip(1-((xx-c0)/.0088)**2,0,1)**.6*(.55+.45*front);H=np.maximum(H,b)
        # small plaits between the cables and a purl ground
        x2=((x+per/2)%per)-per/2
        for k in range(2):c0=.0042*np.sin(2*np.pi*y/.021+np.pi*k);fr=.5+.5*np.cos(2*np.pi*y/.021+np.pi*k);H=np.maximum(H,.62*np.clip(1-((x2-c0)/.0045)**2,0,1)**.6*(.55+.45*fr))
        sx,sy=.0046,.0042;st=np.sin(2*np.pi*(y/sy+abs(((x/sx)%1)-.5)*1.1));Hh=H+.12*st+.05*noise(w,h,160,160,3,oct=2)
        a=mix(flat(w,h,KD),KN,np.clip(.42+.62*Hh,0,1.08));ht=(H*.0042+.00035*st).astype(np.float32);z=P_[...,2]
        if key=='knit':
            m=sm(.664,.656,z);r=np.sin(2*np.pi*x/.0085);a2=mix(flat(w,h,KD),KN,np.clip(.66+.30*r+.08*st,0,1))
            for z0 in(.622,.642):a2=mix(a2,GR*(1+.12*r[...,None]),sm(.0062,.0048,abs(z-z0)))
            a=mix(a,a2,m);ht=ht*(1-m)+(.0010*r+.0002*st)*m
        return np.clip(a,0,1),ht.astype(np.float32),ro*0+.92
    if kind in('rib','ribcuff','sock'):
        P_=posmap(p,w,h);q=(V*Lv) if kind=='rib' and Lu<Lv else U*Lu;per=.0085 if kind!='sock' else .0098;r=np.sin(2*np.pi*q/per);st=np.sin(2*np.pi*(U*Lu+V*Lv)/.0040)*.4;a=mix(flat(w,h,KD if kind!='sock' else C(214,194,170)),KN if kind!='sock' else C(248,238,222),np.clip(.66+.30*r+.08*st,0,1));ht=.0010*r+.0001*st
        if kind=='ribcuff':
            d=(P_[...,0]-P.SH[0])*np.sqrt(.5)-(P_[...,2]-P.SH[2])*np.sqrt(.5)
            for t0 in(.361,.379):a=mix(a,GR*(1+.12*r[...,None]),sm(.0060,.0046,abs(d-t0)))
        if kind=='sock':
            for z0 in(.343,.322):a=mix(a,GR*(1+.12*r[...,None]),sm(.0050,.0036,abs(P_[...,2]-z0)))
        return np.clip(a,0,1),ht.astype(np.float32),ro*0+.90
    if kind=='sockw':r=np.sin(2*np.pi*U*Lu/.0060);n=noise(w,h,8,8,3,True);a=mix(flat(w,h,C(255,248,246)),C(238,218,220),np.clip(.22-.14*r-.2*n,0,1));return a,(.0004*r).astype(np.float32),ro*0+.85
    if kind=='lace':
        c0=col;x,y=U*Lu,V*Lv;per=Lu/max(4,round(Lu/.0185));xx=abs(((x/per)%1)-.5)*per;yb=y;a=flat(w,h,c0);dk=c0*C(226,196,196) if CID=='4' else c0*.8;H=np.ones((h,w),np.float32)
        def hole(cx,cy,r,soft=.0005):
            nonlocal H;d=np.hypot(xx-cx,yb-cy);H=np.minimum(H,sm(r-soft,r+soft,d))
        s_=min(1.,Lv/.045);hole(0,.0105*s_,.0030*s_);hole(.0052,.0072*s_,.0016*s_);hole(.0052,.0140*s_,.0016*s_);hole(0,.0195*s_,.0022*s_);hole(per/2,.0105*s_,.0020*s_);hole(per/2,.0190*s_,.0024*s_);hole(per*.25,.0245*s_,.0014*s_)
        yy=y-.0290*s_;up=yy>0;gx=((x/.0052+(np.floor(yy/.0045)%2)*.5)%1-.5)*.0052;gy=((yy/.0045)%1-.5)*.0045;H=np.where(up,np.minimum(H,.35+.65*sm(.0010,.0016,np.hypot(gx,gy))),H)
        a=mix(a,dk*.78,.72*(1-H));n=noise(w,h,40,1.5,3,True);a=a*(1+.05*n)[...,None];e=np.exp(-((y-.0022)/.0011)**2);a=mix(a,np.minimum(c0*1.06,1),.6*e);a=mix(a,dk*.85,.30*sm(.72,1.,V));ht=(H*.0008+n*.0010).astype(np.float32);return np.clip(a,0,1),ht,ro*0+.80
    if kind=='bluefloral':
        base=C(172,192,236);s,c=canvas(Lu,Lv,w/Lu);g=np.random.default_rng(3)
        for i in range(int(Lu*Lv*5200)):x,y=g.uniform(0,Lu),g.uniform(0,Lv);k=i%3;(c.set_source_rgba(.62,.76,.72,1),leaf(c,x,y,g.uniform(0,6.3),.0075)) if k==2 else tflower(c,x,y,g.uniform(.0045,.0068),[(.99,.94,.96),(.97,.70,.80)][k])
        q=cv2.resize(alpha(s),(w,h));n=noise(w,h,46,1.3,3,True);a=q[...,2::-1]+flat(w,h,base)*(1-q[...,3:]);a=a*(1+.13*n)[...,None];a=mix(a,base*.7,.5*sm(.65,1.,V));a=mix(a,np.minimum(base*1.25,1),.5*(V*Lv<.004));return np.clip(a,0,1),(n*.0012).astype(np.float32),ro*0+.6
    if kind=='pinkp':
        n=noise(w,h,4,14,3) if key=='sash' else noise(w,h,3,6,3);a=flat(w,h,col)*(1+.10*n)[...,None];a=mix(a,col*.70,.5*border(U,V,Lu,Lv,.0036,.0006));a=mix(a,np.minimum(col*1.2,1),.4*border(U,V,Lu,Lv,.0008,.0012))
        return np.clip(a,0,1),(n*.0010).astype(np.float32),ro*0+.58
    if kind=='skirt':
        col=C(242,160,182);P_=posmap(p,w,h);th=np.arctan2(P_[...,0],-P_[...,1]);fo=P.fold(th,P_[...,2]);a=flat(w,h,col)*(1+np.clip(fo*13,-.30,.22))[...,None];g=noise(w,h,60,1.6,3,True)*sm(.80,1.,V);a=a*(1+.14*g)[...,None];n=noise(w,h,40,16,6,True);a=mix(a,np.minimum(col*1.22,1),np.clip(.20*n,0,.3));s,c=canvas(Lu,Lv,w/Lu);r_=np.random.default_rng(8);c.set_source_rgba(.99,.86,.88,.55)
        for i in range(150):x,y=r_.uniform(0,Lu),r_.uniform(0,Lv);leaf(c,x,y,r_.uniform(0,6.3),.0060)
        c.set_source_rgba(1,.95,.93,.9)
        for i in range(110):c.arc(r_.uniform(0,Lu),r_.uniform(0,Lv*.9),.0013,0,7);c.fill()
        q=cv2.resize(alpha(s),(w,h));a=q[...,2::-1]+a*(1-q[...,3:]);return np.clip(a,0,1),(g*.0012).astype(np.float32),ro*0+.50
    if kind=='velvet': return velvet(key,w,h,p,U,V,Lu,Lv)
    raise KeyError(key)
def velvet(key,w,h,p,U,V,Lu,Lv):
    P_=posmap(p,w,h);n=noise(w,h,7 if key in('velvet','vsleeve') else 4,5,21,True);m=noise(w,h,90,90,22,oct=2);a=mix(flat(w,h,NAVY*.62),NAVY*1.30,np.clip(.45+.36*n,0,1));a=mix(a,C(66,84,160),np.clip(.20*(n-.25),0,.22));a=a*(1+.09*m)[...,None];ht=(n*.0022+m*.00006).astype(np.float32);ppm=min(4200,w/Lu*1.15)
    E=np.zeros((h,w),np.float32)
    if key=='velvet':
        s,c=canvas(.44,.56,ppm,-.22,.59);c.set_source_rgba(1,1,1,1)          # back
        for k in(1,-1):
            c.save();c.scale(k,1)
            vine(c,[(.060,1.000),(.100,.985),(.128,.955),(.134,.925),(.128,.895)],seed=1);vine(c,[(.145,.985),(.150,.955),(.147,.920)],w=.0011,step=.013,r=.0045,seed=2)
            rope(c,[(.012,.618),(.150,.618)]);rope(c,[(.004,.745),(.012,.700),(.012,.618)]);vine(c,[(.018,.625),(.055,.632),(.095,.628),(.140,.630)],seed=3,r=.0070);vine(c,[(.018,.628),(.020,.665),(.012,.715)],seed=4,step=.013,r=.0052);vine(c,[(.030,.640),(.050,.660),(.064,.650)],seed=5,r=.0055,step=.012)
            rope(c,[(.150,.618),(.128,.690),(.112,.745)]);vine(c,[(.142,.630),(.128,.670),(.112,.720)],seed=6,step=.013,r=.0050);c.restore()
        B=alpha(s)[...,3];s,c=canvas(.44,.56,ppm,-.22,.59);c.set_source_rgba(1,1,1,1)
        for k in(1,-1):
            c.save();c.scale(k,1);tstar(c,.132,.655,.017);vine(c,[(.120,.636),(.140,.634),(.160,.642)],seed=7,step=.012,r=.0050);rope(c,[(.150,.985),(.158,.940),(.156,.900)],.0016);c.restore()
        F=alpha(s)[...,3];x,z=P_[...,0],P_[...,2];mx=((x+.22)*ppm).astype(np.float32);my=((.59+.56-z)*ppm).astype(np.float32);e=lambda I:cv2.remap(I,mx,my,cv2.INTER_LINEAR);E=np.where(P_[...,1]>0,e(B),e(F))
        eU=np.minimum(U,1-U)*Lu;tw=.75+.25*np.sin(V*Lv/.0026*np.pi);E=np.maximum(E,np.exp(-((eU-.0115)/.0016)**4)*tw);tw=.75+.25*np.sin(U*Lu/.0026*np.pi);E=np.maximum(E,np.exp(-((V*Lv-.028)/.0015)**4)*tw)
        d=np.exp(-(abs(U-.5)*Lu/.0012)**2);a=mix(a,NAVY*.3,.7*d)
    elif key!='vsleeve':
        tw=.75+.25*np.sin((U*Lu+V*Lv)/.0026*np.pi);bd=border(U,V,Lu,Lv,.0062 if key!='vcuff' else .004,.0015)
        s,c=canvas(Lu,Lv,ppm);c.set_source_rgba(1,1,1,1)
        if key=='vlapel':
            E=np.maximum(E,bd*tw);X=lambda q,v:(Lu*q,Lv*v);vine(c,[X(.56,.10),X(.46,.25),X(.54,.40),X(.46,.55),X(.52,.70),X(.46,.86)],seed=11,step=.0145,r=.0062,w=.0014)
        elif key=='vcollar':E=np.maximum(E,np.exp(-((V-.90)*Lv/.0016)**4)*tw);tstar(c,Lu*.10,Lv*.66,.0095);vine(c,[(Lu*.99,Lv*.66),(Lu*.90,Lv*.70),(Lu*.82,Lv*.64),(Lu*.74,Lv*.68)],seed=12,step=.012,r=.0052)
        elif key=='vcuff':
            for v0 in(.30,.40):E=np.maximum(E,np.exp(-((V-v0)*Lv/.0015)**4)*tw)
            E=np.maximum(E,np.exp(-((V-.62)*Lv/.0015)**4)*tw)
            for k in range(4):x0=Lu*k/4;y0=Lv*.50;vine(c,[(x0+.004,y0-.006),(x0+Lu*.08,y0+.007),(x0+Lu*.17,y0-.006),(x0+Lu*.245,y0+.006)],seed=13+k,step=.0125,r=.0052);tstar(c,x0+Lu*.125,y0,.0110,4)
        elif key in('vepaulette','vflap'):E=np.maximum(E,bd*tw);(vine(c,[(Lu*.2,Lv*.5),(Lu*.5,Lv*.6),(Lu*.8,Lv*.5)],seed=17,step=.011,r=.0050) if key=='vepaulette' else None)
        E=np.maximum(E,cv2.resize(alpha(s)[...,3],(w,h),interpolation=cv2.INTER_AREA))
    E=np.clip(E,0,1);sh=noise(w,h,130,130,31,oct=2);sil=mix(flat(w,h,C(196,190,190)),C(246,240,232),np.clip(.5+.7*sh,0,1));a=mix(a,NAVY*.22,.55*np.clip(cv2.GaussianBlur(E,(0,0),2.2)-E*.2,0,1));a=mix(a,sil,E)
    return np.clip(a,0,1),(ht+cv2.GaussianBlur(E,(0,0),.8)*.0011).astype(np.float32),np.where(E>.4,.34,.82).astype(np.float32),(E*.75).astype(np.float32)
