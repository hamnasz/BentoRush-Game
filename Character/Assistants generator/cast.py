"""The four assistants. Every number is read off the drawings (see kit.py for the scale)."""
from kit import *
CV=lambda *r:(lambda a:curve([x[0] for x in a],[x[1] for x in a]))(sorted(r))
def shirt(L,z0,cuff,key='shirt',px=.0085,buttons=(),bk='button',ztop=None,n=40):
    zt=ztop or L.z1; closed('Shirt',key,L,np.linspace(z0,zt,14),n=n)
    z=np.linspace(z0+.004,zt-.02,12); X=np.linspace(-px,px,5)[:,None]*np.ones(12); patch('Placket','placket',L,X,np.broadcast_to(z,X.shape),.0026,edge=.002)
    for i,b in enumerate(buttons): f=L.frame(0,b,.003); disc(f'ShirtButton{i}',bk,f,.0062,.0030,at(w_torso,f.o),n=8)
    t0,t1,r0,r1=cuff
    for s in(1,-1): sleeve('ShirtCuff','cuff',s,np.r_[t0,(t0+t1)/2,t1-.002,t1,t1-.005,t1-.012,t1-.016],np.r_[r0,(r0+r1)/2,r1,r1-.003,r1-.005,r1*.72,.019],cap=False)
def trousers(z,rx,ry,pel,key='trouser',crease=True,n=28,wob=None):
    cr=(lambda a,z:.0030*np.exp(-((a+np.pi/2)/.10)**2)*sm(P.hip+.02,P.hip-.10,z)+(wob(a,z) if wob else 0)) if crease else wob
    global LG; LG=(rx,ry); legtube('Trouser','Outfit',key,z,rx,ry,n=n,clampx=.0012,W=w_trouser,wob=cr,cap1=False)
    L=Loft(pel); closed('Pelvis',key,L,np.linspace(pel[0][0],pel[-1][0],8),n=40,W=lambda V:norm({'Hips':np.ones(len(V))}),caps=True); return L
HIPS=lambda V:{'Hips':np.ones(len(V))}
def buttons(L,rows,key='metal',r=.0115,off=.007,W=w_torso,h=.006):
    for i,(x,z) in enumerate(rows): f=L.frame(x,z,off); disc(f'Button{i}{key}',key,f,r,h,at(W,f.o))
def hipchain(name,key,L,x0,z0,x1,z1,sag,link,off=.008):
    t=np.linspace(0,1,16); x=x0+(x1-x0)*t; z=z0+(z1-z0)*t-sag*4*t*(1-t); Q=L.xz(x,np.maximum(z,L.z0+.05),off+.004*np.sin(np.pi*t)); Q[:,2]=z; rx,ry=LG; zz=np.minimum(z,P.hip+.03); ly=legy(zz)-ry(zz)*np.sqrt(np.clip(1-((x-legx(zz))/rx(zz))**2,.02,1))-off-.003; Q[:,1]=np.where(z<P.hip+.05,np.minimum(Q[:,1],ly),Q[:,1]); return chain(name,key,Q,link,lambda V:norm({'Hips':sm(P.hip-.14,P.hip+.02,V[:,2])*.75+.25,'LeftUpperLeg':(1-sm(P.hip-.14,P.hip+.02,V[:,2]))*.75})),Q
def lapel(name,key,L,zb,xe,xo,ztop_in,ztop_out,off=.0095,nu=9,nv=17,s=1,W=w_hem):
    v=np.linspace(0,1,nv); q=np.linspace(0,1,nu)[:,None]; zi=zb+(ztop_in-zb)*v; ze=zb+(ztop_out-zb)*v; Z=zi[None]*(1-q)+ze[None]*q; X=xe(Z)*(1-q)+xo(Z)*q; X=np.maximum(X,xe(Z)-.002); roll=off*(1+.35*np.sin(np.pi*q)); return patch(name,key,L,s*X,Z,np.broadcast_to(roll,X.shape),W=W,edge=.006)
def earring(kind,key):
    for s in(1,-1):
        o=earpoint(s); w=rigid(side(s)+'Earring'); P['ear%d'%s]=o
        if kind=='hoop': ringband('Hoop'+side(s),key,o+[s*.002,-.002,-.012],(0,0.3,.0) if False else (.25*s,1.,0),.0115,.0028,w); 
        elif kind=='star': star('EarStar'+side(s),key,Frame(o+[s*.004,-.004,-.006],(s*.6,-1,0)),.0125,.005,w)
        elif kind=='hoops':
            ringband('Hoop'+side(s),key,o+[s*.002,-.002,-.010],(.25*s,1.,0),.0110,.0022,w); ringband('HoopB'+side(s),key,o+[s*.012,.012,.006],(.25*s,1.,0),.0095,.0020,w)
            star('EarDrop'+side(s),key,Frame(o+[s*.002,-.004,-.038],(s*.5,-1,0)),.0150,.0035,w,k=4,inner=.34)
        else:
            star('EarGem'+side(s),'gold',Frame(o+[s*.003,-.004,0],(s*.5,-1,0)),.0075,.003,w,k=6,inner=.8); pearls('EarPearl'+side(s),'pearl',[o+[s*.003,-.004,-.010],o+[s*.003,-.004,-.027]],.0085,w); PARTS[-1].V[:len(PARTS[-1].V)//2]=(PARTS[-1].V[:len(PARTS[-1].V)//2]-(o+[s*.003,-.004,-.010]))*.45+(o+[s*.003,-.004,-.010])
# ================================================================ 1. dark-haired boy in the black suit
def c1():
    P.update(name='BlackSuitBoy',game='Aki',out=19,kx=1.156,ky=1.35,kz=1.16,chin=1.178,dy=0.,neck=1.06,cheek=.17,ear=1.52,eary=.016,earz=-.004,eye=NS(x=.0678,z=1.313,w=.0385,up=.0300,dn=.0250),SH=np.array([.152,.004,1.022]),UP=.205,FO=.200,hand=1.18,
      lv=(.76,.87,1.135),hip=.655,knee=.385,ank=.135,ax=.122,hx=.086,fy=.020,ball=.090,splay=7,hem=(.72,.62),skz=(.72,.585),skr=(.19,.135),thigh=.085)
    head();hands();earring('hoop','steel')
    J=Loft([(.585,.205,.138,.145),(.70,.192,.125,.132),(.80,.182,.114,.120),(.92,.179,.108,.114),(1.0,.181,.100,.108),(1.035,.182,.090,.101),(1.060,.172,.079,.092),(1.080,.142,.068,.081),(1.098,.102,.059,.071),(1.121,.070,.054,.064)])
    S=Loft([(.77,.150,.098,.100),(.92,.150,.092,.098),(1.0,.152,.084,.092),(1.04,.142,.074,.084),(1.07,.118,.062,.074),(1.10,.084,.054,.064),(1.125,.062,.050,.059),(1.155,.055,.049,.057)])
    shirt(S,.775,(.345,.408,.040,.040),buttons=(.99,.915,.845))
    xl=CV((.585,.176),(.65,.150),(.70,.116),(.75,.090),(.80,.074),(.9,.060),(1.0,.060),(1.08,.056),(1.121,.050)); xr=CV((.585,.080),(.62,.052),(.68,.036),(.8,.042),(.9,.054),(1.0,.060),(1.08,.056),(1.121,.050))
    wj=lambda th,z:.0035*np.sin(th*5+1)*sm(.80,.60,z)+.0018*np.cos(th*9)*np.exp(-((z-.8)/.06)**2)
    coat('Jacket','jacket',J,np.r_[.585,.61,.65,.70,.75,.80,.85,.90,.95,.99,1.02,1.04,1.058,1.074,1.088,1.103,1.121],xl,xr,wob=wj)
    lapel('LapelLeft','lapel',J,.795,xl,CV((.795,.068),(.86,.092),(.95,.124),(1.0,.137),(1.05,.144)),1.052,1.028); lapel('LapelRight','lapel',J,.795,xr,CV((.795,.045),(.86,.084),(.95,.122),(1.0,.137),(1.05,.144)),1.052,1.028,s=-1)
    collar('JacketCollar','lapel',J,(1.066,1.100,1.116,1.121,1.121),[(0,56,1.046),(.12,68,1.058),(.35,92,1.066),(.65,135,1.060),(1,179.6,1.052)],off=(.006,.0125),stand=.012,t_in=26)
    collar('ShirtCollar','collar',S,(1.140,1.158),[(0,24,1.072),(.10,34,1.086),(.28,58,1.108),(.5,95,1.120),(1,179.6,1.124)],off=(.006,.013),stand=.016,t_in=7)
    R=CV((-.055,.012),(-.035,.036),(0,.047),(.05,.066),(.10,.0745),(.15,.074),(.25,.070),(.33,.067),(.40,.066)); wr=lambda a,t:.0038*np.sin(a*2+t*38)*np.exp(-((t-.215)/.07)**2)+.0022*np.sin(a*3+t*60)*np.exp(-((t-.32)/.04)**2)
    for s in(1,-1):
        t=np.r_[-.055,-.045,-.03,-.012,.01,.04,.08,.12,.16,.19,.215,.24,.27,.30,.325,.35,.372,.3765,.374,.35]; r=R(t);r[-3:]=[.0625,.0600,.0585]; sleeve('Sleeve','sleeve',s,t,r,wob=wr,sag=lambda t:.020*sm(.03,-.055,t))
        for i,tt in enumerate((.325,.349)): o,n,_=armpoint(s,tt,115,.0675); disc(f'CuffButton{side(s)}{i}','steel',Frame(o,n),.0098,.006,at(lambda V,s=s:w_arm(V,s),o))
    for s in(1,-1): # pocket flaps
        q=np.linspace(0,1,9)[:,None];v=np.linspace(0,1,5)[None]; X=.108+(.176-.108)*q+0*v; Z=.722+.012*(1-q)*0+.018*q+.048*v; patch('PocketFlap'+side(s),'flap',J,s*X,Z-.004*np.sin(np.pi*q)*(1-v),.0095,W=w_hem)
    buttons(J,[(-.052,.782),(-.056,.703)],'steel',.0125,W=w_hem); buttons(J,[(.082,.800)],'steel',.0110,W=w_hem)
    f=S.frame(0,1.074,.016); bow('ChestBow',f,.096,.0320,.205,.0225,9,heartsize=.032,pearls=16,stone='heart_black',W=at(w_torso,f.o),droop=20,cut=.6,tailsurf=lambda A,T,Q:np.stack([A[...,0],np.minimum(A[...,1],S.xz(A[...,0],A[...,2],.012)[...,1]),A[...,2]],-1),tailW=w_torso,pearl='steelsmooth')
    L=trousers([.082,.088,.105,.13,.16,.20,.25,.31,.36,.41,.46,.52,.58,.64,.69],CV((.08,.084),(.105,.090),(.15,.094),(.2,.090),(.3,.087),(.4,.087),(.5,.090),(.6,.094),(.7,.090)),CV((.08,.090),(.105,.097),(.15,.103),(.2,.096),(.3,.088),(.4,.087),(.5,.092),(.6,.102),(.7,.106)),
      [(.625,.110,.070,.080),(.65,.152,.096,.106),(.69,.165,.107,.119),(.76,.158,.104,.108),(.835,.153,.102,.104)],wob=lambda a,z:.0055*np.sin(z*95+a*1.0)*np.exp(-((z-.15)/.07)**2))
    B=Loft([(.77,.1595,.1055,.110),(.84,.1555,.1045,.107)]); closed('Waistband','waistband',B,np.r_[.785,.788,.80,.820,.830,.833],W=HIPS,off=np.r_[-.004,.0015,.002,.002,.0015,-.003]); buttons(B,[(.004,.810)],'steel',.0115,.004,HIPS)
    for i,(x1,z1,sg) in enumerate(((.150,.690,.030),(.155,.660,.052))): hipchain(f'Chain{i}','steelsmooth',L,.066,.785,x1,z1,sg,.0165)
    S1=NS(front=.172,back=-.104,wf=.074,wb=.063,st=.050,open=(.060,-.074,.046,.046,.140,.128),dome=.92,bulge=.009,gap=(.012,.034,.030)); P.shoe=S1; shoe(S1)
    for s in(1,-1):
        shoestrap('Strap','strap',s,.074,.0105,zmin=.070); C=np.array([[-1,-1],[0,-1],[1,-1],[1,0],[1,1],[0,1],[-1,1],[-1,0],[-1,-1]])*[.0125,.0105]; C=np.array([fm(s,.074+b,.018+a,shoetop(s,.074+b,.018+a)+.0055) for a,b in C]); chain('ShoeBuckle'+side(s),'steelsmooth',curve(np.linspace(0,1,9),C)(np.linspace(0,1,13)),.0085,lambda V,s=s:w_foot(V,s),wire=.0019,n=5,k=4)
    M=Mane([(1.690,.0,.0,.0),(1.683,.070,.070,.075),(1.658,.140,.136,.142),(1.605,.200,.196,.205),(1.540,.232,.232,.246),(1.465,.244,.240,.260),(1.390,.240,.215,.256),(1.325,.212,.190,.236),(1.265,.162,.165,.188),(1.215,.116,.12,.142),(1.180,.090,.10,.112)]); P.mane=M; rg=np.random.default_rng(11)
    shell(M,curve([0,35,60,85,105,130,180],[1.455,1.440,1.390,1.355,1.300,1.215,1.200]))
    curls(M,[dict(n=17,w0=.06,w1=.48,th=(-180,180),wd=.034,flick=.20,up=.050,swirl=22,hook=.034),dict(n=20,w0=.20,w1=.62,th=(-180,180),wd=.031,flick=.19,up=.048,swirl=20,hook=.032),dict(n=10,w0=.12,w1=.56,th=(-172,172),wd=.022,flick=.22,up=.055,swirl=28,hook=.040,puff=.09),dict(n=21,w0=.38,w1=.78,th=(-160,160),wd=.033,flick=.19,up=.042,swirl=18,hook=.034),
      dict(n=8,w0=.34,w1=.80,th=(46,122),wd=.030,flick=.13,up=.022,swirl=10,part=False,hook=.020,r=.95,puff=.05,jw=.02),dict(n=8,w0=.34,w1=.80,th=(-46,-122),wd=.030,flick=.13,up=.022,swirl=-10,part=False,hook=-.020,r=.95,puff=.05,jw=.02),dict(n=14,w0=.52,w1=.90,th=(100,260),wd=.031,flick=.12,up=.018,swirl=12,part=False,hook=.018),dict(n=12,w0=.66,w1=1.02,th=(100,260),wd=.026,flick=.05,up=.008,swirl=8,part=False,hook=.012,r=.90)],rg)
    fringe(M,[(-14,.10,-.128,1.362,.030,-.016,-60),(-9,.09,-.098,1.374,.030,-.018,-43),(-5,.08,-.066,1.372,.028,-.016,-28),(-3,.08,-.036,1.364,.024,-.012,-14),(-1,.09,-.012,1.358,.016,-.008,-4),(14,.09,.058,1.402,.022,.020,22),(11,.09,.090,1.384,.026,.020,40),(16,.10,.122,1.366,.028,.016,58),(-22,.14,-.150,1.318,.022,-.004,-74),(22,.14,.150,1.318,.022,.004,74)])
# ================================================================ 2. blond boy in the cable-knit cardigan
def c2():
    P.update(name='CableKnitBoy',game='Yuzu',out=21,kx=1.29,ky=1.42,kz=1.29,chin=1.126,dy=0.,neck=1.0,cheek=.17,ear=1.46,eary=.016,earz=-.006,eye=NS(x=.0745,z=1.278,w=.0440,up=.0345,dn=.0290),SH=np.array([.150,.004,.985]),UP=.205,FO=.200,hand=1.30,
      lv=(.74,.84,1.085),hip=.60,knee=.345,ank=.105,ax=.097,hx=.090,fy=.014,ball=.085,splay=5,hem=(.72,.63),skz=(.72,.595),skr=(.19,.135),thigh=.095)
    head();hands();earring('star','gold')
    J=Loft([(.595,.200,.144,.150),(.63,.200,.144,.150),(.655,.209,.150,.156),(.72,.203,.142,.147),(.80,.190,.126,.131),(.90,.184,.117,.122),(.955,.184,.108,.114),(.992,.185,.097,.105),(1.016,.174,.085,.096),(1.035,.142,.073,.085),(1.053,.102,.062,.073),(1.078,.071,.056,.066)])
    S=Loft([(.77,.150,.100,.102),(.88,.150,.096,.100),(.96,.150,.088,.094),(1.0,.138,.077,.085),(1.03,.112,.065,.075),(1.06,.080,.057,.067),(1.085,.063,.053,.062),(1.118,.058,.053,.061)])
    shirt(S,.775,(.340,.412,.045,.043),buttons=(.955,.885,.820))
    xl=CV((.595,.136),(.66,.122),(.73,.100),(.80,.076),(.9,.068),(.98,.076),(1.04,.074),(1.06,.066),(1.078,.056)); xr=CV((.595,.094),(.66,.086),(.73,.076),(.80,.070),(.9,.068),(.98,.076),(1.04,.074),(1.06,.066),(1.078,.056))
    coat('Cardigan','knit',J,np.r_[.595,.60,.615,.63,.645,.67,.71,.76,.81,.86,.90,.94,.97,.995,1.012,1.028,1.044,1.060,1.078],xl,xr,wob=lambda th,z:.0040*np.sin(th*4+.6)*sm(.85,.66,z),thick=.009)
    for s,xe in((1,xl),(-1,xr)):
        z=np.r_[.597,.61,.64,.68,.73,.78,.83,.88,.93,.965,.99,1.01,1.03,1.05,1.072]; q=np.linspace(0,1,7)[:,None]; w=.040*(1-.35*sm(1.0,1.075,z)); X=xe(z)[None]-.003+w[None]*q; patch('RibBand'+side(s),'rib',J,s*X,np.broadcast_to(z,X.shape),.0085,W=w_hem,edge=.008)
    # neck band round the back
    th=np.linspace(38,322,31); zz=np.r_[1.045,1.054,1.066,1.079,1.082]; oo=np.r_[.004,.0085,.0085,.006,-.004]; G('NeckBand','Outfit','rib',J(rad(th)[:,None],np.minimum(zz,1.078)[None],oo[None])+np.stack([0*zz,0*zz,np.maximum(zz-1.078,0)],-1)[None],W=w_torso,hint='body')
    collar('ShirtCollar','collar',S,(1.098,1.122),[(0,26,1.040),(.10,38,1.046),(.28,64,1.066),(.5,98,1.078),(1,179.6,1.083)],off=(.006,.015),stand=.018,t_in=7)
    R=CV((-.055,.012),(-.035,.038),(0,.046),(.05,.066),(.10,.0750),(.15,.077),(.22,.080),(.29,.086),(.33,.082),(.35,.062),(.355,.0585),(.402,.0575)); wr=lambda a,t:.0045*np.sin(a*2+t*34)*np.exp(-((t-.24)/.08)**2)
    for s in(1,-1):
        t=np.r_[-.055,-.045,-.03,-.012,.01,.04,.08,.12,.16,.20,.235,.265,.29,.31,.325,.338,.346]; sleeve('Sleeve','knitsleeve',s,t,R(t),wob=wr,sag=lambda t:.018*sm(.03,-.055,t))
        sleeve('RibCuff','ribcuff',s,np.r_[.338,.345,.350,.365,.380,.395,.401,.4025,.400,.38],np.r_[.060,.0625,.0625,.0615,.0608,.0600,.0590,.0560,.0530,.0500],cap=False)
    buttons(J,[(-.086,.872),(-.090,.784),(-.096,.692),(-.108,.622)],'gold',.0125,.0095,w_hem)
    f=J.frame(.142,.895,.006); star('Brooch','gold',f,.024,.008,at(w_torso,f.o))
    f=S.frame(0,1.028,.018); bow('ChestBow',f,.102,.0350,.150,.0370,21,W=at(w_torso,f.o),droop=6,cut=.8,tailsurf=lambda A,T,Q:np.stack([A[...,0],np.minimum(A[...,1],S.xz(A[...,0],A[...,2],.014)[...,1]),A[...,2]],-1),tailW=w_torso)
    L=Loft([(.575,.100,.070,.080),(.60,.150,.098,.108),(.64,.174,.111,.123),(.72,.170,.110,.116),(.815,.158,.106,.108)]); closed('Pelvis','shorts',L,np.linspace(.575,.815,8),W=HIPS,caps=True)
    global LG; LG=(CV((.5,.094),(.58,.093),(.70,.084)),CV((.5,.108),(.58,.110),(.70,.104))); legtube('Shorts','Outfit','shorts',[.500,.515,.54,.57,.60,.64],CV((.5,.094),(.58,.093),(.64,.084)),CV((.5,.108),(.58,.110),(.64,.104)),n=28,clampx=.0012,W=w_trouser,wob=lambda a,z:.0045*np.exp(-((a+np.pi/2-.05)/.12)**2)+.003*np.exp(-((a+np.pi/2-.55)/.12)**2))
    legtube('ShortsCuff','Outfit','shortscuff',[.505,.480,.473,.471,.475,.50,.530,.536,.537,.530],np.r_[.088,.088,.090,.097,.1015,.1025,.1015,.1000,.0965,.0935],np.r_[.100,.100,.103,.111,.1165,.1170,.1165,.1150,.1110,.1075],n=28,clampx=.0010,W=w_trouser)
    B=Loft([(.77,.1645,.111,.1145),(.82,.1595,.1085,.1105)]); closed('Waistband','waistband',B,np.r_[.772,.775,.79,.806,.815,.818],W=HIPS,off=np.r_[-.004,.0015,.002,.002,.0015,-.003]); buttons(B,[(-.034,.796),(.034,.796)],'gold',.0110,.004,HIPS)
    for i,x in enumerate((-.058,.058,-.110,.110)): X=x+np.linspace(-.006,.006,3)[:,None]*np.ones(4); patch(f'BeltLoop{i}','waistband',B,X,np.broadcast_to(np.linspace(.764,.822,4),X.shape),.0065,W=HIPS,edge=.004)
    for i,(x1,z1,sg) in enumerate(((.125,.700,.022),(.150,.655,.036))): hipchain(f'Chain{i}','goldsmooth',L,.040,.768,x1,z1,sg,.0175)
    legtube('Leg','Skin','leg',[.345,.36,.38,.40,.42,.45,.48,.51,.54,.57],CV((.34,.050),(.40,.052),(.48,.062),(.57,.072)),CV((.34,.053),(.40,.055),(.48,.066),(.57,.078)),n=20)
    rr=CV((.07,.0415),(.115,.0425),(.16,.0445),(.22,.0515),(.29,.0560),(.345,.0555),(.364,.0560)); legtube('Sock','Outfit','sock',[.07,.09,.115,.14,.17,.20,.23,.26,.29,.315,.34,.352,.362,.366,.367,.360],np.r_[rr(np.r_[.07,.09,.115,.14,.17,.20,.23,.26,.29,.315,.34,.352]),.0580,.0570,.0535,.0505],np.r_[rr(np.r_[.07,.09,.115,.14,.17,.20,.23,.26,.29,.315,.34,.352])*1.06,.0615,.0605,.0565,.0535],n=26)
    S2=NS(front=.160,back=-.092,wf=.067,wb=.055,st=.027,open=(.050,-.062,.043,.044,.128,.104),bulge=.007,dome=1.12,gap=(.000,.020,.014)); P.shoe=S2; shoe(S2)
    for s in(1,-1):
        W=lambda V,s=s:w_foot(V,s); shoestrap('Strap','strap',s,.066,.0105,zmin=.045)
        a=np.linspace(-2.0,2.0,27); C=np.array([fm(s,.068+.058*np.cos(x),.042*np.sin(x),shoetop(s,.068+.058*np.cos(x),.042*np.sin(x))+.0012) for x in a]); G('Apron'+side(s),'Outfit','strap',tube(C,np.tile([0,-.4,1.],(27,1)),.0036,.0030,6),closed=True,W=W)
        for i,x in enumerate((-.026,.026)):
            q=np.array([[-1,-.9],[0,-1],[1,-.9],[1,0],[1,.9],[0,1],[-1,.9],[-1,0]])*[.0105,.0125]; C=np.array([fm(s,.066+b,x+a,shoetop(s,.066+b,x+a)+.0062) for a,b in q]); R=[]; b_=2*np.pi*np.arange(6)/6
            c=C.mean(0); ou=unit(C-c); up=np.array([0,-.25,1.]); R=C[:,None]+.0024*(np.cos(b_)[None,:,None]*ou[:,None]+np.sin(b_)[None,:,None]*up); R=np.concatenate([R,R[:,:1]],1); G(f'Horsebit{side(s)}{i}','Outfit','goldsmooth',R,closed=True,W=W,hint=('torus',c,C-c))
        C=np.stack([fm(s,np.full(9,.066),np.linspace(-.019,.019,9),np.array([shoetop(s,.066,y)+.0062 for y in np.linspace(-.019,.019,9)]))][0:1])[0]; G('BitBar'+side(s),'Outfit','goldsmooth',tube(C,np.tile([0,-.3,1.],(9,1)),.0030,.0030,6),closed=True,W=W,cap0=True,cap1=True)
    M=Mane([(1.662,.0,.0,.0),(1.655,.076,.074,.080),(1.632,.148,.142,.150),(1.580,.214,.205,.218),(1.505,.238,.240,.252),(1.435,.256,.262,.274),(1.365,.258,.250,.276),(1.300,.238,.215,.256),(1.240,.188,.185,.208),(1.190,.132,.135,.155),(1.150,.100,.11,.120)]); P.mane=M; rg=np.random.default_rng(23)
    shell(M,curve([0,35,60,85,105,130,180],[1.430,1.415,1.360,1.315,1.260,1.180,1.165]))
    curls(M,[dict(n=16,w0=.06,w1=.46,th=(-180,180),wd=.038,flick=.18,up=.060,swirl=28,hook=.044),dict(n=19,w0=.20,w1=.61,th=(-180,180),wd=.035,flick=.17,up=.058,swirl=26,hook=.042),dict(n=10,w0=.12,w1=.56,th=(-172,172),wd=.024,flick=.21,up=.065,swirl=34,hook=.050,puff=.09),dict(n=21,w0=.38,w1=.76,th=(-160,160),wd=.036,flick=.17,up=.050,swirl=22,hook=.040),
      dict(n=8,w0=.34,w1=.80,th=(46,122),wd=.033,flick=.12,up=.030,swirl=10,part=False,hook=.028,r=.95,puff=.05,jw=.02),dict(n=8,w0=.34,w1=.80,th=(-46,-122),wd=.033,flick=.12,up=.030,swirl=-10,part=False,hook=-.028,r=.95,puff=.05,jw=.02),dict(n=14,w0=.52,w1=.90,th=(100,260),wd=.034,flick=.11,up=.020,swirl=14,part=False,hook=.020),dict(n=13,w0=.68,w1=1.02,th=(98,262),wd=.028,flick=.03,up=.006,swirl=6,part=False,hook=.010,r=.90)],rg)
    fringe(M,[(-16,.10,-.136,1.348,.031,-.022,-60),(-10,.09,-.102,1.356,.031,-.020,-44),(-6,.08,-.066,1.364,.028,.014,-28),(-2,.08,-.026,1.340,.024,.014,-12),(4,.08,.008,1.326,.021,-.010,4),(10,.09,.060,1.374,.027,.022,24),(10,.09,.100,1.364,.031,.022,42),(16,.10,.136,1.350,.031,.018,60),(-22,.14,-.168,1.292,.024,-.004,-75),(22,.14,.168,1.292,.024,.004,75)])
    o=M(rad(40),M.wz(1.447),1.13); n=M.out(o); f=Frame(o,n,up=(.25,0,1)); star('HairStar','gold',f,.031,.010,HEAD); C=np.array([o-f.R[:,1]*.002+f.R[:,0]*x+f.R[:,2]*x*.12 for x in np.linspace(-.044,.044,9)]); G('HairPin','Outfit','goldsmooth',tube(C,np.tile(n,(9,1)),.0042,.0035,6),closed=True,W=HEAD,cap0=True,cap1=True)
# ================================================================ 3. silver-haired prince in the embroidered velvet jacket
def c3():
    P.update(name='AstralPrince',game='Ren',out=19,kx=1.31,ky=1.40,kz=1.31,chin=1.108,dy=0.,neck=.93,cheek=.16,ear=1.36,eary=.018,earz=-.008,eye=NS(x=.0835,z=1.262,w=.0450,up=.0260,dn=.0270),SH=np.array([.146,.004,.968]),UP=.198,FO=.192,hand=1.32,
      lv=(.73,.83,1.070),hip=.655,knee=.390,ank=.120,ax=.114,hx=.084,fy=.016,ball=.085,splay=9,hem=(.75,.66),skz=(.75,.61),skr=(.165,.115),thigh=.070)
    head();hands();earring('hoops','steelsmooth')
    J=Loft([(.610,.190,.134,.140),(.66,.177,.122,.128),(.72,.163,.110,.116),(.79,.156,.104,.109),(.87,.161,.105,.111),(.93,.169,.103,.111),(.965,.174,.095,.106),(.992,.174,.085,.098),(1.012,.154,.074,.088),(1.030,.114,.064,.077),(1.050,.080,.057,.067),(1.073,.066,.054,.062)])
    S=Loft([(.70,.132,.090,.094),(.87,.140,.090,.096),(.93,.146,.088,.095),(.970,.142,.080,.090),(1.0,.124,.068,.080),(1.03,.086,.057,.068),(1.06,.064,.052,.060),(1.108,.056,.051,.058)])
    shirt(S,.80,(.330,.400,.044,.042))
    xe=CV((.61,.112),(.68,.088),(.76,.064),(.85,.066),(.95,.070),(1.02,.066),(1.05,.060),(1.073,.050))
    coat('Jacket','velvet',J,np.r_[.61,.625,.65,.68,.71,.745,.79,.83,.87,.91,.94,.962,.980,.996,1.010,1.024,1.040,1.055,1.073],xe,xe,n=56,wob=lambda th,z:.0075*np.cos(th*6)*sm(.74,.61,z))
    xo=CV((.735,.070),(.80,.092),(.90,.120),(.96,.136),(1.02,.142))
    for s in(1,-1): lapel('Lapel'+side(s),'vlapel',J,.735,xe,xo,1.022,1.004,s=s,nv=19)
    collar('JacketCollar','vcollar',J,(1.024,1.054,1.068,1.073,1.073),[(0,54,1.018),(.12,66,1.024),(.35,92,1.030),(.65,135,1.024),(1,179.6,1.016)],off=(.006,.0125),stand=.012,t_in=27)
    collar('ShirtCollar','collar',S,(1.092,1.112),[(0,25,1.028),(.10,36,1.040),(.28,60,1.060),(.5,95,1.071),(1,179.6,1.076)],off=(.006,.014),stand=.016,t_in=7)
    for s in(1,-1): f=S.frame(s*.048,1.046,.021); star('CollarPin'+side(s),'steelsmooth',f,.0095,.003,at(w_torso,f.o),k=6,inner=.4) if s>0 else None
    # waistcoat: two overlapping fronts with a V
    for s,o in((-1,.0060),(1,.0085)):
        q=np.linspace(0,1,13)[:,None]; v=np.linspace(0,1,13)[None]; X=-.010*s*s+(.120+.010)*q; zt=np.interp(X,[-.01,0,.070,.12],[.862,.870,1.030,1.045]); zb=np.interp(X,[-.01,0,.028,.12],[.722,.716,.698,.735]); patch('Waistcoat'+side(s),'vest',S,s*X,zb+(zt-zb)*v,o,edge=.004)
    buttons(S,[(-.002,.846),(-.002,.808),(-.002,.771)],'steel',.0100,.0095)
    # tie and pendant
    kz=np.linspace(0,1,12); zt=1.052-.028*kz; w=.0175-.0050*kz; q=np.linspace(-1,1,7)[:,None]; patch('TieKnot','tie',S,q*w[None],np.broadcast_to(zt,(7,12)),.018+.006*np.cos(q*np.pi/2)*np.sin(np.pi*np.clip(kz*.9+.05,0,1))[None],edge=.012)
    zt=1.026-.165*kz; w=.0115+.0125*kz**.8; patch('Tie','tie',S,q*w[None],np.broadcast_to(zt,(7,12)),.0095+.005*np.cos(q*np.pi/2)*np.ones(12),edge=.004)
    x=np.linspace(-.062,.062,21); C=S.xz(x,1.036-.058*np.cos(x/.062*np.pi/2),.017); chain('Necklace','steelsmooth',C,.0085,w_torso,n=6)
    a=np.linspace(rad(-205),rad(25),15); C=np.stack([.0105*np.cos(a),0*a,.0105*np.sin(a)],-1); f=S.frame(.002,.958,.023); G('Moon','Outfit','steelsmooth',tube(f(C),np.tile(-f.R[:,1],(15,1)),.0040*np.sin(np.pi*np.linspace(.03,.97,15))+.0004,.0022,6),closed=True,W=at(w_torso,f.o))
    R=CV((-.052,.012),(-.034,.034),(0,.044),(.05,.0570),(.10,.0605),(.15,.0585),(.22,.0560),(.28,.0560),(.30,.0565)); wr=lambda a,t:.0046*np.sin(a*2+t*46)*np.exp(-((t-.20)/.08)**2)+.002*np.sin(a*5+t*20)*np.exp(-((t-.02)/.03)**2)
    for s in(1,-1):
        t=np.r_[-.052,-.042,-.028,-.010,.01,.04,.08,.11,.14,.17,.20,.23,.26,.285,.300]; sleeve('Sleeve','vsleeve',s,t,R(t),wob=wr,sag=lambda t:.016*sm(.03,-.052,t))
        sleeve('TurnCuff','vcuff',s,np.r_[.292,.284,.283,.29,.31,.33,.35,.364,.3685,.367,.35],np.r_[.0545,.0580,.0605,.0625,.0640,.0650,.0665,.0675,.0655,.0620,.0585],n=28,cap=False)
        th=np.linspace(66,114,7); z=np.r_[1.034,1.030,1.022,1.013,1.004,.994,.984,.980]; A=J(rad(th)[:,None],z[None],np.r_[.0005,.0055,.0070,.0075,.0075,.0075,.0065,.0005][None]); A[...,0]*=s; G('Epaulette'+side(s),'Outfit','vepaulette',A,W=w_torso,hint=np.array([s*.6,0,1.]))
        o,n,d=armpoint(s,.374,0,0); ringband('Bracelet'+side(s),'steelsmooth',o+d*.030,d,.0305,.0030,at(lambda V,s=s:w_arm(V,s),o+d*.03),n=16)
        for j,b in enumerate((-.0005,.0100)): # rings on two fingers
            M_=model.armdir(s); fw=np.array([0,-1.,0]); c=P.SH*[s,1,1]+M_*(P.UP+P.FO+.006+.051*P.hand)+fw*b*P.hand+np.array([0,0,-.004]); ringband(f'Ring{side(s)}{j}','steelsmooth',c,M_,.0100,.0022,rigid(side(s)+('Ring1' if j==0 else 'Middle1')),n=10)
        q=np.linspace(0,1,9)[:,None];v=np.linspace(0,1,5)[None]; X=.100+.052*q+0*v; patch('PocketFlap'+side(s),'vflap',J,s*X,.672+.016*q+.044*v,.0115,W=w_hem,edge=.006)
    buttons(J,[(-.122,.868),(-.108,.790),(-.082,.755),(-.092,.700),(.122,.868),(.108,.790)],'steel',.0115,.008,w_hem)
    f=J.frame(.108,.958,.022); star('LapelStar','silvergold',f,.032,.010,at(w_hem,f.o),k=6,inner=.42)
    f=J.frame(0,.970,.006,back=True); star('BackStar','steelsmooth',f,.026,.007,at(w_torso,f.o),k=8,inner=.30,spike=np.array([1,.55,.75,.55,1.,.55,.75,.55])); f=J.frame(0,.925,.006,back=True); star('BackDrop','gem',f,.017,.006,at(w_torso,f.o),k=4,inner=.34)
    for s in(1,-1): f=J.frame(s*.086,.772,.008,back=True); disc('BackButton'+side(s),'steel',f,.011,.006,at(w_hem,f.o))
    L=trousers([.185,.20,.22,.25,.29,.33,.37,.41,.45,.50,.55,.60,.65,.70],CV((.18,.050),(.22,.054),(.30,.055),(.40,.057),(.50,.064),(.58,.076),(.70,.082)),CV((.18,.052),(.22,.058),(.30,.058),(.40,.060),(.50,.069),(.58,.086),(.70,.096)),
      [(.625,.100,.064,.074),(.650,.136,.087,.099),(.685,.147,.096,.108),(.735,.138,.094,.098),(.775,.134,.092,.096)],wob=lambda a,z:.0035*np.sin(z*110+a*1.2)*np.exp(-((z-.25)/.06)**2)+.0025*np.sin(z*80-a)*np.exp(-((z-.42)/.05)**2))
    B=Loft([(.66,.1515,.0995,.1135),(.735,.1395,.0955,.0995)]); closed('Belt','belt',B,np.r_[.684,.687,.70,.718,.728,.731],W=HIPS,off=np.r_[-.004,.003,.004,.004,.003,-.003])
    f=B.frame(0,.707,.007); star('Buckle','steelsmooth',f,.031,.008,HIPS,k=8,inner=.62,spike=np.array([.62,.72,1.,.72,.62,.72,1.,.72])); disc('BuckleGem','steel',B.frame(0,.707,.013),.010,.006,HIPS)
    for i,(x1,z1,sg) in enumerate(((.128,.600,.050),(.134,.555,.062))):
        _,Q=hipchain(f'Chain{i}','steelsmooth',L,.056,.690,x1,z1,sg,.0165)
    o=Q[-1]+[0,-.004,-.036]; star('ChainDrop','steelsmooth',Frame(o,(.5,-1,0)),.026,.006,at(lambda V:w_trouser(V,1),o),k=4,inner=.36,spike=np.array([1,.55,1,.55]))
    S3=NS(front=.168,back=-.094,wf=.064,wb=.054,st=.030,open=(.052,-.058,.049,.050,.135,.125),bulge=.007,dome=1.15,shaft=[(.160,.0520,.0580,-.002),(.180,.0535,.0590,-.002),(.204,.0560,.0610,-.002),(.212,.0565,.0615,-.002)],gap=(.004,.026,.017)); P.shoe=S3; shoe(S3,key='boot')
    for s in(1,-1):
        W=lambda V,s=s:norm({side(s)+'Foot':1-sm(.10,.17,V[:,2])*.6,side(s)+'LowerLeg':sm(.10,.17,V[:,2])*.6}); 
        for p in PARTS[-8:]:
            if p.key=='boot' and p.name.endswith(side(s)): p.W=lambda V,s=s:(lambda k,w:norm({**{n:v*(1-k) for n,v in w.items()},side(s)+'LowerLeg':k}))(sm(.13,.205,V[:,2])*.75,w_foot(V,s))
        a=2*np.pi*np.arange(28)/28; hh=np.r_[-1.02,-1,-.5,.5,1,1.02]; A=np.stack([fm(s,np.cos(a)*(.0600+o_)-.002,np.sin(a)*(.0550+o_),.171+.0115*h) for h,o_ in zip(hh,(0,.0035,.0050,.0050,.0035,0))],1); G('AnkleStrap'+side(s),'Outfit','strap',A,closed=True,W=W)
        star('BootGem'+side(s),'steelsmooth',shoeframe(s,S3,.066,.004,.172,(1,0,0)),.0170,.007,W,k=4,inner=.62); star('BootStar'+side(s),'steelsmooth',shoeframe(s,S3,.020,.0640,.094,(0,1,.35)),.0160,.005,W,k=4,inner=.36)
        shoestrap('InstepStrap','strap',s,.062,.0095,zmin=.045,W=lambda V,s=s:w_foot(V,s))
    M=Mane([(1.704,.0,.0,.0),(1.697,.078,.078,.085),(1.670,.152,.146,.158),(1.615,.220,.214,.232),(1.535,.250,.255,.275),(1.460,.272,.285,.302),(1.385,.276,.275,.306),(1.315,.256,.235,.288),(1.245,.205,.195,.240),(1.190,.150,.145,.182),(1.140,.116,.115,.140)]); P.mane=M; rg=np.random.default_rng(37)
    shell(M,curve([0,35,60,85,105,130,180],[1.440,1.420,1.355,1.310,1.250,1.180,1.160]))
    curls(M,[dict(n=17,w0=.05,w1=.48,th=(-180,180),wd=.034,flick=.22,up=.040,swirl=26,hook=.028,thk=.30),dict(n=20,w0=.18,w1=.63,th=(-180,180),wd=.031,flick=.21,up=.040,swirl=22,hook=.026,thk=.30),dict(n=12,w0=.12,w1=.58,th=(-172,172),wd=.021,flick=.25,up=.045,swirl=30,hook=.034,puff=.09),dict(n=22,w0=.36,w1=.80,th=(-158,158),wd=.031,flick=.21,up=.034,swirl=18,hook=.026,thk=.30),
      dict(n=8,w0=.34,w1=.80,th=(46,122),wd=.029,flick=.16,up=.014,swirl=10,part=False,hook=.016,r=.95,puff=.05,jw=.02),dict(n=8,w0=.34,w1=.80,th=(-46,-122),wd=.029,flick=.16,up=.014,swirl=-10,part=False,hook=-.016,r=.95,puff=.05,jw=.02),dict(n=16,w0=.50,w1=.95,th=(98,262),wd=.029,flick=.16,up=.010,swirl=12,part=False,hook=.012,thk=.30),dict(n=15,w0=.62,w1=1.10,th=(92,268),wd=.025,flick=.10,up=.004,swirl=8,part=False,hook=.008,r=.90,thk=.30)],rg)
    fringe(M,[(-16,.09,-.138,1.306,.027,-.014,-60),(-11,.08,-.112,1.318,.032,-.016,-45),(-8,.08,-.086,1.326,.030,-.014,-34),(-6,.08,-.060,1.312,.028,.016,-24),(-4,.08,-.034,1.272,.026,.022,-14),(-2,.10,-.010,1.244,.020,.024,-5),(12,.08,.030,1.290,.020,-.026,14),(12,.08,.062,1.348,.022,.020,26),(12,.09,.096,1.334,.030,.022,38),(12,.09,.122,1.318,.032,.018,50),(17,.10,.146,1.300,.027,.018,62),(-22,.14,-.176,1.262,.024,-.008,-76),(22,.14,.176,1.262,.024,.008,76)])
    o=M(rad(34),M.wz(1.470),1.16); n=M.out(o); star('HairStar','steelsmooth',Frame(o,n),.032,.008,HEAD,k=8,inner=.24,spike=np.array([1,.55,.85,.55,1.,.55,.85,.55])); disc('HairGem','gem',Frame(o+n*.007,n),.0060,.004,HEAD,n=8)
# ================================================================ 4. pastel girl with the long curls
def w_hair(V,beta):
    z=V[:,2]; HZ=P.HZ; b=np.clip(np.broadcast_to(beta,z.shape),-90,90); W={}; top=1-sm(HZ[0]+.05,HZ[0]-.05,z); g=[np.ones_like(z)]+[sm(HZ[k]+.05,HZ[k]-.05,z) for k in(1,2,3)]+[np.zeros_like(z)]; seg=[g[k]*(1-g[k+1]) if k<3 else g[3] for k in range(4)]; W['Head']=top
    for c in range(5):
        a=np.interp(b,model.CH_X,np.eye(5)[c])
        for k in range(4): W[f'{model.CH_N[c]}_{k+1}']=(1-top)*seg[k]*a
    return norm(W)
def c4():
    P.update(name='PastelLolitaGirl',game='Momo',out=28,kx=1.075,ky=1.27,kz=1.12,chin=1.241,dy=0.,neck=.98,cheek=.14,ear=1.35,eary=.020,earz=-.002,eye=NS(x=.0650,z=1.3715,w=.0400,up=.0315,dn=.0285),SH=np.array([.106,.004,1.128]),UP=.190,FO=.198,hand=1.22,
      lv=(.94,1.04,1.195),hip=.765,knee=.440,ank=.120,ax=.055,hx=.060,fy=.012,ball=.068,splay=3,hem=(.905,.845),hem2=(.75,.64),skz=(.905,.70,.485),thigh=.060,HZ=[1.33,1.19,1.05,.93,.81])
    head();hands();earring('pearl','gold')
    S=Loft([(.925,.092,.076,.078),(.955,.090,.074,.076),(.985,.092,.076,.077),(1.02,.101,.083,.080),(1.06,.107,.086,.082),(1.10,.110,.083,.082),(1.13,.111,.074,.078),(1.155,.104,.062,.070),(1.172,.082,.053,.060),(1.185,.062,.048,.054),(1.205,.050,.045,.050)])
    closed('Blouse','shirt',S,np.linspace(.95,1.205,16),wob=lambda th,z:.0016*np.cos(th*20)*np.exp(-((z-.995)/.02)**2))
    z=np.linspace(.99,1.15,10); X=np.linspace(-.012,.012,5)[:,None]*np.ones(10); patch('Placket','placket',S,X,np.broadcast_to(z,X.shape),.0028,edge=.002); pearls('BlousePearls','pearl',[S.xz(np.array(0.),np.array(q),.006) for q in(1.078,1.052,1.026,1.002)],.0060,w_torso)
    # wide round collar with a lace edge that rests on the puffed sleeves
    rim=[(0,14,1.118),(.10,30,1.098),(.25,52,1.100),(.42,80,1.118),(.6,108,1.120),(.8,145,1.106),(1,179.6,1.100)]; of=[.011,.013,.019,.040,.047,.038,.020,.014]
    collar('Collar','pcollar',S,(1.186,1.200),rim,off=(.006,of),stand=.008,nu=33,nv=9,t_in=10)
    r=np.array(rim); u=np.linspace(0,1,120); th=rad(curve(r[:,0],r[:,1])(u)); zz=curve(r[:,0],r[:,2])(u); o=np.interp(u,np.linspace(0,1,8),of)
    for s in(1,-1):
        E=S(th,zz,o-.0015); I=S(th,zz+.012,o); E2=E-I; E2[:,2]=np.minimum(E2[:,2],-.002); d=unit(unit(E-np.array([0,0,1.13]))*[1,1,.0]+unit(E2)*[.2,.2,.9]); Q=[]
        for k,v in enumerate((-.004,.006,.014,.0215)): Q.append(E+d*(v*(1+.12*abs(np.sin(u*np.pi*26))*(k==3)))[:,None]+np.stack([0*u,0*u,.0022*np.sin(u*2*np.pi*26)*(k/3)],-1)+[0,0,.0012])
        Q=np.stack(Q,1); Q[...,0]*=s; G('CollarLace'+side(s),'Outfit','lace',Q,us=u,W=w_torso,hint='body')
    R=CV((-.050,.014),(-.034,.030),(-.01,.043),(.03,.059),(.08,.069),(.13,.063),(.158,.049),(.172,.0425)); R2=CV((.186,.0425),(.200,.050),(.235,.0600),(.270,.0590),(.305,.0480),(.328,.0350),(.336,.0325)); pw=lambda c0,c1:(lambda a,t:.0030*np.cos(a*13)*(np.exp(-((t-c0)/.022)**2)+np.exp(-((t-c1)/.022)**2)))
    for s in(1,-1):
        Wa=lambda V,s=s:w_arm(V,s)
        sleeve('Puff','sleeve',s,np.r_[-.050,-.042,-.028,-.012,.01,.035,.06,.085,.11,.13,.148,.162,.172],R,n=28,wob=pw(-.01,.155),sag=lambda t:.022*sm(.03,-.05,t))
        sleeve('ElbowBand','cuff',s,np.r_[.168,.170,.176,.182,.188,.190],np.r_[.040,.0445,.0455,.0455,.0445,.040],n=28,cap=False); sleeve('PuffLower','sleeve',s,np.r_[.186,.195,.207,.222,.24,.258,.275,.293,.31,.322,.332,.338],R2,n=28,wob=pw(.195,.325),cap=False)
        a=2*np.pi*(np.arange(60)+.5)/60; vv=np.linspace(0,1,5); d=model.armdir(s); up=np.array([s*np.sin(model.ARM),0,np.cos(model.ARM)]); fw=np.array([0,-1.,0]); rr=.0325+.0240*vv**.8+np.sin(a*15)[:,None]*.0045*vv; C=P.SH*[s,1,1]+(.336+.038*vv)[None,:,None]*d; G('CuffFrill'+side(s),'Outfit','lacefrill',C+(np.cos(a)[:,None]*rr)[...,None]*fw+(np.sin(a)[:,None]*rr)[...,None]*up,closed=True,W=Wa,vs=1-vv)
        sleeve('Forearm','leg',s,np.r_[.318,.335,.355,.375,.392,.402],np.r_[.0245,.0245,.0238,.0228,.0222,.0225],n=16,cap=False,flat=.92); PARTS[-1].mat='Skin';PARTS[-1].key='arm'
        for i,(t,q) in enumerate(((.180,.0505),(.330,.0440))): o_,n_,_=armpoint(s,t,38,q); bow(f'SleeveBow{side(s)}{i}',Frame(o_,n_,up=-d),.020,.0090,.022,.0060,24,W=at(Wa,o_),res=0,droop=4)
        c,_,d=armpoint(s,.388,0,0); u_=np.array([0,-1.,0]);v_=np.cross(d,u_); a=2*np.pi*np.arange(14)/14; pearls('Bracelet'+side(s),'pearl',c+(np.cos(a)[:,None]*u_+np.sin(a)[:,None]*v_)*.0290,.0056,Wa)
    # pinafore straps
    for s in(1,-1):
        zs=np.r_[.975,1.0,1.03,1.06,1.09,1.115,1.138]; xs=np.interp(zs,[.975,1.138],[.048,.080]); q=np.linspace(-1,1,5)[:,None]
        for bk in(False,True): patch('Strap'+side(s)+('Back' if bk else 'Front'),'pinkcloth',S,s*(xs[None]+q*.0125),np.broadcast_to(zs,(5,7)),.0062,back=bk,edge=.004)
        A=S(rad(np.linspace(40,140,11))[:,None],1.140+0*np.linspace(0,1,5)[None],.0); G('StrapTop'+side(s),'Outfit','pinkcloth',np.stack([np.stack([s*(.080+k*.0125)*np.ones(9),np.linspace(-.066,.070,9),1.142+.022*np.sin(np.linspace(0,np.pi,9))-k*.006],-1) for k in np.linspace(-1,1,5)]),W=w_torso,hint=np.array([0,0,1.]))
    f=S.frame(0,1.128,.026); f.R=Frame(f.o,(0,-1,.12)).R; bow('ChestBow',f,.066,.0265,.098,.0185,20,W=at(w_torso,f.o),droop=8,cut=.8,tailsurf=lambda A,T,Q:np.stack([A[...,0],np.minimum(A[...,1],S.xz(A[...,0],A[...,2],.010)[...,1]),A[...,2]],-1),tailW=w_torso)
    # rose brooch: rolled petals over a gold bezel
    o=f([[0,-.013,.002]])[0]; fr=Frame(o); W=at(w_torso,o); ringband('RoseBezel','goldpearl',o+[0,-.002,0],(0,1,.12),.0195,.0036,W,n=20); fr=Frame(o+[0,-.004,0])
    for i,(r0,n) in enumerate(((.0165,5),(.0110,4),(.0055,3))):
        for k in range(n):
            a=2*np.pi*k/n+i*.7; t=np.linspace(-1,1,5);v=np.linspace(0,1,4); A=np.stack([np.stack([(r0+.0035*np.sin(v*2.6))*np.cos(a+tt*1.0),-(.005+i*.0038+.0050*np.sin(v*1.8)*(1-.25*tt*tt)),(r0+.0035*np.sin(v*2.6))*np.sin(a+tt*1.0)],-1) for tt in t]); G(f'Rose{i}{k}','Outfit','rose',fr(A),W=W,hint=np.array([0,-1.,0]))
    pearls('BroochDrops','pearl',[o+[0,-.004,-.030],o+[0,-.003,-.041]],.0050,W)
    # skirt and its tiers
    sk=curve([.99,.955,.940,.92,.88,.80,.738,.672,.606,.54,.48,.45],[[.0945,.079],[.0960,.080],[.103,.086],[.122,.104],[.156,.140],[.208,.196],[.246,.236],[.294,.284],[.334,.324],[.366,.356],[.400,.390],[.412,.402]])
    fold=lambda th,z:sm(.94,.74,z)*(.0190*np.cos(th*11+.5*np.sin(th*11))+.0040*np.cos(th*5+.6)); P.sk=sk;P.fold=fold
    def K(th,z,off=0): r=sk(z);c,sn=np.cos(th),np.sin(th);R_=fold(th,z)+off; return np.stack([(r[...,0]+R_)*sn,-(r[...,1]+R_)*c,np.broadcast_to(z,np.broadcast(th,z).shape)+0.],-1)
    P.K=K; th=2*np.pi*(np.arange(110)+.5)/110; z=np.r_[.952,.938,.92,.89,.85,.81,.77,.73,.69,.655,.63,.622]; G('Skirt','Outfit','skirt',K(th[:,None],z[None],0.)[:,::-1],closed=True,us=np.arange(111)/110,vs=((z-.622)/(.952-.622))[::-1],W=w_hem,hint='body')
    def tier(name,key,z0,z1,o0,o1,waves,amp,n=152):
        t=2*np.pi*(np.arange(n)+.5)/n; v=np.r_[0,.2,.45,.72,1.]; Z=z0+(z1-z0)*v; A=K(t[:,None],Z[None],o0+(o1-o0)*v[None]+np.sin(t*waves)[:,None]*amp*v[None]**.8); A[...,2]+=np.sin(t*waves+.8)[:,None]*amp*.25*v[None]; G(name,'Outfit',key,A[:,::-1],closed=True,us=np.arange(n+1)/n,vs=1-v[::-1],W=w_hem,hint='body')
    tier('LaceTier1','pinklace',.645,.590,.004,.014,40,.0060); tier('LaceTier2','pinklace',.612,.562,-.003,.010,40,.0060); tier('BlueTier','bluefloral',.590,.522,-.012,.002,36,.0075); tier('LaceTier3','creamlace',.545,.470,-.016,.004,36,.0090)
    t=2*np.pi*(np.arange(48)+.5)/48; G('Lining','Outfit','lining',K(t[:,None],np.r_[.935,.88,.80,.72,.62,.53][None],-.020)[:,::-1],closed=True,W=w_hem,hint='body')
    z=np.r_[.662,.6625,.672,.6815,.682]; G('BlueRibbon','Outfit','blueband',K(th[:,None],z[None],np.r_[.001,.0055,.0062,.0055,.001][None])[:,::-1],closed=True,us=np.arange(111)/110,W=w_hem,hint='body')
    W0=Loft([(.93,.0985,.082,.084),(.965,.0945,.079,.0805),(.995,.0965,.080,.081)]); closed('Sash','sash',W0,np.r_[.936,.938,.95,.965,.98,.990,.992],off=np.r_[-.004,.003,.004,.004,.004,.003,-.004],wob=lambda th,z:.0012*np.cos((z-.965)*420))
    def hem_at(deg,z,off):
        o=K(np.array(rad(deg)),np.array(z),off); e=1e-2; n=unit(np.cross(K(np.array(rad(deg)+e),np.array(z))-K(np.array(rad(deg)-e),np.array(z)),K(np.array(rad(deg)),np.array(z+e))-K(np.array(rad(deg)),np.array(z-e)))); n=n if n@np.array([np.sin(rad(deg)),-np.cos(rad(deg)),0])>0 else -n; return o,n
    def onsk(A,off):
        t=np.arctan2(A[...,0],-A[...,1]); q=K(t,np.clip(A[...,2],.46,.95),off); r0=np.hypot(q[...,0],q[...,1]); r1=np.hypot(A[...,0],A[...,1]); k=np.clip(r1,r0,r0+.012); return np.stack([np.sin(t)*k,-np.cos(t)*k,A[...,2]],-1)
    for i,b in enumerate((42,95,145,215,265,318)): o,n=hem_at(b,.672,.018); bow(f'HemBow{i}',Frame(o,n),.050,.0225,.066,.0150,30,heartsize=.0235,pearls=14,stone='heart_pearl',W=at(w_hem,o),tailW=w_hem,tailsurf=lambda A,T,Q:onsk(A,.012),res=0,droop=6,cut=.7,keys=('bribbon','bribbon_tail'),pearl='gold')
    for i,b in enumerate((0,180)): o,n=hem_at(b,.672,.012); brooch(f'HemHeart{i}',Frame(o,n),.026,16,'heart_pearl' if b else 'heart_blue',at(w_hem,o),pk='gold')
    rg=np.random.default_rng(4); 
    for i,(b,z,r,c) in enumerate([(0,.895,.012,'petalwhite'),(8,.838,.015,'petalwhite'),(-8,.775,.014,'petalblue'),(14,.728,.018,'petalblue'),(-32,.812,.018,'petalblue'),(-27,.744,.019,'petalpink'),(34,.814,.018,'petalblue'),(40,.750,.019,'petalpink')]+[(x,q,.018,k) for x,q,k in((62,.80,'petalblue'),(74,.735,'petalpink'),(86,.80,'petalpink'),(100,.745,'petalblue'),(112,.805,'petalblue'),(126,.735,'petalpink'),(142,.775,'petalblue'))]+[(-x,q,.018,k) for x,q,k in((62,.80,'petalblue'),(74,.735,'petalpink'),(86,.80,'petalpink'),(100,.745,'petalblue'),(112,.805,'petalblue'),(126,.735,'petalpink'),(142,.775,'petalblue'))]): o,n=hem_at(b,z,.002); flower(f'SkirtFlower{i}',Frame(o,n),r,at(w_hem,o),c,'goldpearl')
    pearls('SkirtPearls','pearl',[hem_at(b,z,.003)[0] for b,z in((-14,.860),(20,.880),(3,.740),(-18,.720),(26,.770),(50,.772),(-48,.778),(68,.76),(-68,.76),(93,.77),(-93,.77),(118,.77),(-118,.77),(5,.70),(-38,.70),(150,.72),(-150,.72))],.0052,w_hem)
    o=np.array([0,.094,.965]); f=Frame(o,(0,1,.12)); bow('SashBow',f,.108,.0480,.235,.0420,17,W=HIPS,droop=4,cut=.7,res=1,tailW=w_hem,tailsurf=lambda A,T,Q:(lambda t,z:np.where((z<.93)[...,None],np.maximum(1,np.hypot(*np.moveaxis(K(t,np.clip(z,.46,.95),.014)[...,:2],-1,0))/np.maximum(np.hypot(A[...,0],A[...,1]),1e-6))[...,None]*A*[1,1,0]+A*[0,0,1],A))(np.arctan2(A[...,0],-A[...,1]),A[...,2]),keys=('velvetribbon','velvet_tail')); fb=Frame(o+[0,.022,0],(0,1,.1)); disc('SashPearl','heart_pearl',fb,.014,.010,HIPS,n=14); a=2*np.pi*np.arange(12)/12; pearls('SashRing','gold',fb(np.stack([.0165*np.cos(a),0*a-.002,.0165*np.sin(a)],-1)),.0045,HIPS)
    # legs
    legtube('Leg','Skin','leg',[.345,.365,.385,.41,.44,.47,.51,.56,.62,.70,.77],CV((.34,.0445),(.40,.0460),(.47,.0475),(.55,.0510),(.77,.0570)),CV((.34,.047),(.40,.048),(.47,.050),(.55,.055),(.77,.062)),n=20)
    legtube('Bloomers','Outfit','cream',[.585,.587,.60,.64,.69,.74,.78],np.r_[.0545,.0620,.0650,.0665,.0660,.0650,.0620],np.r_[.0590,.0670,.0710,.0730,.0730,.0720,.0690],n=20,clampx=.0012,cap1=True)
    rr=CV((.05,.0350),(.10,.0350),(.14,.0355),(.20,.0400),(.28,.0455),(.34,.0465),(.36,.0465)); zz=np.r_[.05,.07,.09,.11,.13,.155,.18,.21,.24,.27,.30,.33,.352,.358,.354]; r_=rr(np.minimum(zz,.36)); r_[-2:]=[.0478,.0452]
    legtube('Sock','Outfit','sock',zz,r_,r_*1.06,n=24)
    n=80; a=2*np.pi*(np.arange(n)+.5)/n-np.pi/2; vv=np.linspace(0,1,4)
    for s in(1,-1):
        Wl=lambda V,s=s:w_leg(V,s)
        for nm,z0,z1,g1 in(('Up',.350,.372,.007),('Down',.350,.318,.0135)):
            Z=z0+(z1-z0)*vv; g=.0040+(g1-.004)*vv**.8+np.sin(a*18)[:,None]*.0036*vv; X=P.ax+np.cos(a)[:,None]*(.0465+g);Y=legy(Z)[None]+np.sin(a)[:,None]*(.0495+g); X=np.maximum(X,.0015); G('SockLace'+nm+side(s),'Outfit','lacefrill',np.stack([s*X,Y,np.broadcast_to(Z,X.shape)],-1),closed=True,W=Wl,vs=1-vv)
        an=rad(-90+22); o=np.array([s*(P.ax+np.cos(an)*.064),legy(np.array(.345))+np.sin(an)*.066,.343]); bow('SockBow'+side(s),Frame(o,(np.cos(an)*s,np.sin(an),0)),.031,.0140,.046,.0085,22,heartsize=.0175,pearls=12,stone='heart_pearl',W=at(Wl,o),res=0,pearl='gold')
    S4=NS(front=.122,back=-.080,wf=.0525,wb=.044,st=.020,open=(.052,-.058,.034,.036,.060,.088),dip=-.010,bulge=.005,dome=.95,gap=(-.012,.004,.011)); P.shoe=S4; shoe(S4)
    # stocking foot inside the open shoe
    for s in(1,-1):
        W=lambda V,s=s:w_foot(V,s); cs=[(-.010,.100,.0345,.036,12),(.004,.082,.0345,.038,35),(.022,.068,.0350,.032,58),(.045,.056,.0350,.026,75),(.068,.046,.033,.020,85)]; a=2*np.pi*(np.arange(20)+.5)/20; A=np.stack([fm(s,f_-np.sin(a)*ry*np.cos(rad(t)),np.cos(a)*rx,z_+np.sin(a)*ry*np.sin(rad(t))*-1) for f_,z_,rx,ry,t in cs],1); G('SockFoot'+side(s),'Outfit','sock',A,closed=True,W=W)
        t=np.linspace(rad(-10),rad(190),17); A=np.stack([fm(s,.030+.004*h+.006*np.sin(t),.0405*np.cos(t),.078+.031*np.sin(t)+h*.0068) for h in(-1,-.5,0,.5,1)],1); G('Strap'+side(s),'Outfit','strap',A,W=W,hint=np.array([0,-.8,1.]))
        o,nn=fm(s,np.array(.036),np.array(.0415),np.array(.0815)),fm(s,np.array(.35),np.array(1.),np.array(0.))-fm(s,np.array(0.),np.array(0.),np.array(0.)); brooch('Buckle'+side(s),Frame(o,nn),.021,13,'heart_pearl',W,pk='gold')
        o=fm(s,np.array(.072),np.array(0.),np.array(.0640)); bow('ShoeBow'+side(s),Frame(o,(0,-.55,1),up=(0,.8,.5)),.027,.0115,.012,.007,20,W=W,res=0,tails=False,keys=('shoebow','shoebow'))
    hair4()
def hair4():
    M=Mane([(1.660,.0,.0,.0),(1.654,.050,.050,.055),(1.634,.100,.100,.108),(1.590,.150,.150,.160),(1.535,.180,.176,.190),(1.470,.194,.186,.204),(1.405,.196,.180,.206),(1.340,.188,.165,.196),(1.28,.17,.14,.18)]); P.mane=M; rg=np.random.default_rng(5)
    # crown, parted in the middle
    for s in(1,-1):
        sv=np.linspace(0,1,27);t=np.linspace(0,1,15); T0=np.interp(sv,[0,1],[-3,181]); lo=curve([0,.10,.22,.36,.5,.7,1],[1.505,1.492,1.455,1.400,1.375,1.36,1.36])(sv); wl=M.wz(lo)
        w=.012+(wl[:,None]-.012)*t[None]; off=(.965+.012*np.cos(sv*2*np.pi*10)[:,None]*np.sin(np.pi*t)[None]-.018*np.exp(-(t/.05)**2)[None])*(1-np.interp(sv,[0,.38,.5,1],[.19,.16,.05,.03])[:,None]*sm(.62,1.,t)[None]); swing=np.interp(sv,[0,.15,.5,1],[0,10,4,0])[:,None]*t[None]**1.2; A=M(rad(T0[:,None]*1.+swing),w,off); A[...,0]*=s
        G('HairCap'+side(s),'Hair','hair_cap',A,us=sv,vs=1-t,W=HEAD,hint=np.array([s*1.,0,.4]) if False else 'body')
        # wispy bangs
        for i,(a0,xe,ze,wd,fl) in enumerate(((1,-.003,1.462,.017,.005),(2,.016,1.450,.019,.008),(4,.036,1.458,.020,.012),(6,.060,1.446,.022,.016),(9,.084,1.442,.022,.018),(13,.106,1.414,.021,.016),(18,.124,1.366,.019,.010))):
            p0=M(rad(a0),.10,1.0);p1=M(rad(a0+3+i*8),.36,1.035);p2=np.array([xe*.92,hy(np.array([min(xe*.92,.11)]),np.array([ze+.045]))[0]-.024,ze+.045]);p3=np.array([xe,hy(np.array([min(xe,.115)]),np.array([ze]))[0]-.014,ze]);p4=p3+[fl,.004,-.012]
            A_=np.array([M(rad(a0+(3+i*8)*k),.09+.27*k,.985+.05*k) for k in(0,.3,.62,1)]+[p2,p3+[fl*.5,0,-.004]]); C=curve(np.linspace(0,1,6),A_,'c')(np.linspace(0,1,22)); C[:,0]*=s; lock(C,M.out(C),wd,.26,tip=.26)
        # side tendrils in front of the ears
        q=np.linspace(0,1,34); z=1.42-.30*q; C=np.stack([s*(.132+.020*q+.013*np.sin(q*9+.4)),-.060+.010*np.cos(q*9)-.012*q,z],-1); lock(C,unit(C-[0,0,1.3]),.0105,.5,W=lambda V,s=s:w_hair(V,s*90),key='hair_lock')
    X=curve([.76,.85,.95,1.05,1.15,1.25,1.33,1.42,1.52,1.60],[.312,.335,.345,.340,.315,.276,.236,.200,.166,.110]); Yc=curve([.76,.95,1.05,1.15,1.25,1.33,1.42,1.6],[.120,.112,.100,.080,.050,.030,.012,.010]); Yr=curve([.76,.95,1.05,1.15,1.25,1.33,1.42,1.52,1.6],[.120,.120,.112,.110,.130,.150,.168,.150,.110])
    def strand(b,z0,z1,rad_,turn,amp,ph,w,thk,n=8,m=72,key='hair_lock'):
        import kit
        if kit.LOW: m,n,w=(26 if m>30 else 10),4,w*1.12
        q=np.linspace(0,1,m); z=z0+(z1-z0)*q; br=rad(b); r=.90+(rad_-.90)*sm(0,.27,q); ax=np.stack([np.sin(br)*X(z)*r,Yc(z)+np.cos(br)*Yr(z)*r,z],-1); out=unit(np.stack([np.sin(br)*np.ones(m),np.cos(br)*np.ones(m)+.15,0*z],-1)); lat=np.cross(out,[0,0,1.]); A=amp*sm(.10,.55,q)*(1+.35*q); fz=2*np.pi*turn*(q**1.10)+ph
        C=ax+lat*(A*np.sin(fz))[:,None]+out*(A*.62*np.cos(fz))[:,None]+[0,0,1]*(A*.30*np.sin(2*fz))[:,None]; cu=sm(.70,1.05,q); C+=lat*(np.sign(np.cos(fz[-1]))*cu*.018)[:,None]+[0,0,1]*(cu**2*.018)[:,None]; ref=unit(out+lat*(.45*np.cos(fz))[:,None]); lock(C,ref,w,thk,W=lambda V,b=b:w_hair(V,b),n=n,key=key,tip=.36,root=.5)
    for i,b in enumerate(np.linspace(-104,104,27)):
        e=abs(b)/90; strand(b,1.545-.060*e**1.6,.800+.050*e**1.6+rg.uniform(-.03,.02),1.03+.03*(i%2),3.6+rg.uniform(-.15,.15),.040+rg.uniform(-.003,.005),1.9*(1 if b>=0 else -1)+b*.010+(i%3)*.4+rg.uniform(-.3,.3),.031,.52,n=6)
    for i,b in enumerate(np.linspace(-98,98,15)): e=abs(b)/90; strand(b,1.46,.830+.05*e+rg.uniform(-.02,.02),.86,3.0+rg.uniform(-.2,.2),.026,1.2*(1 if b>=0 else -1)+b*.01+rg.uniform(-.3,.3),.044,.40,m=22,n=6,key='hair_under')
    for i,b in enumerate((-104,-90,-70,-45,-15,20,48,72,92,104)): strand(b,1.42,.86+rg.uniform(-.05,.05),1.12,3.9+rg.uniform(-.4,.4),.032,rg.uniform(0,6.28),.0125,.6,n=5,m=60)
    b=rad(np.linspace(-90,90,25)); z=np.linspace(0,1,14); B,Z=np.meshgrid(b,z,indexing='ij'); Z=1.50-Z*(.62+.03*np.sin(B*11)); r=.74+.02*np.cos(B*14+Z*20); G('HairBack','Hair','hair_under_sheet',np.stack([np.sin(B)*X(Z)*r,Yc(Z)+np.cos(B)*Yr(Z)*r,Z],-1)[:,::-1],W=lambda V:w_hair(V,np.degrees(np.arctan2(V[:,0]/.2,np.maximum(V[:,1]-.03,.001)/.1))),hint='body')
    # braids from the temples to the back
    for s in(1,-1):
        T=np.linspace(0,1,40); pts=np.array([M(rad(a),M.wz(z),1.03) for a,z in((34,1.590),(56,1.545),(80,1.490),(105,1.455),(130,1.452),(158,1.480))]); C=curve(np.linspace(0,1,6),pts,'c')(T); C[:,0]*=s; N=M.out(C); Tn=unit(np.gradient(C,axis=0)); L=np.cross(Tn,N)
        for j in range(3): f=2*np.pi*(T*5.0+j/3); D=C+L*(.0125*np.sin(f))[:,None]+N*(.0060*np.sin(2*f)+.004)[:,None]; w=.0120*np.sin(np.pi*np.clip(T*.9+.08,0,1))**.35; G(f'Braid{side(s)}{j}','Hair','hair_lock2',tube(D,N,w,w*.62,6),closed=True,cap0=True,cap1=True,W=HEAD,vs=np.linspace(1,0,40))
        for i,(a,z,r,k) in enumerate(((44,1.560,.0215,'petalpink'),(58,1.505,.0215,'petalwhite'))): o=M(rad(a),M.wz(z),1.13)*[s,1,1]; flower(f'HairFlower{side(s)}{i}',Frame(o,M.out(o)),r,HEAD,k,'goldpearl')
    # the big velvet bow at the back of the crown
    o=np.array([0,.205,1.575]); f=Frame(o,(0,1,.25)); bow('HairBow',f,.205,.0640,.1,.03,20,W=HEAD,tails=False,droop=-14,depth=.20,res=2,keys=('velvetribbon','velvet_tail'))
    f2=Frame(o+[0,-.026,-.008],(0,1,.25)); bow('HairBowB',f2,.232,.0520,.1,.03,20,W=HEAD,tails=False,droop=4,depth=.14,res=1,keys=('velvetribbon','velvet_tail'))
    fb=Frame(o+[0,.026,.004],(0,1,.2)); disc('BowPearl','heart_pearl',fb,.0190,.012,HEAD,n=16); a=2*np.pi*np.arange(14)/14; pearls('BowPearlRing','goldpearl',fb(np.stack([.0225*np.cos(a),0*a-.002,.0225*np.sin(a)],-1)),.0052,HEAD); pearls('BowDrops','pearl',[o+[0,.034+k*.002,-.036-k*.014] for k in range(4)],.0052,HEAD)
    for s in(1,-1):
        nb=side(s)+'BowTail'; t=np.linspace(0,1,12);q=np.linspace(-1,1,6);T,Q=np.meshgrid(t,q,indexing='ij'); an=rad(20); wd=.038*(.42+.58*T**.6); l=.255*T*(1-.10*np.where(T>.99,1-abs(Q)*2,0)); Xx=np.sin(an)*l+np.cos(an)*Q*wd; Zz=o[2]-np.cos(an)*l+np.sin(an)*Q*wd; Yy=o[1]+.012+(Yc(Zz)+Yr(np.minimum(Zz,1.59))*1.0+.052-o[1]-.012)*sm(0,.5,T)+.004*np.cos(Q*np.pi); G('HairBowTail'+side(s),'Outfit','velvet_tail',np.stack([s*Xx,Yy,Zz],-1),W=lambda V,nb=nb:norm({'Head':1-sm(1.54,1.44,V[:,2]),nb:sm(1.54,1.44,V[:,2])}),hint=np.array([0,1.,0]))
CAST={'1':c1,'2':c2,'3':c3,'4':c4}
def build(cid):
    PARTS.clear();P.clear();core.LID={};import kit;kit._k[0]=0; CAST[cid](); kit.fix()
    for p in PARTS: assert np.isfinite(p.V).all(),p.name
    return PARTS
def skeleton():
    B={}; L=P.lv
    def b(n,p,h,t): B[n]=(p,np.asarray(h,float),np.asarray(t,float))
    b('Root',None,(0,0,0),(0,0,.12)); b('Hips','Root',(0,.004,P.hip+.02),(0,.004,L[0])); b('Spine','Hips',(0,.004,L[0]),(0,.004,L[1])); b('Chest','Spine',(0,.004,L[1]),(0,.004,L[2])); b('Neck','Chest',(0,.004,L[2]),(0,.004,P.chin+.004)); b('Head','Neck',(0,.004,P.chin+.004),(0,.004,P.chin+.36))
    for s in(1,-1):
        n=side(s); m=np.array([s,1,1]); d=model.armdir(s); S=P.SH*m; E=S+d*P.UP; Wr=S+d*(P.UP+P.FO); org=S+d*(P.UP+P.FO+.006); HS=P.hand
        b(n+'Shoulder','Chest',(s*.025,.004,P.SH[2]-.004),S); b(n+'UpperArm',n+'Shoulder',S,E); b(n+'LowerArm',n+'UpperArm',E,Wr); b(n+'Hand',n+'LowerArm',Wr,Wr+d*.05); fw=np.array([0,-1,0.])
        for i,f in enumerate(('Little','Ring','Middle','Index')): o=org+(d*.041+fw*(-.0195+.00975*(i+.5)))*HS; b(f'{n}{f}1',n+'Hand',o,o+d*.017*HS); b(f'{n}{f}2',f'{n}{f}1',o+d*.017*HS,o+d*.032*HS)
        t0=org+(d*.016+fw*.018)*HS; t1=org+(d*.026+fw*.033)*HS; b(n+'Thumb1',n+'Hand',t0,t1); b(n+'Thumb2',n+'Thumb1',t1,t1+(d*.014+fw*.009)*HS)
        H=(s*P.hx,.002,P.hip);K=(s*legx(P.knee),P.fy*.3-.004,P.knee);A=(s*P.ax,P.fy,P.ank); zb=P.shoe.st*.6+.008; ball=fm(s,np.array(P.ball),np.array(0.),np.array(zb)); tip=fm(s,np.array(P.shoe.front-.004),np.array(0.),np.array(zb))
        b(n+'UpperLeg','Hips',H,K); b(n+'LowerLeg',n+'UpperLeg',K,A); b(n+'Foot',n+'LowerLeg',A,ball); b(n+'Toes',n+'Foot',ball,tip)
    for k in range(8):
        t=np.array(rad(45*k))
        if 'K' in P:
            q=[P.K(t,np.array(z)) for z in P.skz]; b(f'Skirt{k}_1','Hips',q[0],q[1]); b(f'Skirt{k}_2',f'Skirt{k}_1',q[1],q[2])
        else: q=[np.array([P.skr[0]*np.sin(t),-P.skr[1]*np.cos(t),z]) for z in P.skz]; b(f'Skirt{k}_1','Hips',q[0],q[1])
    if 'HZ' in P:
        Xc=curve([.78,.95,1.1,1.25,1.35],[.31,.34,.325,.27,.225]);Yc=curve([.78,.95,1.1,1.25,1.35],[.12,.112,.09,.05,.025]);Yr=curve([.78,.95,1.1,1.25,1.35],[.12,.12,.11,.13,.155])
        for n,be in zip(model.CH_N,model.CH_X):
            q=[np.array([np.sin(rad(be))*Xc(z),Yc(z)+np.cos(rad(be))*Yr(z),z]) for z in P.HZ]
            for k in range(4): b(f'{n}_{k+1}','Head' if k==0 else f'{n}_{k}',q[k],q[k+1])
    for s in(1,-1):
        n=side(s); pv=core.LID[s][0]; b(n+'EyeLid','Head',pv,pv+np.array([0,0,-.03])); o=P['ear%d'%s]; b(n+'Earring','Head',o,o-[0,0,.035])
        if 'HZ' in P: b(n+'BowTail','Head',(s*.03,.225,1.545),(s*.085,.245,1.35))
    return B
if __name__=='__main__':
    for c in '1234':
        ps=build(c); from collections import Counter; k=Counter()
        for p in ps:k[p.mat]+=len(p.F)
        q=sum(len(f)==4 for p in ps for f in p.F); print(P.name,len(ps),dict(k),'quads',q/sum(k.values()),'keys',sorted({p.key for p in ps})); skeleton()
