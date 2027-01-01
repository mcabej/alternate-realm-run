"""A hand that holds a hilt. VRoid's hands have real finger bones, so this closes them one joint after the other until they touch the hilt, and lays the thumb over them.
The hilt lies the way a swordsman holds one: from the heel of the palm to the root of the first finger, so a little slanted, with the ring and the little finger right round it."""
import bpy, numpy as np
from parts import *
FINGERS=('Index','Middle','Ring','Little'); REST=('Hand','Thumb')
def turn(axis,deg):
    a=np.asarray(axis,float); a=a/np.linalg.norm(a); r=np.radians(deg); K=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]); return np.eye(3)+np.sin(r)*K+(1-np.cos(r))*K@K
def unit(v): return v/np.linalg.norm(v)
def between(p,q,a,d,n=9):
    """How close the stretch from p to q comes to a line through a along d"""
    t=np.linspace(0,1,n)[:,None]; x=p+(q-p)*t-a; return np.linalg.norm(x-(x@d)[:,None]*d,axis=1).min()
class Fist:
    """The right hand of one of the samples, in its own space: +X along the fingers, +Y to the thumb, -Z to the palm. Made for a hilt this thick, slanted by this much"""
    def __init__(s,rig,body,round=.0125,slant=16,scale=1.0,sink=.0065):
        o=bpy.data.objects[body]; bones=bpy.data.objects[rig].data.bones; s.J={b.name.replace('J_Bip_R_',''):np.array(b.head_local) for b in bones if b.name.startswith('J_Bip_R_')}; J=s.J; r=round/scale
        def owner(n): return n.replace('J_Bip_R_','') if n.startswith('J_Bip_R_') else None
        me=o.data; me.calc_loop_triangles(); names=[owner(g.name) for g in o.vertex_groups]; W=[{names[g.group]:g.weight for g in v.groups if g.weight>1e-4} for v in me.vertices]; cut=J['Hand'][0]-.034
        mine=lambda i: me.vertices[i].co[0]>cut and any(k and (k.startswith(FINGERS+REST) or k=='LowerArm') for k in W[i])
        T=[t for t in me.loop_triangles if 'SKIN' in me.materials[t.material_index].name and all(mine(i) for i in t.vertices)]; L=np.array([t.loops[:] for t in T]); corners=L.ravel(); vi=np.array([me.loops[l].vertex_index for l in corners]); uv=np.array([me.uv_layers[0].data[l].uv[:] for l in corners]); nn=np.array([me.corner_normals[l].vector[:] for l in corners])
        key=np.concatenate([vi[:,None],np.round(uv,5),np.round(nn,2)],1); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); s.F=inv.ravel().reshape(-1,3); s.UV=uv[first]; s.N=nn[first]; vi=vi[first]; s.V=np.array([me.vertices[i].co[:] for i in vi]); s.W=[W[i] for i in vi]; s.picture=[n for n in [m for m in me.materials if 'SKIN' in m.name][0].node_tree.nodes if n.type=='TEX_IMAGE' and n.image][0].image
        # Where the hilt lies. The palm is measured, not guessed: how deep the skin under the knuckles is
        mid=(J['Index1']+J['Little1'])/2; near=(np.abs(s.V[:,0]-mid[0]+.012)<.012)&(np.abs(s.V[:,1]-mid[1])<.02); palm=s.V[near][:,2].min(); s.axis=turn([0,0,1],-slant)@np.array([0,1.,0]); s.at=np.array([mid[0]-.010,mid[1],palm-r+sink]); a,d=s.at,s.axis
        M={k:(np.eye(3),np.zeros(3)) for k in ('Hand','LowerArm')}; go=lambda m,p: m[0]@p+m[1]
        def about(m,p,R): return R@m[0],R@(m[1]-p)+p # turns what m does once more, about a point
        s.bends={}; tips={}
        for f in FINGERS:
            m=M['Hand']; flex=unit(np.cross(unit(J[f+'2']-J[f+'1']),[0,0,-1.])); flex=unit(flex*.35+unit(-d*np.sign(-d@flex))*.65); ends=[f+'1',f+'2',f+'3',f+'3_end']; done=[]
            for j in range(3):
                name=ends[j]; p=go(m,J[name]); fat=[.0070,.0062,.0058][j]*(.88 if f=='Little' else 1); most=[88,105,62][j]; best=0
                for deg in np.arange(0,most+.1,2.0):
                    t=about(m,p,turn(flex,deg)); q=go(t,J[ends[j+1]]); mid_=(p+q)/2
                    best=deg
                    if between(p+(q-p)*.45,q,a,d)<r+fat and deg>8: break
                m=about(m,p,turn(flex,best)); M[name]=m; done.append(round_(best))
            s.bends[f]=done; tips[f]=(go(M[f+'2'],J[f+'2']),go(M[f+'2'],J[f+'3']),go(M[f+'3'],J[f+'3_end']))
        # The thumb comes round the other side and lies over the first two fingers, or on the hilt if they leave it room
        rng=np.random.default_rng(3); base=J['Thumb1']; want=(tips['Index'][1]*.35+tips['Middle'][0]*.15+tips['Middle'][1]*.5); out=unit(want-a-((want-a)@d)*d); want=want+out*.0105; solid=[(x,y) for f in ('Index','Middle') for x,y in zip(tips[f][:-1],tips[f][1:])]
        def thumb(x):
            m=about(M['Hand'],base,turn([0,0,1],x[0])@turn([0,1,0],x[1])@turn([1,0,0],x[2])); k=[m]; hinge=unit(np.cross(J['Thumb2']-base,[0,0,-1.]))
            for n,b in (('Thumb2',x[3]),('Thumb3',x[4])): p=go(m,J[n]); m=about(m,p,turn(m[0]@unit(hinge*np.cos(np.radians(x[5]))+np.array([0,0,1.])*np.sin(np.radians(x[5]))),b)); k.append(m)
            return k
        def cost(x):
            k=thumb(x); p=[base,go(k[0],J['Thumb2']),go(k[1],J['Thumb3']),go(k[2],J['Thumb3_end'])]; c=np.linalg.norm(p[3]-want)*45; close=lambda w: min(np.linalg.norm(w-e-(f-e)*np.clip((w-e)@(f-e)/((f-e)@(f-e)),0,1)) for e,f in solid); c+=abs(close(p[3])-.0118)*130+abs(close(p[2]*.45+p[3]*.55)-.0122)*130
            for u,v in zip(p[1:-1],p[2:]):
                for t in np.linspace(.1,1,6):
                    w=u+(v-u)*t; y=w-a; c+=max(0,r+.0085-np.linalg.norm(y-(y@d)*d))*260
                    for e,f in solid: g=f-e; h=np.clip((w-e)@g/(g@g),0,1); c+=max(0,.0115-np.linalg.norm(w-e-g*h))*200
            return c+np.sum(np.maximum(0,np.abs(x[:3])-[45,60,70]))*.08+np.sum(np.maximum(0,np.abs(x[3:5])-[45,60]))*.08+np.sum(np.square(x[:3]))*6e-5+np.sum(np.minimum(x[3:5],0)**2)*.02
        x=np.array([0,12.,-48,39,50,-77]); c=cost(x); step=8.
        for i in range(3200):
            y=x+rng.normal(size=6)*step*(rng.random(6)<.5); e=cost(y)
            if e<c: x,c=y,e
            if i%250==249: step*=.68
        for n,m in zip(('Thumb1','Thumb2','Thumb3'),thumb(x)): M[n]=m
        s.thumb=(x.round(),c.round(3)); P=np.zeros_like(s.V); N=np.zeros_like(s.N)
        for i,w in enumerate(s.W):
            tot=sum(v for k,v in w.items() if k in M) or 1
            for k,v in w.items():
                if k in M: P[i]+=v/tot*(M[k][0]@s.V[i]+M[k][1]); N[i]+=v/tot*(M[k][0]@s.N[i])
        s.V=P; s.N=N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9); s.wrist=J['Hand'].copy(); s.fore=np.array([w.get('LowerArm',0) for w in s.W]); s.reach=np.linalg.norm(s.at-s.wrist); s.scale=scale
def round_(x): return int(x+.5)
SAMPLE=dict(man=('Armature.004','Body.004'),woman=('Armature.001','Body.001'))
def hands(J,kind,scale,stops):
    """Both hands for this skeleton, in a glove that goes from the first of these colours in its folds to the last on its knuckles. Notes in the skeleton where a hilt lies (hilt) and which way it points (tip)"""
    f=Fist(*SAMPLE[kind],scale=scale); img=pixels(f.picture); uv=f.UV*[img.shape[1],img.shape[0]]; lo=np.maximum(np.floor(uv.min(0)-4).astype(int),0); hi=np.ceil(uv.max(0)+4).astype(int); L=img[lo[1]:hi[1],lo[0]:hi[0],:3]@np.array([.3,.59,.11]); flat=img.copy(); a,b=np.percentile(L,[8,92]); k=np.clip((L-a)/max(b-a,1e-3),0,1); q=np.array([s[0] for s in stops]); c=np.array([[(s[1]>>16&255)/255,(s[1]>>8&255)/255,(s[1]&255)/255] for s in stops])
    flat[lo[1]:hi[1],lo[0]:hi[0],:3]=np.stack([np.interp(k,q,c[:,i]) for i in range(3)],-1); flat[:,:,3]=.5; out=[]
    for s,x in (('R',1),('L',-1)):
        m=np.array([x,1,1.]); wrist=J['hand'+s]*m
        def face(y): y=unit(y*m); t=np.array([0,-1.,0]); t=unit(t-y*(y@t)); return np.stack([y,t,np.cross(y,t)],1)
        H,A=face(J['grip'+s]-J['hand'+s]),face(J['hand'+s]-J['fore'+s]); v=(f.V-f.wrist)*scale; w=f.fore[:,None]; V=(v@H.T)*(1-w)+(v@A.T)*w+wrist; N=(f.N@H.T)*(1-w)+(f.N@A.T)*w; W=np.zeros((len(V),len(BONES))); W[:,AT['hand'+s]]=1-f.fore; W[:,AT['fore'+s]]=f.fore
        J['hilt'+s]=(wrist+H@((f.at-f.wrist)*scale))*m; J['tip'+s]=J['hilt'+s]+(H@f.axis)*m*.1; out.append(Part(V*m,N*m,f.UV.copy(),np.ones((len(V),3)),W,f.F[:,::x].copy(),np.zeros(len(f.F),int),flat,'hands'))
    return out
def bare(p):
    """Takes the old hands off"""
    return p.faces(p.on('handL','handR')[p.F].mean(1)<.5)
