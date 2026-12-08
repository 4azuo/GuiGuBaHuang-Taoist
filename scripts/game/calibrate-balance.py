"""The balance measure of the monsters of Taoist (6.6.0): each measured monster against its band (docs/Taoist/10-Balance.md).

A yardstick to look at, nothing written: the stats of the monsters are those of their growths (MonstStrongerEvent; the
numbers of 3161035078/ModProject/ModConf/monst_stronger_configs.json, changed by hand). The standard attacker (three bare
NPCs of the realm at p40, their average: TV_Balance.cs) should need:
- a common monster: 5 / 10 / 20 / 32 / 45 hits at the realm 1 by difficulty 1-5 (BalanceTargets, S&M Level 2), each
  realm after it 20 % to 40 % more (GROW_MIN, GROW_MAX); an elite x4, a boss x15, a sect guardian x30 (BalanceRatio);
- the tortoise (realm 3, the Spiritlock Circles): the hits of the monsters on it 500 / 300 / 200 / 120 / 60;
- the other way, a common monster brings the standard down in 30 / 25 / 20 / 10 / 5 hits at the realm 1, an elite in
  half of them, a boss in a fifth (BalanceTargetsOut), each realm after it 10 % to 20 % more (GROW_OUT_MIN, GROW_OUT_MAX);
each within +- TOLERANCE (the yellow zone past it: near).
Usage: python scripts/game/calibrate-balance.py [run folder]   (default: the newest run with a measure)
The measure (check, grid): scripts/game/balance.ps1; the viewer: logs/test-viewer/index.html#tab=balance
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
# the rows of the measure that are monsters with a kind (AreaMonster, AreaMonster2..: the commons of the area)
MONSTER_ROWS = re.compile(r'^(RefMonster|Monster|AreaMonster\d*|Elite|AreaElite|Boss|AreaBoss|Tortoise)$')
# a measure of the reference monster (TV_Balance RefOnly: Bambuki with the mean stats of the commons of the realm, the
# only monster fought): the common is the reference; the commons of the area and the wave monster as a common are
# references only (their own stats: up to x6 apart in HP within a realm, no formula puts them all in a band)
REF_ROW = 'RefMonster'
COMMON_ROWS = re.compile(r'^(Monster|AreaMonster\d*)$')
# the targets are those of the realm 1; each realm after it takes 20 % to 40 % more hits than the one before it
GROW_MIN, GROW_MAX = 1.2, 1.4
# the other way (a monster brings the standard down): 10 % to 20 % more hits a realm (a higher realm is harder to kill;
# slower than the way in: the fights of the higher realms lean a little to the monsters)
GROW_OUT_MIN, GROW_OUT_MAX = 1.1, 1.2
# the error allowed around a target (for now 40 %)
TOLERANCE = 0.4
# the yellow zone: accepted (the trend near the formula), not in the band: 20 % past it at the realm 1, 50 % at the realm 10
NEAR_R1, NEAR_R10 = 0.2, 0.5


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

# ------------------------------------------------------------------------------------------------- the difficulties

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

def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    run = find_run(args[0] if args else None)
    conf = json.load(open(CONF, encoding='utf-8'))
    print(f'run: {run}')
    check(run, conf)


if __name__ == '__main__':
    main()
