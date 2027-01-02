import bpy, math
import numpy as np
from parts import *
def rgb(h): return np.array([(h>>16&255),(h>>8&255),h&255])/255.
LUM=np.array([.3,.59,.11])
# ---------- Pictures ----------
def mask(p,ids=None,grow=4):
    h,w=p.img.shape[:2]; m=np.zeros((h,w),bool); F=p.F if ids is None else p.F[np.isin(p.I,list(ids))]
    for t in p.UV[F]*[w,h]-0.5:
        lo=np.maximum(np.floor(t.min(0)).astype(int),0); hi=np.minimum(np.ceil(t.max(0)).astype(int)+1,[w,h])
        if (hi<=lo).any(): continue
        x,y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); a,b,c=t; d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        u=((x-a[0])*(c[1]-a[1])-(c[0]-a[0])*(y-a[1]))/d; v=((b[0]-a[0])*(y-a[1])-(x-a[0])*(b[1]-a[1]))/d; m[lo[1]:hi[1],lo[0]:hi[0]]|=(u>=-.02)&(v>=-.02)&(u+v<=1.04)
    for _ in range(grow): n=m.copy(); n[1:]|=m[:-1]; n[:-1]|=m[1:]; n[:,1:]|=m[:,:-1]; n[:,:-1]|=m[:,1:]; m=n
    return m
def ramp(x,stops):
    k=np.array([s[0] for s in stops]); c=np.array([rgb(s[1]) for s in stops]); return np.stack([np.interp(x,k,c[:,i]) for i in range(3)],-1)
def paint(p,ids,stops,low=4,high=97,soft=1.0,keep=0.0):
    """Gives pieces of a suit another colour: dark spots take the first colour, bright ones the last. Everything the artist painted stays readable. keep: how much of the old hue stays"""
    if ids is None or not isinstance(ids,np.ndarray): m=mask(p,ids)
    else: m=ids
    plain=m&(p.img[:,:,3]<0.72); L=p.img[:,:,:3]@LUM; a,b=np.percentile(L[plain],[low,high]); x=np.clip((L[plain]-a)/max(b-a,1e-3),0,1)**soft; new=ramp(x,stops); p.img[plain,:3]=new*(1-keep)+p.img[plain,:3]*keep
    if ids is None or not isinstance(ids,np.ndarray): p.dye(1,ids)
    return p
def own(p): p.img=p.img.copy(); return p
# ---------- The people from VRoid's free samples ----------
class Vrm:
    def __init__(s,rig,body,face,hair): s.rig,s.body,s.face,s.hair=[bpy.data.objects[n] for n in (rig,body,face,hair)]; s.J=s.skeleton()
    MAP={'Hips':'hips','Spine':'spine','Chest':'chest','UpperChest':'chest','Neck':'neck','Head':'head','Shoulder':'clav','UpperArm':'arm','LowerArm':'fore','Hand':'hand','UpperLeg':'thigh','LowerLeg':'shin','Foot':'foot'}
    def skeleton(s):
        J={}
        for b in s.rig.data.bones:
            q=b.name.split('_')
            if b.name.startswith('J_Bip') and q[3] in s.MAP and b.name!='J_Bip_C_UpperChest': J[s.MAP[q[3]]+('' if q[2]=='C' else q[2])]=np.array(b.head_local)*[-1,-1,1]
            if 'Skirt' in b.name and b.name[-1] in '012': k=b.name.split('Skirt')[1]; J[f'tail{k[0]}{q[2]}{k[-1]}']=np.array(b.head_local)*[-1,-1,1]
        for a in 'LR': J['grip'+a]=J['hand'+a]+(J['hand'+a]-J['fore'+a])*.4
        return J
    def bone(s,n):
        b=s.rig.data.bones.get(n)
        while b:
            q=b.name.split('_')
            if 'Skirt' in b.name: k=b.name.split('Skirt')[1]; e=k.replace('_end',''); return f'tail{k[0]}{q[2]}{e[-1] if e[-1] in "012" else 0}'
            if b.name.startswith('J_Bip') and q[3] in s.MAP: return s.MAP[q[3]]+('' if q[2]=='C' else q[2])
            b=b.parent
        return None
    def take(s,o,word,key=None,name=None):
        out=[]
        for i,m in enumerate(o.data.materials):
            if word not in m.name: continue
            im=[n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image][0].image; im.alpha_mode='CHANNEL_PACKED'; a=pixels(im); a[:,:,3]=np.where(a[:,:,3]>.5,.5,0); p=read(o,a,name or word,s.bone,[i],key=key); p.V*=[-1,-1,1]; p.N*=[-1,-1,1]; out.append(p)
        return out[0] if len(out)==1 else out
    def mood(s,**k):
        """The face with some of its expressions worked in for good"""
        kb=s.face.data.shape_keys.key_blocks; import json; names=NAMES[s.face.data.materials[0].name[0]]
        for b in kb: b.value=0
        co=np.empty(len(kb[0].data)*3); kb[0].data.foreach_get('co',co); base=co.copy(); out=co.copy()
        for n,v in k.items(): kb[names[n]+1].data.foreach_get('co',co); out+=(co-base)*v
        class K: pass
        r=K(); 
        class D:
            def foreach_get(self,a,into): into[:]=out
        r.data=D(); return r
NAMES={'F':{'angry':5,'fun':6,'sorrow':8,'eye_angry':11,'close':12,'eye_sorrow':18,'wide':19,'up':21,'down':22,'mad':23,'neutral':24,'smile':25},'M':{'angry':7,'fun':5,'sorrow':6,'eye_angry':16,'close':10,'eye_sorrow':17,'wide':18,'up':21,'down':22,'mad':28,'smile':29}}
def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def head(v,hair=None,iris=0x3aa0ff,skin=0xffffff,brow=0x30283a,lash=0x1a1420,mood={},jaw=1,chin=0,eyes=1,tall=1,cheek=1,nose=1,glow=.25,bare=.07):
    """A face on its neck. jaw: how wide it is at the bottom, chin: how far down it goes, eyes and tall: how big and how high the eyes are"""
    key=v.mood(**mood); f=v.face; J=v.J['head']; P=[]; sk=v.take(f,'Face_00_SKIN',key); ir=v.take(f,'EyeIris',key); wh=v.take(f,'EyeWhite',key); hi=v.take(f,'EyeHighlight',key); la=v.take(f,'FaceEyelash',key); li=v.take(f,'FaceEyeline',key); br=v.take(f,'FaceBrow',key); mo=v.take(f,'FaceMouth',key)
    c=ir.V[ir.V[:,0]>0].mean(0)
    L=ir.img[:,:,:3]@LUM; m=ir.img[:,:,3]>.2; yy=np.linspace(0,1,L.shape[0])[:,None]*np.ones_like(L); rows=np.where(m.any(1))[0]; y0,y1=rows[0]/L.shape[0],rows[-1]/L.shape[0]; h=(yy-y0)/(y1-y0); x=np.clip(L/np.percentile(L[m],96),0,1); b=rgb(iris); col=b*(0.16+0.95*(1-h[:,:,None])**1.1)*(0.45+0.75*x[:,:,None])+np.array([1,1,1])*(.25*(1-h[:,:,None])**3*x[:,:,None]); ir.img[:,:,:3]=np.clip(col,0,1); ir.img[:,:,3]=np.where(m,.5+glow*.5,0); hi.img[:,:,:3]=1; hi.img[:,:,3]=np.where(hi.img[:,:,3]>.2,.85,0)
    wh.img[:,:,:3]=np.clip(wh.img[:,:,:3]*[.98,1.03,1.1],0,1)
    for q,k in ((la,lash),(li,lash),(br,brow)): q.img[:,:,:3]=rgb(k)*(0.55+.45*np.clip(q.img[:,:,:3]@LUM,0,1))[:,:,None]
    neck=v.take(v.body,'Body_00_SKIN'); neck=neck.faces((neck.V[neck.F][:,:,2].min(1)>v.J['neck'][2]-bare)&(np.abs(neck.V[neck.F][:,:,0]).max(1)<.085)); P=[sk,ir,wh,hi,la,li,br,mo,neck]
    for q in P: q.name='face'
    for q in (sk,neck): q.C[:]=rgb(skin)
    mo.C[:]=rgb(skin)*.5+.5
    neck.dense=.3
    for q in P:
        V=q.V
        if q is neck: continue
        ball=V-(J+[0,.05,.01]); ball/=np.linalg.norm(ball,axis=1,keepdims=True); ahead=np.array([0,-.8,.45]); q.N=q.N*.2+ball*.5+ahead*.45; q.N/=np.linalg.norm(q.N,axis=1,keepdims=True)
        side=np.where(V[:,0]>=0,1,-1); e=np.stack([c[0]*side,np.full(len(V),c[1]),np.full(len(V),c[2])],1); d=V-e; w=1-smooth(.022,.055,np.hypot(d[:,0],d[:,2]*1.1)); w*=(V[:,1]<c[1]+.06)
        V[:,0]+=d[:,0]*(eyes-1)*w; V[:,2]+=d[:,2]*(eyes*tall-1)*w
        low=1-smooth(c[2]-.085,c[2]-.02,V[:,2]); V[:,0]*=1+(jaw-1)*low; mid=np.exp(-((V[:,2]-(c[2]-.035))/.03)**2); V[:,0]*=1+(cheek-1)*mid; V[:,2]-=chin*(1-smooth(c[2]-.09,c[2]-.03,V[:,2])); V[:,1]-=abs(chin)*.3*(1-smooth(c[2]-.09,c[2]-.05,V[:,2]))*(V[:,1]<J[1])
    return P
def thin(p,tris):
    """Fewer faces, same shape. The seams of the picture stay where they are"""
    if len(p.F)<=tris: return p
    key=np.round(p.V,5); u,inv=np.unique(key,axis=0,return_inverse=True); F=inv.ravel()[p.F]; ok=(F[:,0]!=F[:,1])&(F[:,1]!=F[:,2])&(F[:,0]!=F[:,2]); me=bpy.data.meshes.new('thin'); me.from_pydata(u.tolist(),[],F[ok].tolist()); l=me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',p.UV[p.F[ok]].astype(np.float32).ravel()) if len(me.polygons)==ok.sum() else None
    o=bpy.data.objects.new('thin',me); bpy.context.scene.collection.objects.link(o); g=o.vertex_groups.new(name='head'); g.add(range(len(u)),1,'REPLACE'); m=o.modifiers.new('d','DECIMATE'); m.ratio=tris/len(p.F); d=bpy.context.evaluated_depsgraph_get(); new=bpy.data.meshes.new_from_object(o.evaluated_get(d)); new.shade_smooth(); q=bpy.data.objects.new('thinned',new); [q.vertex_groups.new(name=x.name) for x in o.vertex_groups if x.name not in q.vertex_groups]; r=read(q,p.img,p.name,lambda b:'head'); bpy.data.objects.remove(o); bpy.data.objects.remove(q); r.W[:]=0; r.W[:,AT['head']]=1; return r
def hair(v,stops,tris=6000,skip=lambda lo,hi:False,only=lambda lo,hi:True,back=True,gain=1):
    out=[]; ps=v.take(v.hair,'Hair_00_HAIR',name='hair'); ps=ps if isinstance(ps,list) else [ps]; total=sum(len(p.F) for p in ps)
    for p in ps[:1]:
        keep=np.ones(len(p.F),bool)
        for k in range(p.I.max()+1):
            V=p.V[p.F[p.I==k]].reshape(-1,3); lo,hi=V.min(0),V.max(0)
            if skip(lo,hi) or not only(lo,hi): keep[p.I==k]=False
        p=p.faces(keep)
        if p.UV[:,0].max()>1.001: p.img=np.concatenate([p.img,p.img],1); p.UV=p.UV*[.5,1]
        p.W[:]=0; p.W[:,AT['head']]=1; p=thin(p,tris); L=p.img[:,:,:3]@LUM; a,b=np.percentile(L,[2,98]); p.img[:,:,:3]=ramp(np.clip((L-a)/(b-a),0,1)*gain,stops); p.img[:,:,3]=.5; out.append(p)
    b=v.take(v.body,'HairBack') if back else []
    if not isinstance(b,list): L=b.img[:,:,:3]@LUM; b.img[:,:,:3]=ramp(np.clip(L*.9,0,1),stops); b.W[:]=0; b.W[:,AT['head']]=1; b.name='hair'; out.append(b)
    return out
def skirt(p,J):
    """Hangs a skirt that is closed all round from the waist, on eight chains of three even links, whatever it came with. From any lower a raised thigh comes out over the top of it"""
    fam=('FL','FR','OL','OR','SL','SR','BL','BR'); arms=p.W[:,[AT[b+s] for b in('arm','fore','hand') for s in 'LR']].sum(1)>.05; V=p.V; h=J['hips']
    girth=[(np.percentile(np.abs(V[~arms&(abs(V[:,2]-z)<.012),0]),95),z) for z in np.arange(h[2]-.02,J['spine'][2]+.14,.01) if (~arms&(abs(V[:,2]-z)<.012)).sum()>8]; top=min(girth)[1]; on=~arms&(V[:,2]<top); low=V[on,2].min()
    c=np.array([0,V[on,1].mean()]); ang=np.arctan2(V[:,0]-c[0],-(V[:,1]-c[1])); at=np.radians([24,-24,60,-60,100,-100,150,-150]); rad=np.hypot(V[:,0]-c[0],V[:,1]-c[1]); print('INFO skirt waist',round(top,3),'hem',round(low,3),'points',on.sum())
    for f,a in zip(fam,at):
        near=on&(np.abs(np.angle(np.exp(1j*(ang-a))))<.3)
        for i in range(3):
            z=top+(low-top)*i/3; q=near&(abs(V[:,2]-z)<.03); q=q if q.any() else near; r=np.percentile(rad[q],80); J[f'gown{f}{i}']=np.array([c[0]+np.sin(a)*r,c[1]-np.cos(a)*r,z])
    o=np.argsort(at); s=at[o]; x=np.clip((top-V[:,2])/(top-low),0,1)*3
    for n in np.where(on)[0]:
        b=np.searchsorted(s,ang[n])%8; a=(b-1)%8; w=np.angle(np.exp(1j*(ang[n]-s[a])))/np.angle(np.exp(1j*(s[b]-s[a]))); was=p.W[n].copy(); body=was[[AT['spine'],AT['hips'],AT['chest']]].copy(); p.W[n]=0; g=min(x[n]/.5,1); stay=body/body.sum() if body.sum()>0 else np.array([0,1.,0]); p.W[n,[AT['spine'],AT['hips'],AT['chest']]]=stay*(1-g)
        i=int(np.clip(x[n]-.5,0,2)); e=np.clip(x[n]-.5-i,0,1)
        for f,m in((a,1-w),(b,w)): p.W[n,AT[f'gown{fam[o[f]]}{i}']]+=g*m*(1-e); p.W[n,AT[f'gown{fam[o[f]]}{min(i+1,2)}']]+=g*m*e
def chain(ps,J,k,top,low,who=lambda V:np.ones(len(V),bool)):
    """Long hair hangs on three links that swing. Above top it goes with the head"""
    V=np.concatenate([p.V[who(p.V)] for p in ps]); pts=[]
    for i in range(3):
        z=top+(low-top)*i/3; near=np.abs(V[:,2]-z)<.04; pts.append(np.array([np.median(V[near,0]) if near.any() else 0,V[near,1].mean() if near.any() else V[:,1].mean(),z])); J[f'hair{k}{i}']=pts[-1]
    for p in ps:
        w=who(p.V); t=(top-p.V[:,2])/(top-low)*3
        for n in np.where(w&(t>-.5))[0]:
            x=t[n]; p.W[n]=0
            if x<.5: a=x+.5; p.W[n,AT['head']]=1-a; p.W[n,AT[f'hair{k}0']]=a
            else: i=min(int(x-.5),2); a=min(x-.5-i,1); p.W[n,AT[f'hair{k}{i}']]=1-a; p.W[n,AT[f'hair{k}{min(i+1,2)}']]+=a
def texels(p,ids=None):
    """For every spot of the picture, where on the body it is"""
    h,w=p.img.shape[:2]; at=np.full((h,w,3),np.nan); nn=np.zeros((h,w,3)); F=p.F if ids is None else p.F[np.isin(p.I,list(ids))]
    for f in F:
        t=p.UV[f]*[w,h]-.5; lo=np.maximum(np.floor(t.min(0)).astype(int),0); hi=np.minimum(np.ceil(t.max(0)).astype(int)+1,[w,h])
        if (hi<=lo).any(): continue
        x,y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); a,b,c=t; d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        u=((x-a[0])*(c[1]-a[1])-(c[0]-a[0])*(y-a[1]))/d; v=((b[0]-a[0])*(y-a[1])-(x-a[0])*(b[1]-a[1]))/d; i=(u>=-.02)&(v>=-.02)&(u+v<=1.04); P=p.V[f[0]]*(1-u-v)[...,None]+p.V[f[1]]*u[...,None]+p.V[f[2]]*v[...,None]; at[lo[1]:hi[1],lo[0]:hi[0]][i]=P[i]; nn[lo[1]:hi[1],lo[0]:hi[0]][i]=p.N[f].mean(0)
    return at,nn
def mark(x,z,r):
    """The sign of a gate: a broken ring, a blade through it, and a smaller ring. Gives 1 where there is a line"""
    d=np.hypot(x,z)/r; a=np.degrees(np.arctan2(x,z)); ring=(np.abs(d-1)<.055)&(np.abs(a)>14)&(np.abs(np.abs(a)-90)>7); inner=(np.abs(d-.62)<.035)&(np.abs(np.abs(a)-45)>10)&(np.abs(np.abs(a)-135)>10); q=z/r; blade=(np.abs(x/r)<.085*np.clip((1.28-np.abs(q))*2,0,1))&(np.abs(q)<1.28); guard=(np.abs(q-.42)<.05)&(np.abs(x/r)<.3); return ring|inner|blade|guard
def sheet(name,P,W,img):
    """A piece of cloth from a grid of points (rows from top to bottom)"""
    r,c=P.shape[:2]; F=[]
    for i in range(r-1):
        for j in range(c-1): a=i*c+j; F+=[(a,a+c,a+1),(a+1,a+c,a+c+1)]
    V=P.reshape(-1,3); F=np.array(F); N=np.zeros_like(V); n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    for k in range(3): np.add.at(N,F[:,k],n)
    N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9)
    if (N[:,1].mean()<0): N=-N; F=F[:,::-1]
    u,v=np.meshgrid(np.linspace(.004,.996,c),np.linspace(.996,.004,r)); return Part(V,N,np.stack([u.ravel(),v.ravel()],1),np.ones_like(V),W.reshape(-1,len(BONES)),F,np.zeros(len(F),int),img,name)
def hang(J,key,a,b):
    for i in range(3): J[f'{key}{i}']=np.array(a)+(np.array(b)-np.array(a))*i/3
def links(t,anchor):
    """How a strip follows its three links: t from 0 at the top to 1 at the end"""
    w=np.zeros(len(BONES)+1); x=t*3
    return x
def cape(J,img,top,low,half,flare,out,back=.0,stand=.03,rows=12,cols=15):
    """Hangs from the shoulders on three strips"""
    P=np.zeros((rows,cols,3)); W=np.zeros((rows,cols,len(BONES))); keys=['capeR','capeB','capeL']
    for j in range(cols):
        s=j/(cols-1)*2-1
        for i in range(rows):
            t=i/(rows-1); w=half*(1+(flare-1)*t); fold=np.cos(s*np.pi*3.5)*.014*t**.7; P[i,j]=[np.sin(s*1.15)/np.sin(1.15)*w,back+out*(t**.8)*(1-.25*s*s)+stand*(1-s*s*1.4)+(1-np.cos(s*1.15))*-.10*(1-t*.3)+fold,top-.035*s*s*(1-t)+(low-top)*t]
            g=(s+1); a=min(int(g),1); f=g-a
            for k,m in ((keys[a],1-f),(keys[a+1],f)):
                x=t*3
                if x<.5: W[i,j,AT['chest']]+=m*(1-(x+.5)) if x<.5 else 0; W[i,j,AT[k+'0']]+=m*(x+.5)
                else: q=min(int(x-.5),2); e=min(x-.5-q,1); W[i,j,AT[k+str(q)]]+=m*(1-e); W[i,j,AT[k+str(min(q+1,2))]]+=m*e
    for n,j in (('capeR',0),('capeB',cols//2),('capeL',cols-1)): hang(J,n,P[0,j],P[-1,j])
    return sheet('cape',P,W,img)
def cloth(h,w,stops,hem,folds=5,glow=False,sign=None,band=.035):
    """A picture of hanging cloth, with an edge in another colour"""
    y,x=np.mgrid[0:h,0:w]; u=x/(w-1); v=y/(h-1); f=.5+.28*np.sin(u*np.pi*2*folds+np.sin(v*5)*.5)*(.35+.65*(1-v))+.12*np.sin(u*np.pi*2*folds*2.7+1)+.25*(v-.5); a=np.ones((h,w,4)); a[:,:,:3]=ramp(np.clip(f,0,1),stops); a[:,:,3]=.5; e=band*w; edge=(x<e)|(x>w-e)|(y<e); a[edge,:3]=rgb(hem)*(.75+.35*f[edge])[:,None]
    if glow: a[edge,3]=.9
    if sign is not None:
        c,r,col,g=sign; m=mark(x-w/2,y-h*c,r*w); a[m,:3]=rgb(col); a[m,3]=.9 if g else .5
    return a
def beard(f,c,stops,kind='full'):
    """Grows on a face: along the jaw up to the ears, round the mouth, and bare where the lips are. kind: all of it, or only on the chin or the lip"""
    s=f.copy(); V=s.V; low=V[np.abs(V[:,0])<.02][:,2].min(); t=(V[:,2]-low)/(c[2]-low); s=s.where(((t<.9)&(V[:,1]<c[1]+.075)).astype(float)); V=s.V; t=(V[:,2]-low)/(c[2]-low); full=1-smooth(.25,.75,t); full=full*(1-.8*smooth(.008,.026,np.abs(V[:,0]))) if kind=='chin' else full; s.V=V+s.N*(.0035+.010*full[:,None])+np.array([0,-.25,-1])*(.020*(1-smooth(0,.3,t))*(1-smooth(.02,.06,np.abs(V[:,0]))))[:,None]
    ang=np.arctan2(V[:,0],-(V[:,1]-c[1]-.075)); s.UV=np.stack([.5+ang/3.4,np.clip(t/1.0,0,1)*.9+.05],1); n=512; y,x=np.mgrid[0:n,0:n]; a=np.abs((x/n-.5)*3.4)*.078; q=(y/n-.05)/.9; r=np.random.default_rng(4); st=np.repeat(r.random((1,n//3+1)),3,1)[:,:n]; st2=np.repeat(r.random((1,n//6+1)),6,1)[:,:n]; jag=(np.interp(np.arange(n),np.arange(0,n+9,9),r.random(n//9+2))-.5)[None]*np.ones((n,1))*.07
    top=np.interp(a,[0,.004,.012,.030,.045,.060,.082,.2],[.425,.445,.450,.405,.415,.55,.79,.79])+jag*np.interp(a,[0,.03,.06],[.25,.4,1]); lips=np.abs(q-.326)<.019*np.sqrt(np.clip(1-(a/.024)**2,0,1))
    m={'full':(q<top)&~lips,'chin':a<np.interp(q,[0,.12,.22,.30,.315,.316],[.026,.024,.016,.009,.007,0])*(1+jag*2),'lip':np.abs(q-.408+a*1.1)<.040*(.7+.3*smooth(0,.008,a))*np.sqrt(np.clip(1-a/.036,0,1))*(1+jag*3)}[kind]; im=np.zeros((n,n,4)); im[:,:,:3]=ramp(np.clip(.35+.5*(st*.5+st2*.5)+.25*(q-.3),0,1),stops); im[:,:,3]=np.where(m,.5,0); s.img=im; s.C[:]=1; s.name='hair'; s.W[:]=0; s.W[:,AT['head']]=1; return s
# ---------- Putting somebody together ----------
def push(p,body,room,only=None):
    """Lifts whatever sank into a body back out of it"""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    t=BVHTree.FromPolygons(body.V.tolist(),body.F.tolist())
    for i,v in enumerate(p.V):
        if only is not None and not only[i]: continue
        q,n,f,d=t.find_nearest(Vector(v))
        if q is None: continue
        o=(Vector(v)-q).dot(n)
        if o<room and d<.08: p.V[i]=np.array(q+n*room)
def pack(name,ps,size):
    """Lays the pictures of all these parts out in one, each as big as it deserves (dense), and gives every part its place in it (UV2). whole: also what no point of it lies on"""
    groups={}
    for p in ps: groups.setdefault(id(p.img),[]).append(p)
    boxes=[]
    for g in groups.values():
        h,w=g[0].img.shape[:2]; U=np.concatenate([p.UV for p in g]); lo=np.maximum(np.floor(U.min(0)*[w,h]-3).astype(int),0); hi=np.minimum(np.ceil(U.max(0)*[w,h]+3).astype(int),[w,h]); lo,hi=(np.zeros(2,int),np.array([w,h])) if any(getattr(p,'whole',False) for p in g) else (lo,hi); s=max(getattr(p,'dense',1) for p in g); boxes.append([g,lo,hi,s])
    for shrink in np.arange(1,.2,-.04):
        sized=sorted(((b,max(4,int((b[2][0]-b[1][0])*b[3]*shrink)),max(4,int((b[2][1]-b[1][1])*b[3]*shrink))) for b in boxes),key=lambda q:-q[2]); x=y=row=0; at=[]
        for b,w,h in sized:
            if x+w>size: x=0; y+=row+4; row=0
            at.append((x,y)); x+=w+4; row=max(row,h)
            if w>size: y=size*9
        if y+row<=size: break
    atlas=np.zeros((size,size,4),np.float32); atlas[:,:,3]=.5; print('INFO',name,'pictures',[(b[0][0].name,w,h) for b,w,h in sized],'shrunk to',round(shrink,2))
    for (b,w,h),(X,Y) in zip(sized,at):
        g,lo,hi,_=b; im=g[0].img[lo[1]:hi[1],lo[0]:hi[0]]; H,W=im.shape[:2]; ys=(np.arange(h)+.5)*H/h-.5; xs=(np.arange(w)+.5)*W/w-.5; k=max(1,int(round(H/h)))
        if k>1: im=np.stack([np.stack([im[i::k][:H//k,j::k][:,:W//k] for i in range(k)]).mean(0) for j in range(k)]).mean(0); ys=(np.arange(h)+.5)*im.shape[0]/h-.5; xs=(np.arange(w)+.5)*im.shape[1]/w-.5
        y0=np.clip(np.floor(ys).astype(int),0,im.shape[0]-1); y1=np.minimum(y0+1,im.shape[0]-1); x0=np.clip(np.floor(xs).astype(int),0,im.shape[1]-1); x1=np.minimum(x0+1,im.shape[1]-1); fy=np.clip(ys-y0,0,1)[:,None,None]; fx=np.clip(xs-x0,0,1)[None,:,None]; atlas[Y:Y+h,X:X+w]=(im[y0][:,x0]*(1-fx)+im[y0][:,x1]*fx)*(1-fy)+(im[y1][:,x0]*(1-fx)+im[y1][:,x1]*fx)*fy
        for p in g:
            p.UV2=((p.UV*[g[0].img.shape[1],g[0].img.shape[0]]-lo)*[w/W,h/H]+[X,Y])/size
            if p.X is not None: p.X[:,5]*=g[0].img.shape[0]*h/H/size
    return atlas
def assemble(name,ps,J,size=2048):
    """One mesh, one picture, one skeleton"""
    from mathutils import Vector
    atlas=pack(name,ps,size)
    n=0; F=[]
    for p in ps: F.append(p.F+n); n+=len(p.V)
    V=np.concatenate([p.V for p in ps]); N=np.concatenate([p.N for p in ps]); U=np.concatenate([p.UV2 for p in ps]); C=np.concatenate([p.C for p in ps]); W=np.concatenate([p.W for p in ps]); F=np.concatenate(F); F=F[(F[:,0]!=F[:,1])&(F[:,1]!=F[:,2])&(F[:,0]!=F[:,2])]
    l,r=(W[:,[AT[b+s] for b in('thigh','shin','foot')]].sum(1) for s in 'LR'); F=F[~((l[F].max(1)>.5)&(r[F].max(1)>.5)&(V[F][:,:,2].max(1)<.68))] # nothing may hold on to both knees
    me=bpy.data.meshes.new(name); me.from_pydata(V.tolist(),[],F.tolist()); me.uv_layers.new(name='UVMap').data.foreach_set('uv',U[F].astype(np.float32).ravel()); c=me.color_attributes.new('Color','BYTE_COLOR','CORNER'); c.data.foreach_set('color_srgb',np.concatenate([np.clip(C,0,1),np.ones((len(C),1))],1)[F].astype(np.float32).ravel()); me.shade_smooth(); me.normals_split_custom_set_from_vertices(N.tolist())
    im=bpy.data.images.new(name,size,size,alpha=True); im.alpha_mode='CHANNEL_PACKED'; im.pixels.foreach_set(atlas.ravel()); im.update()
    sc=bpy.context.scene; rig=bpy.data.objects.new('Rig',bpy.data.armatures.new('Rig')); o=bpy.data.objects.new('Skin',me); sc.collection.objects.link(rig); sc.collection.objects.link(o); o.parent=rig; o.modifiers.new('a','ARMATURE').object=rig
    bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT'); UP={'spine':'hips','chest':'spine','neck':'chest','head':'neck'}; used=[b for b in BONES+['gripL','gripR','hiltL','hiltR','tipL','tipR'] if b in J and (b in CORE or b[:-1] in('grip','hilt','tip') or W[:,AT[b]].any() or any(W[:,AT[b[:-1]+str(i)]].any() for i in range(3)))]
    for b in used: e=rig.data.edit_bones.new(b); e.head=Vector(J[b]); e.tail=e.head+Vector((0,0,.08))
    for b in used:
        s=b[-1]; up=UP.get(b) or {'clav':'chest','arm':'clav'+s,'fore':'arm'+s,'hand':'fore'+s,'grip':'hand'+s,'hilt':'hand'+s,'tip':'hand'+s,'thigh':'hips','shin':'thigh'+s,'foot':'shin'+s}.get(b[:-1])
        if b[:4] in('tail','gown'): up='hips' if s=='0' else b[:-1]+str(int(s)-1)
        if b[:4] in('hair','cape','scar'): up=('head' if b[:4]=='hair' else 'chest') if s=='0' else b[:-1]+str(int(s)-1)
        if up: rig.data.edit_bones[b].parent=rig.data.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT')
    top=np.argsort(-W,1)[:,:4]; 
    for b in used:
        if b[:-1] in('grip','hilt','tip'): continue
        g=o.vertex_groups.new(name=b); w=np.where((top==AT[b]).any(1),W[:,AT[b]],0)
        for i in np.where(w>.004)[0]: g.add([int(i)],float(w[i]),'REPLACE')
    print('INFO',name,'faces',len(F),'points',len(V),'tall',V[:,2].max().round(2)); return rig,o,im
