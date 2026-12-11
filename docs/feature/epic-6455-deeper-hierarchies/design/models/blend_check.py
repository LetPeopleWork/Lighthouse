"""Port of ComonotonicCompletionDistribution.Min, CompletionHistogram, JointCompletionDistribution and EveryRunOf (bit-faithful: IEEE doubles,
same order of operations), to check the claimed law 'blend level by level == blend directly'."""
import math, random
def cum(b, days):
    t = float(sum(v for _, v in b)); out = []; c = 0; n = 0
    for d in days:
        while n < len(b) and b[n][0] <= d:
            c += b[n][1]; n += 1
        out.append(c / t)
    return out
def dist(days, ex, T):
    tr = [math.floor(x) for x in ex]; res = T - sum(tr)
    for i in sorted(range(len(days)), key=lambda i: (-(ex[i] - tr[i]), days[i]))[:max(res, 0)]:
        tr[i] += 1
    return {days[i]: tr[i] for i in range(len(days)) if tr[i] > 0}
def prep(hs):
    return [b for b in (sorted(h.items()) for h in hs) if sum(v for _, v in b) > 0]
def Min(hs):
    cs = prep(hs)
    if not cs: return {}
    if len(cs) == 1: return dict(cs[0])
    T = max(sum(v for _, v in b) for b in cs); days = sorted({d for b in cs for d, _ in b})
    cp = [cum(b, days) for b in cs]; ex = []; p = 0.0
    for i in range(len(days)):
        m = min(c[i] for c in cp); ex.append((m - p) * T); p = m
    return dist(days, ex, T)
def Joint(hs):
    cs = prep(hs)
    if not cs: return {}
    T = max(sum(v for _, v in b) for b in cs); days = sorted({d for b in cs for d, _ in b})
    cp = [cum(b, days) for b in cs]; ex = []; p = 0.0
    for i in range(len(days)):
        j = 1.0
        for x in sorted(c[i] for c in cp): j *= x
        ex.append(max(0, (j - p) * T)); p = j
    return dist(days, ex, T)
def pct(h, q):
    T = sum(h.values()); n = math.ceil(T / 100 * q); c = 0
    for d, v in sorted(h.items()):
        c += v
        if c >= n: return d
def gen(r, T, span):
    h = {}
    lo = r.randint(0, 40); sp = r.randint(1, span)
    for _ in range(T):
        d = lo + r.randint(0, sp); h[d] = h.get(d, 0) + 1
    return h
r = random.Random(20261211)
for T in (10000, 500):
    diff = pdiff = 0; worst = 0; N = 400
    for _ in range(N):
        a, b, c, d = (gen(r, T, 60) for _ in range(4))
        direct = Min([a, b, c, d]); lvl = Min([Min([a, b]), Min([c, d])])
        if {k: v for k, v in direct.items() if v} != {k: v for k, v in lvl.items() if v}:
            diff += 1
            worst = max(worst, max(abs(direct.get(k, 0) - lvl.get(k, 0)) for k in set(direct) | set(lvl)))
        if any(pct(direct, q) != pct(lvl, q) for q in (50, 70, 85, 95)): pdiff += 1
    print(f"T={T}: same-trials histograms differ {diff}/{N}, worst day off by {worst} trials, percentile day differs {pdiff}/{N}")
diff = pdiff = 0
for _ in range(400):
    a, b, c, d = gen(r, 10000, 60), gen(r, 500, 60), gen(r, 1000, 60), gen(r, 333, 60)
    direct = Min([a, b, c, d]); lvl = Min([Min([b, d]), Min([c, a])])
    if direct != lvl: diff += 1
    if any(pct(direct, q) != pct(lvl, q) for q in (50, 70, 85, 95)): pdiff += 1
print(f"mixed trial counts: histograms differ {diff}/400, percentile day differs {pdiff}/400")
# integer-exact Min when every row has the same trial count
def MinInt(hs):
    cs = prep(hs)
    days = sorted({d for b in cs for d, _ in b}); acc = []
    for b in cs:
        c = 0; n = 0; o = []
        for d in days:
            while n < len(b) and b[n][0] <= d: c += b[n][1]; n += 1
            o.append(c)
        acc.append(o)
    m = [min(x) for x in zip(*acc)]; p = 0; out = {}
    for d, v in zip(days, m):
        if v - p: out[d] = v - p
        p = v
    return out
bad = old = 0
for _ in range(400):
    a, b, c, d = (gen(r, 10000, 60) for _ in range(4))
    if MinInt([a, b, c, d]) != MinInt([MinInt([a, b]), MinInt([c, d])]): bad += 1
    if MinInt([a, b, c, d]) != Min([a, b, c, d]): old += 1
print(f"integer Min: level-by-level differs {bad}/400; integer Min differs from today's Min {old}/400")
# combining Teams too early
late = 0
for _ in range(200):
    t1a, t1b, t2 = (gen(r, 10000, 60) for _ in range(3))
    right = Joint([Min([t1a, t1b]), t2]); early = Joint([Joint([t1a, t2]), Joint([t1b, t2])])
    if pct(early, 85) > pct(right, 85): late += 1
    assert pct(early, 85) >= pct(right, 85)
print(f"combining Teams before passing up: 85% day later in {late}/200, earlier in 0")
