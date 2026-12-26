"""Paint albedo / height / roughness per UV island, pack three atlases, derive tangent-space normals and bake vertex AO."""
import numpy as np,cv2,cairocffi as cairo
from core import *
import model
R=np.random.default_rng(5)
def C(*c): return np.array(c,np.float32)/255
def mix(a,b,t): t=np.asarray(t,np.float32)[...,None]; return a*(1-t)+b*t
def uv(w,h): return np.meshgrid((np.arange(w)+.5)/w,1-(np.arange(h)+.5)/h) # v up
def noise(w,h,fx,fy,seed=0,wrap=False,oct=3):
    r=np.random.default_rng(seed); o=np.zeros((h,w),np.float32);a=1;t=0
    for k in range(oct):
        gx,gy=max(2,int(fx*2**k)),max(2,int(fy*2**k)); g=r.standard_normal((gy+3,gx+3)).astype(np.float32)
        if wrap: g[:,gx:]=g[:,:gx+3-gx]
        mx,my=np.meshgrid(np.linspace(1 if not wrap else 0,gx if wrap else gx+1,w,dtype=np.float32),np.linspace(1,gy+1,h,dtype=np.float32)); o+=a*cv2.remap(g,mx,my,cv2.INTER_CUBIC);t+=a;a*=.5
    return o/t
def twill(w,h,Lu,Lv,pitch=.0011,amp=.00006):
    U,V=uv(w,h); p=max(pitch,3.2*max(Lu/w,Lv/h)); return amp*np.sin(2*np.pi*(U*Lu+V*Lv)/p).astype(np.float32)
HAIRC=(C(54,32,27),C(103,66,55),C(172,122,104))
def flat(w,h,c): return np.broadcast_to(c.astype(np.float32),(h,w,3)).copy()
EYE_SCALE=1. # raised for the small on-screen version
BLK=C(29,25,27); IV=C(249,238,233); IVS=C(226,208,200); SK=C(253,216,203); SKS=C(243,178,160)

# ---------------------------------------------------------------- face, painted on a front projection at 9 px/mm
def face_canvas():
    S=9000; x0,x1,z0,z1=-.125,.125,1.262,1.532; W,H=int((x1-x0)*S),int((z1-z0)*S)
    base=np.zeros((H,W,4),np.uint8); sf=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H); c=cairo.Context(sf); c.translate(-x0*S,z1*S); c.scale(S/1000,-S/1000) # units: mm, z up
    def soft(paint,blur):
        s2=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H);k=cairo.Context(s2);k.translate(-x0*S,z1*S);k.scale(S/1000,-S/1000);paint(k)
        a=np.frombuffer(s2.get_data(),np.uint8).reshape(H,W,4).copy(); q=4; m=cv2.resize(a,(W//q,H//q),interpolation=cv2.INTER_AREA); m=cv2.GaussianBlur(m,(0,0),blur*S/1000/q); m=cv2.resize(m,(W,H),interpolation=cv2.INTER_LINEAR)
        s3=cairo.ImageSurface.create_for_data(bytearray(m.tobytes()),cairo.FORMAT_ARGB32,W,H); c.save();c.identity_matrix();c.set_source_surface(s3);c.paint();c.restore()
    def ell(k,x,y,a,b,col): k.save();k.translate(x,y);k.scale(a,b);k.arc(0,0,1,0,7);k.restore();k.set_source_rgba(*[v/255 for v in col[:3]],col[3]);k.fill()
    def path(k,pts,close=True):
        P=np.array(pts,float); n=len(P); k.move_to(*P[0])
        rng_=range(n if close else n-1)
        for i in rng_:
            p0=P[(i-1)%n] if close or i>0 else P[i];p1=P[i];p2=P[(i+1)%n];p3=P[(i+2)%n] if close or i+2<n else p2
            k.curve_to(*(p1+(p2-p0)/6),*(p2-(p3-p1)/6),*p2)
    Z=1398.5
    # blush, eye-socket and nose tint
    def bl(k):
        for s in(1,-1): ell(k,s*61,1360,25,15,(246,150,140,.40)); ell(k,s*58,1361,14,8,(248,140,132,.12))
        ell(k,0,1353,9,6,(244,160,146,.45)); ell(k,0,1311,13,2.6,(238,160,146,.45))
    soft(bl,5.5)
    def sh(k):
        for s in(1,-1): ell(k,s*51,Z+9,34,26,(240,165,146,.42)); ell(k,s*51,Z-15,29,16,(243,160,146,.32))
    soft(sh,4)
    for s in(1,-1):
        c.save();c.translate(s*48.3,Z);c.scale(s*EYE_SCALE,EYE_SCALE)
        T=lambda p:p
        eye=[(-21.5,-2),(-18.5,9.5),(-10,18.5),(2,21.6),(14,19.6),(24,13.0),(31.5,3.5),(28,-8.5),(19,-17.5),(8,-21.7),(-4,-22),(-14.5,-16)]
        # crease and socket line
        c.set_line_cap(cairo.LINE_CAP_ROUND); path(c,[(-20,9),(-12,22),(2,27.5),(17,26),(30,17.5),(37,9)],False); c.set_source_rgba(.80,.46,.40,.55);c.set_line_width(1.0);c.stroke()
        c.save(); path(c,eye); c.clip(); g=cairo.LinearGradient(0,22,0,-22);g.add_color_stop_rgb(0,.80,.74,.75);g.add_color_stop_rgb(.35,.975,.955,.955);g.add_color_stop_rgb(1,.99,.975,.97);c.set_source(g);c.paint()
        # iris
        ir=21.0; c.save();c.scale(1,1.03); c.arc(0,-.4,ir,0,7);c.clip()
        g=cairo.LinearGradient(0,ir,0,-ir)
        for t,col in((0,(34,24,24)),(.36,(52,37,35)),(.58,(76,54,46)),(.82,(118,90,76)),(1,(138,109,94))): g.add_color_stop_rgb(t,*[v/255 for v in col])
        c.set_source(g);c.paint()
        for i in range(84):
            a=i/84*2*np.pi+R.uniform(-.02,.02);r0,r1=R.uniform(9.5,12),R.uniform(15.5,19); lt=np.sin(a)<.2
            c.move_to(r0*np.cos(a),r0*np.sin(a));c.line_to(r1*np.cos(a),r1*np.sin(a));c.set_line_width(R.uniform(.25,.6));c.set_source_rgba(*((.80,.68,.58,.34) if lt else (.12,.08,.08,.30)));c.stroke()
        g=cairo.RadialGradient(0,-15,1,0,-13,13);g.add_color_stop_rgba(0,.93,.80,.68,.50);g.add_color_stop_rgba(1,.8,.65,.55,0);c.set_source(g);c.paint()
        c.arc(0,0,ir,0,7);c.set_source_rgba(.10,.065,.065,1);c.set_line_width(2.6);c.stroke()
        c.arc(0,.8,10.8,0,7);c.set_source_rgb(.045,.03,.035);c.fill(); c.restore()
        # lid shadow over the ball
        path(c,[(-24,8),(-10,14.5),(2,16.6),(14,14.6),(25,8.5),(34,3),(34,40),(-30,40)]);c.set_source_rgba(.10,.05,.06,.42);c.fill()
        c.restore()
        # catch lights: same side on both eyes
        c.scale(s,1); 
        ell(c,-4.4,8.6,3.9,4.3,(255,255,255,1)); ell(c,9.6,6.6,1.7,1.4,(255,245,240,.85)); ell(c,-12.5,6.6,1.5,1.1,(255,240,235,.75)); ell(c,8.4,-10.5,2.3,1.9,(255,238,226,.80)); ell(c,-8.5,-13.6,1.2,1.0,(255,238,226,.7)); c.scale(s,1)
        # lower lid line and lashes
        path(c,[(33,1.5),(28.5,-9),(19.3,-18),(8,-22.3),(-4,-22.6),(-15,-16.6)],False);c.set_source_rgba(.62,.33,.29,.75);c.set_line_width(1.1);c.stroke()
        for (x,z),(dx,dz) in zip([(30,-6.5),(26.5,-11.5),(22,-16),(16.5,-19.6),(10.5,-22),(4,-23),(-2.5,-22.9)],[(5.2,-2.6),(4.8,-3.8),(3.8,-4.6),(2.6,-4.6),(1.6,-4.2),(.8,-3.6),(0,-3)]):
            c.move_to(x-.7,z+.2);c.curve_to(x+dx*.4,z+dz*.35,x+dx*.8,z+dz*.7,x+dx,z+dz);c.curve_to(x+dx*.6,z+dz*.75,x+dx*.3,z+dz*.5,x+.7,z+.5);c.set_source_rgba(.42,.22,.20,.85);c.fill()
        # upper lash band with wing
        path(c,[(-23,-3.2),(-20.3,9.8),(-11.5,20.2),(2,24.6),(16,23.4),(27.5,17.2),(37,11.2),(47,8.6),(40,4.4),(33.2,1.6),(30.5,5.2),(23.5,11.5),(13.5,17.8),(2,20.0),(-9.6,17.0),(-18.0,8.2),(-21.6,-2.4)]);c.set_source_rgb(.115,.062,.062);c.fill()
        for (x,z,dx,dz,w) in[(37,9.5,12,3.6,2.2),(32,14,11,8.2,2.1),(26,18.2,8.8,10.2,1.9),(18.5,21.8,6,10,1.6),(10,23.6,3.2,8.6,1.35),(1.5,24,.6,7.2,1.15),(-7,21.5,-1.8,6,1.0),(-14,16.5,-3.6,4.8,.8)]:
            n=np.array([-dz,dx])/np.hypot(dx,dz)*w; c.move_to(x+n[0],z+n[1]);c.curve_to(x+dx*.5+n[0]*.5,z+dz*.30+n[1]*.5,x+dx*.85,z+dz*.7,x+dx,z+dz);c.curve_to(x+dx*.7-n[0]*.2,z+dz*.45-n[1]*.3,x+dx*.4-n[0]*.8,z+dz*.15-n[1]*.8,x-n[0],z-n[1]);c.set_source_rgb(.115,.062,.062);c.fill()
        c.restore()
        # brow
        def br(k):
            k.save();k.scale(s,1);path(k,[(24,1441.5),(33,1446.8),(46,1450.2),(60,1448.8),(74,1442.0),(80,1437.0),(71,1439.6),(59,1443.2),(46,1443.4),(34,1441.0)]);k.set_source_rgba(.33,.215,.195,1);k.fill();k.restore()
        soft(br,1.0)
        for i in range(34):
            t=i/33; x=26+t*50; z=1442+7*np.sin(np.pi*(t*.72+.12))-3*t; c.move_to(s*x,z-1.5);c.line_to(s*(x+4.5),z+2.0-3.2*t);c.set_line_width(.5);c.set_source_rgba(.29,.18,.165,.42);c.stroke()
    # nose
    def ns(k):
        for s in(1,-1): ell(k,s*6.6,1347.3,2.6,1.5,(196,98,88,.75))
        ell(k,0,1345.6,7,1.4,(226,140,126,.5))
    soft(ns,.8); soft(lambda k:ell(k,-1.0,1357.5,2.6,2.4,(255,246,240,.9)),1.1)
    # mouth
    M=1325.0; up=[(-28,M+3.2),(-17,M+4.4),(-7,M+7.4),(0,M+5.6),(7,M+7.4),(17,M+4.4),(28,M+3.2),(15,M-.6),(5,M-1.2),(0,M-2.2),(-5,M-1.2),(-15,M-.6)]
    lo=[(-23,M+1.2),(-14,M-.8),(-5,M-1.3),(0,M-2.3),(5,M-1.3),(14,M-.8),(23,M+1.2),(14,M-8.4),(6,M-12.2),(-6,M-12.2),(-14,M-8.4)]
    path(c,lo);g=cairo.LinearGradient(0,M,0,M-12);g.add_color_stop_rgb(0,.90,.40,.43);g.add_color_stop_rgb(1,.965,.55,.55);c.set_source(g);c.fill()
    path(c,up);g=cairo.LinearGradient(0,M+7,0,M-2);g.add_color_stop_rgb(0,.955,.56,.55);g.add_color_stop_rgb(1,.86,.36,.39);c.set_source(g);c.fill()
    path(c,[(-29,M+3.6),(-20,M+1.0),(-12,M-.5),(-5,M-1.2),(0,M-2.2),(5,M-1.2),(12,M-.5),(20,M+1.0),(29,M+3.6)],False);c.set_line_width(1.0);c.set_source_rgba(.52,.17,.19,.95);c.stroke()
    for s in(1,-1): c.move_to(s*27,M+2.8);c.line_to(s*30.5,M+4.8);c.set_line_width(1.3);c.set_source_rgba(.50,.22,.21,.8);c.stroke()
    soft(lambda k:(ell(k,-5,M-6.2,6.5,1.1,(255,236,232,.75)),ell(k,7,M-6.0,2.2,.8,(255,236,232,.6))),.55)
    a=np.frombuffer(sf.get_data(),np.uint8).reshape(H,W,4).astype(np.float32)/255
    return a,(x0,z1,S)   # premultiplied BGRA
def posmap(p,w,h):
    iu=np.interp((np.arange(w)+.5)/w,p.us,np.arange(len(p.us))).astype(np.float32); v=1-(np.arange(h)+.5)/h
    o=np.argsort(p.vs); iv=np.interp(v,p.vs[o],np.arange(len(p.vs))[o]).astype(np.float32); mx,my=np.meshgrid(iv,iu.astype(np.float32)); 
    mx,my=np.meshgrid(iu,iv); return cv2.remap(p.grid.astype(np.float32),my,mx,cv2.INTER_LINEAR)

def paint(key,w,h,p):
    U,V=uv(w,h);U=U.astype(np.float32);V=V.astype(np.float32); Lu,Lv=p.size; Z0=np.zeros((h,w),np.float32); rough=np.full((h,w),.6,np.float32); ht=Z0.copy()
    if key=='head':
        P=posmap(p,w,h); x,y,z=P[...,0],P[...,1],P[...,2]; a=flat(w,h,SK)
        a=mix(a,SKS,.55*sm(1.292,1.262,z)*sm(-.10,-.02,y)*(z>1.2)); a=mix(a,SKS,.50*sm(1.275,1.235,z)); a=mix(a,SKS,.38*sm(1.485,1.528,z)*(y<0)); a=mix(a,SKS,.35*sm(.080,.105,abs(x))*(y<.02))
        cv,(x0,z1,S)=face_canvas(); f=cv2.remap(cv,((x-x0)*S).astype(np.float32),((z1-z)*S).astype(np.float32),cv2.INTER_AREA if False else cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT); f=f*((y<-.012)&(z>1.284-0*z))[...,None]
        a=f[...,2::-1]+a*(1-f[...,3:]); rough=.52+.03*noise(w,h,60,40,1)
        def el(cx,cz,rx,rz): return ((abs(x)-cx)/rx)**2+((z-cz)/rz)**2
        rough=np.where((el(.0505,1.3985,.0285,.0215)<1)&(y<0),.12,rough); rough=np.where((el(0,1.3225,.024,.0085)<1)&(y<0),.30,rough); ht=.00003*noise(w,h,160,120,2)
        return a,ht,rough.astype(np.float32)
    if key=='lid': #
        a=mix(flat(w,h,SK),C(243,170,155),.30); e=np.sqrt(np.clip(1-(U*2-1)**2*.93,0,1)); d=V; a=mix(a,C(226,140,126),.35*np.exp(-((V-.45)/.3)**2))
        a=mix(a,C(34,18,18),sm(.20,.14,d)); 
        for i in range(9): u0=.10+i*.1; a=mix(a,C(34,18,18),(abs(U-u0-(V-.1)*(u0-.5)*.5)<.012*(1-V/.42))&(V<.36)) if False else a
        return a,ht,rough*0+.5
    if key=='ear':
        a=flat(w,h,SK); rr=V if p.vs[0]<p.vs[-1] else 1-V; t=1-V; d=np.exp(-((V-.80)/.16)**2) if p.vs[-1]>p.vs[0] else np.exp(-((V-.2)/.16)**2); a=mix(a,C(236,150,134),.62*d); return a,ht,rough*0+.52
    if key=='hand':
        a=flat(w,h,SK); fin=sm(.50,.96,U); a=mix(a,C(247,168,154),.55*sm(.62,.98,U)); a=mix(a,SKS,.35*np.exp(-((U-.50)/.05)**2)*(V>.5)); 
        for j in range(4): a=mix(a,C(238,158,142),.40*np.exp(-(((U-.505)/.018)**2+(((V-.5)-(.25+(j-1.5)*.00975/.075*.40))/.016)**2))*(V>.5))
        a=mix(a,C(246,182,168),.35*(V<.5)); return a,ht,rough*0+.52
    if key=='leg':
        P=posmap(p,w,h); z=P[...,2]; f=P[...,1]<0; a=flat(w,h,SK); a=mix(a,SKS,.55*sm(.56,.68,z)); a=mix(a,C(247,170,154),.50*np.exp(-((z-.492)/.024)**2)*sm(.0,-.03,P[...,1])); a=mix(a,SKS,.28*np.exp(-((z-.470)/.010)**2)*sm(.0,-.03,P[...,1])); a=mix(a,SKS,.45*sm(.445,.425,z))
        return a,ht,rough*0+.52
    # ---- cloth
    if key in('torso','sleeve','collar','cuff','placket','frill','petticoat','sock','sockband','lining','lace'):
        a=flat(w,h,IV); ht=twill(w,h,Lu,Lv,.0010,.00003); rough=rough*0+.72; 
        if key=='torso':
            P=posmap(p,w,h); z=P[...,2]; g=np.exp(-((z-1.045)/.030)**2); n=noise(w,h,46,2,3,True); ht=ht+n*.0011*g; a=mix(a,IVS,np.clip(.42*g*(.5-n*.7),0,1)); m=noise(w,h,9,3,4,True); ht=ht+m*.0012*(1-g)*.8; a=mix(a,IVS,np.clip(.22-m*.35,0,.5)*(1-g*.5)); a=mix(a,C(216,190,182),.35*sm(1.045,1.028,z))
        if key=='sleeve':
            t=V if p.vs[-1]>p.vs[0] else 1-V; t=1-V if p.vs[0]>p.vs[-1] else V; gc=sm(.80,.97,t); gs=sm(.26,.08,t); n=noise(w,h,30,2,6,True); n2=noise(w,h,7,2.2,7,True); ht=ht+n*.0013*(gc+gs*.7)+n2*.0016*(1-gc)*.7
            a=mix(a,IVS,np.clip((.45-n*.8)*gc+(.30-n*.6)*gs*.7,0,.75)); a=mix(a,IVS,np.clip(.16-n2*.38,0,.5)*(1-gc))
        if key in('cuff','sockband'): s_=np.sin(U*2*np.pi*(48 if key=='cuff' else 60)); ht=ht+.0005*s_; a=mix(a,IVS,.30-.28*s_)
        if key in('frill','petticoat'):
            n=48 if key=='petticoat' else 20; s_=noise(w,h,n*2,1.2,8,True); t=V if key!='petticoat' else 1-V; ht=ht+.0010*s_*t; a=mix(a,IVS,np.clip(.30-.45*s_,0,.8)*(.35+.65*t)); e=np.exp(-((V-.07)/.018)**2); a=mix(a,C(214,190,182),.55*e); ht=ht-.0004*e; a=mix(a,C(224,200,192),.5*sm(.80,1.,t))
        if key=='placket':
            a=mix(a,IVS,.75*(np.exp(-((U-.13)/.03)**2)+np.exp(-((U-.87)/.03)**2)))
            for k in(.10,.33,.56): d=np.hypot((U-.5)*Lu,(V-k)*Lv); a=mix(a,C(238,226,220),d<.0040);a=mix(a,C(205,178,170),(abs(d-.0041)<.0005)); ht=ht+.0010*(d<.0040); [None]
        if key=='sock':
            r=np.sin(U*2*np.pi*34); ht=ht+.00055*r; a=mix(a,C(234,218,212),.32-.30*r); P=posmap(p,w,h); a=mix(a,IVS,.5*sm(.41,.424,P[...,2]))
        if key=='collar':
            q=1-V if p.vs[0]<p.vs[-1] else V; a=mix(a,IVS,.45*sm(.86,1.,V)*0+.32*np.exp(-((V-.95)/.012)**2)); e=np.exp(-((V-.945)/.008)**2); ht=ht-.0005*e; a=mix(a,IVS,.45*sm(.32,.12,V))
        if key=='lace':
            k=24; d=np.hypot((abs(((U*k)%1)-.5))*Lu/k,(V-.62)*Lv); hole=d<.0017; ht=ht+.0010*np.exp(-((d-.0026)/.0008)**2); a=mix(a,C(190,160,152),hole*.85); d2=np.hypot((abs(((U*k*2)%1)-.5))*Lu/k/2,(V-.30)*Lv); a=mix(a,C(200,172,164),(d2<.0008)*.8); a=mix(a,IVS,.7*np.exp(-((V-.10)/.05)**2)+.4*np.exp(-((V-.93)/.03)**2)); ht=ht+.0006*np.sin(U*2*np.pi*k*4)*(V>.85)
        if key=='lining': a=mix(a,IVS,.45)
        return a,ht.astype(np.float32),rough
    if key=='plaid':
        nu=20; nv=3.4; 
        def st(t):
            t=t%1; o=.42*((t>.27)&(t<.73)); 
            for c_ in(.355,.5,.645): o=np.where(abs(t-c_)<.036,.92,o)
            return np.where(abs(t-.02)<.018,.34,o).astype(np.float32)
        P=posmap(p,w,h); th=np.arctan2(P[...,0],-P[...,1]); a_=st(U*nu+.5+noise(w,h,40,120,9)*.004); b_=st(V*nv+.10+noise(w,h,220,14,10)*.004)
        hu=noise(w,h,1100,8,11,oct=2); hv=noise(w,h,12,260,12,oct=2); tw=.5+.5*np.sign(np.sin(2*np.pi*(U*Lu+V*Lv)/.0032)); 
        a_=np.clip(a_+hu*.22*(a_>.1),0,1); b_=np.clip(b_+hv*.22*(b_>.1),0,1); c_=np.clip(.5*(a_+b_)+(tw-.5)*(a_-b_)*.35,0,1)
        a=mix(mix(flat(w,h,C(38,33,35)),C(126,113,111),np.clip(c_*2,0,1)),C(236,224,218),np.clip(c_*2-1,0,1)); f=model.fold(th,P[...,2]); a=a*(1+np.clip(f*11,-.30,.10))[...,None]; a=mix(a,BLK*.8,(V<.016)*1.); ht=twill(w,h,Lu,Lv,.0020,.00010); return a,ht,rough*0+.80
    if key in('panel','panel_side','waist','strapcloth','ribbon','ribbon_tail'):
        a=flat(w,h,BLK); ht=twill(w,h,Lu,Lv,.0014,.00006); rough=rough*0+.82; n=noise(w,h,5,3,13); a=a*(1+.10*n)[...,None]; ed=np.minimum(U*Lu,(1-U)*Lu)
        if key.startswith('panel'):
            P=posmap(p,w,h); th=np.arctan2(P[...,0],-P[...,1]); f=model.fold(th,P[...,2]); a=a*(1+np.clip(f*20,-.42,.50))[...,None]; d=(V-.03)*Lv; e=np.minimum(ed,np.maximum(d,0)); st_=(abs(e-.0052)<.0007); a=mix(a,C(70,62,65),st_*.55); ht=ht-.0003*np.exp(-((e-.0052)/.0010)**2); a=mix(a,C(78,70,72),.55*(e<.0012))
            pl=noise(w,h,14,1.2,14); ht=ht+.0011*pl*sm(.70,1.,V); a=a*(1+.22*pl*sm(.65,1.,V))[...,None]
        elif key=='waist': 
            for k in(.10,.90): ht=ht-.0004*np.exp(-((V-k)/.012)**2); a=mix(a,C(74,66,68),.45*(abs(V-k)<.010))
        elif key=='strapcloth':
            e=np.minimum(U,1-U); a=mix(a,C(78,70,72),.5*(abs(e-.17)<.018)); ht=ht-.0003*np.exp(-((e-.17)/.02)**2)
        else:
            rough=rough*0+.58; a=a*1.12; ht=ht*0; 
            if key=='ribbon':
                c1=np.abs(U-.5)*2; fo=noise(w,h,2.2,9,15); k=sm(.45,1.,c1); ht=ht+.0016*fo*k; a=a*(1+.45*fo*k)[...,None]; e=np.minimum(V,1-V); a=mix(a,C(76,68,71),.55*(e<.020)); a=mix(a,C(66,59,62),.45*np.exp(-((c1-.42)/.18)**2)*np.exp(-((V-.62)/.2)**2))
            else:
                e=np.minimum(np.minimum(U,1-U),np.minimum(V,1-V)*1.0); a=mix(a,C(78,70,73),.50*(e<.016)); q=noise(w,h,3,1.2,16,oct=1); ht=ht+.0010*q; a=a*(1+.12*q)[...,None]
        return np.clip(a,0,1),ht.astype(np.float32),rough
    if key=='shoe': 
        a=flat(w,h,C(17,13,14)); a=mix(a,C(40,34,36),.4*np.exp(-((V-.02)/.02)**2)); return a,noise(w,h,12,5,17,True)*.00010,rough*0+.10+.03*noise(w,h,20,10,18)
    if key in('shoetrim','strap'):
        a=flat(w,h,C(20,16,17)); 
        if key=='strap': e=np.minimum(U,1-U); a=mix(a,C(52,45,47),.6*np.exp(-((e-.10)/.02)**2)); ht=ht-.0004*np.exp(-((e-.10)/.025)**2)
        return a,ht,rough*0+.14
    if key=='sole':
        a=flat(w,h,C(47,42,44)); g=np.exp(-((V-.62)/.012)**2); ht=-.0006*g+.00006*noise(w,h,200,60,19); a=mix(a,C(26,22,24),.6*g); return a,ht.astype(np.float32),rough*0+.72
    if key in('pearl','pearl_gold','pearlbow'):
        d=V; a=mix(flat(w,h,C(250,241,232) if key!='pearl_gold' else C(248,226,196)),C(206,180,166) if key!='pearl_gold' else C(196,146,104),.62*sm(.60,.05,d)); a=mix(a,C(255,214,214),.18*np.exp(-((V-.35)/.12)**2))
        if key=='pearlbow': a=mix(flat(w,h,C(246,236,228)),C(206,184,174),np.clip(.4-.5*noise(w,h,3,12,20),0,.8)); 
        return a,ht,rough*0+.20
    if key.startswith('heart'):
        d=np.hypot((U-.5)*1.05,(V-.52)); s_=key=='heart_silver'; a=mix(flat(w,h,C(214,206,203) if s_ else C(20,17,18)),C(150,136,134) if s_ else C(6,5,6),sm(.15,.50,d)); hl=np.exp(-(((U-.33)/.07)**2+((V-.70)/.055)**2)); a=mix(a,C(255,252,250),.85*np.clip(hl*1.4-.2,0,1)); return a,ht,rough*0+(.22 if s_ else .08)
    # ---- hair
    if key.startswith('hair'):
        dk,md,hi=HAIRC; lk=key.startswith('hair_lock'); sd=30+ord(key[-1]); w1=noise(w,h,4,5,sd,lk)*.012
        nst=70 if lk else 150 if key=='hair_cap' else 40; g=np.random.default_rng(sd).standard_normal(8192).astype(np.float32)
        def st(n,sh): 
            if key=='hair_cap': c_=(U+w1*.5)*n
            else: c_=((U+w1)%1)*n
            i=np.floor(c_).astype(int); f=c_-i; f=f*f*(3-2*f); m=n if lk else 4000; return g[(i%m)+sh]*(1-f)+g[((i+1)%m)+sh]*f
        s1=st(nst,0);s2=st(nst*3,500);s3=st(max(5,nst//7),1500); s_=.45*s1+.30*s2+.45*s3
        if lk: ph=.5+.5*np.sin(2*np.pi*(V*5.2+.10*s3)+sd); sheen=ph**2.2*sm(.02,.2,V); t=np.clip(.40+.17*s_+.36*(sheen-.35)-.40*sm(.75,1.,V),0,1)
        elif key=='hair_cap': b=np.exp(-((V-.62-.03*s1)/.13)**2)+.45*np.exp(-((V-.25-.03*s2)/.10)**2); t=np.clip(.34+.15*s_+.42*b-.35*sm(.93,1.,V)-.22*sm(.16,0,V),0,1)
        elif key=='hair_wisp': t=np.clip(.32+.12*s_,0,1)
        else: t=np.clip(.10+.09*s_+.10*np.sin(V*30),0,1)
        a=mix(mix(flat(w,h,dk),md,np.clip(t*2,0,1)),hi,np.clip(t*2-1,0,1)); ht=.00020*s1+.00006*s2+.0008*s3
        if key=='hair_cap': k=np.exp(-((1-V)/.012)**2); a=mix(a,C(150,104,92),.55*k*(U<.62)); ht=ht-.002*np.exp(-((1-V)/.03)**2)
        return a,ht.astype(np.float32),np.clip(.60+.04*s_,.5,.7).astype(np.float32)
    raise KeyError(key)

SIZE={'Skin':dict(head=(2032,1330),lid=(360,260),ear=(260,260),hand=(640,680),leg=(560,560)),
 'Outfit':dict(plaid=(1960,440),panel=(560,560),panel_side=(900,520),petticoat=(1960,104),torso=(740,380),sleeve=(420,540),collar=(520,200),lace=(860,60),placket=(70,300),cuff=(420,40),frill=(960,84),lining=(180,90),waist=(860,90),strapcloth=(96,560),ribbon=(300,200),ribbon_tail=(200,400),sock=(420,560),sockband=(420,40),shoe=(560,260),shoetrim=(420,24),sole=(760,180),strap=(80,300),pearl=(60,60),pearl_gold=(60,60),pearlbow=(80,60),heart_black=(130,130),heart_silver=(130,130)),
 'Hair':dict(hair_lock=(400,1240),hair_lock2=(400,1240),hair_lock3=(400,1240),hair_cap=(1240,760),hair_under=(300,640),hair_under_sheet=(280,640),hair_wisp=(80,640),hair_lock4=(400,1240))}
def pack(sz,W,H,pad=7):
    """skyline packer; scales everything down until it fits"""
    sc=1.
    while True:
        it=sorted(((k,int(a*sc),int(b*sc)) for k,(a,b) in sz.items()),key=lambda t:(-t[2],-t[1])); sky=np.zeros(W,int); out={};ok=True
        for k,a,b in it:
            aw,bh=a+2*pad,b+2*pad; best=None
            if aw>W: ok=False;break
            xs=np.r_[0,np.where(np.diff(sky))[0]+1]
            for x in xs:
                if x+aw>W: continue
                y=sky[x:x+aw].max()
                if y+bh<=H and(best is None or y<best[0]): best=(y,x)
            if best is None: ok=False;break
            y,x=best; sky[x:x+aw]=y+bh; out[k]=(x+pad,y+pad,a,b)
        if ok: return out,sc
        sc*=.985
RES={'Skin':(2048,2048),'Outfit':(2048,2048),'Hair':(2048,2048)}
def assign_lock_variants(parts):
    i=0
    for p in parts:
        if p.key=='hair_lock': p.key=('hair_lock','hair_lock2','hair_lock3','hair_lock4')[i%4]; i+=1
def vertex_ao(parts,rays=28,dist=.11):
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    V=[];F=[];o=0
    for p in parts:
        if p.key=='lid': continue
        V.append(p.V);F+=[[i+o for i in f] for f in p.F];o+=len(p.V)
    bv=BVHTree.FromPolygons([Vector(v) for v in np.concatenate(V)],F); r=np.random.default_rng(1)
    for p in parts:
        if p.gidx is None or p.key in('lid','pearlbow'): p.ao=None;continue
        N=np.zeros_like(p.V)
        q=np.array([f for f in p.F if len(f)==4]); n=np.cross(p.V[q[:,2]]-p.V[q[:,0]],p.V[q[:,3]]-p.V[q[:,1]])
        for k in range(4): np.add.at(N,q[:,k],n)
        N=unit(N); D=unit(r.standard_normal((len(p.V),rays,3))); s=np.sign((D*N[:,None]).sum(-1)); D=unit(D*np.where(s==0,1,s)[...,None]+N[:,None]*.9); ao=np.zeros(len(p.V))
        for i in range(len(p.V)):
            b=Vector(p.V[i]+N[i]*.0016); h=0
            for d in D[i]:
                t=bv.ray_cast(b,Vector(d),dist)
                if t[0] is not None: h+=1-(t[3]/dist)**1.0*.75
            ao[i]=1-h/rays
        g=ao[p.gidx]; p.ao=np.concatenate([g,g[:1]],0) if len(p.us)==g.shape[0]+1 else g
def bake(parts,out,ao=True):
    import os; os.makedirs(out,exist_ok=True); assign_lock_variants(parts); rep={}
    if ao: vertex_ao(parts)
    first={}
    for p in parts:
        q=first.get(p.key)
        if q is None or(p.size[0]*p.size[1]>q.size[0]*q.size[1]*1.02): first[p.key]=p
    for mat,sz in SIZE.items():
        W,H=RES[mat]; sz={k:v for k,v in sz.items() if k in first}; lay,sc=pack(sz,W,H); rep[mat]=(sc,sum(a*b for *_,a,b in lay.values())/(W*H))
        base=C(250,205,190) if mat=='Skin' else BLK if mat=='Outfit' else C(70,45,40); A=flat(W,H,base); Nm=flat(W,H,np.array([.5,.5,1.])); O=np.ones((H,W,3),np.float32);O[...,1]=.6;O[...,2]=0
        for k,(x,y,a,b) in lay.items():
            p=first[k]; res=paint(k,a,b,p); al,ht,ro=res[:3]; me=res[3] if len(res)>3 else 0*ro; al=np.clip(al,0,1).astype(np.float32); Lu,Lv=p.size
            hx=cv2.copyMakeBorder(ht.astype(np.float32),1,1,1,1,cv2.BORDER_REPLICATE); dx=(hx[1:-1,2:]-hx[1:-1,:-2])/2*a/Lu; dy=-(hx[2:,1:-1]-hx[:-2,1:-1])/2*b/Lv
            n=np.stack([-dx,-dy,np.ones_like(dx)],-1); n[...,:2]=np.clip(n[...,:2],-1.4,1.4); n/=np.linalg.norm(n,axis=-1,keepdims=True)
            ax=np.ones((b,a),np.float32)
            if ao:
                L=[q for q in parts if q.key==k and getattr(q,'ao',None) is not None]
                if L:
                    acc=0
                    for q in L[:14]:
                        iu=np.interp((np.arange(a)+.5)/a,q.us,np.arange(len(q.us))).astype(np.float32); o=np.argsort(q.vs); iv=np.interp(1-(np.arange(b)+.5)/b,q.vs[o],np.arange(len(q.vs))[o]).astype(np.float32); mx,my=np.meshgrid(iu,iv); acc=acc+cv2.remap(q.ao.astype(np.float32),my,mx,cv2.INTER_LINEAR)
                    ax=np.clip(cv2.GaussianBlur(acc/min(len(L),14),(0,0),2.5)*1.12,.25,1)
                    dark=(1-ax)[...,None]*(.30 if mat=='Skin' else .20 if k.startswith('sock') else .34); al=al*(1-dark*np.array([.95,1,1.]) if mat!='Hair' else 1-dark)
            orm=np.stack([ax,np.clip(ro,.04,1),np.zeros_like(ax)+me],-1).astype(np.float32); P=7
            for dst,src in((A,al),(Nm,n*.5+.5),(O,orm)): dst[y-P:y+b+P,x-P:x+a+P]=cv2.copyMakeBorder(src.astype(np.float32),P,P,P,P,cv2.BORDER_REPLICATE)
            for q in parts:
                if q.key==k: q.UV=[[((x+np.clip(u,0,1)*a)/W,1-(y+(1-np.clip(v,0,1))*b)/H) for u,v in f] for f in q.UV]; q.mat=mat
        sv=lambda n,i:cv2.imwrite(f'{out}/{n}.png',np.round(np.clip(i,0,1)*255).astype(np.uint8)[...,::-1])
        sv(f'T_{mat}_Albedo',A);cv2.imwrite(f'{out}/T_{mat}_Metallic.png',np.round(O[...,2]*255).astype(np.uint8));sv(f'T_{mat}_Normal',Nm);sv(f'T_{mat}_ORM',O);cv2.imwrite(f'{out}/T_{mat}_Roughness.png',np.round(O[...,1]*255).astype(np.uint8))
    return rep
