"""Generate docs/Taoist/03-Test-Scenarios.md from 3161035078/tests/scenarios.json.

usage: python scripts/game/export-scenarios-doc.py
"""
import json
import os
repo = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
d = json.load(open(repo + r'\3161035078\tests\scenarios.json', encoding='utf-8'))['scenarios']
files = {
    'TT-01': 'Title/TT01_UITitleScreenEvent.cs', 'TT-02': 'Title/TT02_SMGlobalConfigsEvent.cs',
}
import os, re
base = repo + r'\3161035078\ModProject\ModCode\ModMain\AutoTest\Scenarios'
# the file of each id: its Id in the code (a file may hold several: TV_Balance.cs, TS_Storylines.cs), else its name;
# the scenarios of ModLib (effect galleries TE-xx) by their path in the submodule
ID_RE = re.compile(r'\bId\s*(?:=>|=)\s*"(T[A-Z]-\d+)"')
for root, prefix in ((base, ''), (repo + r'\GuiGuBaHuang-ModLib\ModLib\AutoTest\Scenarios', 'ModLib: AutoTest/Scenarios/')):
    for r, _, fs in os.walk(root):
        for f in fs:
            if not f.endswith('.cs'):
                continue
            path = os.path.join(r, f)
            rel = prefix + os.path.relpath(path, root).replace('\\', '/')
            for i in ID_RE.findall(open(path, encoding='utf-8-sig', errors='ignore').read()):
                files.setdefault(i, rel)
            m = re.match(r'(T[A-Z])(\d{2,3})_', f)
            if m:
                files.setdefault(f'{m.group(1)}-{m.group(2)}', rel)


def cell(x):
    if isinstance(x, str):
        x = x.replace('<', '&lt;').replace('>', '&gt;')
    elif isinstance(x, list):
        x = [v.replace('<', '&lt;').replace('>', '&gt;') for v in x]
    if isinstance(x, list):
        return '<br>'.join(f'{i + 1}. {v}' for i, v in enumerate(x)) if x else ''
    return str(x).replace('|', '/')


out = ['# Taoist - Test scenarios', '',
       'Source of truth: `3161035078/tests/scenarios.json` (this page is generated from it: `python scripts/game/export-scenarios-doc.py`).',
       'Latest OK/NG result of every id: `3161035078/tests/scenario-status.json` (updated by `run-autotest.ps1`, manual results with `set-scenario-status.ps1`; view: `logs/test-viewer/index.html`, tab Scenario status).', '',
       '## Ids', '',
       '| Prefix | Kind | Executed by |', '|---|---|---|',
       '| `TT-nn` | auto, title screen | `AutoTestEvent` before the save is loaded |',
       '| `TP-nn` | auto, pre-test | creates the new character used by the run (trainer on, CrueltyShura); skipped with an existing save |',
       '| `TG-nn` | auto, in game | `AutoTestEvent` after the save is loaded |',
       '| `TB-01/02` | watch, battle | `AutoTestEvent` while you play battles (`-WatchBattles`) |',
       '| `TB-03+` | auto, battle | `AutoTestEvent` starts the battle by code, hits/kills units, ends it and goes back to the map |',
       '| `TX-nn` | auto, time-changing | `AutoTestEvent` last (skip time, currency reform, rebirth); the save is restored after the run |',
       '| `TZ-nn` | auto, very last | ends the character (one-life); the save is restored after the run |',
       '| `TS-nn` | auto, storylines | `AutoTestEvent` plays a storyline (its dramas and battles) |',
       '| `TP-02` | tool, performance | resources by phase (`-Scenario TP-02`) |',
       '| `TI-nn` | tool, investigation | probes of the game (read only, or put back), run by id only |',
       '| `TR-nn` | tool, promotion | promotion pictures (`run-autotest.ps1 -Promo`) |',
       '| `TV-nn`, `TW-nnn` | tool, balance | balance report by realm (TV) and the balance grid difficulty x S&M Level (TW: `scripts/game/balance.ps1`, docs/Taoist/10-Balance.md) |',
       '| `TE-nn` | tool, effects | effect galleries of ModLib (`run-effect-gallery.ps1`) |',
       '',
       'Each automatic check also gets an id `<scenario id>-<nn>` (e.g. `TG-04-02`) in `results.json`, the report and the status file, so a NG can be traced to the exact assertion.',
       'Automatic scenario code: `3161035078/ModProject/ModCode/ModMain/AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs` (one file per id; a family of ids in one file: `TS_Storylines.cs`, `TV_Balance.cs`).', '',
       '**Test data**: use a dedicated copy of a save (mid game, in or near a town, a few NPCs around, some items in storage). The scenarios call mod functions on it (most changes are reverted, NPC exp is not).', '']
for kind, title in (('auto', 'Automatic scenarios'), ('watch', 'Battle watch scenarios'), ('tool', 'Tool scenarios'), ('manual', 'Manual scenarios')):
    rows = [x for x in d if x['kind'] == kind]
    if not rows:
        continue  # no empty section (all former manual scenarios are automated)
    out += [f'## {title} ({len(rows)})', '']
    if kind == 'auto':
        out += ['Field `replaces`: former manual ids now covered by the scenario.', '']
    if kind == 'tool':
        out += ['Not in a full run (only by id, `-Scenario`, or by their own script): probes, performance, promotion pictures, balance, effect galleries.', '']
    if kind == 'manual':
        out += ['| Id | Feature | Title | Preconditions | Steps | Expected | Why manual |', '|---|---|---|---|---|---|---|']
        for x in rows:
            out.append(f"| {x['id']} | {cell(x['feature'])} | {cell(x['title'])} | {cell(x['preconditions'])} | {cell(x['steps'])} | {cell(x['expected'])} | {cell(x.get('manualReason', ''))} |")
    else:
        out += ['| Id | Feature | Title | Preconditions | Expected | Code |', '|---|---|---|---|---|---|']
        for x in rows:
            code = files.get(x['id'], '?')
            out.append(f"| {x['id']} | {cell(x['feature'])} | {cell(x['title'])} | {cell(x['preconditions'])} | {cell(x['expected'])} | `{code}` |")
    out.append('')
open(repo + r'\docs\Taoist\03-Test-Scenarios.md', 'w', encoding='utf-8', newline='\n').write('\n'.join(out))
missing = [x['id'] for x in d if x['kind'] != 'manual' and x['id'] not in files]
extra = [k for k in files if k not in [x['id'] for x in d]]
print('missing code:', missing, 'code without json:', extra)
