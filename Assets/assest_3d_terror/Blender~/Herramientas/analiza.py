import json, numpy as np
M=json.load(open('/home/claude/esc/meshes.json'))
def tris_of(m):
    V=np.array(m['v']); T=np.array(m['t'])
    return V[T]  # (n,3,3)
ALL=[(m['path'],tris_of(m)) for m in M if len(m['t'])]
def height_at(TR, x, z, up=None):
    """alturas y de los triángulos que contienen (x,z) en planta"""
    a,b,c=TR[:,0],TR[:,1],TR[:,2]
    v0=c[:,[0,2]]-a[:,[0,2]]; v1=b[:,[0,2]]-a[:,[0,2]]; v2=np.array([x,z])-a[:,[0,2]]
    d00=(v0*v0).sum(1); d01=(v0*v1).sum(1); d11=(v1*v1).sum(1); d02=(v0*v2).sum(1); d12=(v1*v2).sum(1)
    den=d00*d11-d01*d01; ok=np.abs(den)>1e-9
    u=np.where(ok,(d11*d02-d01*d12)/np.where(ok,den,1),-1); v=np.where(ok,(d00*d12-d01*d02)/np.where(ok,den,1),-1)
    ins=ok&(u>=-1e-6)&(v>=-1e-6)&(u+v<=1+1e-6)
    y=a[:,1]+u*(c[:,1]-a[:,1])+v*(b[:,1]-a[:,1])
    n=np.cross(b-a,c-a); ny=n[:,1]/(np.linalg.norm(n,axis=1)+1e-12)
    return y[ins], ny[ins]
res={}
for name,TR in ALL:
    if 'Stairs' not in name: continue
    V=TR.reshape(-1,3); mn,mx=V.min(0),V.max(0)
    # dirección: comparar altura de superficie cerca de cada extremo
    cx,cz=(mn[0]+mx[0])/2,(mn[2]+mx[2])/2
    def surf(x,z):
        y,ny=height_at(TR,x,z); y=y[np.abs(ny)>0.5]; return y.max() if len(y) else None
    ex={'x-':surf(mn[0]+.15,cz),'x+':surf(mx[0]-.15,cz),'z-':surf(cx,mn[2]+.15),'z+':surf(cx,mx[2]-.15)}
    rng={k:v for k,v in ex.items() if v is not None}
    eje='x' if abs((rng.get('x+',0) or 0)-(rng.get('x-',0) or 0))>abs((rng.get('z+',0) or 0)-(rng.get('z-',0) or 0)) else 'z'
    sube = '+' if rng[eje+'+']>rng[eje+'-'] else '-'
    L = mx[0]-mn[0] if eje=='x' else mx[2]-mn[2]; W = mx[2]-mn[2] if eje=='x' else mx[0]-mn[0]
    # holgura sobre el tramo (3 líneas: centro y ±1 m)
    peor=(99,None)
    others=[(n,T) for n,T in ALL if n!=name]
    for off in (-1.0,0,1.0):
        for t in np.linspace(0.03,0.97,40):
            if eje=='x': x=mn[0]+t*L; z=cz+off
            else: z=mn[2]+t*L; x=cx+off
            ys=surf(x,z)
            if ys is None: continue
            for n,T in others:
                y,ny=height_at(T,x,z)
                y=y[(y>ys+0.05)]
                if len(y):
                    g=y.min()-ys
                    if g<peor[0]: peor=(g,(round(x,2),round(z,2),round(ys,2),n))
    res[name]=dict(eje=eje,sube=sube,largo=round(L,2),ancho=round(W,2),y0=round(mn[1],2),y1=round(mx[1],2),holgura_min=round(peor[0],2),donde=peor[1])
    print(name,res[name])
json.dump(res,open('/home/claude/esc/stairs.json','w'),indent=1)
