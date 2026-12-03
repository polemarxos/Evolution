# Builds a baby body for Evolution from the CC0 MakeHuman base mesh and targets.
# Output: a little binary file the game reads to skin the baby onto its own skeleton.
import json, struct, sys, os, re
import numpy as np
D = '/home/claude/makehumancommunity/makehuman/makehuman/data'

def load_obj(path):
    V, VT, faces = [], [], []
    group = None
    for line in open(path):
        if line.startswith('v '): V.append([float(x) for x in line.split()[1:4]])
        elif line.startswith('vt '): VT.append([float(x) for x in line.split()[1:3]])
        elif line.startswith('g '): group = line.split()[1].strip()
        elif line.startswith('f ') and group == 'body':
            pts = []
            for tok in line.split()[1:]:
                a = tok.split('/'); pts.append((int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1))
            faces.append(pts)
    return np.array(V, dtype=np.float64), np.array(VT, dtype=np.float64), faces

def load_target(path):
    d = {}
    for line in open(path):
        if not line.strip() or line[0] == '#': continue
        p = line.split(); d[int(p[0])] = np.array([float(p[1]), float(p[2]), float(p[3])])
    return d

def apply(V, path, w):
    for i, dv in load_target(path).items(): V[i] += dv * w

def build(sex, ages):
    V, VT, faces = load_obj(D + '/3dobjs/base.obj')
    # macro mix: age weights over baby/child, the given sex, average muscle and weight
    # the age shape lives in the ethnic targets; an even mix of the three is MakeHuman's default
    for age, w in ages:
        for eth in ('african', 'asian', 'caucasian'):
            apply(V, f'{D}/targets/macrodetails/{eth}-{sex}-{age}.target', w / 3.0)
    skel = json.load(open(D + '/rigs/default.mhskel'))
    J = {n: V[idx].mean(axis=0) for n, idx in skel['joints'].items()}
    return V, VT, faces, J, skel

FING = {1: 'thumb', 2: 'index', 3: 'middle', 4: 'ring', 5: 'pinky'}
def ourbone(mh):
    s = 'l' if mh.endswith('.L') else 'r' if mh.endswith('.R') else ''
    b = mh[:-2] if s else mh
    if b in ('root', 'spine05', 'pelvis'): return 'pelvis'
    if b == 'spine04': return 'spine_01'
    if b == 'spine03': return 'spine_02'
    if b in ('spine02', 'spine01', 'breast'): return 'spine_03'
    if b in ('neck01', 'neck02'): return 'neck_01'
    if b in ('clavicle', 'shoulder01'): return 'clavicle_' + s
    if b.startswith('upperarm'): return 'upperarm_' + s
    if b.startswith('lowerarm'): return 'lowerarm_' + s
    if b in ('wrist',) or b.startswith('metacarpal'): return 'hand_' + s
    m = re.match(r'finger(\d)-(\d)', b)
    if m: return f'{FING[int(m.group(1))]}_0{m.group(2)}_{s}'
    if b.startswith('upperleg'): return 'thigh_' + s
    if b.startswith('lowerleg'): return 'calf_' + s
    if b == 'foot': return 'foot_' + s
    if b.startswith('toe'): return 'ball_' + s
    return 'Head'      # neck03, head, jaw, eyes, the face

def heads(J):
    h = {'pelvis': J['spine05____head'], 'spine_01': J['spine04____head'], 'spine_02': J['spine03____head'], 'spine_03': J['spine02____head'],
         'neck_01': J['neck01____head'], 'Head': J['head____head'], 'Head_end': J['head____tail']}
    for s, S in (('l', 'L'), ('r', 'R')):
        h['clavicle_' + s] = J[f'clavicle.{S}____head']; h['upperarm_' + s] = J[f'upperarm01.{S}____head']
        h['lowerarm_' + s] = J[f'lowerarm01.{S}____head']; h['hand_' + s] = J[f'wrist.{S}____head']
        for n, nm in FING.items():
            for k in (1, 2, 3): h[f'{nm}_0{k}_{s}'] = J[f'finger{n}-{k}.{S}____head']
            h[f'{nm}_04_leaf_{s}'] = J[f'finger{n}-3.{S}____tail']
        h['eye_' + s] = J[f'eye.{S}____head']; h['eyetip_' + s] = J[f'eye.{S}____tail']
        h['thigh_' + s] = J[f'upperleg01.{S}____head']; h['calf_' + s] = J[f'lowerleg01.{S}____head']
        h['foot_' + s] = J[f'foot.{S}____head']; h['ball_' + s] = J[f'toe3-1.{S}____head']; h['ball_leaf_' + s] = J[f'toe3-3.{S}____tail']
    return h

def write(path, V, VT, faces, J, skel):
    W = json.load(open(D + '/rigs/default_weights.mhw'))['weights']
    per = {}
    for mh, lst in W.items():
        ob = ourbone(mh)
        for vi, w in lst: per.setdefault(vi, {}); per[vi][ob] = per[vi].get(ob, 0) + w
    # unique (v, vt) corners
    key2i, verts, uvs, tris = {}, [], [], []
    def idx(c):
        if c not in key2i: key2i[c] = len(verts); verts.append(c[0]); uvs.append(VT[c[1]] if c[1] >= 0 else (0, 0))
        return key2i[c]
    for f in faces:
        ids = [idx(c) for c in f]
        for k in range(1, len(ids) - 1): tris += [ids[0], ids[k], ids[k + 1]]
    H = heads(J)
    names = sorted(set(ob for d in per.values() for ob in d) | set(H.keys()))
    ni = {n: i for i, n in enumerate(names)}
    with open(path, 'wb') as o:
        o.write(b'EVOBABY1')
        o.write(struct.pack('<i', len(names)))
        for n in names:
            b = n.encode(); o.write(struct.pack('<i', len(b))); o.write(b)
            p = H.get(n, (np.nan, np.nan, np.nan)); o.write(struct.pack('<3f', *p))
        o.write(struct.pack('<i', len(verts)))
        for vi, uv in zip(verts, uvs):
            o.write(struct.pack('<3f', *V[vi])); o.write(struct.pack('<2f', *uv))
            d = sorted(per.get(vi, {'pelvis': 1}).items(), key=lambda kv: -kv[1])[:4]
            tot = sum(w for _, w in d) or 1
            d = d + [('pelvis', 0)] * (4 - len(d))
            for n, w in d: o.write(struct.pack('<hf', ni[n], w / tot))
        o.write(struct.pack('<i', len(tris))); o.write(struct.pack(f'<{len(tris)}i', *tris))
    ys = V[verts][:, 1]
    print(path, 'verts', len(verts), 'tris', len(tris) // 3, 'bones', len(names), 'height', ys.max() - ys.min(),
          'thigh_l', H['thigh_l'], 'head', H['Head'])

out = sys.argv[1]
for sex in ('male', 'female'):
    V, VT, faces, J, skel = build(sex, [('baby', 1.0)])
    write(f'{out}/Baby_{sex[0].upper()}.bytes', V, VT, faces, J, skel)
