"""Builds what somebody can be put together from (Core/Wardrobe) into Models/Wardrobe and Textures/Wardrobe: faces, hair, things on the head and outfits.
Every piece is made for one and the same average body, so all of them fit each other; the game makes that body taller, slimmer or stronger (Core/Wardrobe/Physique.cs, Game/Wardrobe/Stature.cs).
Nothing has a colour of its own. What can be dyed is grey in its picture (or as white as it gets), and each point says which dye it takes. See stamp.
  blender -b --factory-startup --python Art/Cast/pieces.py -- heads|coat|plate|iron|ribbed|hoodie|gown      (build.sh runs them all at once)"""
import bpy,sys,os; import numpy as np; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from parts import *; from kit import *; from hand import hands,bare; import cast
from cast import vrm,lower,bust,tailor,hero,suit,wear,fists,scarf
from mathutils.kdtree import KDTree; from mathutils.bvhtree import BVHTree
# The places of these are in Core/Wardrobe/Dyes.cs
SKIN,HAIR,TIPS,BROWS,EYE_L,EYE_R,MARK,CLOTH,UNDER,LEATHER,METAL,TRIM,OVER,LINING,PLAIN=range(15)
GREY=[(0,0x000000),(1,0xffffff)]
def stamp(p,dye,value=1,ramp=True,second=None,t=0,step=0):
    """Which dye each point takes. ramp: the picture is grey, from deep folds to highlights, and the dye is its middle. Otherwise the dye is laid over the picture.
    second: another dye, where the picture is green or as far as t says (0 to 1, along a lock of hair). step: how far down its picture the next kind of eye is"""
    n=len(p.V); one=lambda a: np.broadcast_to(np.asarray(a,float),(n,)).copy(); p.X=np.stack([one(dye),one(1 if ramp else 0),one(value),one(PLAIN if second is None else second),one(t),one(step)],1); return p
def keyed(p,A,B,wide={},keys=None,keep=()):
    """Fits p and every shape it can take"""
    q=fit(p,A,B,wide,keep); q.keys={}
    for k,d in (keys or {}).items(): r=p.copy(); r.V=p.V+d; q.keys[k]=fit(r,A,B,wide,keep).V-q.V
    return q
def median(img,on): return np.median(img[on][:,:3],0)
def grey(p,ids=None,low=2,high=98,middle=.5,into=None):
    """The picture of these pieces as light and dark only, with what there is most of in the middle"""
    m=mask(p,ids) if not isinstance(ids,np.ndarray) or ids.dtype!=bool else ids; m=m&(p.img[:,:,3]>.02); L=p.img[:,:,:3]@LUM; a,b=np.percentile(L[m],[low,high]); x=np.clip((L-a)/max(b-a,1e-3),0,1); mid=np.clip(np.median(x[m]),.08,.92); x=x**(np.log(middle)/np.log(mid)); p.img[m,0]=x[m]; p.img[m,1]=0; p.img[m,2]=0; return m
# ---------- The body everything is made for ----------
_,HERO=game('Hero'); BODY=mirror({k:v.copy() for k,v in HERO.items() if k in CORE or k[:-1]=='grip'})
WOMAN={'chest':(.84,.86,1),'spine':(.74,.77,1),'hips':(1.06,1.07,1),'clav':(1,.84,.84),'arm':.74,'fore':.78,'hand':.80,'thigh':(.98,1.01,1),'shin':.85,'foot':(.82,.86,.86),'neck':(.78,.78,1),'tail':(1.22,1.16,1)} # how much slimmer the game makes this body at its most feminine (Core/Wardrobe/Physique.cs): what was made on a woman is made wider here, so that she gets it back as it was
def unwoman(wide={}):
    out={}
    for b in set(WOMAN)|set(wide): w,k=[(v,v,v) if np.isscalar(v) else v for v in (wide.get(b,1),WOMAN.get(b,1))]; out[b]=tuple(a/c for a,c in zip(w,k))
    return out
CROWN=1.03 # how big a head is on it
SK=dict(ears=(.0923,-.1045,-.0112,.199),gown=(.0923,-.1045,-.0112,.199),bob=(.0923,-.1045,-.0112,.199),long=(.0928,-.105,-.0112,.1999),boy=(.0905,-.108,-.0136,.1951),man=(.0872,-.104,-.0131,.1879)) # half as wide as the skull of each sample is, its front and back, and its top
# ---------- Faces ----------
def mould(P,c,J,jaw=1,chin=0,cheek=1,eyes=1,tall=1,tilt=0,apart=0,nose=0,mouth=1,lips=0,brow=0,browtilt=0,browthick=1,ears=0):
    """Moves a face about. c: the middle of its left eye"""
    for q in P:
        V=q.V; side=np.where(V[:,0]>=0,1.,-1.); d=np.stack([V[:,0]-c[0]*side,V[:,2]-c[2]],1); front=V[:,1]<c[1]+.06
        if q.name=='neck': continue
        if q.name=='brow':
            b=np.array([c[0]*1.02,V[:,2].mean()]); u=V[:,0]*side-b[0]; v=V[:,2]-b[1]; r=np.radians(browtilt); v2=v*browthick; V[:,0]=(u*np.cos(r)-v2*np.sin(r)+b[0])*side; V[:,2]=u*np.sin(r)+v2*np.cos(r)+b[1]+brow; continue
        w=(1-smooth(.022,.055,np.hypot(d[:,0],d[:,1]*1.1)))*front; r=np.radians(tilt)*side*w; x,z=d[:,0]*(1+(eyes-1)*w),d[:,1]*(1+(eyes*tall-1)*w); V[:,0]=c[0]*side+x*np.cos(r)-z*np.sin(r)+apart*side*w; V[:,2]=c[2]+x*np.sin(r)+z*np.cos(r)
        fore=1-smooth(-.055,.015,V[:,1]-J[1]); low=(1-smooth(c[2]-.085,c[2]-.02,V[:,2]))*(.25+.75*fore); V[:,0]*=1+(jaw-1)*low; mid=np.exp(-((V[:,2]-(c[2]-.035))/.03)**2); V[:,0]*=1+(cheek-1)*mid
        m=np.exp(-((V[:,2]-MOUTH-J[2])/.011)**2-(V[:,0]/.035)**4)*(V[:,1]<J[1]-.05); V[:,0]*=1+(mouth-1)*m; V[:,2]+=lips*m
        n=np.exp(-((V[:,2]-NOSE-J[2])/.013)**2-(V[:,0]/.014)**2)*(V[:,1]<J[1]-.07); V[:,1]-=nose*.006*n; V[:,0]*=1+nose*.35*n; V[:,2]-=nose*.0025*n
        V[:,2]-=chin*(1-smooth(c[2]-.09,c[2]-.03,V[:,2]))*fore; V[:,1]-=abs(chin)*.3*(1-smooth(c[2]-.09,c[2]-.05,V[:,2]))*(V[:,1]<J[1])
        if ears and q.name=='skin': # the upper half goes up, out and back, to a point
            e=smooth(.086,.099,np.abs(V[:,0]))*(V[:,1]>c[1]+.05)*(V[:,2]<c[2]+.034)*ears; up=smooth(c[2]-.014,c[2]+.026,V[:,2]); y0=V[e>.5,1].mean()+.006; V[:,1]+=(y0-V[:,1])*.72*e*up**2+.030*e*up**1.5; V[:,0]+=side*.030*e*up**1.5; V[:,2]+=.046*e*up**1.5
    return P
NOSE,MOUTH=.022,-.002
ENDS=dict(Jaw=dict(jaw=1.22),Chin=dict(chin=.015),Cheeks=dict(cheek=1.10),Nose=dict(nose=1.8),Mouth=dict(mouth=1.5),Lips=dict(lips=.006),EyeSize=dict(eyes=1.22),EyeOpen=dict(tall=1.24),EyeTilt=dict(tilt=11),EyeApart=dict(apart=.0055),BrowHeight=dict(brow=.010),BrowTilt=dict(browtilt=-15),BrowThick=dict(browthick=1.9),Long=dict(ears=1)) # every slide at its far end, and long ears
MOODS=dict(Stern=dict(angry=.55,eye_angry=.25),Smile=dict(smile=.5,fun=.35),Close=dict(close=1))
def face(v,**k):
    """All of a head without its hair, and what each of its expressions moves"""
    PARTS=(('skin',v.face,'Face_00_SKIN'),('iris',v.face,'EyeIris'),('white',v.face,'EyeWhite'),('shine',v.face,'EyeHighlight'),('lash',v.face,'FaceEyelash'),('line',v.face,'FaceEyeline'),('brow',v.face,'FaceBrow'),('mouth',v.face,'FaceMouth')); out=[]
    for n,o,w in PARTS: p=v.take(o,w,v.mood(**k)); p.name=n; out.append(p)
    return out
def irises():
    """Five kinds of eye under each other, in light and dark only"""
    w,h=1024,512; y,x=np.mgrid[0:h,0:w]; out=[]
    for kind in range(5):
        im=np.zeros((h,w,4)); 
        for cx in (256,768):
            dx,dy=(x-cx)/118.,(y-256)/130.; r=np.hypot(dx,dy); a=np.arctan2(dy,dx); u=(dy+1)/2; on=r<1
            L=.16+.50*(1-u)**1.1; L+=.10*np.sin(a*23+np.sin(a*7)*2)*np.clip((r-.35)/.3,0,1)*(1-u); L+=.34*np.exp(-((dx/.52)**2+((dy+.62)/.30)**2)); rim=smooth(.80,.95,r); L=L*(1-rim)+.03*rim; L-=.16*smooth(.35,1,u)*(1-rim)
            p=dict(enumerate((r<.34,(np.abs(dx)<.13*np.sqrt(np.clip(1-(dy/.74)**2,0,1))),np.zeros_like(on),np.zeros_like(on),np.zeros_like(on))))[kind]
            if kind==2: p=(np.abs(r-.46)<.085)|(r<.13)
            if kind==3: q=np.abs(((a+np.pi/2)/(2*np.pi)*5)%1-.5)*2; p=r<.22+.26*(1-np.clip((1-q)*1.9,0,1))*1.0
            if kind==4: p=mark(dx,-dy*1.0,.52)
            soft=p.astype(float)
            for _ in range(3): soft=(soft+np.roll(soft,1,0)+np.roll(soft,-1,0)+np.roll(soft,1,1)+np.roll(soft,-1,1))/5
            L=L*(1-soft)+.02*soft
            if kind in(2,4): glow=np.exp(-((r-.46)/.2)**2)*.22; L+=glow*(1-soft)
            im[on]=np.stack([np.clip(L,0,1),L*0,L*0,np.where(u<.5,.5+.16*(1-u),.52)],-1)[on]
        out.append(im)
    return np.concatenate(out,0) # from the bottom up
def draw(kind,at,c):
    """Marks on a skin: 1 where there is one. at: where on the head every spot of the picture is, c: the left eye"""
    X,Z=at[:,:,0],at[:,:,2]; f=at[:,:,1]<c[1]+.075; X=np.nan_to_num(X,nan=9); Z=np.nan_to_num(Z,nan=9); ez=Z-c[2]; ex=np.abs(X)-c[0]
    def stroke(a,b,w): a,b=np.array(a),np.array(b); d=b-a; t=np.clip(((X-a[0])*d[0]+(ez-a[1])*d[1])/(d@d),0,1); return np.hypot(X-a[0]-d[0]*t,ez-a[1]-d[1]*t)<w*np.sqrt(np.clip(np.sin(np.pi*(t*.9+.05)),0,1))
    r=np.random.default_rng(7)
    if kind=='MarkScar': m=stroke((c[0]-.012,.046),(c[0]+.012,-.050),.0026)|stroke((c[0]-.014,.032),(c[0]-.002,.029),.0012)|stroke((c[0]+.001,-.030),(c[0]+.014,-.034),.0012)
    if kind=='MarkCross': m=stroke((c[0]-.006,-.030),(c[0]+.014,-.052),.0020)|stroke((c[0]-.005,-.052),(c[0]+.012,-.031),.0020)
    if kind=='MarkFreckles':
        m=np.zeros_like(f)
        for _ in range(46): x,z,s=r.normal(0,.028),-.036+r.normal(0,.0065),r.uniform(.0007,.0015); m|=np.hypot(X-x,ez-z)<s
    if kind=='MarkStripe': m=(np.abs(ez+.036-np.abs(X)*.06)<.0062+.0006*np.sin(X*700)+.0004*np.sin(X*1700))&(np.abs(X)<.064)
    if kind=='MarkFangs': t=(-.026-ez)/.034; m=(t>0)&(t<1)&(np.abs(ex-.004+t*.003)<.0062*(1-t))
    if kind=='MarkGate': m=mark(X-c[0]-.006,ez+.042,.0125)
    if kind=='MarkTears': t=(-.024-ez)/.040; m=((t>0)&(t<1)&(np.abs(ex)<.0019*(1-.5*t)))|((np.abs(ex)/.0042+np.abs(ez+.052)/.0075)<1)
    if kind=='MarkShade': m=(np.hypot(ex/.031,(ez-.001-ex*.10)/.0215)<1)|((ex>0)&(ex<.047)&(np.abs(ez-.004-ex*.22)<.012*(1-ex/.047)))
    return m&f
MARKS=dict(MarkScar=(SKIN,.66,.5),MarkCross=(SKIN,.66,.5),MarkFreckles=(SKIN,.70,.5),MarkStripe=(MARK,1,.5),MarkFangs=(MARK,1,.5),MarkGate=(MARK,1,.95),MarkTears=(MARK,1,.95),MarkShade=(MARK,.8,.5)) # dye, how much of it, and .95 for one that glows
def follow(p,skin):
    """What lies on a face goes where the face goes"""
    k=KDTree(len(skin.V)); [k.insert(x,i) for i,x in enumerate(skin.V)]; k.balance(); near=np.array([k.find(x)[1] for x in p.V]); p.keys={n:d[near] for n,d in skin.keys.items()}; return p
def tuck(p,room):
    """Pulls a bare head in under what every hairstyle has on it, so that no hair has to fear for scalp"""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    cap=skullcap(); t=BVHTree.FromPolygons(cap.V.tolist(),cap.F.tolist()); o=BODY['head']+[0,.01,.085]; d=p.V-o; far=np.linalg.norm(d,axis=1)
    for i in np.where(p.V[:,2]>BODY['head'][2]+.10)[0]:
        hit=t.ray_cast(Vector(o),Vector(d[i]/far[i]))[3]
        if hit and far[i]>hit-room: p.V[i]=o+d[i]/far[i]*(hit-room)
    return p
def bald(V):
    """How light falls on a bare skull: the same on both of the pieces it is made of, so that nobody sees where they meet"""
    n=V-[0,.01,.09]; n=n/np.linalg.norm(n,axis=1,keepdims=True)+np.array([0,-.8,.45])*.45*(1-smooth(-.06,.06,V[:,1:2])); return n/np.linalg.norm(n,axis=1,keepdims=True)
SAME={}
def same(name,img):
    """One picture for both faces wherever theirs are the same"""
    a=SAME.setdefault(name,img); return a if a.shape==img.shape and np.abs(a-img).mean()<.01 else img
def scalp():
    """What closes a head where neither its face nor its neck reaches: the skull cap in skin, just under it"""
    p=skullcap(); p=p.where((p.V[:,2]>BODY['head'][2]+.07).astype(float)*3); o=BODY['head']+[0,.01,.085]; d=p.V-o; far=np.linalg.norm(d,axis=1,keepdims=True); p.V=o+d/far*(far-.006); p.N=bald(p.V-BODY['head']); p.img=np.full((8,8,4),.97); p.img[:,:,3]=.5; p.UV=np.full_like(p.UV,.5); p.name='scalp'; p.dense=.1; return stamp(p,SKIN,ramp=False)
def somebodys(n,neckwide):
    """A face with its neck, on the body: the meshes of one file"""
    v=vrm(n); J=v.J['head']; c=face(v)[1].V; c=c[c[:,0]>0].mean(0); base=lambda **k: mould(face(v,**k),c,J,browthick=1.35); P=base(); keys=[{} for _ in P]
    for name,k in ENDS.items():
        Q=mould([q.copy() for q in P],c,J,**k)
        for q,p,d in zip(Q,P,keys): d[name]=q.V-p.V
    for name,k in MOODS.items():
        for q,p,d in zip(base(**k),P,keys): d[name]=q.V-p.V
    for q in P: # as round a light on it as the game's own faces have, but not on the back of the ears
        ball=q.V-(J+[0,.05,.01]); ball/=np.linalg.norm(ball,axis=1,keepdims=True); f=1-smooth(-.035,-.005,q.V[:,1:2]-J[1]); q.N=q.N*(1-.8*f)+ball*.5+np.array([0,-.8,.45])*.45*f; q.N/=np.linalg.norm(q.N,axis=1,keepdims=True); g=smooth(.10,.15,q.V[:,2:]-J[2]); q.N=q.N*(1-g)+bald(q.V-J)*g
    neck=v.take(v.body,'Body_00_SKIN'); F=neck.V[neck.F]; neck=neck.faces((F[:,:,2].min(1)>v.J['neck'][2]-.055)&(np.abs(F[:,:,0]).max(1)<.085)); neck.name='neck'; neck.dense=.3; f=smooth(.0,.05,neck.V[:,2:]-J[2]); neck.N=neck.N*(1-f)+bald(neck.V-J)*f; P.append(neck); keys.append({k:np.zeros_like(neck.V) for k in keys[0]})
    at,_=texels(P[0]); size=CROWN*SK['bob'][0]/SK[n][0]; wide={'head':size,'neck':(size*neckwide,size*neckwide,1),'chest':(size*neckwide,size*neckwide,1),'hips':size,'spine':size}; out={}
    for p in (P[0],neck): on=mask(p); p.img[:,:,:3]=np.clip(p.img[:,:,:3]/median(p.img,on)*.97,0,1)
    P[2].img[:,:,:3]=np.clip(P[2].img[:,:,:3]/np.percentile(P[2].img[:,:,:3],97)*[.97,.99,1.02],0,1)
    for q in (P[4],P[5]): q.img[:,:,:3]=rgb(0x1a1420)*(.55+.45*np.clip(q.img[:,:,:3]@LUM,0,1))[:,:,None]
    P[6].img[:,:,0]=.42+.25*(P[6].img[:,:,:3]@LUM); P[6].img[:,:,1:3]=0
    
    for q in P[2:]: q.img=same(q.name,q.img)
    P[1].img=IRISES; P[1].UV=P[1].UV*[1,.2]; step=.2
    body=[]
    for p,k in zip(P,keys):
        q=keyed(p,v.J,BODY,wide,k); q.name=p.name; q.dense={'skin':.8,'neck':.3,'iris':.55,'white':.3,'shine':.4,'lash':.7,'line':.7,'brow':.6,'mouth':.4}[p.name]
        if p.name=='iris': q.whole=True; stamp(q,np.where(q.V[:,0]>0,EYE_L,EYE_R),step=step)
        elif p.name=='brow': stamp(q,BROWS)
        elif p.name in('skin','neck'): stamp(q,SKIN,ramp=False)
        else: stamp(q,PLAIN,ramp=False)
        if p.name in('skin','neck'): tuck(q,.003 if p.name=='skin' else .009)
        body.append(q)
    neck=body.pop(); skin=body[0]; bare=scalp(); bare.keys={k:np.zeros_like(bare.V) for k in keys[0]}; body.append(bare); near=KDTree(len(skin.V)); [near.insert(x,i) for i,x in enumerate(skin.V)]; near.balance(); hit=[near.find(x)[1:] for x in neck.V]; pull=(1-smooth(.008,.035,np.array([d for _,d in hit])))[:,None]; neck.keys={k:d[[i for i,_ in hit]]*pull for k,d in skin.keys.items() if k in ENDS}; # a chin that goes up takes what is under it along
    yield [body]; yield 'Neck',[neck]; rim=BODY['neck'][2]+.030+.55*(neck.V[:,1]-BODY['head'][1]+.035); low=neck.V[:,2]<rim; throat=neck.where((~low).astype(float)*3); low=throat.V[:,2]<(BODY['neck'][2]+.030+.55*(throat.V[:,1]-BODY['head'][1]+.035)); mid=np.array([0,BODY['head'][1]+.018]); throat.V[low,:2]=mid+(throat.V[low,:2]-mid)*.8; throat.dense=neck.dense; yield 'Throat',[throat] # what shows of it over a closed collar
    for name,(dye,much,alpha) in MARKS.items():
        im=np.ones((*at.shape[:2],4)); im[:,:,3]=np.where(draw(name,at,c),alpha,0); im=same(name,im); on=im[:,:,3]>0; h,w=on.shape; u=np.clip((skin.UV*[w,h]).astype(int),0,w-1); wide_=on.copy()
        for _ in range(26): g=wide_.copy(); g[1:]|=wide_[:-1]; g[:-1]|=wide_[1:]; g[:,1:]|=wide_[:,:-1]; g[:,:-1]|=wide_[:,1:]; wide_=g
        p=skin.faces(wide_[u[:,1],u[:,0]][skin.F].any(1)); follow(p,skin); p.V=p.V+p.N*.0007; p.img=im; p.name=name; p.dense=.6 if name in('MarkStripe','MarkShade') else .8; stamp(p,dye,much,ramp=False); yield name,[p]
    for name,kind in (('BeardFull','full'),('BeardChin','chin'),('BeardLip','lip')):
        raw=face(v)[0]; b=beard(raw,c,GREY,kind); q=fit(b,v.J,BODY,wide); follow(q,skin); q.name=name; q.dense=.7; q.img[:,:,1:3]=0; q.img[:,:,0]=.2+.6*q.img[:,:,0]; q.img=same(name,q.img); stamp(q,BROWS); yield name,[q]
# ---------- Hair ----------
def lifted(p,n):
    """From the head of a sample onto the head of this body"""
    a,b=SK[n],SK['bob']; k=np.array([b[0]/a[0],(b[2]-b[1])/(a[2]-a[1]),b[3]/a[3]]); mid=np.array([0,((b[1]+b[2])-(a[1]+a[2])*k[1])/2,0]); q=p.copy(); q.V=((q.V-vrm(n).J['head'])*k+mid)*CROWN+BODY['head']; q.W[:]=0; q.W[:,AT['head']]=1; return q
STRAND={}
def locks(n):
    """All the locks of a sample, as light and dark, and which of them lie over the face"""
    v=vrm(n); ps=v.take(v.hair,'Hair_00_HAIR',name='hair'); ps=ps if isinstance(ps,list) else [ps]; p=ps[0]; gloss=n in('ears','boy'); rest=ps[1:]
    if gloss not in STRAND:
        im=p.img.copy(); L=im[:,:,:3]@LUM; a,b=np.percentile(L,[2,99]); x=np.clip((L-a)/(b-a),0,1); m=np.median(x); im[:,:,0]=.06+.88*x**(np.log(.42)/np.log(np.clip(m,.1,.9))); im[:,:,1:3]=0; im[:,:,3]=.5; STRAND[gloss]=im
    p.img=STRAND[gloss]
    if gloss: p.UV=p.UV*[1/1.6,1] if p.UV[:,0].max()>1.001 else p.UV
    p=lifted(p,n); h=BODY['head']; f=np.zeros(len(p.F),bool); top=f.copy(); tail=f.copy(); 
    for k in range(p.I.max()+1):
        m=p.I==k; X=(p.V[p.F[m]].reshape(-1,3)-h)/CROWN; lo,hi=X.min(0),X.max(0); tip=X[X[:,2]<lo[2]+.02].mean(0)
        f[m]=tip[1]<-.045 and hi[1]<.06 and abs(tip[0])<.125
        if n=='ears': top[m]=hi[2]>.246 or (hi[2]>.15 and max(hi-lo)<.075); tail[m]=max(abs(lo[0]),abs(hi[0]))>.135 and hi[2]<1.655-1.422
    return p,f&~top,top,tail&~top,[lifted(r,n) for r in rest]
def along(p):
    """How far down its lock every point is"""
    t=np.zeros(len(p.V)); 
    for k in np.unique(p.I): i=np.unique(p.F[p.I==k]); z=p.V[i,2]; t[i]=(z.max()-z)/max(z.max()-z.min(),.05)
    return t
def done(p,tris):
    t=KDTree(len(p.V)); a=along(p); [t.insert(x,i) for i,x in enumerate(p.V)]; t.balance(); W=p.W; q=thin(p,tris); q.X=None; near=np.array([t.find(x)[1] for x in q.V]); q.W=W[near]; q.name='hair'; q.dense=.75; return stamp(q,HAIR,second=TIPS,t=smooth(.30,1,a[near]))
def skullcap():
    """What is under every hairstyle."""
    v=vrm('bob'); b=v.take(v.body,'HairBack'); L=b.img[:,:,:3]@LUM; on=b.img[:,:,3]>.2; a,c=np.percentile(L[on],[2,98]); b.img[:,:,0]=.17+.55*np.clip((L-a)/(c-a),0,1); b.img[:,:,1:3]=0; b=lifted(b,'bob'); b.name='cap'; b.dense=.25; return stamp(b,HAIR,second=TIPS)
def crop():
    """Hair so short that it is only a colour on the skull: in front on the skin itself up to a hairline, and the skull cap behind that"""
    v=vrm('bob'); P=face(v); c=P[1].V[P[1].V[:,0]>0].mean(0); q=P[0]; V=q.V; ang=np.degrees(np.arctan2(V[:,0],-(V[:,1]-v.J['head'][1]-.01))); up=V[:,2]-c[2]; q=q.where(((up>-.035)&((up>.045)|(np.abs(ang)>48))).astype(float)*3)
    V=q.V; ang=np.degrees(np.arctan2(V[:,0],-(V[:,1]-v.J['head'][1]-.01))); up=V[:,2]-c[2]; q.UV=np.stack([.5+ang/300,np.clip((up+.05)/.25,0,.98)],1); n=512; y,x=np.mgrid[0:n,0:n]; a=np.abs(x/n-.5)*300; h=y/n*.25-.05; r=np.random.default_rng(5); st,st2=(np.repeat(r.random((1,n//k+1)),k,1)[:,:n] for k in(2,7)); line=np.interp(a,[0,14,34,47,55,61,66,70,74,79,84,180],[.083,.081,.084,.078,.060,.030,.002,-.012,-.010,.012,.026,.026])+(st*.75+st2*.25-.5)*np.interp(a,[0,50,60,80],[.008,.007,.005,.003])
    im=np.zeros((n,n,4)); im[:,:,0]=.16+.26*(st*.5+st2*.5)+.16*smooth(.05,.13,h); im[:,:,3]=np.where(h>line,.5,0); q.V=V+q.N*.0035; q.img=im; q.name='crop'; q=tuck(lifted(q,'bob'),-.0012); over=q.V[up>.115,2].min(); q.dense=.45; cap=skullcap(); ang=np.degrees(np.arctan2(cap.V[:,0],-(cap.V[:,1]-BODY['head'][1]))); return [stamp(q,HAIR,second=TIPS),cap.where(((np.abs(ang)>62)|(cap.V[:,2]>over)).astype(float)*3)]
def hairs():
    L={n:locks(n) for n in('ears','bob','long','boy','man')}; cap=skullcap(); J={}
    for name,n,tris in (('FringeWild','boy',2200),('FringeSwept','man',2600),('FringeSplit','ears',2600),('FringeCut','long',2600),('FringeSide','bob',2600)): p,f,_,_,_=L[n]; yield name,[done(p.faces(f),tris)],{}
    for name,n,tris in (('BackWild','boy',4200),('BackShort','man',4600),('BackBob','bob',4200)): p,f,_,_,_=L[n]; yield name,[done(p.faces(~f),tris),cap.copy()],{}
    yield 'BackCrop',crop(),{}
    h=BODY['head']; p,f,_,_,_=L['long']; q=p.faces(~f); J={}; chain([q],J,'B',h[2]-.045,h[2]-.34); yield 'BackLong',[done(q,4600),cap.copy()],J
    p,f,top,tail,rest=L['ears']; close=p.faces(~f&~top&~tail); t=p.faces(tail); J={}
    for s,x in (('L',1),('R',-1)): chain([t],J,s,h[2]+.135,h[2]-.13,who=lambda V,x=x:V[:,0]*x>.05)
    yield 'BackTwin',[done(t.copy(),2800),done(close.copy(),2400),cap.copy()],J
    t=p.faces(tail); t=t.where((t.V[:,0]>0).astype(float)); J={}; c=t.V[t.V[:,2]>h[2]+.15].mean(0); q=t.V-c; t.V=np.stack([q[:,1]*1.25,q[:,0]+.02,q[:,2]*1.55],1)+[0,h[1]+.077,h[2]+.205]; m=t.N; t.N=np.stack([m[:,1],m[:,0],m[:,2]],1); t.F=t.F[:,::-1]; o=t.copy(); o.V[:,0]*=-1; o.N[:,0]*=-1; o.F=o.F[:,::-1]; chain([t,o],J,'B',h[2]+.16,h[2]-.24); yield 'BackTail',[done(t,1700),done(o,1700),done(close,2400),cap.copy()],J
    e=p.faces(top); e=stamp(e,HAIR); e.name='ears'; e.dense=.75; inner=[stamp(r,TIPS) for r in rest]
    for r in inner: r.img=STRAND[True]; r.name='hair'; r.dense=.75; r.UV=r.UV*[.3,1]+[.3,0]
    yield 'TopCat',[e]+inner,{}
# ---------- On the head ----------
def tube(path,thick,sides=10,img=None,name='horn'):
    P=np.array(path); n=len(P); V,N,U=[],[],[]
    for i in range(n):
        d=P[min(i+1,n-1)]-P[max(i-1,0)]; d/=np.linalg.norm(d); a=np.cross(d,[0,1.,0]); a/=np.linalg.norm(a); b=np.cross(d,a)
        for s in range(sides+1): g=s/sides*2*np.pi; o=a*np.cos(g)+b*np.sin(g); V.append(P[i]+o*thick[i]); N.append(o); U.append((s/sides*.98+.01,i/(n-1)*.98+.01))
    F=[]
    for i in range(n-1):
        for s in range(sides): a=i*(sides+1)+s; F+=[(a,a+1,a+sides+1),(a+1,a+sides+2,a+sides+1)]
    W=np.zeros((len(V),len(BONES))); W[:,AT['head']]=1; return Part(np.array(V),np.array(N),np.array(U),np.ones((len(V),3)),W,np.array(F),np.zeros(len(F),int),img,name)
def tops():
    h=BODY['head']; y,x=np.mgrid[0:256,0:64]; v=y/255; L=.62-.42*v+.16*np.sin(v**.8*70)*(1-v)+.05*np.sin(x/64*np.pi*10); im=np.zeros((256,64,4)); im[:,:,0]=np.clip(L,0,1); im[:,:,3]=.5; horns=[]
    for s in (1,-1):
        t=np.linspace(0,1,14)[:,None]; path=np.concatenate([s*(.052+.050*np.sin(t*2.6)),-.030+.030*t+.095*t**2.2,.170+.120*np.sin(t*1.75)-.012*np.sin(t*np.pi)],1)*CROWN+h; horns.append(stamp(tube(path,(.0195*(1-t[:,0]**1.5)+.0008),img=im),OVER))
    yield 'TopHorns',horns,{}
    a=np.linspace(-np.pi,np.pi,49); rx,ry=.118,.1275; mid=-.014; ring=np.stack([np.sin(a)*rx,mid-np.cos(a)*ry,.128-.012*np.cos(a)+.010*np.exp(-(a/.16)**2)*-1],1)*CROWN+h; gl=np.zeros((32,32,4)); gl[:,:,0]=.35+.5*np.linspace(0,1,32)[:,None]; gl[:,:,3]=.5; band=tube(ring,np.full(49,.0032),6,gl,'band'); band.V[:,2]=ring.repeat(7,0)[:,2]+(band.V[:,2]-ring.repeat(7,0)[:,2])*1.9
    g=ring[24]+[0,-.005,0]; o=np.array([[0,-.008,0],[.009,0,0],[0,0,.016],[-.009,0,0],[0,0,-.016],[0,.006,0]]); F=np.array([(0,1,2),(0,2,3),(0,3,4),(0,4,1),(5,2,1),(5,3,2),(5,4,3),(5,1,4)]); V=(o+g)[F].reshape(-1,3); N=np.repeat(np.cross(o[F][:,1]-o[F][:,0],o[F][:,2]-o[F][:,0]),3,0); N/=np.linalg.norm(N,axis=1,keepdims=True); N*=np.where((N*(V-g)).sum(1,keepdims=True)<0,-1,1); W=np.zeros((24,len(BONES))); W[:,AT['head']]=1; gi=gl.copy(); gi[:,:,0]=.62; gi[:,:,3]=.9; gem=Part(V,N,np.full((24,2),.5),np.ones((24,3)),W,np.arange(24).reshape(-1,3),np.zeros(8,int),gi,'gem')
    c=h+np.array([0,mid,0])*CROWN
    for p in (band,gem): q=(ring[24] if p is gem else p.V)-c; k=np.array([.885,.895,0]); p.keys={'Cropped':np.broadcast_to(q*[1,1,0]*(k-1),p.V.shape).copy()} # with no hair to lie on
    yield 'TopCirclet',[stamp(band,METAL),stamp(gem,TRIM)],{}
# ---------- Outfits ----------
def worn(p,dye,value=1,ramp=True,second=None):
    """Half of every outfit: what it is dyed with, piece by piece. dye: one, or one for every piece"""
    if np.isscalar(dye): return stamp(p,dye,value,ramp,second)
    z=np.zeros(len(p.V)); 
    for k in np.unique(p.I): z[np.unique(p.F[p.I==k])]=dye[k]
    return stamp(p,z,value,ramp,second)
def chested(p,a,J=BODY,**k):
    """A fuller chest, as a shape of its own"""
    q=p.copy(); bust([q],J,a,**k); d=q.V-p.V; assert np.isfinite(d).all(); p.keys['Chest']=d; return p
def shaped(ps,name,J=BODY,**k):
    """A tailored figure shape ('Her' or 'Him') applied across one or more parts."""
    items=ps if isinstance(ps,(list,tuple)) else [ps]
    for p in items: q=p.copy(); tailor([q],J,**k); d=q.V-p.V; assert np.isfinite(d).all(); p.keys[name]=d
    return ps
def coatof():
    """The hero's own outfit, or pieces of it. Its picture is white where nothing is painted on it, so a dye lies over that"""
    p,A=hero(0xff0000,0x00ff00,0x0000ff,0xffff00,0x00ffff,0xff00ff); p=p.islands([0],drop=True); kinds=np.array([[1,0,0],[0,1,0],[0,0,1],[1,1,0],[0,1,1],[1,0,1]]); own=[CLOTH,UNDER,LINING,LEATHER,METAL,TRIM]; m=p.C.max(1,keepdims=True); z=np.argmin(((p.C/np.maximum(m,1e-3))[:,None]-kinds[None]).__abs__().sum(2),1); return p,A,np.array(own)[z],np.clip(m[:,0],.3,1.3)
def lined(p,collar=None,below=.016,n=40):
    """Closes a collar that stands away from the neck: cloth goes from just under its rim in to the neck. Without it you look down into nothing. collar: the pieces of it that stand round the neck. Where it is open at the throat there is skin to see, so nothing goes there"""
    c=p if collar is None else p.faces(collar[p.F].all(1)); tree=BVHTree.FromPolygons(c.V.tolist(),c.F.tolist()); near=KDTree(len(c.V)); [near.insert(v,i) for i,v in enumerate(c.V)]; near.balance(); a0,b0=BODY['neck'],BODY['head']; mid=lambda z: a0+(b0-a0)*((z-a0[2])/(b0[2]-a0[2])); R,Z=[],[]; turns=np.arange(n)/n*2*np.pi; out=np.stack([np.sin(turns),-np.cos(turns),0*turns],1)
    for d in out:
        hits=[(z,h[3]) for z in np.arange(a0[2]-.06,b0[2]+.03,.003) for h in [tree.ray_cast(mid(z).tolist(),d.tolist(),.13)] if h[0] is not None]; Z.append(hits[-1][0]-below if hits else -9); R.append(min(hits,key=lambda h:abs(h[0]-Z[-1]))[1] if hits else 0)
    R,Z=np.array(R),np.array(Z); on=Z>Z.max()-.055; near3=lambda x: np.stack([np.roll(x,k) for k in(-1,0,1)]); Z=np.where(on,near3(np.where(on,Z,9)).min(0),Z); V=np.array([mid(z)+d*(r+.002) for z,d,r in zip(Z,out,R)]+[mid(Z[on].min()-.02)]); W=np.array([c.W[near.find(v.tolist())[1]] for v in V[:-1]]); W=np.concatenate([W,W[on].mean(0)[None]]); i=np.arange(n); F=np.stack([i,(i+1)%n,np.full(n,n)],1)[on&np.roll(on,-1)]; print('INFO lining',on.sum(),'of',n,'rim',np.round(Z[on].min(),3),np.round(Z.max(),3),'wide',np.round(R[on],3).tolist())
    img=np.zeros((8,8,4)); img[:,:,0]=.16; img[:,:,3]=.5; return [p,stamp(Part(V,np.tile([0,0,1.],(n+1,1)),np.full((n+1,2),.5),np.ones((n+1,3)),W,F,np.zeros(len(F),int),img,'lining'),UNDER)]
def coat():
    p,A,z,v=coatof(); q=unhand(fit(stamp(p,z,v,ramp=False),A,BODY)); chested(q,.054,bridge=.82,tuck=.14)
    shaped(q,'Her',waist_x=-.19,waist_y=-.014,waist_z=.035,back_y=.024,hip_x=.10,seat_y=.026,thigh_x=.06,shoulder_x=-.05)
    shaped(q,'Him',shoulder_x=.04,hem_x=-.04)
    return lined(q,q.X[:,0]==UNDER)
def bits(ids,wide={}):
    """Some of the hero's own pieces, for under another outfit"""
    p,A,z,v=coatof(); return fit(stamp(p,z,v,ramp=False).islands(ids),A,BODY,wide)
def unhand(p): return p.faces(p.on('handL','handR')[p.F].mean(1)<.5)
def plate():
    p,A=suit('Lancer',(6,7)); plates=[1,4,8,9,10,11,12,13,14,15,24,25]; drape=[26,37,5]; m=mask(p,plates); rest=mask(p)&~m; low=p.faces((p.I==0)&(p.V[p.F][:,:,2].max(1)<.47)); boots=mask(low)&~m; src=p.img.copy(); grey(p,rest&~boots,high=97,middle=.42); d=mask(p,drape); p.img[d]=src[d]; grey(p,d); p.img[m]=src[m]; grey(p,m,middle=.55); p.img[boots]=src[boots]; grey(p,boots,middle=.55); p.img[boots,1]=1; p.C[:]=1
    dye=np.full(p.I.max()+1,UNDER); dye[plates]=METAL; dye[drape]=CLOTH; dye[[10,11,12,13]]=TRIM; q=fit(p,A,BODY,{'chest':(.98,1,1),'spine':(1,1,1),'hips':(1.06,1.04,1),'arm':1.06,'fore':1.06,'thigh':1.08,'shin':1.05}); worn(q,dye,second=METAL); q=unhand(q)
    chested(q,.050,bridge=.86,tuck=.12); shaped(q,'Her',waist_x=-.19,waist_y=-.014,back_y=.022,hip_x=.10,seat_y=.024,thigh_x=.09,shoulder_x=-.09); shaped(q,'Him',shoulder_x=.05)
    return lined(q)
def iron():
    p,A=suit('King',(1,11,13)); m=grey(p,None,high=99,middle=.36); L=p.img[:,:,0].copy(); gold=smooth(.56,.70,L); p.img[:,:,1]=np.where(m,gold,0); p.img[:,:,0]=np.where(m&(gold>.5),.30+(L-.56)/.44*.62,L*.92); p.C[:]=1; q=fit(p,A,BODY,{'chest':(1.05,1.06,1),'spine':(1.09,1.09,1),'hips':(1.03,1.05,1),'clav':(1,1.05,1.02),'arm':1.08,'fore':1.06,'thigh':1.04,'shin':1.02,'foot':1.0,'tail':(1.03,1.03,1)}); worn(q,METAL,second=TRIM); q=unhand(q)
    chested(q,.050,bridge=.86,tuck=.14); shaped(q,'Her',waist_x=-.22,waist_y=-.018,back_y=.026,hip_x=.11,seat_y=.028,thigh_x=.08,shoulder_x=-.12); shaped(q,'Him',shoulder_x=.04,hem_x=-.04)
    return [q]
def ribbed():
    p,A=suit('Blade',(1,)); back=[k for k in range(p.I.max()+1) if (p.I==k).any() and (p.I==k).sum()<40 and p.V[p.F[p.I==k]][:,:,1].min()>.11 and p.V[p.F[p.I==k]][:,:,2].min()>1.2]; p=p.islands(back,drop=True); plates=[2,3,6,7,8,9,10,11,12,13,18,19,14,15]; m=mask(p,plates); rest=mask(p)&~m; src=p.img.copy(); grey(p,rest,middle=.45); p.img[m]=src[m]; grey(p,m,middle=.52); p.C[:]=1; dye=np.full(p.I.max()+1,UNDER); dye[plates]=METAL
    q=fit(p,A,BODY,{'chest':(.97,.97,1),'spine':(.93,.94,1),'hips':(.97,.96,1),'arm':.94,'fore':.97,'hand':.95,'thigh':.95,'shin':.96,'foot':.97}); q=unhand(worn(q,dye))
    chested(q,.052,bridge=.80,tuck=.14); shaped(q,'Her',waist_x=-.17,waist_y=-.012,back_y=.022,hip_x=.07,seat_y=.024,thigh_x=.10,shoulder_x=-.05); shaped(q,'Him',shoulder_x=.05)
    return [q]
def hoodie():
    v=vrm('boy'); A=mirror(lower(v.J,48)); raw=v.J; top,leg=(v.take(v.body,w) for w in('Tops','Bottoms')); at,nn=texels(top); z0=v.J['chest'][2]+.045; on=(nn[:,:,1]>.35)&(at[:,:,1]>.03)&mark(np.nan_to_num(at[:,:,0],nan=9),np.nan_to_num(at[:,:,2],nan=9)-z0,.105)&(np.abs(at[:,:,0])<.2); grey(top,middle=.52); grey(leg,middle=.5); top.img[on,0]=.6; top.img[on,1]=1; top.img[on,3]=.95
    w={b:1.07 for b in CORE}; t,l=fit(top,raw,BODY,w),fit(leg,raw,BODY,w); stamp(t,CLOTH,second=TRIM); stamp(l,UNDER); chested(t,.064,bridge=.80,tuck=.20)
    shaped(t,'Her',waist_x=-.28,waist_y=-.026,waist_z=.025,back_y=.034,belly_y=.030,hip_x=.03,seat_y=.018,hem_x=-.15,hem_z=.045,shoulder_x=-.07)
    shaped(l,'Her',waist_x=-.20,back_y=.022,hip_x=.05,seat_y=.020,thigh_x=.05)
    t_her,l_her=t.copy(),l.copy(); t_her.V=t.V+t.keys['Her']; l_her.V=l.V+l.keys['Her']; push(t_her,l_her,.009,t_her.V[:,2]<1.06); t.keys['Her']=t_her.V-t.V
    shaped(t,'Him',shoulder_x=.06,hem_x=-.10,belly_y=.014); shaped(l,'Him',hip_x=-.04)
    g=bits([6,7,17,19,45,46,47,48,171,172,9,10,20,21,30,31,40,43,38,39,62,71,73,74]); push(g,t,.006,g.on('foreL','foreR')>.5); push(g,l,.005,g.on('shinL','shinR')>.5); return [t,l,unhand(g)]
def gown():
    v=vrm('gown'); top=v.take(v.body,'Tops'); im=top.img; blue=(im[:,:,2]>.62)&(im[:,:,0]<.55)&(im[:,:,3]>.2); a=im[:,:,3].copy(); grey(top,middle=.46); im=top.img; im[blue,0]=.62; im[blue,1]=1; im[:,:,3]=np.where(blue,.72,a); J={k:x.copy() for k,x in v.J.items() if k[:4]!='tail'}; skirt(top,J); wide=unwoman({b:1.04 for b in CORE}); wide['tail']=1.0; t=fit(top,J,BODY,wide); stamp(t,CLOTH,second=TRIM); chested(t,.058,bridge=.78,tuck=.14); t.V=t.V-t.keys['Chest']*.42
    shaped(t,'Her',waist_x=-.08,waist_y=-.008,back_y=.016,hip_x=.04,seat_y=.018)
    shaped(t,'Him',waist_x=.22,waist_y=-.018,waist_z=.09,belly_y=.018,shoulder_x=.06,hem_x=-.10)
    g=bits([2,6,7,9,10,20,21,30,31,40,43,38,39,62,71,73,74],{'hips':(.80,.78,1),'thigh':.95,'shin':.95}); return [t,unhand(g)]
OUTFITS=dict(Coat=(coat,'man'),Plate=(plate,'man'),Iron=(iron,'man'),Ribbed=(ribbed,'man'),Hoodie=(hoodie,'man'),Gown=(gown,'woman'))
def overs():
    img=cloth(768,512,GREY,0xffffff,sign=(.60,.20,0xffffff,False)); flat=cloth(768,512,GREY,0x000000); L=flat[:,:,0]; on=(img[:,:,0]-L>.02)&(img[:,:,0]>.60); e=int(.035*512); y,x=np.mgrid[0:768,0:512]; edge=(x<e)|(x>512-e)|(y<e); s=mark(x-256,y-768*.60,.20*512); im=np.zeros_like(img); im[:,:,0]=.12+.72*np.clip(cloth(768,512,GREY,0x000000,band=0)[:,:,0],0,1); im[edge|s,0]=.55; im[edge|s,1]=1; im[:,:,3]=.5; c=cape(BODY,im,BODY['neck'][2]+.015,.30,.20,1.7,.16,back=.105); c.dense=.75; t=np.clip((BODY['neck'][2]+.015-c.V[:,2])/.9,0,1); c.keys={'Hood':np.stack([0*t,.055-.030*t,0*t],1)}; yield 'Cape',[stamp(c,OVER,second=TRIM)],{k:BODY.pop(k) for k in list(BODY) if k.startswith('cape')}
    ps=scarf(BODY,GREY,0xffffff)
    for p in ps: a=p.img.copy(); glow=a[:,:,3]>.8; a[:,:,0]=np.where(glow,.6,.12+.74*a[:,:,0]); a[:,:,1]=glow; a[:,:,2]=0; p.img=a; stamp(p,OVER,second=TRIM); p.dense=.8; n=BODY['neck']; q=p.V-n; p.keys={'Hood':np.stack([q[:,0]*.10,np.maximum(q[:,1],0)*.10+.012,0*t[:1]+.018+0*q[:,0]],1) if p is ps[0] else np.tile([0,.050,0],(len(q),1))} # over a hood that hangs there
    yield 'Scarf',ps,{k:BODY.pop(k) for k in list(BODY) if k.startswith('scarf')}
# ---------- Files ----------
def rigged(J,extra):
    """This body's bones, and those the cloth of this piece hangs on"""
    from mathutils import Vector
    sc=bpy.context.scene; rig=bpy.data.objects.new('Rig',bpy.data.armatures.new('Rig')); sc.collection.objects.link(rig); bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT'); UP={'spine':'hips','chest':'spine','neck':'chest','head':'neck'}; all={**J,**extra}
    for b,x in all.items(): e=rig.data.edit_bones.new(b); e.head=Vector(x); e.tail=e.head+Vector((0,0,.08))
    for b in all:
        s=b[-1]; up=UP.get(b) or {'clav':'chest','arm':'clav'+s,'fore':'arm'+s,'hand':'fore'+s,'grip':'hand'+s,'hilt':'hand'+s,'tip':'hand'+s,'thigh':'hips','shin':'thigh'+s,'foot':'shin'+s}.get(b[:-1])
        if b[:4] in('tail','gown'): up='hips' if s=='0' else b[:-1]+str(int(s)-1)
        if b[:4] in('hair','cape','scar'): up=('head' if b[:4]=='hair' else 'chest') if s=='0' else b[:-1]+str(int(s)-1)
        if up: rig.data.edit_bones[b].parent=rig.data.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT'); return rig
def meshed(name,ps,rig):
    n=0; F=[]
    for p in ps: F.append(p.F+n); n+=len(p.V)
    V,N,U,W,X=(np.concatenate([getattr(p,k) for p in ps]) for k in('V','N','UV2','W','X')); F=np.concatenate(F); F=F[(F[:,0]!=F[:,1])&(F[:,1]!=F[:,2])&(F[:,0]!=F[:,2])]; l,r=(W[:,[AT[b+s] for b in('thigh','shin','foot')]].sum(1) for s in 'LR'); F=F[~((l[F].max(1)>.5)&(r[F].max(1)>.5)&(V[F][:,:,2].max(1)<.68))]
    me=bpy.data.meshes.new(name); me.from_pydata(V.tolist(),[],F.tolist()); me.uv_layers.new(name='UVMap').data.foreach_set('uv',U[F].astype(np.float32).ravel()); e=np.stack([X[:,4],X[:,5]],1); me.uv_layers.new(name='More').data.foreach_set('uv',e[F].astype(np.float32).ravel())
    C=np.stack([(X[:,0]+16*X[:,1])*8/255,np.clip(X[:,2]/2,0,1),X[:,3]*16/255,np.ones(len(X))],1); c=me.color_attributes.new('Color','BYTE_COLOR','CORNER'); c.data.foreach_set('color_srgb',C[F].astype(np.float32).ravel()); me.shade_smooth(); me.normals_split_custom_set_from_vertices(N.tolist())
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.parent=rig; o.modifiers.new('a','ARMATURE').object=rig; top=np.argsort(-W,1)[:,:4]
    for b in rig.data.bones.keys():
        if b not in AT: continue
        g=o.vertex_groups.new(name=b); w=np.where((top==AT[b]).any(1),W[:,AT[b]],0); [g.add([int(i)],float(w[i]),'REPLACE') for i in np.where(w>.004)[0]]
    names=sorted({k for p in ps for k in p.keys})
    if names: o.shape_key_add(name='Basis')
    for k in names: d=np.concatenate([p.keys.get(k,np.zeros_like(p.V)) for p in ps]); o.shape_key_add(name=k).data.foreach_set('co',(V+d).astype(np.float32).ravel())
    print('INFO',name,'faces',len(F),'points',len(V),'shapes',len(names)); return o
RES=os.path.abspath('Assets/RealmRun/Resources')
def file(name,things,extra):
    """things: name to parts, all in one file"""
    for x in list(bpy.data.objects): x.select_set(False)
    rig=rigged(BODY,extra); os=[meshed(k,ps,rig) for k,ps in things.items()]
    for x in [rig]+os: x.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{RES}/Models/Wardrobe/{name}.fbx',use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,colors_type='SRGB',mesh_smooth_type='OFF',use_mesh_modifiers=False)
    for x in [rig]+os: bpy.data.objects.remove(x)
def picture(name,ps):
    a=pack(name,ps); im=bpy.data.images.new(name,a.shape[1],a.shape[0],alpha=True); im.alpha_mode='CHANNEL_PACKED'; im.pixels.foreach_set(a.ravel()); im.filepath_raw=f'{RES}/Textures/Wardrobe/{name}.png'; im.file_format='PNG'; im.save()
if __name__=='__main__':
    what=sys.argv[sys.argv.index('--')+1:][-1]; [os.makedirs(f'{RES}/{d}/Wardrobe',exist_ok=True) for d in('Models','Textures')]; cast.samples()
    if what=='heads':
        IRISES=irises(); files={}
        for name,n,wide in (('Keen','boy',1.10),('Soft','bob',.95/WOMAN['neck'][0])):
            things={}
            for x in somebodys(n,wide): things.update({name:x[0]} if len(x)==1 else {x[0]:x[1]})
            files[name]=(things,{})
        for g in (hairs(),tops(),overs()):
            for name,ps,J in g: files[name]=({name:ps},J)
        picture('Heads',[p for t,_ in files.values() for ps in t.values() for p in ps])
        for name,(t,J) in files.items(): file(name,t,J)
    else:
        name=what.capitalize(); make,kind=OUTFITS[name]; ps=make(); tails={b:BODY[b] for b in list(BODY) if b[:4] in('tail','gown')}; used={b for p in ps for b in TAILS if p.W[:,AT[b]].any()}; tails={b:x for b,x in tails.items() if b[:-1] in {u[:-1] for u in used}}; [BODY.pop(b) for b in list(BODY) if b[:4] in('tail','gown')]
        k=1/WOMAN['hand'] if kind=='woman' else 1; gloves=hands(BODY,kind,(1.08 if kind=='woman' else 1.16)*k,GREY)
        for g in gloves: g.img[:,:,1:3]=0; g.img[:,:,0]=.18+.55*g.img[:,:,0]; stamp(g,UNDER if what=='ribbed' else LEATHER); g.dense=.5
        picture(name,ps+gloves); file(name,{name:ps+gloves},tails)
