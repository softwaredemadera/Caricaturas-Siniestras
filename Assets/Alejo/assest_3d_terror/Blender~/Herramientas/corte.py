import json, math, numpy as np
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
exec(open('/home/claude/esc/analiza.py').read().split("res={}")[0])
E=json.load(open('/home/claude/mapa/decoracion_funeraria.json'))['escaleras']
viejas={'Stairs (5)':(4.98,10.55,-25.25,-21.0),'Stairs (4)':(-6.55,-0.58,-21,-16.75),'Stairs (3)':(5.06,10.63,-17.24,-12.99),
        'Stairs (2)':(-6.94,0.23,-13.0,-8.75),'Stairs (1)':(4.89,10.6,-8.75,-4.5),'Stairs':(-6.1,0.6,-4.0,0.25)}
fig,axs=plt.subplots(3,2,figsize=(18,15)); problemas=[]
for ax,e in zip(axs.flat,E):
    n=e['peldanos']; L=e['hasta']-e['desde']; H=e['y1']-e['y0']; t=L/n; r=H/n
    lat=(e['a0']+e['a1'])/2
    # geometría del entorno en el corte (otras mallas)
    xs=np.linspace(e['desde']-2.0,e['hasta']+2.0,260)
    for n_,T in ALL:
        if 'Stairs' in n_: continue
        pts=[]
        for x in xs:
            px,pz=(x,lat) if e['eje']=='x' else (lat,x)
            y,ny=height_at(T,px,pz)
            for yy in y: pts.append((x,yy))
        if pts:
            P=np.array(pts); ax.plot(P[:,0],P[:,1],'.',ms=1.5,color='gray')
    # vieja
    d0,d1,v0,v1=viejas[e['nombre']]; tv=(d1-d0)/10; rv=(v1-v0)/10
    sx=[d0]; sy=[v0]
    for i in range(1,11): sx+= [d0+(i-1)*tv, d0+i*tv]; sy+=[v0+i*rv, v0+i*rv]
    ax.plot(sx,sy,color='tab:red',lw=1.5,label='antes: 10 peldaños de %.0f cm'%(rv*100))
    # nueva
    sx=[e['desde']]; sy=[e['y0']]
    for i in range(1,n+1): sx+=[e['desde']+(i-1)*t, e['desde']+i*t]; sy+=[e['y0']+i*r,e['y0']+i*r]
    ax.plot(sx,sy,color='tab:green',lw=2,label='ahora: %d peldaños de %.1f cm'%(n,r*100))
    ax.plot([e['desde']-t,e['hasta']-t],[e['y0'],e['y1']],'--',color='tab:blue',lw=1.2,label='rampa invisible %.1f°'%math.degrees(math.atan2(H,L)))
    # personaje 2 m en 3 puntos y chequeo de cabeza
    for f in (0.15,0.5,0.85, 1.0):
        x=e['desde']-t+f*L; y=e['y0']+f*H
        ax.add_patch(plt.Rectangle((x-0.25,y),0.5,2.0,fc='orange',alpha=.35,ec='orange'))
    for x in np.linspace(e['desde']-t,e['hasta']+0.5,120):
        y=min(e['y1'], e['y0']+max(0,(x-(e['desde']-t)))*H/L)
        px,pz=(x,lat) if e['eje']=='x' else (lat,x)
        for n_,T in ALL:
            if 'Stairs' in n_: continue
            yy,ny=height_at(T,px,pz); yy=yy[(yy>y+0.05)&(yy<y+2.05)]
            if len(yy): problemas.append((e['nombre'],round(x,2),round(y,2),round(float(yy.min()-y),2),n_))
    ax.set_title(f"{e['nombre']}  ({e['eje']} {e['desde']}→{e['hasta']})"); ax.set_aspect('equal'); ax.grid(alpha=.3); ax.legend(fontsize=8,loc='upper left')
    ax.set_xlim(e['desde']-2,e['hasta']+2); ax.set_ylim(e['y0']-0.8,e['y1']+3)
plt.tight_layout(); plt.savefig('cortes.png',dpi=55)
import collections
print(len(problemas),'choques de cabeza'); 
for k,v in collections.Counter((p[0],p[4]) for p in problemas).items(): print(k,v, [p for p in problemas if (p[0],p[4])==k][:2])
