"""The balance of the monsters of Taoist (6.6.0): the general formula from the measure (docs/Taoist/10-Balance.md).

Every monster keeps its own stats (those of the base game); its max HP and its attack are multiplied, after its growths,
by a formula of its kind (Common, Elite, BOSS, Tortoise: its type in the game, the calKind column of the measure):
    multiplier = A x Q ^ (grade - 1) x D[difficulty]          (Helper/HpCalibration.Formula)
in 3161035078/ModProject/ModConf/monst_stronger_configs.json: HpFormula, AtkFormula, GuardianHp (the max HP of
a sect guardian, the same formula). The standard attacker (three bare NPCs of the realm at p40, their average:
TV_Balance.cs) should need:
- a common monster: 5 / 10 / 20 / 32 / 45 hits at the realm 1 by difficulty 1-5 (BalanceTargets, S&M Level 2), each
  realm after it 20 % to 40 % more (GROW_MIN, GROW_MAX); an elite x4, a boss x15, a sect guardian x30 (BalanceRatio);
- the tortoise (realm 3, the Spiritlock Circles): the hits of the monsters on it 500 / 300 / 200 / 120 / 60;
- the other way, a common monster brings the standard down in 30 / 25 / 20 / 10 / 5 hits at the realm 1, an elite in
  half of them, a boss in a fifth (BalanceTargetsOut), each realm after it 10 % to 20 % more (GROW_OUT_MIN, GROW_OUT_MAX);
each within +- TOLERANCE.
How (the base cell, difficulty 2, measured once: TW-202):
- each measured monster gives the multiplier it should have: HP: the hits it should take (as measured within its band,
  else the nearest end) x the damage of the standard on it / (its own HP x its growth); attack: the multiplier it had x
  its hits on the standard / the hits it should need; the guardian: its hits x the damage on it
- A and Q: the least squares of log(multiplier) over the grades (one realm alone is noisy: the formula is smooth)
- D: 1 at the difficulty 2; the others target(d) / target(2) / K (HP; K: the growth / damage of the monsters at d over
  d 2) and K x target(2) / target(d) (attack; K: their hits on the standard at d over d 2), from the newest run of the
  five difficulties (--ref=<run>); the tortoise and the guardian: the target ratio
Usage: python scripts/game/calibrate-balance.py [run folder] [--dry] [--full: no damping] [--ref=<run>]
       python scripts/game/calibrate-balance.py [run folder] --difficulties   (D from a run of the five difficulties)
       python scripts/game/calibrate-balance.py [run folder] --check   (each monster against its band, nothing written)
       python scripts/game/calibrate-balance.py [run folder] --optimize   (A, Q, D that put the most monsters of a run
         of the five difficulties in their bands, no new measure: the hits of each at any formula from the one it had)
       ... --optimize --also=<run>[,<run>]   (more runs of the five difficulties pooled: other worlds)
The whole process (base, check, grid): scripts/game/balance.ps1
"""
import csv
import glob
import json
import math
import os
import re
import sys

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CONF = os.path.join(REPO, '3161035078', 'ModProject', 'ModConf', 'monst_stronger_configs.json')
STD_KINDS = ['Common', 'Elite', 'BOSS']
# the rows of the measure that are monsters with a kind (AreaMonster, AreaMonster2..: the commons of the area)
MONSTER_ROWS = re.compile(r'^(RefMonster|Monster|AreaMonster\d*|Elite|AreaElite|Boss|AreaBoss|Tortoise)$')
# a measure of the reference monster (TV_Balance RefOnly: Bambuki with the mean stats of the commons of the realm, the
# only monster fought): the common is the reference; the commons of the area and the wave monster as a common are
# references only (their own stats: up to x6 apart in HP within a realm, no formula puts them all in a band)
REF_ROW = 'RefMonster'
COMMON_ROWS = re.compile(r'^(Monster|AreaMonster\d*)$')
# the formula moves this far towards a new measure (a run of its own world: other NPCs); --full: all the way
DAMPING = 0.75
# the targets are those of the realm 1; each realm after it takes 20 % to 40 % more hits than the one before it
GROW_MIN, GROW_MAX = 1.2, 1.4
# the other way (a monster brings the standard down): 10 % to 20 % more hits a realm (a higher realm is harder to kill;
# slower than the way in: the fights of the higher realms lean a little to the monsters)
GROW_OUT_MIN, GROW_OUT_MAX = 1.1, 1.2
# the error allowed around a target (for now 40 %)
TOLERANCE = 0.4
# the yellow zone: accepted (the trend near the formula), not in the band: 20 % past it at the realm 1, 50 % at the realm 10
NEAR_R1, NEAR_R10 = 0.2, 0.5
BASE_D = 2


def read_csv(path):
    with open(path, encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def num(v):
    try:
        x = float(v)
        return x if math.isfinite(x) else None
    except (TypeError, ValueError):
        return None


def gmean(v):
    v = [x for x in v if x and x > 0]
    return math.exp(sum(math.log(x) for x in v) / len(v)) if v else None


def find_run(arg):
    if arg:
        return arg
    for r in sorted(glob.glob(os.path.join(REPO, 'logs', 'autotest', '*')), reverse=True):
        if glob.glob(os.path.join(r, 'balance-units-TW-?02.csv')):
            return r
    sys.exit('no run with balance-units-TW-d02 files (scripts/game/balance.ps1 -Step base)')


def find_ref():
    """The newest run with the five TW-d02 scenarios and the hpGrowth column (the factors of the difficulties)"""
    for r in sorted(glob.glob(os.path.join(REPO, 'logs', 'autotest', '*')), reverse=True):
        files = glob.glob(os.path.join(r, 'balance-units-TW-?02.csv'))
        if len(files) >= 5:
            rows = read_csv(files[0])
            if rows and 'hpGrowth' in rows[0]:
                return r
    return None


def cal_kind(u):
    """The kind of a measured unit: its calKind column (its type in the game), else its row"""
    if u is None:
        return None
    if u['kind'] == 'SectGuardian':
        return 'Guardian'
    if not MONSTER_ROWS.match(u['kind']):
        return None
    kind = u.get('calKind')
    if u.get('_ref') and COMMON_ROWS.match(u['kind']) and (kind or 'Common') == 'Common':
        return None
    if kind:
        return kind
    k = u['kind']
    return 'Tortoise' if k == 'Tortoise' else 'Elite' if 'Elite' in k else 'BOSS' if 'Boss' in k else 'Common'


def units_of(run, d):
    """(units by (realm, row), matrix rows) of the TW-d02 scenario of a run, or (None, None)"""
    path = os.path.join(run, f'balance-units-TW-{d}02.csv') if run else ''
    if not run or not os.path.exists(path):
        return None, None
    rows = read_csv(path)
    ref = any(u['kind'] == REF_ROW for u in rows)
    for u in rows:
        u['_ref'] = ref
    return {(u['realm'], u['kind']): u for u in rows}, read_csv(path.replace('balance-units-', 'balance-matrix-'))


def tortoise_by(units):
    """The monsters whose hits on the tortoise are its measure: the reference, else the wave and the first area monster"""
    return (REF_ROW,) if units and any(u.get('_ref') for u in units.values()) else ('Monster', 'AreaMonster')


def atk_scale(atk, dfn, hits, want):
    """The scale of a monster's attack at which its hits on the standard are want (they are hits now): the damage of the
    game is P x max(A - D, 0.3 A) x 30 / (100 (30 + R)) x M (Tale of Immortal wiki; fits the hits of the measure: the
    slope of the log damage on log max(A - D, 0.3 A), the target fixed, 0.89); P, R, M and the crits stay as the attack
    moves, the damage goes with max(A - D, 0.3 A): the one that is hits / want times it, solved for A"""
    if not atk or atk <= 0 or not hits or not want or want <= 0:
        return None
    dfn = max(0.0, dfn or 0.0)
    f = max(atk - dfn, 0.3 * atk) * hits / want
    m = (f + dfn) / atk if f >= 0.3 * dfn / 0.7 else f / (0.3 * atk)
    return clamp(m, 1 / 4096, 4096)


def npc_def(units, realm):
    """The defense of the standard NPC of a realm (the Cultivator row: the average of the NPCs)"""
    u = units.get((realm, 'Cultivator')) if units else None
    return num(u.get('def')) if u else None


def target(conf, kind, d):
    t = conf.get('BalanceTargets', {})
    if kind in t:
        return t[kind][min(d, len(t[kind])) - 1]
    return t['Common'][min(d, len(t['Common'])) - 1] * conf.get('BalanceRatio', {}).get(kind, 1)


def target_out(conf, kind, d):
    t = (conf.get('BalanceTargetsOut') or {}).get(kind)
    return t[min(d, len(t)) - 1] if t else None


def band_out(conf, kind, d, g):
    """The hits a monster of grade g may need to bring the standard down at difficulty d (the realm 1 target, then 10 %
    to 20 % a realm); None: not judged that way"""
    t = target_out(conf, kind, d)
    if not t:
        return None
    return t * GROW_OUT_MIN ** (g - 1), t * GROW_OUT_MAX ** (g - 1)


def band(conf, kind, d, g):
    """The hits a monster of grade g may take at difficulty d (the realm 1 target, then 20 % to 40 % a realm)"""
    t = target(conf, kind, d)
    if kind == 'Tortoise':
        return t, t
    return t * GROW_MIN ** (g - 1), t * GROW_MAX ** (g - 1)


def near_zone(g):
    """The yellow zone past either end of a band: NEAR_R1 at the realm 1 up to NEAR_R10 at the realm 10 (the viewer: balNear)"""
    return NEAR_R1 + (NEAR_R10 - NEAR_R1) * (max(1, min(10, g)) - 1) / 9


def clamp(v, lo, hi):
    return min(hi, max(lo, v))


# ---------------------------------------------------------------------------------------------- the estimates by grade

def estimates(run, conf, d):
    """{('hp', kind, grade) / ('atk', kind, grade) / ('guard', grade): [the multiplier each measured monster should have]}"""
    units, matrix = units_of(run, d)
    out = {}
    if units is None:
        return out
    hits = {(m['attacker'], m['realm'], m['target']): m for m in matrix}
    for (realm, row), u in units.items():
        kind = cal_kind(u)
        if kind is None:
            continue
        g = int(u.get('grade') or realm)
        hp, base, gr = num(u.get('hp')), num(u.get('hpBase')), num(u.get('hpGrowth'))
        if kind == 'Tortoise':
            # the monsters on it: the multiplier it had x the hits it should take / those measured
            hs = [num((hits.get((a, realm, row)) or {}).get('hitsToKill')) for a in tortoise_by(units)]
            h = gmean(hs)
            if h and hp and base and gr:
                out.setdefault(('hp', kind, g), []).append(hp / (base * gr) * target(conf, kind, d) / h)
            continue
        m = hits.get(('Cultivator', realm, row))
        dmg, h = (num(m.get('damage')), num(m.get('hitsToKill'))) if m else (None, None)
        if dmg and dmg > 0:
            lo, hi = band(conf, kind, d, g)
            want = clamp(h or lo, lo * (1 - TOLERANCE / 2), hi * (1 + TOLERANCE / 2))
            if kind == 'Guardian':
                out.setdefault(('guard', g), []).append(want * dmg)
            elif base and gr:
                out.setdefault(('hp', kind, g), []).append(want * dmg / (base * gr))
        bo = band_out(conf, kind, d, g)
        o = hits.get((row, realm, 'Cultivator'))
        ho = num(o.get('hitsToKill')) if o else None
        if bo and ho and ho > 0:
            am = num(u.get('atkMult')) or 1.0
            want = clamp(ho, bo[0] * (1 - TOLERANCE / 2), bo[1] * (1 + TOLERANCE / 2))
            # the damage formula of the game (atk_scale): the scale of its attack that gives the hits wanted
            s = atk_scale(num(u.get('atk')), npc_def(units, realm), ho, want)
            out.setdefault(('atk', kind, g), []).append(am * (s if s else ho / want))
    return out


def fit(points):
    """A, Q of log(v) = log(A) + (g - 1) log(Q), least squares over the grades (one grade: Q = 1)"""
    pts = [(g, math.log(v)) for g, v in points if v and v > 0]
    if not pts:
        return None
    if len({g for g, _ in pts}) < 2:
        return math.exp(sum(y for _, y in pts) / len(pts)), 1.0
    n = len(pts)
    mx = sum(g - 1 for g, _ in pts) / n
    my = sum(y for _, y in pts) / n
    sxx = sum((g - 1 - mx) ** 2 for g, _ in pts)
    b = sum((g - 1 - mx) * (y - my) for g, y in pts) / sxx
    a = my - b * mx
    return math.exp(a), math.exp(b)


# ------------------------------------------------------------------------------------------------- the difficulties

def k_hp(ref, kind):
    """{d: K}: the growth / damage of the monsters of the kind at d over d 2 (the geometric mean over the grades)"""
    u0, m0 = units_of(ref, BASE_D)
    if u0 is None:
        return {}
    dmg0 = {(m['realm'], m['target']): num(m.get('damage')) for m in m0 if m['attacker'] == 'Cultivator'}
    out = {}
    for d in range(1, 6):
        ud, md = units_of(ref, d)
        if ud is None:
            continue
        dmgd = {(m['realm'], m['target']): num(m.get('damage')) for m in md if m['attacker'] == 'Cultivator'}
        v = []
        for key, u in ud.items():
            b = u0.get(key)
            if cal_kind(u) != kind or b is None or cal_kind(b) != kind:
                continue
            gd, g0, xd, x0 = num(u.get('hpGrowth')), num(b.get('hpGrowth')), dmgd.get(key), dmg0.get(key)
            if gd and g0 and xd and x0:
                v.append((gd / xd) / (g0 / x0))
        if v:
            out[d] = gmean(v)
    return out


def k_atk(ref, kind):
    """{d: K}: the hits of the monsters of the kind on the standard at d over d 2 (their attack multiplier alike)"""
    u0, m0 = units_of(ref, BASE_D)
    if u0 is None:
        return {}
    h0 = {(m['realm'], m['attacker']): num(m.get('hitsToKill')) for m in m0 if m['target'] == 'Cultivator'}
    out = {}
    for d in range(1, 6):
        ud, md = units_of(ref, d)
        if ud is None:
            continue
        hd = {(m['realm'], m['attacker']): num(m.get('hitsToKill')) for m in md if m['target'] == 'Cultivator'}
        v = []
        for key, u in ud.items():
            b = u0.get(key)
            if cal_kind(u) != kind or b is None or cal_kind(b) != kind:
                continue
            x, y = hd.get(key), h0.get(key)
            if x and y:
                v.append(x / y)
        if v:
            out[d] = gmean(v)
    return out


def formula(conf, kind, d_of, est, old, damp):
    """{A, Q, D} of a kind: A, Q fitted on the estimates of the base difficulty, D by d_of(d); damped towards the old one"""
    ab = fit(est)
    if ab is None:
        return old
    a, q = ab
    q = clamp(q, 0.5, 3.0)
    d = [round(d_of(i), 5) for i in range(1, 6)]
    if old and not damp >= 1:
        a = old.get('A', a) * (a / old.get('A', a)) ** damp if old.get('A') else a
        q = old.get('Q', q) * (q / old.get('Q', q)) ** damp if old.get('Q') else q
    return {'A': float(f'{a:.5g}'), 'Q': float(f'{q:.5g}'), 'D': d}


# -------------------------------------------------------------------------------------------------------- the check

def check(run, conf):
    """Each measured monster of the TW-d02 scenarios against its band, both ways; returns the share in the band"""
    total = good = near = 0
    for d in range(1, 6):
        units, matrix = units_of(run, d)
        if units is None:
            continue
        hits = {(m['attacker'], m['realm'], m['target']): m.get('hitsToKill') for m in matrix}
        rows = sorted({row for (_, row) in units if cal_kind(units[(_, row)]) is not None}, key=lambda r: (r.rstrip('0123456789'), r))
        print(f'difficulty {d} (the standard attacker; + in the band, ~ in the yellow zone, ^ above, v below, ! no damage)')
        for way in ('in', 'out'):
            for row in rows:
                cells = []
                for g in range(1, 11):
                    u = units.get((str(g), row))
                    kind = cal_kind(u)
                    if way == 'in' and row == 'Tortoise':
                        hs = [num(hits.get((a, str(g), row))) for a in tortoise_by(units)]
                        h = gmean(hs) if any(hs) else None
                        lo = hi = target(conf, 'Tortoise', d)
                        if u is None or h is None:
                            cells.append(f'{"":>8}')
                            continue
                    elif way == 'in':
                        raw = hits.get(('Cultivator', str(g), row))
                        if u is None or raw is None:
                            cells.append(f'{"":>8}')
                            continue
                        h = num(raw)
                        lo, hi = band(conf, kind, d, g)
                    else:
                        bo = band_out(conf, kind, d, g) if kind else None
                        raw = hits.get((row, str(g), 'Cultivator'))
                        if u is None or not bo or raw is None:
                            cells.append(f'{"":>8}')
                            continue
                        h, (lo, hi) = num(raw), bo
                    lo, hi = lo * (1 - TOLERANCE), hi * (1 + TOLERANCE)
                    # a measure of the reference: it alone is counted (the others marked, references)
                    judged = not (u and u.get('_ref')) or row == REF_ROW
                    total += judged
                    if not h:
                        cells.append(f'{"!":>8}')
                        continue
                    ok = lo <= h <= hi
                    nz = near_zone(g)
                    nr = not ok and lo * (1 - nz) <= h <= hi * (1 + nz)
                    good += ok and judged
                    near += nr and judged
                    cells.append(f'{h:7.0f}{"+" if ok else "~" if nr else ("^" if h > hi else "v")}')
                if any(c.strip() for c in cells):
                    ref_note = ' (reference)' if units and any(x.get('_ref') for x in units.values()) and row != REF_ROW else ''
                    print(f'  {(row if way == "in" else row + ">NPC"):16} ' + ' '.join(cells) + ref_note)
    share = good / total if total else 0
    print(f'in the band: {good} / {total} ({share:.0%}); with the yellow zone: {good + near} / {total} ({(good + near) / total if total else 0:.0%})')
    return share


# ------------------------------------------------------------------------------- the difficulties from a check run

def value(f, d, g):
    """A x Q ^ (grade - 1) x D[d] (Helper/HpCalibration.Value)"""
    if not f:
        return 1.0
    dd = f['D'][min(d, len(f['D'])) - 1] if f.get('D') else 1.0
    return f['A'] * f['Q'] ** (max(1, min(10, g)) - 1) * (dd if dd > 0 else 1.0)


def fit_difficulties(run, conf, damp):
    """D of every formula from a run of the five difficulties (the check), A and Q kept: D[d] x the geometric mean over
    the monsters of the kind at d of (the hits they should take / those measured) (HP, the guardian, the tortoise) or
    (the hits measured / those they should need) (attack); D[2] stays 1 (A carries the base cell)"""
    hp, atk, guard = conf.get('HpFormula') or {}, conf.get('AtkFormula') or {}, conf.get('GuardianHp')
    ratios = {}
    for d in range(1, 6):
        if d == BASE_D:
            continue
        units, matrix = units_of(run, d)
        if units is None:
            continue
        hits = {(m['attacker'], m['realm'], m['target']): num(m.get('hitsToKill')) for m in matrix}
        for (realm, row), u in units.items():
            kind = cal_kind(u)
            if kind is None:
                continue
            g = int(u.get('grade') or realm)
            if kind == 'Tortoise':
                h = gmean([hits.get((a, realm, row)) for a in tortoise_by(units)])
                if h:
                    ratios.setdefault(('hp', kind, d), []).append(target(conf, kind, d) / h)
                continue
            h = hits.get(('Cultivator', realm, row))
            if h and h > 1:
                lo, hi = band(conf, kind, d, g)
                ratios.setdefault(('guard' if kind == 'Guardian' else 'hp', kind, d), []).append(clamp(h, lo, hi) / h)
            bo = band_out(conf, kind, d, g)
            t = math.sqrt(bo[0] * bo[1]) if bo else None
            ho = hits.get((row, realm, 'Cultivator'))
            if t and ho and ho > 0:
                s = atk_scale(num(u.get('atk')), npc_def(units, realm), ho, t)
                ratios.setdefault(('atk', kind, d), []).append(s if s else ho / t)
    # a difficulty measured in part (its scenario broke off: the realm 1 alone) moves nothing: fewer than half the
    # monsters of the kind at its best difficulty
    most = {}
    for (w, kind, d), v in ratios.items():
        most[(w, kind)] = max(most.get((w, kind), 0), len(v))
    for (w, kind, d), v in sorted(ratios.items()):
        if len(v) < most[(w, kind)] / 2:
            print(f'{w:5} {kind:9} d{d}: {len(v)} monsters of {most[(w, kind)]}: measured in part, D kept')
            continue
        f = guard if w == 'guard' else (hp if w == 'hp' else atk).get(kind)
        r = gmean(v)
        if not f or not r:
            continue
        old = f['D'][d - 1]
        f['D'][d - 1] = round(old * r ** damp, 5)
        print(f'{w:5} {kind:9} d{d}: x{r ** damp:.3f} ({len(v)} monsters)  D {old:g} -> {f["D"][d - 1]:g}')
    return hp, atk, guard


def write(text, hp, atk, guard, dry):
    """Prints the formulas and writes them in the config (HpFormula, AtkFormula, GuardianHp)"""
    for name, tab in (('HpFormula', hp), ('AtkFormula', atk)):
        for k, f in tab.items():
            print(f'{name:11} {k:9} A {f["A"]:<10g} Q {f["Q"]:<8g} D {f["D"]}')
    if guard:
        print(f'GuardianHp         A {guard["A"]:<10g} Q {guard["Q"]:<8g} D {guard["D"]}')
    if dry:
        print('--dry: nothing written')
        return

    def one(f):
        return '{ "A": %s, "Q": %s, "D": [%s] }' % (f'{f["A"]:g}', f'{f["Q"]:g}', ', '.join(f'{v:g}' for v in f['D']))

    def block(tab):
        if not tab:
            return '{}'
        nl, t = chr(10), chr(9)
        return '{' + nl + (',' + nl).join(f'{t * 2}"{k}": {one(f)}' for k, f in tab.items()) + nl + t + '}'

    text2 = text
    for name, body in (('HpFormula', block(hp)), ('AtkFormula', block(atk)), ('GuardianHp', one(guard) if guard else 'null')):
        text2, n = re.subn(r'"%s":\s*(\{[^{}]*(\{[^{}]*\}[^{}]*)*\}|null)' % name, f'"{name}": {body}', text2, count=1)
        if n != 1:
            sys.exit(f'{name} not found in {CONF}')
    json.loads(text2)
    open(CONF, 'w', encoding='utf-8', newline=chr(10)).write(text2)
    print(f'written: {CONF} (rebuild Taoist)')


# ------------------------------------------------------------------------------ the best formula from the numbers had

# the weight of a monster in the yellow zone against one in the band (the gate is on the band: the yellow breaks ties)
YELLOW_WEIGHT = 0.25
# the Q tried: from Q_MIN to Q_MAX in Q_STEPS steps (log)
Q_MIN, Q_MAX, Q_STEPS = 0.5, 3.0, 400
# the next measure is another world (other NPCs at p40, other skills cast): the hits of a monster move from run to run
# by about this much (the sd of log, measured on runs of one formula: the way in x1.20, out x1.64). The formula is the
# one with the most monsters expected in their bands under that move (a monster on the edge of its band counts a half),
# not the most in them in this run alone (the edges fitted to the points of one world: the next run fell short)
NOISE = {'in': math.log(1.20), 'out': math.log(1.64)}
# the A x D tried around the monsters of a difficulty (log steps)
C_STEPS = 300


def _phi(x):
    """The normal CDF (numpy; erf by Abramowitz-Stegun 7.1.26, error < 1.5e-7)"""
    import numpy as np
    z = np.abs(x) / math.sqrt(2)
    t = 1 / (1 + 0.3275911 * z)
    y = 1 - (((((1.061405429 * t - 1.453152027) * t) + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * np.exp(-z * z)
    return 0.5 * (1 + np.sign(x) * y)


def best_c_noise(items, q, sigma):
    """The A x D of a difficulty with the most monsters expected in their bands at that Q (each one's hits moved by a
    normal of sd sigma in log: the next run); its expected score"""
    import numpy as np
    it = [(g, old, gb, yb) for g, old, gb, yb in items if gb[0] > 0 and gb[1] >= gb[0] and yb[0] > 0]
    if not it:
        return None, 0
    k = np.array([math.log(old) - (g - 1) * math.log(q) for g, old, _, _ in it])
    gl = np.log([x[2][0] for x in it]) + k; gh = np.log([x[2][1] for x in it]) + k
    yl = np.log([x[3][0] for x in it]) + k; yh = np.log([x[3][1] for x in it]) + k
    cs = np.linspace(yl.min() - sigma, yh.max() + sigma, C_STEPS)[:, None]
    p = lambda lo, hi: _phi((hi - cs) / sigma) - _phi((lo - cs) / sigma)
    score = ((1 - YELLOW_WEIGHT) * p(gl, gh) + YELLOW_WEIGHT * p(yl, yh)).sum(axis=1)
    i = int(score.argmax())
    return math.exp(cs[i, 0]), float(score[i])


def cells(run, conf):
    """[(formula, kind, d, g, old, band of the scale, yellow of the scale)]: every judged monster of a run of the five
    difficulties with the multiplier it had (HP: hp / (hpBase x hpGrowth), the guardian its hp; attack: atkMult) and
    the scales of that multiplier that put it in its band and in the yellow zone: HP the hits go with the multiplier,
    attack by the damage formula of the game (atk_scale)"""
    out = []
    for d in range(1, 6):
        units, matrix = units_of(run, d)
        if units is None:
            continue
        hits = {(m['attacker'], m['realm'], m['target']): num(m.get('hitsToKill')) for m in matrix}
        for (realm, row), u in units.items():
            kind = cal_kind(u)
            if kind is None:
                continue
            g = int(u.get('grade') or realm)
            hp, base, gr = num(u.get('hp')), num(u.get('hpBase')), num(u.get('hpGrowth'))
            old = hp if kind == 'Guardian' else (hp / (base * gr) if hp and base and gr else None)
            nz = near_zone(g)
            if kind == 'Tortoise':
                h = gmean([hits.get((a, realm, row)) for a in tortoise_by(units)])
                lo = hi = target(conf, kind, d)
            else:
                h = hits.get(('Cultivator', realm, row))
                lo, hi = band(conf, kind, d, g)
            lo, hi = lo * (1 - TOLERANCE), hi * (1 + TOLERANCE)
            if h and h > 0 and old:
                out.append(('guard' if kind == 'Guardian' else 'hp', kind, d, g, old,
                            (lo / h, hi / h), (lo * (1 - nz) / h, hi * (1 + nz) / h)))
            bo = band_out(conf, kind, d, g)
            ho = hits.get((row, realm, 'Cultivator'))
            am = num(u.get('atkMult'))
            if bo and ho and ho > 0 and am:
                a, dfn = num(u.get('atk')), npc_def(units, realm)
                lo, hi = bo[0] * (1 - TOLERANCE), bo[1] * (1 + TOLERANCE)
                s = lambda want: atk_scale(a, dfn, ho, want) or ho / want
                out.append(('atk', kind, d, g, am, (s(hi), s(lo)), (s(hi * (1 + nz)), s(lo * (1 - nz)))))
    return out


def optimize(run, conf, also=()):
    """A, Q, D of every formula that put the most monsters of the run (the five difficulties) in their bands: the hits
    of each at any formula from the multiplier it had; Q tried over a range, A x D of each difficulty swept"""
    # --also: more runs of the five difficulties pooled (other worlds: the formula less bent to the NPCs of one)
    runs = [run] + [find_run(r) for r in also]
    all_cells = [x for r in runs for x in cells(r, conf)]
    hp, atk = dict(conf.get('HpFormula') or {}), dict(conf.get('AtkFormula') or {})
    guard = conf.get('GuardianHp')
    groups = sorted({(c[0], c[1]) for c in all_cells})
    for w, kind in groups:
        mine = [c for c in all_cells if c[0] == w and c[1] == kind]
        qs = [1.0] if kind == 'Tortoise' else [Q_MIN * (Q_MAX / Q_MIN) ** (i / (Q_STEPS - 1)) for i in range(Q_STEPS)]
        top = None
        for q in qs:
            cs, score = {}, 0.0
            for d in range(1, 6):
                c, s = best_c_noise([(x[3], x[4], x[5], x[6]) for x in mine if x[2] == d], q, NOISE['out' if w == 'atk' else 'in'])
                if c:
                    cs[d], score = c, score + s
            if top is None or score > top[0] + 1e-9:
                top = (score, q, cs)
        _, q, cs = top
        old = guard if w == 'guard' else (hp if w == 'hp' else atk).get(kind)
        a = cs.get(BASE_D) or (old or {}).get('A', 1.0)
        dd = [round(cs[d] / a, 5) if d in cs else (old['D'][d - 1] if old else 1.0) for d in range(1, 6)]
        f = {'A': float(f'{a:.5g}'), 'Q': float(f'{q:.5g}'), 'D': dd}
        if w == 'guard':
            guard = f
        else:
            (hp if w == 'hp' else atk)[kind] = f
    # what the run would have been at these formulas
    # (and the share expected of the next run: each monster's hits moved by NOISE, the band and the yellow zone as
    # chances)
    ref = any(units_of(r, d)[0] and any(u.get('_ref') for u in units_of(r, d)[0].values()) for r in runs for d in range(1, 6))
    tab = {}
    cdf = lambda x: 0.5 * (1 + math.erf(x / math.sqrt(2)))
    for w, kind, d, g, old, (gl, gh), (yl, yh) in all_cells:
        f = guard if w == 'guard' else (hp if w == 'hp' else atk).get(kind)
        s = value(f, d, g) / old
        way = 'out' if w == 'atk' else 'in'
        sg = NOISE[way]
        pin = lambda lo, hi: cdf((math.log(hi) - math.log(s)) / sg) - cdf((math.log(lo) - math.log(s)) / sg) if lo > 0 and hi > 0 else 0
        # a measure of the reference: the reference alone judged (the others' formulas from it, references)
        if ref and not (w == 'hp' or w == 'atk') or ref and kind != 'Common':
            continue
        t = tab.setdefault((d, way), [0, 0, 0, 0.0, 0.0])
        t[0] += 1
        t[1] += gl <= s <= gh
        t[2] += not gl <= s <= gh and yl <= s <= yh
        t[3] += pin(gl, gh)
        t[4] += pin(yl, yh)
    n = sum(t[0] for t in tab.values())
    for (d, way), (k, ok, nr, eg, ey) in sorted(tab.items()):
        print(f'difficulty {d} {way:3}: in the band {ok} / {k} ({ok / k:.0%}); with the yellow zone {(ok + nr) / k:.0%}; the next run expected {eg / k:.0%} / {ey / k:.0%}')
    ok, nr = sum(t[1] for t in tab.values()), sum(t[2] for t in tab.values())
    eg, ey = sum(t[3] for t in tab.values()), sum(t[4] for t in tab.values())
    print(f'the run at these formulas: in the band {ok} / {n} ({ok / n:.0%}); with the yellow zone {(ok + nr) / n:.0%}')
    print(f'the next run expected (another world: NOISE): in the band {eg / n:.0%}; with the yellow zone {ey / n:.0%}')
    return hp, atk, guard


# --------------------------------------------------------------------------------------------------------- the main

def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    opts = {a.split('=')[0]: (a.split('=') + [''])[1] for a in sys.argv[1:] if a.startswith('--')}
    run = find_run(args[0] if args else None)
    text = open(CONF, encoding='utf-8').read()
    conf = json.loads(text)
    print(f'run: {run}')
    if '--check' in opts:
        check(run, conf)
        return
    if '--optimize' in opts:
        # the best formulas from a run of the five difficulties, no new measure
        hp_new, atk_new, guard = optimize(run, conf, [x for x in opts.get('--also', '').split(',') if x])
        write(text, hp_new, atk_new, guard, '--dry' in opts)
        return
    ref = opts.get('--ref') or find_ref()
    damp = 1.0 if '--full' in opts else DAMPING
    if '--difficulties' in opts:
        # the check step: D of every formula from the five difficulties of the run, A and Q kept
        hp_new, atk_new, guard = fit_difficulties(run, conf, damp)
        write(text, hp_new, atk_new, guard, '--dry' in opts)
        return
    print(f'factors of the difficulties: {ref or "none (the target ratios alone)"}')
    est = estimates(run, conf, BASE_D)
    if not est:
        sys.exit(f'no measure of the difficulty {BASE_D} (TW-{BASE_D}02) in {run}')
    hp_old, atk_old = conf.get('HpFormula') or {}, conf.get('AtkFormula') or {}
    hp_new, atk_new = dict(hp_old), dict(atk_old)
    for kind in STD_KINDS + ['Tortoise']:
        pts = [(g, gmean(v)) for (w, k, g), v in ((key, v) for key, v in est.items() if len(key) == 3) if w == 'hp' and k == kind]
        if not pts:
            continue
        if kind == 'Tortoise':
            d_of = lambda d, k=kind: target(conf, k, d) / target(conf, k, BASE_D)
        else:
            kh = k_hp(ref, kind) if ref else {}
            d_of = lambda d, k=kind, kh=kh: target(conf, k, d) / target(conf, k, BASE_D) / (kh.get(d) or 1.0)
        hp_new[kind] = formula(conf, kind, d_of, pts, hp_old.get(kind), damp)
    for kind in STD_KINDS:
        pts = [(g, gmean(v)) for (w, k, g), v in ((key, v) for key, v in est.items() if len(key) == 3) if w == 'atk' and k == kind]
        if not pts:
            continue
        ka = k_atk(ref, kind) if ref else {}
        d_of = lambda d, k=kind, ka=ka: (ka.get(d) or 1.0) * target_out(conf, k, BASE_D) / target_out(conf, k, d)
        atk_new[kind] = formula(conf, kind, d_of, pts, atk_old.get(kind), damp)
    gpts = [(g, gmean(v)) for key, v in est.items() if key[0] == 'guard' for g in [key[1]]]
    guard = conf.get('GuardianHp')
    if gpts:
        guard = formula(conf, 'Guardian', lambda d: target(conf, 'Guardian', d) / target(conf, 'Guardian', BASE_D), gpts, guard, damp)
    write(text, hp_new, atk_new, guard, '--dry' in opts)


if __name__ == '__main__':
    main()
