"""What the wardrobe is made out of: the samples in Cast.blend, the hunter's own outfit and the armour of his enemies"""
import bpy,sys,os; import numpy as np; sys.path.insert(0,os.path.dirname(__file__)); from parts import *; from kit import *; from hand import hands,bare
def samples():
    """Opens what everybody is made out of"""
    bpy.ops.wm.open_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'Cast.blend'))
    for o in list(bpy.data.objects):
        if o.name.startswith(('Skin','Rig','Icos')) or o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
V=dict(ears=('Armature','Body','Face','Hair001'),gown=('Armature.001','Body.001','Face.001','Hair001.001'),bob=('Armature.002','Body.002','Face.002','Hair001.002'),long=('Armature.003','Body.003','Face.003','Hair001.003'),boy=('Armature.004','Body.004','Face.004','Hair001.004'),man=('Armature.005','Body.005','Face.005','Hair001.005'))
def vrm(n): return Vrm(*V[n])
def bust(ps,J,a,z=.058,x=.064,rx=.058,up=.098,dn=.052,bridge=.82,side=.14,tuck=.14):
    """Two soft feminine forms with a gentle upper slope, fuller lower curve, smooth cloth/plate span between them, and subtle underbust tuck."""
    z0=J['chest'][2]+z; y0=J['chest'][1]
    for p in ps:
        V=p.V; arms=p.on('armL','armR','foreL','foreR','handL','handR')
        m=p.on('chest','spine')*(1-smooth(.12,.50,arms))*smooth(y0+.01,y0-.055,V[:,1])*(1-smooth(.135,.195,np.abs(V[:,0])))
        dz=V[:,2]-z0; adz=np.abs(dz); vz=np.exp(-np.where(dz>=0,(adz/up)**1.85,(adz/dn)**2.2))
        lobes=(np.exp(-((V[:,0]-x)/rx)**2)+np.exp(-((V[:,0]+x)/rx)**2))/(1+np.exp(-(2*x/rx)**2))
        center=np.exp(-(V[:,0]/(x*.72))**2); hx=lobes+(bridge-lobes)*center; f=vz*hx*m
        V[:,1]-=a*f; V[:,2]-=a*.12*f*smooth(.03,-.04,dz)
        V[:,0]+=np.sign(V[:,0])*a*side*vz*np.exp(-((np.abs(V[:,0])-x*1.15)/.045)**2)*m
        V[:,1]+=a*tuck*np.exp(-((V[:,2]-(z0-.092))/.040)**2)*np.exp(-(V[:,0]/.115)**2)*m
def tailor(ps,J,waist_x=0,waist_y=0,waist_z=.06,back_y=0,hip_x=0,seat_y=0,thigh_x=0,shoulder_x=0,hem_x=0,hem_z=0,belly_y=0):
    """Smoothly tailors torso, waist, hips, seat, thighs, shoulders and hem without pulling arms or inner seams."""
    for p in ps:
        V=p.V; arms=p.on('armL','armR','foreL','foreR','handL','handR'); head=p.on('neck','head')
        no_head=1-smooth(.10,.45,head); body=(1-smooth(.10,.45,arms))*no_head; ax=np.abs(V[:,0])
        if waist_x or waist_y:
            wz=np.exp(-((V[:,2]-(J['spine'][2]+waist_z))/.095)**2)*body
            if waist_x: V[:,0]*=1+waist_x*wz
            if waist_y: V[:,1]+=(-waist_y)*wz*smooth(.02,-.06,V[:,1])
        if back_y:
            bz=np.exp(-((V[:,2]-(J['spine'][2]+waist_z-.02))/.090)**2)*smooth(-.01,.05,V[:,1])*body; V[:,1]-=back_y*bz
        if belly_y:
            fz=(1-smooth(.92,1.16,V[:,2]))*smooth(.02,-.06,V[:,1])*body; V[:,1]+=belly_y*fz
        if hip_x:
            hz=np.exp(-((V[:,2]-(J['hips'][2]-.02))/.115)**2)*body*smooth(.02,.09,ax); V[:,0]+=V[:,0]*hip_x*hz
        if seat_y:
            sz=np.exp(-((V[:,2]-(J['hips'][2]-.05))/.095)**2)*smooth(-.01,.045,V[:,1])*body; V[:,1]+=seat_y*sz
        if thigh_x:
            tz=np.exp(-((V[:,2]-(J['thighL'][2]-.14))/.12)**2)*body*smooth(.06,.13,ax); V[:,0]+=V[:,0]*thigh_x*tz
        if shoulder_x:
            shz=smooth(1.26,1.40,V[:,2])*(1-smooth(1.48,1.56,V[:,2]))*no_head*smooth(.06,.14,ax); V[:,0]*=1+shoulder_x*shz
        if hem_x or hem_z:
            hmz=(1-smooth(.86,1.08,V[:,2]))*body
            if hem_x: V[:,0]*=1+hem_x*hmz
            if hem_z: V[:,2]+=hem_z*hmz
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
def suit(role,drop=(),cut=True):
    p,A=game(role); own(p)
    if cut: p=p.where(1-p.on('head'))
    return p.islands(drop,drop=True),A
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
def wear(v,word,stops,**k): p=v.take(v.body,word); p.img[:,:,:3]=ramp(np.clip((p.img[:,:,:3]@LUM-k.get('low',.35))/(k.get('high',.97)-k.get('low',.35)),0,1),stops) if stops else p.img[:,:,:3]; return p
