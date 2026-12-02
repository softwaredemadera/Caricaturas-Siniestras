import re, json, struct, numpy as np
F="/mnt/user-data/uploads/Caricaturas-Siniestras/Assets/_Juego/Escenas/Mapa_caricaturas.unity"
txt=open(F,encoding='utf-8').read()
docs=re.split(r'^--- !u!(\d+) &(-?\d+)( stripped)?\n', txt, flags=re.M)
objs={docs[i+1]:(int(docs[i]),docs[i+3]) for i in range(1,len(docs),4)}
def v3(s,key):
    m=re.search(key+r': \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)',s); return np.array([float(m.group(k)) for k in (1,2,3)]) if m else None
def qmat(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
go={};tr={}
for fid,(t,s) in objs.items():
    if t==1:
        m=re.search(r'm_Name: (.*)',s); go[fid]=m.group(1) if m else '(prefab)'
    elif t==4 and 'm_LocalPosition' in s:
        q=re.search(r'm_LocalRotation: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+), w: ([-\d.eE]+)',s)
        tr[fid]={'go':re.search(r'm_GameObject: \{fileID: (-?\d+)',s).group(1),'p':v3(s,'m_LocalPosition'),'r':[float(q.group(k)) for k in (1,2,3,4)],'s':v3(s,'m_LocalScale'),'father':re.search(r'm_Father: \{fileID: (-?\d+)',s).group(1)}
trbygo={v['go']:k for k,v in tr.items()}
def world(tid):
    t=tr[tid]; M=np.eye(4); M[:3,:3]=qmat(t['r'])*t['s']; M[:3,3]=t['p']
    return world(t['father'])@M if t['father']!='0' and t['father'] in tr else M
def path(tid):
    t=tr[tid]; n=go.get(t['go'],'?')
    return (path(t['father'])+'/' if t['father']!='0' and t['father'] in tr else '')+n
meshes=[]
for fid,(t,s) in objs.items():
    if t!=114 or 'm_Positions:' not in s or 'm_Faces:' not in s: continue
    g=re.search(r'm_GameObject: \{fileID: (-?\d+)',s).group(1)
    if g not in trbygo: continue
    pos_block=s.split('m_Positions:')[1]
    pos=[]
    for line in pos_block.split('\n')[1:]:
        m=re.match(r'\s*- \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}',line)
        if not m: break
        pos.append([float(m.group(i)) for i in (1,2,3)])
    idx=re.findall(r'- m_Indexes: ([0-9a-f]+)',s.split('m_Faces:')[1].split('m_SharedVertices')[0])
    tris=[]
    for h in idx:
        b=bytes.fromhex(h); ints=struct.unpack('<%di'%(len(b)//4),b)
        tris += [ints[i:i+3] for i in range(0,len(ints),3)]
    W=world(trbygo[g]); P=np.array(pos); Pw=(W@np.c_[P,np.ones(len(P))].T).T[:,:3]
    meshes.append({'path':path(trbygo[g]),'v':Pw.round(4).tolist(),'t':tris})
json.dump(meshes,open('/home/claude/esc/meshes.json','w'))
print(len(meshes),'mallas ProBuilder')
for m in meshes:
    if 'Stairs' in m['path']:
        V=np.array(m['v']); print(m['path'],'tris',len(m['t']),'min',V.min(0).round(2),'max',V.max(0).round(2))
