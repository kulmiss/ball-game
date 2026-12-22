"""Sculpts the animals, trees and rocks out of soft shapes that melt together, like clay.
Every model gets smooth normals, painted colours and soft baked shade, and is then reduced to few triangles.
Result: Assets/Game/Resources/Models/models.bytes, read by ModelBank.cs.
Needs numpy, scikit-image, fast-simplification. Run: python3 tools/art/sculpt.py"""
import os, struct, sys
import numpy as np
from skimage.measure import marching_cubes
import fast_simplification as fs

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Game/Resources/Models/models.bytes")
PAINT, PLANKS, GRASS, LEAF, ROCK, THATCH, CLOTH, METAL = range(8)
rng = np.random.default_rng(5)
def rgb(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], float)
def V(*a): return np.array(a, float)


class Clay:
    """A list of soft blobs. k is how far neighbours melt into each other."""
    def __init__(s, k=.12): s.items = []; s.k = k
    def ball(s, p, r, c, k=None):
        """r is one size or three."""
        r = np.broadcast_to(np.asarray(r, float), 3); s.items.append(("e", V(*p), r, None, rgb(c), k)); return s
    def limb(s, a, b, ra, rb, c, k=None): s.items.append(("l", V(*a), V(*b), (ra, rb), rgb(c), k)); return s
    def both(s, f): f(1); f(-1); return s
    def _one(s, it, P):
        kind, a, b, r, c, k = it
        if kind == "e":
            q = (P - a) / b; n = np.linalg.norm(q, axis=-1); g = np.linalg.norm(q / b, axis=-1) + 1e-9; return n * (n - 1) / g
        ab = b - a; t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1); return np.linalg.norm(P - a - t[..., None] * ab, axis=-1) - (r[0] + (r[1] - r[0]) * t)
    def dist(s, P):
        d = None
        for it in s.items:
            e = s._one(it, P); k = it[5] or s.k
            if d is None: d = e
            else: h = np.maximum(k - np.abs(d - e), 0) / k; d = np.minimum(d, e) - h * h * h * k / 6
        return d
    def color(s, P, sharp=26):
        D = np.stack([s._one(it, P) for it in s.items], -1); w = np.exp(-(D - D.min(-1, keepdims=True)) * sharp); w /= w.sum(-1, keepdims=True); return w @ np.stack([it[4] for it in s.items])
    def bounds(s):
        lo, hi = [], []
        for kind, a, b, r, c, k in s.items:
            if kind == "e": lo.append(a - b); hi.append(a + b)
            else: m = max(r); lo.append(np.minimum(a, b) - m); hi.append(np.maximum(a, b) + m)
        return np.min(lo, 0) - .12, np.max(hi, 0) + .12


def mesh(clay, tris, res=72, bump=None, whole=None, paint=None, surf=PAINT, ao=1., wind=None, uvscale=.5, mark=None):
    lo, hi = clay.bounds(); f = lambda Q: clay.dist(Q) + (bump(Q) if bump else 0)
    while True:
        step = (hi - lo).max() / res; n = np.ceil((hi - lo) / step).astype(int) + 1; ax = [lo[i] + np.arange(n[i]) * step for i in range(3)]; P = np.stack(np.meshgrid(*ax, indexing="ij"), -1)
        v, t, _, _ = marching_cubes(f(P), 0, spacing=(step,) * 3); v = v + lo
        # Models with stripes or spots keep even triangles, so that the pattern stays clean.
        if not mark or len(t) <= tris * 1.05: break
        res *= .93
    if mark: tris = 10 ** 9
    for agg in (3, 5, 7, 8, 9, 10):
        if len(t) > tris * 1.08: v, t = fs.simplify(v.astype(np.float32), t.astype(np.int32), target_count=tris, agg=agg)
    v = v.astype(float)
    e = step * .8; N = np.stack([f(v + np.eye(3)[i] * e) - f(v - np.eye(3)[i] * e) for i in range(3)], -1); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
    # Clockwise from outside, as Unity wants it (left-handed axes).
    g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); flip = np.einsum("ij,ij->i", g, N[t].mean(1)) < 0; t[flip] = t[flip][:, ::-1]
    C = paint(v, clay.color(v), N) if paint else clay.color(v); F = mark[0](v, C) if mark else None; W = whole or clay; shade = np.ones(len(v))
    for h, w in ((.06, .9), (.16, .7), (.36, .45)): shade -= w * np.clip(h - W.dist(v + N * h), 0, h) / h * .5 * ao
    shade = np.clip(shade, .35, 1) * (1 + .10 * N[:, 1]); warm = np.stack([shade ** .85, shade, shade ** .92], 1); C = np.clip(C * warm, 0, 255); K = np.clip(rgb(mark[1]) * warm, 0, 255) if mark else C
    # Pattern goes round the model like a label on a tin. The seam gets its own corners.
    r = max(.2, np.median(np.linalg.norm(v[:, [0, 2]], axis=1))); turns = max(1, round(2 * np.pi * r * uvscale)); u = (np.arctan2(v[:, 0], v[:, 2]) / (2 * np.pi) + .5) * turns; U = np.stack([u, v[:, 1] * uvscale], 1)
    s = U[t][:, :, 0]; wrap = (s.max(1) - s.min(1)) > turns / 2; extra = {}
    for i in np.where(wrap)[0]:
        for j in range(3):
            q = t[i, j]
            if U[q, 0] < turns / 2: 
                if q not in extra: extra[q] = len(v) + len(extra)
                t[i, j] = extra[q]
    if extra: ks = list(extra); v = np.vstack([v, v[ks]]); N = np.vstack([N, N[ks]]); C = np.vstack([C, C[ks]]); U = np.vstack([U, U[ks] + [turns, 0]]); K = np.vstack([K, K[ks]]); F = np.append(F, F[ks]) if mark else None
    w = np.clip(wind(v), 0, 1) if wind else np.zeros(len(v)); m = dict(v=v, n=N, c=C, u=U, t=t, a=surf * 32 + (w * 31).astype(int)); return cut(m, F, K) if mark else m


def cut(m, F, K):
    """Stripes and spots with a clean edge: triangles are cut in two where F changes sign, and the side above zero gets colour K."""
    out = {k: [] for k in "vncua"}; T = []; seen = {}
    def corner(i, j, w, dark):
        key = (min(i, j), max(i, j), dark) if w else (i, i, dark)
        if key not in seen:
            seen[key] = len(out["v"]); mix = lambda A: A[i] * (1 - w) + A[j] * w; out["v"].append(mix(m["v"])); n = mix(m["n"]); out["n"].append(n / (np.linalg.norm(n) + 1e-9)); out["c"].append(mix(K if dark else m["c"])); out["u"].append(mix(m["u"])); out["a"].append(m["a"][i])
        return seen[key]
    for tri in m["t"]:
        up = [F[i] > 0 for i in tri]
        if all(up) or not any(up): T.append([corner(i, i, 0, up[0]) for i in tri]); continue
        lone = up.index(True) if sum(up) == 1 else up.index(False); a, b, c = tri[lone], tri[(lone + 1) % 3], tri[(lone + 2) % 3]; d = up[lone]; wb, wc = F[a] / (F[a] - F[b]), F[a] / (F[a] - F[c])
        T.append([corner(a, a, 0, d), corner(a, b, wb, d), corner(a, c, wc, d)]); p, q = corner(a, b, wb, not d), corner(a, c, wc, not d); B, D = corner(b, b, 0, not d), corner(c, c, 0, not d); T += [[p, B, D], [p, D, q]]
    return {**{k: np.array(x) for k, x in out.items()}, "t": np.array(T)}
def blob(p, r, c, A=9, E=6):
    v, n, t = [], [], []; p, r = V(*p), np.broadcast_to(np.asarray(r, float), 3)
    for e in range(E + 1):
        for s in range(A + 1): h, q = np.pi * (e / E - .5), 2 * np.pi * s / A; d = V(np.cos(h) * np.sin(q), np.sin(h), np.cos(h) * np.cos(q)); v.append(p + d * r); n.append(d / r / np.linalg.norm(d / r))
    for e in range(E):
        for s in range(A):
            i = e * (A + 1) + s; t += ([] if e == 0 else [[i, i + A + 1, i + 1]]) + ([] if e == E - 1 else [[i + 1, i + A + 1, i + A + 2]])
    v, n, t = np.array(v), np.array(n), np.array(t); g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); bad = np.einsum("ij,ij->i", g, n[t].mean(1)) < 0; t[bad] = t[bad][:, ::-1]
    return dict(v=v, n=n, c=np.tile(rgb(c), (len(v), 1)), u=np.zeros((len(v), 2)), t=t, a=np.full(len(v), PAINT * 32))

def join(*ms):
    o = 0; T = []
    for m in ms: T.append(m["t"] + o); o += len(m["v"])
    return {**{k: np.concatenate([m[k] for m in ms]) for k in "vncua"}, "t": np.concatenate(T)}
def leaves(m, count, size, col, lift=.0):
    """Loose leaf shapes on the outside, so that the edge of a tree looks fluffy and not cut."""
    pick = rng.choice(len(m["v"]), count); v, n, c, u, a, t = [], [], [], [], [], []
    for i in pick:
        p, d = m["v"][i], m["n"][i]
        if d[1] < -.35: continue
        s = np.cross(d, rng.normal(size=3)); s /= np.linalg.norm(s) + 1e-9; q = np.cross(d, s); L = size * rng.uniform(.7, 1.3); o = p - d * size * .25; out = d * .75 + q * rng.uniform(-.7, .7) + V(0, lift, 0); b = len(v)
        k = np.clip(m["c"][i] * rng.uniform(.88, 1.06) + rgb(col) * .02, 0, 255); v += [o - s * L * .42, o + out * L * .8, o + s * L * .42]; n += [d] * 3; c += [k * .92, k * 1.04, k * .95]; u += [m["u"][i]] * 3; a += [int(m["a"][i]) | 12, LEAF * 32 + 26, int(m["a"][i]) | 12]; t += [[b, b + 1, b + 2], [b, b + 2, b + 1]]
    return join(m, dict(v=np.array(v), n=np.array(n), c=np.clip(np.array(c), 0, 255), u=np.array(u), a=np.array(a), t=np.array(t)))


MODELS = {}
def add(name, m): MODELS[name] = m; print(f"{name:14} {len(m['t']):5} triangles")
def eyes(m, x, y, z, r, out=.8):
    """Big friendly eyes with clean edges, added after the head is reduced. out is how far they face sideways."""
    d = V(out, .12, 1); d /= np.linalg.norm(d); parts = [m]
    for s in (-1, 1):
        o, q = V(s * x, y, z), d * V(s, 1, 1); parts += [blob(o, V(1, 1.12, 1) * r * 1.06, 0xFFFFFF), blob(o + q * r * .30, V(1, 1.1, 1) * r * .87, 0x2A1712), blob(o + q * r * 1.02 + V(s * -.10, .38, 0) * r, r * .26, 0xFFFFFF, 6, 4)]
    return join(*parts)
def wave(v, f, p=0): return np.sin(v @ f + p)


def elephant():
    g, d, l, pk = 0x8E9AB8, 0x7683A5, 0xA9B4CE, 0xE39AA6
    body = Clay(.3).ball((0, 1.62, -.15), (.88, .84, 1.2), g).ball((0, 1.78, .65), (.7, .7, .62), g).ball((0, 1.5, -.95), (.78, .78, .6), g).ball((0, 1.25, -.1), (.72, .6, .95), l)
    legs = {}
    for n, x, z in (("fl", -.46, .62), ("fr", .46, .62), ("bl", -.44, -.88), ("br", .44, -.88)):
        legs[n] = Clay(.16).limb((x, 1.35, z), (x, .62, z), .36, .29, d).limb((x, .62, z), (x, .18, z + .02), .28, .30, d).ball((x, .1, z + .04), (.33, .13, .35), d); [legs[n].ball((x + i*.15, .09, z + .32), .075, 0xF3E6D8, .03) for i in (-1, 0, 1)]
    head = Clay(.22).ball((0, 2.28, 1.22), (.62, .62, .56), g).ball((0, 2.55, 1.12), (.46, .34, .42), g).ball((0, 1.98, 1.5), (.42, .34, .36), g)
    head.both(lambda s: head.ball((s*.4, 2.02, 1.42), .2, pk, .3)); head.both(lambda s: head.limb((s*.3, 1.86, 1.62), (s*.36, 1.62, 2.02), .085, .04, 0xFFF6E0, .03))
    trunk = Clay(.12); pts = [V(0, 2.05, 1.68), V(0, 1.72, 2.02), V(0, 1.3, 2.14), V(0, .92, 2.12), V(0, .68, 2.3)]; rr = [.27, .22, .175, .145, .13]; [trunk.limb(pts[i], pts[i+1], rr[i], rr[i+1], g) for i in range(4)]
    ear = lambda s: Clay(.12).ball((s*.98, 2.3, .98), (.56, .62, .1), g).ball((s*.98, 2.02, 1.0), (.4, .5, .09), g).ball((s*.98, 2.2, 1.08), (.4, .5, .07), pk)
    tail = Clay(.05).limb((0, 1.85, -1.42), (0, 1.1, -1.68), .06, .04, d).ball((0, 1.02, -1.7), (.08, .15, .08), 0x4A5270); wh = Clay(.2); wh.items = body.items + head.items + sum((l.items for l in legs.values()), [])
    sk = lambda Q: .012 * wave(Q, V(5, 13, 3)) * wave(Q, V(3, 4, 11), 1); tr = lambda Q: .012 * np.sin(Q[..., 1] * 32)
    add("ele_body", mesh(body, 620, bump=sk, whole=wh)); [add("ele_" + n, mesh(l, 210, whole=wh)) for n, l in legs.items()]; add("ele_head", eyes(mesh(head, 760, 96, bump=sk, whole=wh), .38, 2.38, 1.60, .135)); add("ele_trunk", mesh(trunk, 300, bump=tr)); add("ele_earl", mesh(ear(-1), 200, 56)); add("ele_earr", mesh(ear(1), 200, 56)); add("ele_tail", mesh(tail, 80, 50))


def giraffe():
    y, b, cr = 0xF6BE55, 0xA8592A, 0xFFE7B5
    cell = rng.uniform((-.9, .6, -1.6), (.9, 4.7, 1.9), (900, 3)); keep = []
    for q in cell:
        if all(np.linalg.norm(q - o) > .40 for o in keep): keep.append(q)
    cell = np.array(keep)
    def spots(v, c):
        D = np.linalg.norm(v[:, None] - cell[None], axis=2); D.sort(1); own = 1 - np.abs(c - rgb(y)).sum(1) / 90; return np.minimum.reduce([(D[:, 1] - D[:, 0]) - .075, own * .1, (v[:, 1] - 1.0) * .3])
    spots = (spots, b)
    body = Clay(.28).ball((0, 1.95, -.2), (.52, .52, .92), y).ball((0, 2.12, .45), (.44, .5, .45), y).ball((0, 1.85, -.75), (.46, .48, .42), y)
    legs = {}
    for n, x, z in (("fl", -.27, .48), ("fr", .27, .48), ("bl", -.27, -.78), ("br", .27, -.78)): legs[n] = Clay(.1).limb((x, 1.8, z), (x, .95, z), .19, .115, y).limb((x, .95, z), (x, .22, z), .12, .09, cr).limb((x, .2, z), (x, .06, z + .03), .1, .13, 0x5A3020)
    neck = Clay(.2).limb((0, 2.15, .55), (0, 3.95, 1.05), .34, .19, y); mane = [neck.ball((0, 2.65 + i*.2, .42 + i*.056), (.055, .16, .12), b, .04) for i in range(8)]
    head = Clay(.14).ball((0, 4.12, 1.18), (.27, .28, .32), y).limb((0, 4.08, 1.3), (0, 3.92, 1.66), .22, .19, cr).ball((0, 3.92, 1.76), (.19, .15, .13), 0xE8A070); head.both(lambda s: head.limb((s*.12, 4.3, 1.1), (s*.15, 4.62, 1.02), .045, .04, y, .04).ball((s*.15, 4.66, 1.02), .075, 0x5A3020, .03).ball((s*.4, 4.24, 1.02), (.2, .08, .06), y, .06).ball((s*.08, 3.98, 1.87), .03, 0x5A3020, .01))
    tail = Clay(.05).limb((0, 2.1, -1.1), (0, 1.35, -1.28), .05, .035, y).ball((0, 1.22, -1.3), (.08, .18, .08), 0x5A3020); wh = Clay(.2); wh.items = body.items + neck.items + sum((l.items for l in legs.values()), [])
    add("gir_body", mesh(body, 900, 80, whole=wh, mark=spots)); [add("gir_" + n, mesh(l, 130, whole=wh, mark=spots)) for n, l in legs.items()]; add("gir_neck", mesh(neck, 620, 96, whole=wh, mark=spots)); add("gir_head", eyes(mesh(head, 700, 96), .2, 4.2, 1.32, .105)); add("gir_tail", mesh(tail, 80, 50))


def zebra():
    w, k = 0xFFFAF0, 0x2B2130
    def st(f): return lambda v, c: np.minimum(np.sin(f(v) + .5 * np.sin(v[:, 1] * 5 + v[:, 2] * 3)) - .12, (1 - np.abs(c - rgb(w)).sum(1) / 60)), k
    body = Clay(.24).ball((0, 1.18, -.1), (.42, .43, .78), w).ball((0, 1.22, .42), (.36, .4, .36), w).ball((0, 1.2, -.58), (.41, .42, .38), w); legs = {}
    for n, x, z in (("fl", -.22, .46), ("fr", .22, .46), ("bl", -.23, -.62), ("br", .23, -.62)): legs[n] = Clay(.09).limb((x, 1.05, z), (x, .55, z), .16, .1, w).limb((x, .55, z), (x, .16, z), .1, .08, w).limb((x, .14, z), (x, .05, z + .03), .09, .115, k)
    head = Clay(.16).limb((0, 1.35, .55), (0, 1.86, .92), .27, .2, w).ball((0, 1.98, 1.0), (.24, .25, .28), w).limb((0, 1.94, 1.1), (0, 1.78, 1.42), .19, .155, w).ball((0, 1.76, 1.47), (.165, .14, .13), k); [head.ball((0, 1.55 + i*.125, .46 + i*.085), (.06, .16, .1), k if i % 2 else w, .03) for i in range(6)]
    tail = Clay(.04).limb((0, 1.35, -.9), (0, .85, -1.06), .045, .035, w).ball((0, .74, -1.07), (.07, .17, .07), k); wh = Clay(.2); wh.items = body.items + sum((l.items for l in legs.values()), [])
    add("zeb_body", mesh(body, 640, 90, whole=wh, mark=st(lambda v: v[:, 2] * 15))); [add("zeb_" + n, mesh(l, 120, whole=wh, mark=st(lambda v: v[:, 1] * 22))) for n, l in legs.items()]; add("zeb_head", join(eyes(mesh(head, 760, 96, whole=wh, mark=st(lambda v: (v[:, 1] * .8 + v[:, 2]) * 15)), .185, 2.05, 1.15, .095), *[blob((q*.17, 2.27, .9 + d), (.08 - d, .19 - d * 1.5, .05), c, 7, 4) for q in (-1, 1) for d, c in ((0, w), (.025, 0x8A6A70))])); add("zeb_tail", mesh(tail, 70, 46))


def rhino():
    g, d, l = 0x8D8794, 0x716B7C, 0xA59FAE
    body = Clay(.3).ball((0, 1.35, -.1), (.84, .8, 1.25), g).ball((0, 1.62, .62), (.7, .66, .56), g).ball((0, 1.35, -.95), (.76, .74, .5), g).ball((0, 1.0, -.1), (.7, .55, 1), l); legs = {}
    for n, x, z in (("fl", -.46, .66), ("fr", .46, .66), ("bl", -.44, -.86), ("br", .44, -.86)): legs[n] = Clay(.14).limb((x, 1.05, z), (x, .3, z), .34, .27, d).ball((x, .12, z + .04), (.31, .15, .33), d); [legs[n].ball((x + i*.15, .1, z + .3), .07, 0xE9DCCB, .03) for i in (-1, 0, 1)]
    head = Clay(.2).ball((0, 1.55, 1.3), (.5, .5, .55), g).limb((0, 1.4, 1.5), (0, 1.12, 2.05), .43, .36, g).ball((0, 1.08, 2.2), (.36, .28, .22), l).limb((0, 1.42, 2.1), (0, 2.12, 2.42), .19, .03, 0xFFF1D6, .06).limb((0, 1.68, 1.72), (0, 2.02, 1.82), .13, .03, 0xFFF1D6, .06)
    head.both(lambda s: head.ball((s*.38, 2.04, 1.08), (.14, .24, .09), g, .06).ball((s*.39, 2.05, 1.14), (.08, .16, .05), 0xE39AA6, .03).ball((s*.14, 1.12, 2.38), .055, 0x3A3040, .02).limb((s*.24, 1.86, 1.62), (s*.42, 1.72, 1.66), .05, .06, d, .03)); tail = Clay(.04).limb((0, 1.55, -1.38), (0, 1.0, -1.55), .06, .04, d).ball((0, .92, -1.56), (.07, .12, .07), 0x3A3040); wh = Clay(.2); wh.items = body.items + head.items + sum((q.items for q in legs.values()), [])
    fold = lambda Q: .02 * np.exp(-((Q[..., 2] - .28) * 9) ** 2) + .02 * np.exp(-((Q[..., 2] + .62) * 9) ** 2)
    add("rhi_body", mesh(body, 900, 90, bump=fold, whole=wh)); [add("rhi_" + n, mesh(q, 200, whole=wh)) for n, q in legs.items()]; add("rhi_head", eyes(mesh(head, 1000, 100, whole=wh), .385, 1.62, 1.62, .115)); add("rhi_tail", mesh(tail, 70, 46))


def bird():
    for n, c in (("bir", 0xFFFFFF),):
        body = Clay(.08).ball((0, 0, 0), (.13, .13, .3), c).ball((0, .07, .25), .11, c).limb((0, .06, .32), (0, .03, .5), .045, .015, 0xF59A22, .02).limb((0, 0, -.22), (0, .02, -.5), .08, .04, 0xE9E3F2); add(n + "_body", mesh(body, 130, 50))
        for s, q in ((-1, "l"), (1, "r")): add(f"{n}_wing{q}", mesh(Clay(.06).ball((s*.38, .02, .02), (.36, .028, .15), c).ball((s*.68, .02, -.06), (.24, .022, .1), 0x4A4458), 70, 60))


def camel():
    y, d, l = 0xDDA35E, 0xB97C40, 0xF3CF98
    body = Clay(.3).ball((0, 1.75, -.15), (.5, .52, 1.0), y).ball((0, 2.3, -.2), (.34, .5, .42), d).ball((0, 1.8, .55), (.42, .48, .42), y).ball((0, 1.7, -.85), (.44, .46, .4), y); legs = {}
    for n, x, z in (("fl", -.27, .52), ("fr", .27, .52), ("bl", -.27, -.82), ("br", .27, -.82)): legs[n] = Clay(.1).limb((x, 1.65, z), (x, .85, z), .2, .12, y).limb((x, .85, z), (x, .2, z), .13, .09, l).limb((x, .16, z), (x, .07, z + .05), .1, .17, d)
    neck = Clay(.18).limb((0, 1.95, .6), (0, 1.75, 1.15), .3, .24, y).limb((0, 1.75, 1.15), (0, 2.85, 1.55), .24, .17, y); head = Clay(.14).ball((0, 2.98, 1.68), (.24, .24, .28), y).limb((0, 2.94, 1.8), (0, 2.8, 2.15), .19, .16, l).ball((0, 2.78, 2.22), (.18, .14, .13), l)
    head.both(lambda s: head.ball((s*.2, 3.2, 1.55), (.07, .13, .06), y, .05).ball((s*.07, 2.85, 2.33), .03, 0x5A3020, .01)); tail = Clay(.05).limb((0, 1.9, -1.15), (0, 1.15, -1.35), .05, .035, y).ball((0, 1.05, -1.37), (.08, .16, .08), d); wh = Clay(.2); wh.items = body.items + neck.items + sum((q.items for q in legs.values()), [])
    cloth = Clay(.1).ball((0, 1.95, -.2), (.56, .5, .55), 0xD8303A); fringe = lambda P, C, n: np.where((np.sin(P[:, 1:2] * 24) > .2), rgb(0xFFC421), C)
    add("cam_body", join(mesh(body, 620, whole=wh), mesh(cloth, 260, paint=fringe, surf=CLOTH))); [add("cam_" + n, mesh(q, 170, whole=wh)) for n, q in legs.items()]; add("cam_neck", mesh(neck, 300, 80, whole=wh)); add("cam_head", eyes(mesh(head, 460, 90), .19, 3.04, 1.8, .095)); add("cam_tail", mesh(tail, 70, 46))


def ape(pre, f, skin, belly, big):
    """A monkey, or a gorilla when big is above zero."""
    b = big; body = Clay(.2).ball((0, .95, 0), (.40 + .28*b, .48 + .1*b, .36 + .16*b), f).ball((0, .62, 0), (.38 + .12*b, .32, .36 + .1*b), f).ball((0, .85, .16 + .12*b), (.29 + .15*b, .38, .26), belly)
    head = Clay(.16).ball((0, 1.62 + .06*b, .04 + .1*b), (.40, .38 + .06*b, .38), f).ball((0, 1.56, .24 + .12*b), (.31, .27, .22), skin).ball((0, 1.47, .38 + .14*b), (.2, .14, .14), skin); head.both(lambda s: head.ball((s*.42, 1.64, .02), (.09, .15 - .05*b, .13 - .04*b), skin, .05).ball((s*.05, 1.51, .52 + .14*b), .022, 0x4A2A1E, .01)); head.limb((-.08, 1.41, .49 + .14*b), (.08, 1.41, .49 + .14*b), .016, .016, 0x7A3A2E, .01)
    wh = Clay(.2); wh.items = body.items + head.items; add(pre + "_body", mesh(body, 420, whole=wh)); add(pre + "_head", eyes(mesh(head, 620, 90, whole=wh), .14, 1.68, .37 + .13*b, .095, .25))
    for s, n in ((-1, "l"), (1, "r")):
        x = s * (.38 + .27*b); add(f"{pre}_arm{n}", mesh(Clay(.08).limb((x, 1.2, 0), (x + s*.1, .8, .05), .13 + .08*b, .11 + .06*b, f).limb((x + s*.1, .8, .05), (x + s*.08, .42, .12), .1 + .06*b, .09 + .06*b, f).ball((x + s*.08, .34, .14), .11 + .04*b, skin), 190, 60))
        x = s * .2; add(f"{pre}_{'b' + n}", mesh(Clay(.08).limb((x, .55, 0), (x + s*.04, .15, .05), .15 + .05*b, .11 + .04*b, f).ball((x + s*.04, .08, .14), (.12, .08, .19), skin), 150, 56))
    if not b: pts = [(0, .6, -.3), (0, .5, -.62), (0, .72, -.88), (0, 1.1, -.92), (0, 1.32, -.76)]; t = Clay(.05); [t.limb(pts[i], pts[i+1], .07, .065, f) for i in range(4)]; add(pre + "_tail", mesh(t, 130, 60))


def seaside():
    p, d = 0xFF8FA8, 0xE85C84; body = Clay(.12).ball((0, 1.32, 0), (.3, .29, .46), p).ball((0, 1.36, -.42), (.18, .14, .26), d); wing = lambda P, C, n: np.where(((np.abs(P[:, 0:1]) > .22) & (P[:, 1:2] > 1.25)), rgb(0xF56A8C), C); add("fla_body", mesh(body, 260, paint=wing))
    for n, x in (("bl", -.1), ("br", .1)): add("fla_" + n, mesh(Clay(.03).limb((x, 1.15, 0), (x, .62, -.05), .04, .03, d).ball((x, .6, -.05), .045, d).limb((x, .6, -.05), (x, .06, 0), .03, .028, d).ball((x, .04, .07), (.08, .03, .12), d), 90, 60))
    pts = [V(0, 1.42, .36), V(0, 1.62, .62), V(0, 1.95, .6), V(0, 2.22, .46), V(0, 2.45, .5)]; neck = Clay(.06); [neck.limb(pts[i], pts[i+1], .095 - i*.012, .085 - i*.012, p) for i in range(4)]; neck.ball((0, 2.5, .56), (.12, .12, .15), p).limb((0, 2.48, .66), (0, 2.36, .84), .06, .045, 0xFFE8D8, .02).limb((0, 2.36, .84), (0, 2.27, .85), .045, .02, 0x33262A, .02); add("fla_neck", eyes(mesh(neck, 420, 90), .095, 2.53, .6, .045))
    b, w = 0x4E8FC7, 0xEAF6FF; body = Clay(.2).ball((0, 0, .1), (.36, .38, 1.0), b).ball((0, -.12, .25), (.28, .27, .8), w).ball((0, .06, .95), (.27, .27, .32), b).limb((0, -.03, 1.15), (0, -.05, 1.5), .13, .08, b, .1).limb((0, .3, -.05), (0, .68, -.35), .13, .03, b, .1); body.both(lambda s: body.limb((s*.28, -.12, .35), (s*.68, -.32, .02), .11, .03, b, .08)); add("dol_body", eyes(mesh(body, 620, 80), .22, .08, 1.08, .065)); tail = Clay(.1).limb((0, 0, -.7), (0, .03, -1.45), .23, .08, b); tail.both(lambda s: tail.limb((0, .03, -1.4), (s*.45, .05, -1.72), .09, .04, b, .08)); add("dol_tail", mesh(tail, 220, 60))


def palms():
    for v in range(2):
        lean = (1.2, -.7)[v]; H = (5.2, 4.2)[v]; pts = [V(lean * (k/6)**2, H * k/6 - .2, 0) for k in range(7)]; t = Clay(.05); [t.limb(pts[i], pts[i+1], .27 - i*.022, .235 - i*.022, 0xB98B5C) for i in range(6)]; rings = lambda P, C, n: C * (1 - .25 * (np.sin(P[:, 1:2] * 15) > .55)); top = pts[-1]; m = [mesh(t, 260, 90, bump=lambda Q: .018 * np.sin(Q[..., 1] * 15), paint=rings, surf=ROCK, whole=t)]
        for i in range(3): a = i * 2.1 + .5; m.append(blob(top + V(np.cos(a)*.24, -.22, np.sin(a)*.24), .19, 0x7A4A26, 7, 5))
        vv, n, c, u, aa, tt = [], [], [], [], [], []
        for i in range(10):
            az = i * 2*np.pi/10 + .2*v; droop = (.55, .95)[i % 2]; L = (2.9, 2.5)[i % 2]; f = V(np.sin(az), 0, np.cos(az)); r = V(f[2], 0, -f[0]); g = rgb((0x58B04A, 0x3F9A44)[i % 2]); b0 = len(vv)
            for k in range(7):
                q = k / 6; mid = top + f * L * q * (1 - .16*q) + V(0, .55*np.sin(q*2.2) - droop*2.0*q*q, 0); w = .5 * np.sin(np.pi * min(1, q*.9 + .12)) + .02; col = np.clip(g * (.75 + .45*q) + rgb(0xFFE36A) * .12 * q, 0, 255); sw = LEAF*32 + int(4 + 24*q)
                for side in (-1, 0, 1): vv.append(mid + r*side*w + V(0, -.32*w*abs(side), 0)); n.append((V(0, 1, 0) + r*side*.5) / 1.118); c.append(col * (1.1 if side == 0 else .92)); u.append([side*.5, q*2]); aa.append(sw)
            for k in range(6):
                for side in range(2): a, b_, c_, d = b0 + k*3 + side, b0 + k*3 + 3 + side, b0 + k*3 + 4 + side, b0 + k*3 + 1 + side; tt += [[a, b_, c_], [a, c_, b_], [a, c_, d], [a, d, c_]]
        m.append(dict(v=np.array(vv), n=np.array(n), c=np.clip(np.array(c), 0, 255), u=np.array(u), a=np.array(aa), t=np.array(tt))); add(f"palm{v}", join(*m))
def isle(P, C, n): k = np.clip((P[:, 1:2] - .12) * 5, 0, 1); g = np.clip((P[:, 1:2] - .75) * 3, 0, 1); return (rgb(0xE8C98A) * (1 - k) + rgb(0xFFEBB8) * k) * (1 - g) + rgb(0x8CC152) * g
def islands():
    c = Clay(1.2).ball((0, -.7, 0), (5.2, 1.7, 4.4), 0xFFEBB8).ball((1.5, -.2, -.6), (2.4, 1.4, 2.0), 0xFFEBB8); add("island", mesh(c, 420, 60, bump=lambda Q: .12 * wave(Q, V(.9, .4, 1.1)), paint=isle, surf=ROCK, uvscale=.3))
    c = Clay(.6).limb((0, -2, 0), (.2, 3.2, .1), 2.0, 1.2, 0xD9A878).limb((1.7, -2, .6), (1.5, 1.5, .4), 1.2, .8, 0xD9A878).ball((.2, 3.5, .1), (1.5, .6, 1.4), 0x7DB648)
    add("seastack", mesh(c, 520, 64, bump=lambda Q: .13 * np.sin(Q[..., 1] * 3.2 + np.sin(Q[..., 0])) + .1 * wave(Q, V(1.6, .7, 2)), paint=lambda P, C, n: np.where(n[:, 1:2] * .6 + (P[:, 1:2] - 3) * .8 > .55, rgb(0x86BE4C), C * (1 - .2 * (np.sin(P[:, 1:2] * 3.2 + np.sin(P[:, 0:1])) > .3))), surf=ROCK, uvscale=.4, ao=.5))
def snowland():
    def snow(at, base): return lambda P, C, n: np.where(n[:, 1:2] > at, rgb(0xFBFDFF) - 16 * (1 - n[:, 1:2]) * V(1.6, 1, .3), rgb(base) * (.72 + .3 * np.clip(P[:, 1:2] / 4, 0, 1)))
    for v in range(2):
        H = (4.6, 3.8)[v]; m = [mesh(Clay(.1).limb((0, -.3, 0), (0, 1.2, 0), .26, .2, 0x8A5E3E), 60, 40, surf=ROCK)]
        for i in range(4):
            y = .8 + i * (H - 1) / 4; r = 1.55 - i * .36; vv, n, c, u, a, t = [], [], [], [], [], []; A = 11; turn = i * .4 + v
            for k, (rr, yy, col) in enumerate(((0, .02, 0x1E5F50), (r, -.14, 0x246B58), (r, -.14, 0x2F8468), (r * .97, .02, 0x3E9C7C), (r * .60, .55, 0x4FAE8C), (r * .56, .60, 0xF4FAFF), (.02, 1.5, 0xFFFFFF))):
                for s in range(A + 1): q = s * 2*np.pi/A + turn; wob = 1 + .14 * ((s % 2) * 2 - 1) * (k in (1, 2, 3)); drip = -.13 * (s % 2) * (k in (1, 2, 3)); vv.append(V(np.sin(q)*rr*wob, y + yy + drip, np.cos(q)*rr*wob)); d = V(np.sin(q), (.55, -.9)[k < 2], np.cos(q)); n.append(d / np.linalg.norm(d)); c.append(rgb(col)); u.append([s * .4, k * .4]); a.append((LEAF if col not in (0xF4FAFF, 0xFFFFFF) else PAINT) * 32)
            for k in range(6):
                for s in range(A): q = k * (A + 1) + s; t += [[q, q + A + 1, q + A + 2], [q, q + A + 2, q + 1]]
            vv, n, t = np.array(vv), np.array(n), np.array(t); g = np.cross(vv[t[:, 1]] - vv[t[:, 0]], vv[t[:, 2]] - vv[t[:, 0]]); mid = vv[t].mean(1) - V(0, y + .45, 0); bad = np.einsum("ij,ij->i", g, mid) < 0; t[bad] = t[bad][:, ::-1]; keep = np.linalg.norm(g, axis=1) > 1e-6; m.append(dict(v=vv, n=n, c=np.array(c), u=np.array(u), a=np.array(a), t=t[keep]))
        add(f"pine{v}", join(*m))
    q = np.random.default_rng(77); c = Clay(.15); [c.ball((q.uniform(-.7, .7), q.uniform(.1, .5), q.uniform(-.5, .5)), q.uniform(.4, .75, 3), 0x8E9CC0) for _ in range(5)]; add("snowrock", mesh(c, 240, 48, bump=lambda Q: .1 * np.abs(wave(Q, V(3.1, 2, 1.4))), paint=snow(.45, 0x8E9CC0), surf=ROCK, uvscale=.6))
    m = MODELS["arch"]; k = np.clip((m["n"][:, 1:2] - .35) * 4, 0, 1); lum = m["c"].mean(1, keepdims=True) / 190; add("icearch", {**m, "c": np.clip(rgb(0xB4E4FF) * (lum * .6 + .5) * (1 - k) + rgb(0xFCFEFF) * k, 0, 255), "a": np.full(len(m["v"]), PAINT * 32), "t": m["t"]})


def lump(a, f): return lambda Q: a * wave(Q, V(f, f*.8, f*.3)) * wave(Q, V(-f*.3, f*.7, f), 1.3)
def trees():
    for v in range(3):
        bark, g = 0x8A5636, (0x6FA83A, 0x86B53C, 0x5E9A40)[v]; q = np.random.default_rng(20 + v); H = (3.5, 4.2, 3.0)[v]; lean = (.35, -.25, .1)[v]; t = Clay(.16).limb((0, -.3, 0), (lean*.5, H*.5, 0), .3, .2, bark); [t.limb((0, .25, 0), (np.cos(a)*.55, -.12, np.sin(a)*.55), .16, .08, bark) for a in (0.4, 2.3, 4.4)]; tops = []
        for i in range((5, 4, 6)[v]): a = i * 2.399 + v; R = (1.75, 1.5, 1.45)[v] * (.55 + .45 * (i % 2)); p = V(lean + np.cos(a)*R, H + q.uniform(-.15, .55), np.sin(a)*R); t.limb((lean*.5, H*.5, 0), p, .15, .06, bark); tops.append(p)
        can = Clay(.35); [can.ball(p + V(0, .18, 0), (q.uniform(1.0, 1.4), q.uniform(.42, .58), q.uniform(1.0, 1.4)), g) for p in tops]; can.ball((lean, H + .62, 0), (1.35, .5, 1.3), g)
        def pc(P, c, n, lo=H): k = np.clip((P[:, 1] - lo + .3) / 1.25, 0, 1)[:, None]; return (c * .62 + rgb(0x1D4A3A) * .12) * (1 - k) + (c * 1.08 + rgb(0xFFE36A) * .15) * k
        can_ = lambda n: mesh(can, n, 64, bump=lump(.11, 4.2), paint=pc, surf=LEAF, ao=.7, wind=lambda P: np.full(len(P), .35), uvscale=.4); add(f"acacia{v}", join(mesh(t, 220, 80, surf=ROCK, whole=t, uvscale=.8), leaves(can_(400), 130, .38, 0xFFE36A, .15)))
        if v < 2: add(f"acaciafar{v}", join(mesh(t, 80, 80, surf=ROCK, whole=t, uvscale=.8), leaves(can_(150), 40, .5, 0xFFE36A, .15)))
    bark = 0xB08068; t = Clay(.35).limb((0, -.3, 0), (0, 1.6, 0), 1.18, 1.0, bark).limb((0, 1.5, 0), (0, 3.1, 0), 1.02, .66, bark); [t.limb((np.cos(a)*.6, .3, np.sin(a)*.6), (np.cos(a)*1.55, -.15, np.sin(a)*1.55), .4, .16, bark) for a in np.arange(6) * 1.05]; can = Clay(.3)
    for i in range(7): a = i * 2.399; R = 1.0 + .75 * (i % 3) / 2; p = V(np.cos(a)*R*1.15, 4.0 + .3*(i % 3), np.sin(a)*R*1.15); t.limb((np.cos(a)*.3, 2.8, np.sin(a)*.3), p, .32, .1, bark); can.ball(p + V(0, .2, 0), (.78, .52, .78), 0x7DB043)
    def pc(P, c, n): k = np.clip((P[:, 1] - 3.6) / 1.5, 0, 1)[:, None]; return c * .6 * (1 - k) + (c * 1.1 + rgb(0xFFE36A) * .12) * k
    add("baobab", join(mesh(t, 460, 80, bump=lambda Q: .035 * np.sin(np.arctan2(Q[..., 0], Q[..., 2]) * 13), surf=ROCK, uvscale=.6), leaves(mesh(can, 420, 64, bump=lump(.08, 5), paint=pc, surf=LEAF, ao=.7, wind=lambda P: np.full(len(P), .3), uvscale=.5), 110, .3, 0xFFE36A, .1)))
    for v, g in enumerate((0x8DB03C, 0xB9A63A)):
        c = Clay(.2); [c.ball((np.cos(i*2.2+v)*.55*(i > 0), .32 + .12*(i % 2), np.sin(i*2.2+v)*.5*(i > 0)), (.52, .44, .5), g) for i in range(5)]
        def pb(P, c, n): k = np.clip(P[:, 1] / .8, 0, 1)[:, None]; return c * .5 * (1 - k) + (c * 1.12 + rgb(0xFFE36A) * .1) * k
        add(f"bush{v}", leaves(mesh(c, 150, 48, bump=lump(.05, 8), paint=pb, surf=LEAF, wind=lambda P: P[:, 1] * .4, uvscale=.7), 70, .26, 0xFFE36A, .3))
    for v in range(3):
        q = np.random.default_rng(40 + v); c = Clay(.08); [c.ball((q.uniform(-.6, .6), q.uniform(.1, .45), q.uniform(-.45, .45)), q.uniform(.38, .68, 3) * V(1.15, .9, 1), 0xB98A6A) for i in range(4 + v)]
        def pr(P, c, n): k = np.clip(n[:, 1:2] * .5 + .5, 0, 1); return c * (.72 + .42 * k) + rgb(0xFFD9A0) * .08 * k
        add(f"rock{v}", mesh(c, 150, 48, bump=lambda Q: .10 * np.abs(wave(Q, V(3.1, 2, 1.4))) + .07 * np.abs(wave(Q, V(-1.5, 3.3, 3), .7)), paint=pr, surf=ROCK, uvscale=.6))

    c = Clay(1.6); r_, d_ = 0xF2A468, 0xD98650
    for q in (-1, 1): c.limb((q*8.2, -11, 0), (q*7.2, -2, .3), 3.0, 2.2, d_).limb((q*7.2, -2, .3), (q*6.9, 5.2, 0), 2.2, 1.7, r_).ball((q*8.6, -7, 1.6), (2.4, 3, 2.2), d_).ball((q*7.6, 3, -.6), (1.7, 1.2, 1.9), r_)
    c.limb((-6.9, 5.2, 0), (-3.2, 9.4, .2), 1.8, 1.6, r_).limb((-3.2, 9.4, .2), (3.4, 9.8, -.2), 1.5, 1.6, r_).limb((3.4, 9.8, -.2), (6.9, 5.2, 0), 1.6, 1.8, r_).ball((-1, 10.6, 0), (2.6, .8, 1.5), 0xE9A468)
    def layers(P, C, n): k = np.clip(np.sin(P[:, 1] * 2.1 + .5 * np.sin(P[:, 0] * .6)) * 2.5, 0, 1)[:, None]; up = np.clip(n[:, 1:2], 0, 1); return C * (1 - .22 * k) + rgb(0xFFD9A0) * .16 * up
    add("arch", mesh(c, 1000, 64, bump=lambda Q: .16 * np.sin(Q[..., 1] * 2.1 + .5 * np.sin(Q[..., 0] * .6)) + .12 * wave(Q, V(1.1, .7, 1.7)), paint=layers, surf=ROCK, uvscale=.25, ao=.22))


def save():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "wb") as f:
        f.write(struct.pack("<ii", 0x314D4742, len(MODELS)))
        for name, m in MODELS.items():
            b = name.encode(); nv, nt = len(m["v"]), len(m["t"]); f.write(struct.pack("<B", len(b)) + b + struct.pack("<ii", nv, nt * 3))
            for i, (k, ty, s) in enumerate((("v", "<f4", 1), ("n", "i1", 127), ("c", "u1", 1), ("u", "<f4", 1), ("a", "u1", 1), ("t", "<u2", 1))): f.write((np.round(m[k] * s) if ty[-2] in "iu" else m[k]).astype(ty).tobytes())
    print(sum(len(m["t"]) for m in MODELS.values()), "triangles,", os.path.getsize(OUT) // 1024, "KB")


if __name__ == "__main__": elephant(); giraffe(); zebra(); rhino(); bird(); trees(); camel(); ape('mon', 0x9A5A30, 0xF6CDA0, 0xF0C493, 0); ape('gor', 0x3E4356, 0x7C7F92, 0x565C74, 1); seaside(); palms(); islands(); snowland(); save()
