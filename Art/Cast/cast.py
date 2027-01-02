"""Builds the line-up in Models/Cast out of the parts in Cast.blend and the outfits of the hero and his enemies. Run build.sh from the root of the repo."""
import bpy,sys,os; import numpy as np; sys.path.insert(0,os.path.dirname(__file__)); import view; from parts import *; from kit import *; from hand import hands,bare
def samples():
    """Opens what everybody is made out of"""
    bpy.ops.wm.open_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'Cast.blend'))
    for o in list(bpy.data.objects):
        if o.name.startswith(('Skin','Rig','Icos')) or o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
V=dict(ears=('Armature','Body','Face','Hair001'),gown=('Armature.001','Body.001','Face.001','Hair001.001'),bob=('Armature.002','Body.002','Face.002','Hair001.002'),long=('Armature.003','Body.003','Face.003','Hair001.003'),boy=('Armature.004','Body.004','Face.004','Hair001.004'),man=('Armature.005','Body.005','Face.005','Hair001.005'))
def vrm(n): return Vrm(*V[n])
def crown(v,parts,J,size,neck=1,bones=()):
    """Puts a head made for somebody else on this neck"""
    return [fit(p,v.J,J,{'head':size,'neck':(size*neck,size*neck,1),'chest':(size*neck,size*neck,1),'hips':size,'spine':size},keep=bones) for p in parts]
def bust(ps,J,a,z=.1,x=.075,r=.062):
    for p in ps:
        c=p.on('chest','spine')
        for s in (-1,1): d=np.hypot((p.V[:,0]-x*s)/r,(p.V[:,2]-J['chest'][2]-z)/r); p.V[:,1]-=a*np.exp(-d**2)*(p.V[:,1]<J['chest'][1]-.02)*c
def lower(J,deg):
    """Arms from a T down to where the other bodies hold them"""
    J={k:v.copy() for k,v in J.items()}
    for s,x in (('L',1),('R',-1)):
        for a,b,d in (('arm','fore',deg),('fore','hand',deg-4)): n=np.linalg.norm(J[b+s]-J[a+s]); r=np.radians(d); J['_'+b+s]=np.array([x*np.cos(r),-.10 if a=='fore' else 0,-np.sin(r)])*n
        J['fore'+s]=J['arm'+s]+J.pop('_fore'+s); J['hand'+s]=J['fore'+s]+J.pop('_hand'+s)
    return J
def fists(B,A,k=1):
    for s in 'LR': B['grip'+s]=B['hand'+s]+frame(B,'fore'+s)@frame(A,'fore'+s).T@(A['grip'+s]-A['hand'+s])*k
def hero(cloth,under,lining,leather,metal,trim,trousers=None,glove=None,boot=None):
    """The hero's own outfit in other colours"""
    p,A=game('Hero'); p=p.where(1-p.on('head')); own(p); kinds={1:cloth,2:trousers or under,5:cloth,8:under,12:under,42:under,6:glove or under,7:glove or under,9:boot or under,10:boot or under}
    for k in np.unique(p.I):
        v=np.unique(p.F[p.I==k]); c=p.C[v]; m=c.mean(0); r=(c/np.maximum(m,.02)).mean(1,keepdims=True); glows=m[1]>.7; t=trim if glows else kinds.get(k) or (lining if m[2]>.4 and m[0]<.1 else metal if m[2]>.3 else leather if m[0]>=m[2]*.85 and m[0]>m[1]*1.15 else under); p.C[v]=np.clip(rgb(t)*np.clip(r,.86,1.12)*(m@LUM/max(m@LUM,.02)),0,1)
    from mathutils.bvhtree import BVHTree
    u=p.islands([1]); t=BVHTree.FromPolygons(u.V.tolist(),u.F.tolist()); m=p.V[p.F].mean(1); hid=np.array([(i in(12,8) or i==2 and c[1]>.04 and c[2]>.7) and (t.find_nearest(tuple(c))[3] or 1)<.03 and (c[1]>-.06 or abs(c[0])>.085) for i,c in zip(p.I,m)]); p=p.faces(~hid) # what is under the coat would only poke through it
    return p,A
# ---------- The six ----------
def ivory():
    """White coat edged in gold, a high tail of black hair"""
    p,A=hero(0xcbc5bb,0x201e28,0x7a1f35,0x4a3022,0xb58c45,0xffc65c,trousers=0x22202a,glove=0x262330,boot=0x35303a); p=p.islands([27,28,29],drop=True)
    B=mirror(build(A,tall=.945,shoulders=.84,hips=1.02,torso=.97,legs=1.03,arms=.94)); p=fit(p,A,B,{'chest':(.88,.90,1),'spine':(.78,.82,1),'hips':(.93,.92,1),'clav':(1,.9,.9),'arm':.80,'fore':.84,'hand':.86,'thigh':.84,'shin':.9,'foot':(.88,.92,.92),'neck':(.84,.84,1),'tail':(1.18,1.12,1)}); bust([p],B,.022)
    v=vrm('ears'); f=head(v,iris=0xffb43c,mood=dict(angry=.35,eye_angry=.3),eyes=.9,jaw=.97,chin=.005,bare=.0,brow=0x17141c,lash=0x120e16)
    h=hair(v,[(0,0x0c0a12),(.5,0x1e1a2c),(1,0x4a4368)],6500,skip=lambda lo,hi:(hi[2]>1.668) or (max(abs(lo[0]),abs(hi[0]))>.135))
    t=hair(v,[(0,0x0c0a12),(.5,0x1e1a2c),(1,0x4a4368)],3200,only=lambda lo,hi:hi[0]>.135 and hi[2]<1.655,back=False)[0]
    c=t.V[t.V[:,2]>1.57].mean(0); q=t.V-c; r=np.radians(-90); t.V=np.stack([q[:,0]*0+q[:,1]*1.25,q[:,0]*1.0+.02,q[:,2]*1.55],1)+[0,.085,v.J['head'][2]+.20]; n=t.N; t.N=np.stack([n[:,1],n[:,0],n[:,2]],1); t.F=t.F[:,::-1]; n=t.copy(); n.V[:,0]*=-1; n.N[:,0]*=-1; n.F=n.F[:,::-1]; J=v.J; chain([t,n],J,'B',J['head'][2]+.16,J['head'][2]-.24); f+=h+[t,n]; B2=dict(B); k=1.03
    for b in ('hairB0','hairB1','hairB2'): B2[b]=B['head']+(J[b]-J['head'])*k
    return [bare(p)]+hands(B2,'woman',1.14,[(0,0x17141c),(.6,0x2a2633),(1,0x413b4e)])+crown(v,f,B2,k,.95),B2
def suit(role,drop=(),cut=True):
    p,A=game(role); own(p)
    if cut: p=p.where(1-p.on('head'))
    return p.islands(drop,drop=True),A
def knight():
    """Tall and strong, in pale plate over deep blue, copper hair cut short"""
    p,A=suit('Lancer',(6,7)); plates=[1,4,8,9,10,11,12,13,14,15,24,25]; drape=[26,37,5]; m=mask(p,plates); rest=mask(p)&~m; low=p.faces((p.I==0)&(p.V[p.F][:,:,2].max(1)<.47)); m|=mask(low); rest=mask(p)&~m; paint(p,rest,[(0,0x0e1222),(.45,0x1d2c52),(1,0x5a6f9e)],high=96); paint(p,drape,[(0,0x14224a),(.6,0x2c4f9a),(1,0x86a8e0)]); paint(p,m,[(0,0x2b2530),(.3,0x8c8078),(.7,0xcfc6b8),(1,0xf2ead8)]); p.dye(rgb(0xd2a050),[12,13]); p.dye(rgb(0xd2a050),[10,11])
    B=mirror(build(A,tall=.985,shoulders=1.04,hips=1.06,legs=1.0,torso=.98)); p=fit(p,A,B,{'chest':(.98,1,1),'spine':(1.0,1,1),'hips':(1.06,1.04,1),'arm':1.08,'fore':1.08,'hand':1.0,'thigh':1.1,'shin':1.06,'foot':1.02})
    v=vrm('bob'); c=[(0,0x3a0f0c),(.45,0x9a3a1c),(1,0xf09a54)]; f=head(v,iris=0x4fc08a,skin=0xf0d2bc,mood=dict(angry=.5,eye_angry=.25),eyes=.88,jaw=1.06,chin=.006,brow=0x5a2414,lash=0x2a120e)+hair(v,c,7500)
    a=cape(B,cloth(768,512,[(0,0x0e1838),(.5,0x1f3a7c),(1,0x3f68b8)],0xc8983f,sign=(.60,.20,0xd9ab52,False)),B['neck'][2]+.015,.30,.20,1.7,.16,back=.105); return [bare(p),a]+hands(B,'man',1.18,[(0,0x141d36),(.6,0x24355f),(1,0x4a5f92)])+crown(v,f,B,1.05,1.12),B
def giant():
    """Broad as a door. Black iron with gold worked in, white hair cropped short and a beard"""
    p,A=suit('King',(1,11,13)); paint(p,None,[(0,0x0b0d10),(.22,0x1c2a2a),(.45,0x2f4a46),(.62,0x8a6428),(1,0xf2cd7c)],high=99)
    B=mirror(build(A,tall=1.0,shoulders=1.12,hips=1.06,legs=.97,torso=1.0,arms=1.03)); p=fit(p,A,B,{'chest':(1.14,1.16,1),'spine':(1.2,1.2,1),'hips':(1.12,1.14,1),'clav':(1,1.1,1.05),'arm':1.18,'fore':1.16,'hand':1.1,'thigh':1.12,'shin':1.08,'foot':1.05,'tail':(1.1,1.1,1)})
    v=vrm('man'); skin=0x8f6248; c=[(0,0x6e7480),(.5,0xb9c0cc),(1,0xf6f8ff)]; f=head(v,iris=0xf0b048,skin=skin,mood=dict(angry=.12,eye_angry=.7),eyes=.82,tall=.95,jaw=1.16,chin=.012,cheek=1.05,brow=0xb9c0cc,lash=0x140e0c); H=hair(v,c,10,back=True)[1:]
    c0=f[1].V[f[1].V[:,0]>0].mean(0); bd=beard(f[0],c0,c)
    return [bare(p)]+hands(B,'man',1.38,[(0,0x0c1011),(.6,0x1a2423),(1,0x33423e)])+crown(v,f+H+[bd],B,1.06,1.5),B
def scarf(J,stops,hem):
    """Twice round the neck, and two long ends that fly behind"""
    img=cloth(64,512,stops,stops[1][1],folds=14,band=0); n=J['neck']; rows,cols=9,29; P=np.zeros((rows,cols,3)); W=np.zeros((rows,cols,len(BONES)))
    for i in range(rows):
        a=i/(rows-1)*2*np.pi
        for j in range(cols): b=j/(cols-1)*2*np.pi; r=.092+.030*np.cos(a)+.006*np.sin(b*7+a); P[i,j]=[np.sin(b)*r,-np.cos(b)*r*1.0+.012+(-.018 if np.cos(b)>0 else .0),n[2]+.022+.036*np.sin(a)-.022*np.cos(b)]; W[i,j,AT['chest']]=.7; W[i,j,AT['neck']]=.3
    ring=sheet('scarf',P,W,img); c=P.mean((0,1)); out=ring.V-c; out[:,2]=0; h=np.linalg.norm(out,axis=1,keepdims=True); mid=c+out/h*.092; ring.N=ring.V-mid; ring.N/=np.linalg.norm(ring.N,axis=1,keepdims=True); parts=[ring]; img2=cloth(768,128,stops,hem,folds=2,glow=True,band=.10)
    for s,k,l in ((1,'scarfL',.86),(-1,'scarfR',.70)):
        rows,cols=13,5; P=np.zeros((rows,cols,3)); W=np.zeros((rows,cols,len(BONES)))
        for i in range(rows):
            t=i/(rows-1)
            for j in range(cols):
                u=j/(cols-1)*2-1; P[i,j]=[s*(.045+.05*t)+u*(.042+.022*t),n[1]+.115+.16*t+np.cos(u*2.4)*.012,n[2]+.03-l*t]; x=t*3
                if x<.5: W[i,j,AT['chest']]=.5-x; W[i,j,AT[k+'0']]=.5+x
                else: q=min(int(x-.5),2); e=min(x-.5-q,1); W[i,j,AT[k+str(q)]]+=1-e; W[i,j,AT[k+str(min(q+1,2))]]+=e
        hang(J,k,P[0,2],P[-1,2]); parts.append(sheet('scarf',P,W,img2))
    return parts
def frost():
    """Lean and tall, in ribbed silver over midnight, pale hair in his eyes"""
    p,A=suit('Blade',(1,)); back=[k for k in range(p.I.max()+1) if (p.I==k).any() and (p.I==k).sum()<40 and p.V[p.F[p.I==k]][:,:,1].min()>.11 and p.V[p.F[p.I==k]][:,:,2].min()>1.2]; p=p.islands(back,drop=True); plates=[2,3,6,7,8,9,10,11,12,13,18,19,14,15]; m=mask(p,plates); rest=mask(p)&~m; paint(p,rest,[(0,0x0a0b16),(.5,0x1c2140),(1,0x46507c)],high=98); paint(p,m,[(0,0x1a1d33),(.35,0x6d7898),(.7,0xbcc6dc),(1,0xf4f7ff)],high=98)
    B=mirror(build(A,tall=.985,shoulders=.95,hips=.98,legs=1.05,torso=.98,arms=1.02)); p=fit(p,A,B,{'chest':(.92,.92,1),'spine':(.85,.86,1),'hips':(.92,.9,1),'arm':.86,'fore':.9,'hand':.92,'thigh':.88,'shin':.9,'foot':.95})
    v=vrm('man'); f=head(v,iris=0x9a7bff,skin=0xfaf0f0,mood=dict(angry=.3),eyes=.95,jaw=.97,chin=.004,brow=0x8a90b0,lash=0x2a2840)+hair(v,[(0,0x3c4266),(.5,0x9aa4cc),(1,0xf4f7ff)],8500)
    sc=scarf(B,[(0,0x2a1450),(.5,0x5a34a8),(1,0x9a74f0)],0xb890ff); return [bare(p)]+hands(B,'man',1.14,[(0,0x12142a),(.6,0x262c50),(1,0x56618f)])+sc+crown(v,f,B,1.0,1.05),B
def wear(v,word,stops,**k): p=v.take(v.body,word); p.img[:,:,:3]=ramp(np.clip((p.img[:,:,:3]@LUM-k.get('low',.35))/(k.get('high',.97)-k.get('low',.35)),0,1),stops) if stops else p.img[:,:,:3]; return p
def ember():
    """Came straight from home: a red hoodie, and a hunter's gloves, guards and boots"""
    v=vrm('boy'); B=mirror(lower(build(v.J,tall=1.035,shoulders=1.04),48)); g,A=hero(0x2a2a32,0x1d1d24,0x2a2a32,0x4a3022,0x565e70,0xff8a3c,boot=0x23222a,glove=0x26252c); fists(B,A)
    top=wear(v,'Tops',[(0,0x2e080d),(.5,0x86202a),(1,0xc8483f)],low=.5); at,nn=texels(top); z0=v.J['chest'][2]+.045; on=(nn[:,:,1]>.35)&(at[:,:,1]>.03)&mark(np.nan_to_num(at[:,:,0],nan=9),np.nan_to_num(at[:,:,2],nan=9)-z0,.105)&(np.abs(at[:,:,0])<.2); top.img[on,:3]=rgb(0xffa04a); top.img[on,3]=.95; leg=wear(v,'Bottoms',None); leg.img[:,:,:3]=np.clip(leg.img[:,:,:3]*1.5,0,1); body=[fit(q,v.J,B,{'arm':1.0}) for q in (top,leg)]
    keep=[6,7,17,19,45,46,47,48,171,172,9,10,20,21,30,31,40,43,38,39,62,71,73,74]; g=fit(g.islands(keep),A,B,{'hand':.95,'fore':1.0,'shin':1.0,'foot':.95}); push(g,body[0],.006,g.on('foreL','foreR')>.5); push(g,body[1],.005,(g.on('shinL','shinR')>.5))
    f=head(v,iris=0xff8a3c,skin=0xd8ab88,mood=dict(angry=.45,smile=.25),eyes=.92,jaw=1.0,brow=0x3a2620,lash=0x20140f)+hair(v,[(0,0x140d0c),(.5,0x38241c),(1,0x8a5a3c)],7000)
    return body+[bare(g)]+hands(B,'man',1.1,[(0,0x17161c),(.6,0x2a2931),(1,0x484650)])+crown(v,f,B,1.03,1.0),B
def night():
    """A gown with the night sky on it, and hair to her waist"""
    v=vrm('gown'); L=vrm('long'); B=mirror(lower(build(v.J,tall=1.04,legs=1.06),48)); g,A=hero(0x1c1a30,0x17152a,0x1c1a30,0x2a2440,0x4a4f80,0x8f7bff,trousers=0x17152a,boot=0x1d1a30,glove=0x1b1830); fists(B,A,.9)
    top=v.take(v.body,'Tops'); im=top.img; im[:,:,:3]=np.clip(im[:,:,:3]*1.15,0,1); blue=(im[:,:,2]>.62)&(im[:,:,0]<.55); im[:,:,3]=np.where((im[:,:,3]>.2)&blue,.62,im[:,:,3]); skirt(top,v.J); top=fit(top,v.J,B,{'hips':(1,1,1),'tail':1})
    keep=[2,6,7,9,10,20,21,30,31,40,43,38,39,62,71,73,74]; g=fit(g.islands(keep),A,B,{'hand':.78,'fore':.8,'hips':(.78,.8,1),'thigh':.8,'shin':.82,'foot':.82})
    f=head(v,iris=0x8f7bff,skin=0xfff0f0,mood=dict(angry=.25,eye_angry=.15),eyes=.94,jaw=.97,chin=.003,brow=0x6a5a90,lash=0x1c1630); J=L.J; h=hair(L,[(0,0x3a2f66),(.5,0x9a8ad0),(1,0xf0eaff)],8500); chain(h,J,'B',J['neck'][2]+.02,1.09)
    k=1.03; S=vrm('gown'); 
    for b in ('hairB0','hairB1','hairB2'): B[b]=B['head']+(J[b]-J['head'])*k
    return [top,bare(g)]+hands(B,'woman',1.08,[(0,0x141128),(.6,0x241f40),(1,0x433c6e)])+crown(v,f,B,k)+crown(L,h,B,k),B
CAST=dict(ivory=ivory,knight=knight,giant=giant,frost=frost,ember=ember,night=night)
if __name__=='__main__':
    out,who=sys.argv[sys.argv.index('--')+1:][:2]; samples(); ps,J=CAST[who](); rig,o,im=assemble(who,ps,J)
    for x in list(bpy.data.objects):
        if x not in (rig,o): bpy.data.objects.remove(x)
    name=who.capitalize(); res=os.path.abspath('Assets/RealmRun/Resources'); os.makedirs(res+'/Models/Cast',exist_ok=True); os.makedirs(res+'/Textures/Cast',exist_ok=True); im.filepath_raw=f'{res}/Textures/Cast/{name}.png'; im.file_format='PNG'; im.save()
    bpy.ops.export_scene.fbx(filepath=f'{res}/Models/Cast/{name}.fbx',object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,colors_type='SRGB',mesh_smooth_type='OFF',use_mesh_modifiers=False)
    rig.hide_render=True; o.data.materials.append(view.toon(who,im)); c=view.stage((.16,.16,.22)); h=o.data
    for i,t in enumerate((0,90,180,-35)): view.shot(c,f'{out}/{who}_{i}.png',0,.95,1.25,500,800,t)
    z=J['head'][2]+.07; view.shot(c,f'{out}/{who}_4.png',0,z,.55,640,800,0); view.shot(c,f'{out}/{who}_5.png',0,z,.55,640,800,-40)
    bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{who}.blend')
    ims=[pixels(bpy.data.images.load(f'{out}/{who}_{i}.png')) for i in range(6)]; g=np.concatenate(ims,1); r=bpy.data.images.new('r',g.shape[1],g.shape[0]); r.pixels.foreach_set(g.ravel()); r.scale(g.shape[1]*2//3,g.shape[0]*2//3); r.filepath_raw=f'{out}/{who}_look.png'; r.file_format='PNG'; r.save()
