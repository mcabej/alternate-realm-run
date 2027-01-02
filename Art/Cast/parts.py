import bpy, os, math
import numpy as np
CORE=['hips','spine','chest','neck','head','clavL','armL','foreL','handL','clavR','armR','foreR','handR','thighL','shinL','footL','thighR','shinR','footR']
TAILS=[f'tail{k}{i}' for k in ('F','B','L','R','FL','FR','SL','SR','BL','BR') for i in range(3)]+[f'gown{k}{i}' for k in ('FL','FR','OL','OR','SL','SR','BL','BR') for i in range(3)]
HAIR=[f'{k}{i}' for k in ('hairB','hairL','hairR','capeL','capeB','capeR','scarfL','scarfR') for i in range(3)]
BONES=CORE+TAILS+HAIR; AT={b:i for i,b in enumerate(BONES)}
class Part:
    """A piece of somebody: points, normals, where they are in a picture, a colour to multiply it by, which bones they follow, faces, and the piece of the original each face was in.
    X: which dye every point takes (stamp in pieces.py). keys: how far each point goes in every other shape it can take"""
    def __init__(s,V,N,UV,C,W,F,I,img,name,X=None,keys={}): s.V,s.N,s.UV,s.C,s.W,s.F,s.I,s.img,s.name,s.X,s.keys=V,N,UV,C,W,F,I,img,name,X,dict(keys)
    def copy(s): return Part(s.V.copy(),s.N.copy(),s.UV.copy(),s.C.copy(),s.W.copy(),s.F.copy(),s.I.copy(),s.img,s.name,None if s.X is None else s.X.copy(),s.keys)
    def faces(s,keep):
        F=s.F[keep]; used=np.unique(F); back=np.full(len(s.V),-1); back[used]=np.arange(len(used)); return Part(s.V[used],s.N[used],s.UV[used],s.C[used],s.W[used],back[F],s.I[keep],s.img,s.name,None if s.X is None else s.X[used],{k:d[used] for k,d in s.keys.items()})
    def islands(s,ids,drop=False): return s.faces(np.isin(s.I,list(ids))!=drop)
    def on(s,*bones): return s.W[:,[AT[b] for b in bones]].sum(1)   # how much each point follows these bones
    def where(s,points): return s.faces(points[s.F].mean(1)>0.5)
    def dye(s,c,ids=None):
        if ids is None: s.C[:]=c
        else: s.C[np.unique(s.F[np.isin(s.I,list(ids))])]=c
        return s
def pixels(im):
    a=np.empty(im.size[0]*im.size[1]*4,np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1],im.size[0],4).copy()
def number(V,F):
    """Pieces that hang together, also across the seams of the picture"""
    _,w=np.unique(np.round(V,5),axis=0,return_inverse=True); w=w.ravel(); p=np.arange(w.max()+1)
    def find(a):
        while p[a]!=a: p[a]=p[p[a]]; a=p[a]
        return a
    for a,b,c in w[F]: ra,rb,rc=find(a),find(b),find(c); p[rb]=ra; p[find(rc)]=ra
    r=np.array([find(a) for a in w[F[:,0]]]); u,inv,n=np.unique(r,return_inverse=True,return_counts=True); order=np.argsort(-n,kind='stable'); rank=np.empty(len(u),int); rank[order]=np.arange(len(u)); return rank[inv.ravel()]
def read(o,img,name,bone,faces=None,turn=False,key=None):
    """An object as a Part. bone: what one of its bones is called here"""
    me=o.data; me.calc_loop_triangles(); T=np.empty(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('loops',T); T=T.reshape(-1,3); mi=np.empty(len(T),int); me.loop_triangles.foreach_get('material_index',mi)
    if faces is not None: T=T[np.isin(mi,faces)]
    n=len(me.loops); lv=np.empty(n,int); me.loops.foreach_get('vertex_index',lv); uv=np.empty(n*2); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); nn=np.empty(n*3); me.corner_normals.foreach_get('vector',nn); nn=nn.reshape(-1,3)
    co=np.empty(len(me.vertices)*3); (key or me).__class__; (key.data if key else me.vertices).foreach_get('co',co); co=co.reshape(-1,3)
    c=np.ones((n,3)); at=me.color_attributes.get('Color')
    if at:
        k=np.empty(len(at.data)*4); at.data.foreach_get('color_srgb',k); k=k.reshape(-1,4)[:,:3]; c=k if at.domain=='CORNER' else k[lv]
    groups=[bone(g.name) for g in o.vertex_groups]; W=np.zeros((len(me.vertices),len(BONES)))
    for v in me.vertices:
        for g in v.groups:
            b=groups[g.group]
            if b: W[v.index,AT[b]]+=g.weight
    W/=np.maximum(W.sum(1,keepdims=True),1e-9); m=np.array(o.matrix_world) if turn else np.eye(4)
    row=np.concatenate([lv[:,None].astype(float),np.round(uv,5),np.round(nn,2),np.round(c,3)],1)[T.ravel()]; _,first,inv=np.unique(row,axis=0,return_index=True,return_inverse=True); l=T.ravel()[first]; V=co[lv[l]]@m[:3,:3].T; N=nn[l]@m[:3,:3].T; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9); F=inv.reshape(-1,3); return Part(V,N,uv[l],c[l],W[lv[l]],F,number(V,F),img,name)
def joints(rig): return {b.name:np.array(b.head_local) for b in rig.data.bones}
def game(role):
    with bpy.data.libraries.load(os.path.abspath(f'Art/{role}.blend')) as (a,b): b.objects=a.objects
    rig=[o for o in b.objects if o.type=='ARMATURE'][0]; skin=[o for o in b.objects if o.type=='MESH'][0]; im=bpy.data.images.load(os.path.abspath('Art/Hero.png' if role=='Hero' else f'Assets/RealmRun/Resources/Textures/{role}.png')); im.alpha_mode='CHANNEL_PACKED'
    return read(skin,pixels(im),role,lambda n:n if n in AT else None), joints(rig)
# ---------- Fitting a piece made for one skeleton onto another ----------
NEXT={'hips':'spine','spine':'chest','chest':'neck','neck':'head','armL':'foreL','foreL':'handL','handL':'gripL','thighL':'shinL','shinL':'footL','armR':'foreR','foreR':'handR','handR':'gripR','thighR':'shinR','shinR':'footR'}
LIMB={b for b in NEXT if b[-1] in 'LR'}
def frame(J,b):
    if b not in LIMB: return np.eye(3)
    y=J[NEXT[b]]-J[b]; y/=np.linalg.norm(y); f=np.array([0,-1.,0]); f=f-y*f.dot(y); f/=np.linalg.norm(f); return np.stack([np.cross(y,f),y,f],1)
def fit(p,A,B,wide={},keep=()):
    """Moves p from skeleton A to skeleton B. wide: for a bone, how much thicker across and front to back (and for head, hand and foot, lengthwise as well)"""
    M={}
    for b in BONES:
        root='tail' if b[:4] in('tail','gown') else 'head' if b.startswith('hair') else 'chest' if b[:4] in('cape','scar') else b
        if b not in CORE and b in A and b in B and b in keep: root=b
        if root in M: M[b]=M[root]; continue
        w=wide.get(root,wide.get(root[:-1] if root[-1] in 'LR' else root,1)); w=(w,w,w) if np.isscalar(w) else w; at='hips' if root=='tail' else root; Ra,Rb=frame(A,root),frame(B,root); k=np.ones(3)
        if root in LIMB: k[:]=w[0],np.linalg.norm(B[NEXT[root]]-B[root])/np.linalg.norm(A[NEXT[root]]-A[root]),w[1]
        elif root in NEXT: k[:]=w[0],w[1],(B[NEXT[root]][2]-B[root][2])/(A[NEXT[root]][2]-A[root][2])
        elif root=='tail': k[:]=w[0],w[1],w[2]*(B['thighL'][2]-B['footL'][2])/(A['thighL'][2]-A['footL'][2])
        elif root.startswith('clav'): a='arm'+root[-1]; k[:]=(B[a][0]-B[root][0])/(A[a][0]-A[root][0]),w[1],w[2]
        else: k[:]=w
        if root in ('hand'+root[-1],): k[1]=w[2]
        L=Rb@np.diag(k)@Ra.T; M[b]=M[root]=(L,B[at]-L@A[at],Rb@np.diag(1/k)@Ra.T)
    q=p.copy(); q.V=np.zeros_like(p.V); q.N=np.zeros_like(p.N)
    for b in BONES:
        w=p.W[:,AT[b]]; s=w>0
        if s.any(): L,t,n=M[b]; q.V[s]+=w[s,None]*(p.V[s]@L.T+t); q.N[s]+=w[s,None]*(p.N[s]@n.T)
    q.N/=np.maximum(np.linalg.norm(q.N,axis=1,keepdims=True),1e-9)
    for b in TAILS:
        if b in A and p.W[:,[AT[b[:-1]+i] for i in '012']].any(): B[b]=M[b][0]@A[b]+M[b][1] # only what this piece hangs from: a head brings the skirt of whoever it came from
    return q
def mirror(J): 
    for b in list(J):
        if b.endswith('R') and b[:-1]+'L' in J and b[:4] not in('tail','gown'): J[b]=J[b[:-1]+'L']*[-1,1,1]
    return J
def build(A,tall=1,torso=1,legs=1,arms=1,shoulders=1,hips=1,neck=1):
    """A new skeleton out of an old one, by how long and how wide it is"""
    B={k:v.copy() for k,v in A.items()}
    def go(a,b,k): B[b]=B[a]+(A[b]-A[a])*k
    lift=(A['thighL'][2]-A['footL'][2])*(legs-1); B['hips']=A['hips']+[0,0,lift]; go('hips','spine',torso); go('spine','chest',torso); go('chest','neck',torso); go('neck','head',neck)
    for s in 'LR':
        B['clav'+s]=B['neck']+(A['clav'+s]-A['neck'])*[shoulders,1,torso]; B['arm'+s]=B['neck']+(A['arm'+s]-A['neck'])*[shoulders,1,torso]; go('arm'+s,'fore'+s,arms); go('fore'+s,'hand'+s,arms); go('hand'+s,'grip'+s,1)
        B['thigh'+s]=B['hips']+(A['thigh'+s]-A['hips'])*[hips,1,1]; go('thigh'+s,'shin'+s,legs); go('shin'+s,'foot'+s,legs); B['foot'+s][2]=A['foot'+s][2]
    for b in A:
        if b[:4] in('tail','gown'): B[b]=B['hips']+(A[b]-A['hips'])*[hips,1,legs]
    return {k:v*tall for k,v in B.items()}
