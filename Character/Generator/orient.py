import numpy as np,model
from core import *
def axis_out(p):
    """outward test: normals should point away from the part's local core"""
    V=p.V; res=[]
    for f in p.F:
        q=V[f]; n=np.cross(q[2]-q[0],q[3]-q[1]); c=q.mean(0); res.append((n,c))
    N=np.array([r[0] for r in res]);C=np.array([r[1] for r in res]); return N,C
def score(p):
    N,C=axis_out(p); nm=p.name; V=p.V
    if nm.startswith(('Collar','Lace','Placket','Suspender','Waistband','Blouse','Plaid','Panel','Petticoat','Lining','HairCap','HairBack')): core=np.stack([0*C[:,0],0*C[:,1],C[:,2]],1); 
    elif nm.startswith('HairBowTail'): core=C*[1,0,1]
    elif 'Tail' in nm: core=np.stack([0*C[:,0]+(np.sign(V[:,0].mean())*model.LEGX if nm.startswith('SockBow') else 0),0*C[:,1]+(.014 if nm.startswith('SockBow') else 0),C[:,2]],1)
    elif nm.startswith('ShoeTrim'): U=p.grid[:-1]; m=U.mean(1); core=m[np.argmin(((C[:,None]-m[None])**2).sum(-1),1)]
    elif 'Pearls' in nm:
        import scipy.sparse as sp; from scipy.sparse.csgraph import connected_components as cc
        E=np.array([(f[i],f[i-1]) for f in p.F for i in range(4)]); k,l=cc(sp.coo_matrix((np.ones(len(E)),E.T),(len(V),)*2)); m=np.array([V[l==i].mean(0) for i in range(k)]); core=m[l[[f[0] for f in p.F]]]
    elif nm.startswith(('Head',)): core=np.stack([0*C[:,0],0*C[:,1]+.0,C[:,2]],1)
    elif nm.startswith('Lid'): core=C+[0,1,0]
    elif p.grid is not None and getattr(p,'closed',False): 
        g=p.grid[:-1]; m=g.mean(0); core=m[np.argmin(((C[:,None]-m[None])**2).sum(-1),1)]
    else: core=V0=p.V.mean(0)[None]
    if core is None: return None
    d=C-core
    if nm.startswith(('HairCap',)): d=C-np.array([0,.01,1.472])
    return float(np.sign((N*d).sum(-1)).mean())
def fix(parts):
    n=0
    for p in parts:
        if score(p)<-.5: p.F=[f[::-1] for f in p.F];p.UV=[u[::-1] for u in p.UV]; n+=1
    return n
if __name__=='__main__':
    P=model.build(); print('flipped',fix(P))
    for p in P:
        s=score(p)
        if s is None or s<.3: print(p.name,s)
