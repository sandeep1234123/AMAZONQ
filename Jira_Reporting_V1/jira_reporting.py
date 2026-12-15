#!/usr/bin/env python3
"""JIRA REPORTING - ONE CLICK.

Double-click this file (or Run_Reports.bat, or `python jira_reporting.py`).
It reads the newest CSV in  input/  and refreshes EVERY file in  outputs/ :
  - Jira_Reporting_Tracker.xlsx              (dashboard, daily productivity, employee card ...)
  - JIRA_Status_Dynamic_Pivot_v3_Updated.xlsx ('Jira Input' sheet filled from the CSV by column name)
  - Jira_Management_Synopsis.pptx, Jira_Pending_Actions.pptx
  - Management_Synopsis.md, Pending_Action_Report.md, Employee_Email_Drafts.md

Optional (all automatic if the files are in input/):
  Pending_Action_Inputs*.xlsx   notes carried forward by Issue Key
  JIRA_Worklog_Tracker*.xlsx    'Users' sheet: worklog author ID -> name
  Worklog_Authors.csv           same mapping as a simple CSV (the script keeps it up to date)
Advanced: python jira_reporting.py file.csv --output-dir out --as-of 2026-10-30 --report-date 2026-11-03
"""
import argparse, os, re, sys, tempfile, traceback, zipfile
import xml.etree.ElementTree as ET
from copy import deepcopy
from collections import Counter
from datetime import date, datetime, timedelta
from functools import lru_cache
from pathlib import Path
from xml.sax.saxutils import escape
import numpy as np
import pandas as pd
from openpyxl import Workbook, load_workbook
from openpyxl.comments import Comment
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.chart import LineChart, BarChart, DoughnutChart, Reference
from openpyxl.formatting.rule import ColorScaleRule, FormulaRule
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.workbook.defined_name import DefinedName
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE

BASE = Path(__file__).resolve().parent
INPUT_DIR, OUTPUT_DIR, TEMPLATE_DIR = BASE / 'input', BASE / 'outputs', BASE / 'template'
TRACKER_FILE, PIVOT_FILE, AUTHOR_FILE = 'Jira_Reporting_Tracker.xlsx', 'JIRA_Status_Dynamic_Pivot_v3_Updated.xlsx', 'Worklog_Authors.csv'
STD_HOURS = 8                      # standard working hours per day (editable inside the workbook)
ASOF = date(2026, 10, 30)          # replaced at run time by the latest Updated date in the CSV
SNAP_TS = None                     # exact time of the latest Updated stamp (tells readers if 'today' is a part-day)
NAVY = '17324D'; BLUE = '2563EB'; TEAL = '0F766E'; GOLD = 'D97706'; GRAY = '64748B'
AGE_ALERTS = [7, 15, 30]

ALIASES = {
 'Issue Key': ['Issue key', 'Key', 'Ticket key', 'Ticket ID'], 'Summary': ['Summary', 'Title'],
 'Status': ['Status'], 'Status Category': ['Status category'], 'Assignee': ['Assignee', 'Assigned to', 'Owner'],
 'Created': ['Created', 'Created date'], 'Resolved': ['Resolved', 'Resolved date', 'Done Date'],
 'Done Date Field': ['Custom field (Done Date)'], 'Status Category Changed': ['Status category changed'],
 'Updated': ['Updated', 'Last updated'], 'Due Date': ['Due date', 'DueDate'],
 'Priority': ['Priority'], 'Issue Type': ['Issue Type', 'Type'], 'Resolution': ['Resolution'],
 'Time Spent': ['Time Spent', 'Σ Time Spent'], 'Project': ['Project name', 'Project', 'Project key']}
DONE = {'done', 'closed', 'resolved', 'complete', 'completed', 'released', 'not required', 'rejected', 'cancelled', 'canceled', 'qa done'}
INPROG = {'in progress', 'resolution in progress', 'fix in progress', 'dev in progress', 'qa in progress', 'under qa validation', 'ready for qa', 'in analysis', 'on hold'}
OVERRIDE = {s: 'Done' for s in DONE} | {s: 'In Progress' for s in INPROG} | {'to do': 'Open', 'open': 'Open', 'new': 'Open', 'reopened': 'Open', 'pending': 'Open'}
# The 11 columns the pivot workbook ('Jira Input' sheet) and the tracker's 'Jira Input' view expect, in order.
INPUT_SPECS = [('Issue Type', ['issue type', 'type']), ('Issue key', ['issue key', 'key', 'ticket key', 'ticket id']), ('Summary', ['summary', 'title']),
 ('Assignee', ['assignee', 'assigned to', 'owner']), ('Reporter', ['reporter']), ('Priority', ['priority']), ('Status', ['status']),
 ('Custom field (Application)', ['custom field application']), ('Custom field (Package)', ['custom field package']),
 ('Created', ['created', 'created date']), ('Custom field (Root Cause Category)', ['custom field root cause category'])]
INPUT_HEADS = [s[0] for s in INPUT_SPECS]
MANUAL_FIELDS = ['Pending Action', 'Dependency Team', 'Dependency Details', 'Action Taken', 'Follow-up Date', 'Remarks']

def say(msg=''): print(msg, flush=True)
def norm(x): return re.sub(r'[^a-z0-9]+', ' ', str(x).lower()).strip()

_FMTS = ('%d/%b/%y %I:%M %p', '%d/%b/%Y %I:%M %p', '%d/%b/%y %H:%M', '%d/%b/%Y %H:%M', '%d/%b/%y', '%d/%b/%Y',
         '%Y-%m-%d %H:%M:%S', '%Y-%m-%d %H:%M', '%Y-%m-%d', '%d-%m-%Y %H:%M', '%d-%m-%Y', '%d/%m/%Y %H:%M', '%d/%m/%Y')
@lru_cache(maxsize=None)
def parse_ts(s):
    s = str(s).strip()
    if not s: return None
    for f in _FMTS:
        try: return pd.Timestamp(datetime.strptime(s, f))
        except ValueError: pass
    try:
        v = pd.to_datetime(s, dayfirst=True)
        return None if pd.isna(v) else pd.Timestamp(v)
    except Exception: return None
def dt(x):
    ts = parse_ts(str(x)); return ts.date() if ts is not None else None

def load_csv(path):
    for enc in ('utf-8-sig', 'utf-8', 'cp1252'):
        try: return pd.read_csv(path, dtype=str, keep_default_na=False, encoding=enc)
        except UnicodeDecodeError: pass
    raise ValueError('Cannot decode CSV; please export as UTF-8.')

def find_columns(headers):
    out = {}; log = []; nh = [norm(h) for h in headers]
    for field, alts in ALIASES.items():
        ids = [i for i, h in enumerate(nh) if h in [norm(a) for a in alts]]
        if ids: out[field] = ids[0]; log.append([field, ' | '.join(headers[i] for i in ids), len(ids), 'Mapped'])
        else: log.append([field, '', 0, 'Missing' if field in ['Issue Key', 'Summary', 'Status', 'Assignee', 'Created'] else 'Optional'])
    logs = [i for i, h in enumerate(nh) if h in ['log work', 'work log'] or h.startswith('log work ')]
    out['Log Work'] = logs
    log.append(['Log Work', ' | '.join(headers[i] for i in logs), len(logs), 'Mapped' if logs else 'Missing'])
    used = set(out.get(k) for k in out if k != 'Log Work') | set(logs)
    for i, h in enumerate(headers):
        if i not in used: log.append(['Extra source column', str(h), 1, 'Retained in Tickets'])
    return out, log

def input_rows(df):
    """The 11 standard columns, matched by HEADER NAME (first non-blank among duplicate columns). Created becomes a real date."""
    nh = [norm(h) for h in df.columns]; chosen = []
    for _, aliases in INPUT_SPECS:
        al = [norm(x) for x in aliases]
        chosen.append([i for i, h in enumerate(nh) if any(h == a or re.fullmatch(re.escape(a) + r'\s+\d+', h) for a in al)])
    rows = []
    for vals in df.itertuples(index=False, name=None):
        row = []
        for (head, _), ids in zip(INPUT_SPECS, chosen):
            v = next((str(vals[i]).strip() for i in ids if str(vals[i]).strip()), None)
            if v and head == 'Created':
                ts = parse_ts(v); v = ts if ts is not None else v
            row.append(v)
        rows.append(row)
    return rows, chosen

# ---------------------------------------------------------------- status map (single source of truth for all outputs)
STATUS_MAP = {}       # lower-case Jira status -> Open | In Progress | Done   (mirrors the pivot workbook's 'Status Map' sheet)
STATUS_DISPLAY = {}   # lower-case -> original spelling
def read_status_map(path):
    out = {}
    try:
        wb = load_workbook(path, read_only=True, data_only=True)
        if 'Status Map' in wb.sheetnames:
            for r in wb['Status Map'].iter_rows(min_row=2, max_row=41, max_col=2, values_only=True):
                if r[0] and r[1] and str(r[1]).strip() in ('Open', 'In Progress', 'Done'): out[str(r[0]).strip().lower()] = str(r[1]).strip()
        wb.close()
    except Exception: pass
    return out
def jira_group(status, category):
    c = str(category).lower().strip(); s = str(status).lower().strip()
    if c == 'done': return 'Done'
    if c in ('in progress', 'inprogress'): return 'In Progress'
    if c in ('to do', 'todo', 'open'): return 'Open'
    return OVERRIDE.get(s, 'Unmapped')
def group_status(status, category):
    return STATUS_MAP.get(str(status).strip().lower()) or jira_group(status, category)
def discover_statuses(df, cols):
    """Statuses in the CSV that the Status Map does not know yet; they are added (Jira's own category) so no report shows 'Unmapped'."""
    added = []
    if 'Status' not in cols: return added
    cat = cols.get('Status Category')
    seen = {}
    for i in range(len(df)):
        st = str(df.iat[i, cols['Status']]).strip()
        if st and st.lower() not in seen: seen[st.lower()] = (st, str(df.iat[i, cat]).strip() if cat is not None else '')
    for low, (st, c) in seen.items():
        STATUS_DISPLAY.setdefault(low, st)
        if low not in STATUS_MAP:
            g = jira_group(st, c)
            if g != 'Unmapped': STATUS_MAP[low] = g; added.append((st, g))
    return added

# ---------------------------------------------------------------- worklog author names
def read_authors(path):
    if not path: return {}
    try:
        ws = load_workbook(path, data_only=True, read_only=True)['Users']; out = {}
        for r in ws.iter_rows(min_row=2, values_only=True):
            if r and r[0] and r[1]: out[str(r[0])] = str(r[1]).strip()
        return out
    except Exception: return {}
def read_author_csv(path):
    out = {}
    try:
        if path and Path(path).exists():
            d = pd.read_csv(path, dtype=str, keep_default_na=False, encoding='utf-8-sig')
            for _, r in d.iterrows():
                if str(r.iloc[0]).strip() and str(r.iloc[1]).strip(): out[str(r.iloc[0]).strip()] = str(r.iloc[1]).strip()
    except Exception: pass
    return out
def write_author_csv(path, w, authors):
    """Keeps input/Worklog_Authors.csv complete: existing names untouched, unknown IDs listed with usage hints for you to fill in."""
    rows = {}
    try:
        if Path(path).exists():
            d = pd.read_csv(path, dtype=str, keep_default_na=False, encoding='utf-8-sig')
            for _, r in d.iterrows():
                if str(r.iloc[0]).strip(): rows[str(r.iloc[0]).strip()] = [str(r.iloc[1]).strip(), '', '', '']
    except Exception: pass
    if len(w):
        for aid, g in w.groupby('Author ID'):
            hint = g.groupby('Assignee')['Hours'].sum().sort_values(ascending=False)
            top = f"{hint.index[0]} ({hint.iloc[0] / g['Hours'].sum():.0%} of hours)" if len(hint) else ''
            rows[aid] = [rows.get(aid, [authors.get(aid, '')])[0] or authors.get(aid, ''), round(float(g['Hours'].sum()), 1), len(g), top]
    out = pd.DataFrame([[k] + v for k, v in rows.items()], columns=['Author ID', 'Person', 'Hours logged', 'Entries', 'Hint only - most common assignee on tickets they logged (NOT verified)'])
    out = out.sort_values(['Person', 'Hours logged'], key=lambda s: s.map(lambda v: (v == '', v)) if s.name == 'Person' else s, ascending=[True, False])
    out.to_csv(path, index=False, encoding='utf-8-sig')

# ---------------------------------------------------------------- notes typed into the previous tracker are carried forward
def read_manual(path):
    if not path: return {}
    wb = load_workbook(path, data_only=True, read_only=True); out = {}
    if 'Manual Inputs' in wb.sheetnames:
        ws = wb['Manual Inputs']; hdr = 5; heads = [str(c.value or '').strip() for c in ws[hdr]]
        for row in ws.iter_rows(min_row=hdr + 1, values_only=True):
            if row and row[0]: out[str(row[0]).strip()] = {heads[i]: row[i] for i in range(min(len(heads), len(row)))}
    elif 'Tracker Notes' in wb.sheetnames:
        for row in wb['Tracker Notes'].iter_rows(min_row=2, values_only=True):
            if row and row[0]: out[str(row[0]).strip()] = {'Pending Action': row[2], 'Action Taken': row[1], 'Follow-up Date': row[3], 'Remarks': row[4]}
    return out
def read_previous_notes(path):
    out = {}
    if not path or not Path(path).exists(): return out
    try:
        wb = load_workbook(path, read_only=True, data_only=True)
        if 'Pending Actions' in wb.sheetnames:
            rows = wb['Pending Actions'].iter_rows(values_only=True); heads = [str(x or '').strip() for x in next(rows)]
            ix = {h: i for i, h in enumerate(heads)}
            if 'Issue Key' in ix:
                for r in rows:
                    key = str(r[ix['Issue Key']] or '').strip()
                    vals = {f: r[ix[f]] for f in MANUAL_FIELDS if f in ix and r[ix[f]] not in (None, '')}
                    if key and vals: out[key] = vals
        wb.close()
    except Exception: pass
    return out

def suggested(r):
    if str(r['Status']).lower() in ('on hold', 'pending'): return 'Confirm dependency owner and next update'
    if r['Due Date'] and r['Due Date'] < ASOF: return 'Review overdue due date and agree next step'
    if r['Age (days)'] is not None and r['Age (days)'] >= 90: return 'Review aging and confirm next milestone'
    if r['Status Group'] == 'Unmapped': return 'Confirm status mapping before action'
    return 'Confirm next action and follow-up date'

def build(df, cols, manual, authors):
    tickets = []; logs = []; quality = []
    for ix, s in df.iterrows():
        get = lambda k: str(s.iloc[cols[k]]).strip() if k in cols else ''
        key = get('Issue Key')
        if not key: quality.append(['Missing Issue Key', ix + 2, 1, 'Excluded from normalized view']); continue
        created = dt(get('Created')); resolved = dt(get('Resolved')); st = group_status(get('Status'), get('Status Category'))
        age = (ASOF - created).days if created else None
        completed = None; source = ''
        if st == 'Done':   # Completed Date: Resolved, else the Done Date field, else when the status category last changed
            for label, val in (('Resolved date', resolved), ('Done Date field', dt(get('Done Date Field'))), ('Status category changed', dt(get('Status Category Changed')))):
                if val: completed = val; source = label; break
            if not completed: source = 'No date available'
        r = {'Issue Key': key, 'Summary': get('Summary'), 'Status': get('Status'), 'Status Group': st, 'Assignee': get('Assignee') or '(Unassigned)', 'Issue Type': get('Issue Type'), 'Priority': get('Priority'),
             'Created': created, 'Resolved': resolved, 'Completed Date': completed, 'Completed Source': source, 'Updated': dt(get('Updated')), 'Due Date': dt(get('Due Date')), 'Age (days)': age,
             'Resolution': get('Resolution'), 'Project': get('Project'), 'Worklog Entries': 0, 'Worklog Hours': 0.0, 'Time Spent (h)': None}
        for ci in cols.get('Log Work', []):
            cell = str(s.iloc[ci]).strip()
            if not cell: continue
            p = cell.split(';')
            if len(p) < 4: continue
            text, author, sec = p[-3], p[-2], p[-1]
            try: seconds = float(sec)
            except Exception: continue
            name = authors.get(author) or authors.get(author.replace('ug:', '', 1))
            person = name or ('User ' + author[:8] if author else 'Unmapped author')
            logs.append({'Issue Key': key, 'Log Date': dt(text), 'Date Text': text, 'Author ID': author, 'Person': person, 'Mapped': bool(name), 'Seconds': seconds, 'Hours': seconds / 3600, 'Summary': r['Summary'], 'Assignee': r['Assignee']})
            r['Worklog Entries'] += 1; r['Worklog Hours'] += seconds / 3600
        if get('Time Spent'):
            try: r['Time Spent (h)'] = float(get('Time Spent')) / 3600
            except Exception: pass
        tickets.append(r)
    t = pd.DataFrame(tickets); w = pd.DataFrame(logs)
    if not len(w): w = pd.DataFrame(columns=['Issue Key', 'Log Date', 'Date Text', 'Author ID', 'Person', 'Mapped', 'Seconds', 'Hours', 'Summary', 'Assignee'])
    pend = []
    for r in tickets:
        if r['Status Group'] == 'Done': continue
        m = manual.get(r['Issue Key'], {})
        pend.append({k: r.get(k) for k in ['Issue Key', 'Summary', 'Assignee', 'Status', 'Priority', 'Age (days)', 'Created', 'Due Date']} | {'Suggested Action': suggested(r), 'Pending Action': m.get('Pending Action'), 'Dependency Team': m.get('Dependency Team'), 'Dependency Details': m.get('Dependency Details'), 'Action Taken': m.get('Action Taken'), 'Follow-up Date': m.get('Follow-up Date'), 'Remarks': m.get('Remarks'), 'Manual Input Match': 'Matched' if m else 'New / blank'})
    return t, w, pd.DataFrame(pend), quality

def views(t, w, p):
    a = t.groupby('Assignee').agg(Tickets=('Issue Key', 'count'), Done=('Status Group', lambda x: (x == 'Done').sum()), Pending=('Status Group', lambda x: (x != 'Done').sum()),
                                 Hours_assigned=('Worklog Hours', 'sum'), Entries_assigned=('Worklog Entries', 'sum'), Tickets_with_worklogs=('Worklog Entries', lambda x: (x > 0).sum())).reset_index()
    a['Completion'] = a['Done'] / a['Tickets']
    if len(w):
        by = w[w['Mapped']].groupby('Person').agg(Hours_author=('Hours', 'sum'), Entries_author=('Issue Key', 'count')).reset_index()
        a = a.merge(by, left_on='Assignee', right_on='Person', how='left').drop(columns=['Person'])
    else: a['Hours_author'] = 0.0; a['Entries_author'] = 0
    a['Hours_author'] = a['Hours_author'].fillna(0); a['Entries_author'] = a['Entries_author'].fillna(0)
    a = a[['Assignee', 'Tickets', 'Done', 'Pending', 'Completion', 'Hours_assigned', 'Entries_assigned', 'Tickets_with_worklogs', 'Hours_author', 'Entries_author']].sort_values(['Pending', 'Tickets'], ascending=False)
    daily = {}; monthly = {}
    done = t[t['Status Group'] == 'Done']
    for col, label, frame in [('Created', 'Created', t), ('Completed Date', 'Completed', done)]:
        for d, n in frame.dropna(subset=[col]).groupby(col).size().items():
            daily.setdefault(d, {'Created': 0, 'Completed': 0})[label] = int(n)
            monthly.setdefault(d.strftime('%Y-%m'), {'Created': 0, 'Completed': 0})[label] += int(n)
    return a, daily, monthly

def workdays(start, end):
    return 0 if end < start else max(1, int(np.busday_count(start, end + timedelta(days=1))))
def productivity(t, w, start, end, std=STD_HOURS, low=0.75, high=1.10):
    """Per assignee for [start,end]: done/closed in period, pending at end, hours on assigned tickets, efficiency vs std hours (same maths as the workbook formulas)."""
    days = workdays(start, end); f = pd.DataFrame({'A': t['Assignee'], 'Created': pd.to_datetime(t['Created']), 'Done': t['Status Group'] == 'Done', 'CD': pd.to_datetime(t['Completed Date'])})
    s, e = pd.Timestamp(start), pd.Timestamp(end); ld = pd.to_datetime(w['Log Date']) if len(w) else pd.Series(dtype='datetime64[ns]')
    rows = []
    for n in sorted(f['A'].unique()):
        m = f[f['A'] == n]
        done = int((m['Done'] & m['CD'].between(s, e)).sum())
        pend = int((m['Created'] <= e).sum()) - int((m['Done'] & (m['CD'] <= e)).sum())
        hrs = float(w.loc[(w['Assignee'] == n) & ld.between(s, e), 'Hours'].sum()) if len(w) else 0.0
        target = std * days; eff = hrs / target if target else None
        status = '' if (done == 0 and hrs == 0) else ('No time logged' if hrs == 0 else ('Under target' if eff < low else ('Above target' if eff > high else 'On target')))
        rows.append({'Assignee': n, 'Done': done, 'Pending': pend, 'Workload': done + pend, 'Completion': done / (done + pend) if done + pend else None, 'Hours': hrs, 'Target': target, 'Efficiency': eff, 'HoursPerDone': hrs / done if done else None, 'Check': status})
    return pd.DataFrame(rows)

# ================================================================= PIVOT WORKBOOK: fill 'Jira Input' from the CSV
NS_R = '{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id'
NS_M = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
INPUT_SHEETS = ('Jira Input', 'Jira (7)')     # the data sheet name used by the pivot workbook's formulas
def _xml_clean(v): return re.sub(r'[^\x09\x0A\x0D\x20-\uD7FF\uE000-\uFFFD\U00010000-\U0010FFFF]', '', str(v))
def _sheet_map(z):
    rels = {r.get('Id'): r.get('Target') for r in ET.fromstring(z.read('xl/_rels/workbook.xml.rels'))}
    out = []
    for sh in ET.fromstring(z.read('xl/workbook.xml')).find(NS_M + 'sheets'):
        tg = rels.get(sh.get(NS_R)); out.append((sh.get('name'), tg.lstrip('/') if tg.startswith('/') else 'xl/' + tg, sh.get(NS_R)))
    return out
def pivot_base(out_path):
    """Previous output first (keeps your pivot choices, targets and Status Map edits), then template/."""
    cands = [Path(out_path)] + sorted(TEMPLATE_DIR.glob('*.xlsx')) + sorted(INPUT_DIR.glob('JIRA_Status_Dynamic_Pivot_v3*.xlsx'))
    for c in cands:
        try:
            if c.exists() and c.stat().st_size > 0:
                with zipfile.ZipFile(c) as z:
                    if any(n in INPUT_SHEETS for n, _, _ in _sheet_map(z)): return c
        except Exception: continue
    return None
def _row_xml(r, vals, styles, heads=False):
    cells = []
    for c, (v, s) in enumerate(zip(vals, styles), 1):
        ref = get_column_letter(c) + str(r); sa = f' s="{s}"' if s else ''
        if v is None or v == '': cells.append(f'<c r="{ref}"{sa}/>')
        elif isinstance(v, pd.Timestamp): cells.append(f'<c r="{ref}"{sa}><v>{(v - pd.Timestamp("1899-12-30")).total_seconds() / 86400:.10f}</v></c>')
        else: cells.append(f'<c r="{ref}"{sa} t="inlineStr"><is><t xml:space="preserve">{escape(_xml_clean(v))}</t></is></c>')
    return cells
def _strip_cached(x):
    """Drop stale cached results of formulas so no viewer can show old numbers; Excel recalculates on open (fullCalcOnLoad)."""
    def fix(m):
        attrs = re.sub(r'\s+t="(?:str|e|b|n)"', '', m.group(1)); return f'<c{attrs}>{m.group(2)}</c>'
    return re.sub(r'<c\b([^>]*)>(<f\b[^>]*/>|<f\b[^>]*>[^<]*</f>)<v>[^<]*</v></c>', fix, x)   # linear time: formula text never contains a raw '<'
def _patch_status_map(x, adds):
    rows = list(re.finditer(r'<row r="(\d+)"[^>]*?(?:/>|>.*?</row>)', x, flags=re.S))
    used = [int(m.group(1)) for m in rows if int(m.group(1)) > 1 and re.search(r'<c r="A%s"[^>]*>\s*(?:<v>|<is>)' % m.group(1), m.group(0))]
    nxt = (max(used) if used else 1) + 1; placed = 0; note = 'Added automatically from the latest Jira export (group taken from Jira status category) - change in the yellow cell if needed'
    for m in rows:
        r = int(m.group(1))
        if r >= nxt and r <= 41 and placed < len(adds):
            name, grp = adds[placed]; placed += 1
            new = f'<row r="{r}"><c r="A{r}" s="72" t="inlineStr"><is><t xml:space="preserve">{escape(_xml_clean(name))}</t></is></c><c r="B{r}" s="57" t="inlineStr"><is><t>{grp}</t></is></c><c r="D{r}" s="73" t="inlineStr"><is><t>{note}</t></is></c></row>'
            x = x.replace(m.group(0), new, 1)
    return x, placed
def refresh_pivot_workbook(csv_df, out_path):
    """Fill the data sheet ('Jira Input') of the pivot workbook from the CSV by column name; every formula sheet then refreshes."""
    out_path = Path(out_path); base = pivot_base(out_path)
    if base is None: return None
    rows, chosen = input_rows(csv_df); n = len(rows)
    with zipfile.ZipFile(base) as zin:
        sheets = _sheet_map(zin); names = [s[0] for s in sheets]
        target = next(nm for nm in INPUT_SHEETS if nm in names); tpart = next(p for nm, p, _ in sheets if nm == target)
        parts = {i.filename: zin.read(i.filename) for i in zin.infolist()}; infos = {i.filename: i for i in zin.infolist()}
    wbx = parts['xl/workbook.xml'].decode('utf-8'); rels = parts['xl/_rels/workbook.xml.rels'].decode('utf-8'); ct = parts['[Content_Types].xml'].decode('utf-8')
    # 1) data sheet: keep the sheet's own look (styles, banding, filters); replace only the rows
    ox = parts[tpart].decode('utf-8'); head, rest = ox.split('<sheetData>', 1); _, tail = rest.split('</sheetData>', 1)
    def styles(rn): return [int(m.group(1)) if (m := re.search(r'<c r="%s%d"[^>]*?\bs="(\d+)"' % (get_column_letter(c), rn), ox)) else 0 for c in range(1, 12)]
    hs, bs = styles(1), styles(2)
    r1 = re.search(r'<row r="1"([^>]*)>', ox); r1a = re.sub(r'\s*spans="[^"]*"', '', r1.group(1)) if r1 else ''
    xml = f'<row r="1"{r1a}>' + ''.join(_row_xml(1, INPUT_HEADS, hs)) + '</row>'
    for i, row in enumerate(rows, 2): xml += f'<row r="{i}">' + ''.join(_row_xml(i, row, bs)) + '</row>'
    head = re.sub(r'<dimension ref="[^"]*"/>', f'<dimension ref="A1:K{n + 1}"/>', head)
    head = re.sub(r'\s+tabSelected="1"', '', head)
    tail = re.sub(r'<autoFilter ref="[^"]*"/>', f'<autoFilter ref="A1:K{n + 1}"/>', tail)
    parts[tpart] = (head + '<sheetData>' + xml + '</sheetData>' + tail).encode('utf-8')
    # 2) Status Map: add statuses present in the CSV but missing from the map
    known = read_status_map(base); adds = [(STATUS_DISPLAY.get(k, k), g) for k, g in STATUS_MAP.items() if k not in known]; placed = 0
    smp = next((p for nm, p, _ in sheets if nm == 'Status Map'), None)
    if smp and adds:
        sx, placed = _patch_status_map(parts[smp].decode('utf-8'), adds); parts[smp] = sx.encode('utf-8')
    # 3) drop the obsolete side sheet written by older versions
    if 'Jira Input Update' in names:
        _, upart, urid = next(s for s in sheets if s[0] == 'Jira Input Update')
        wbx = re.sub(r'<sheet\b[^>]*\bname="Jira Input Update"[^>]*/>', '', wbx)
        rels = re.sub(r'<Relationship\b[^>]*\bId="%s"[^>]*/>' % urid, '', rels)
        ct = re.sub(r'<Override\b[^>]*PartName="/%s"[^>]*/>' % re.escape(upart), '', ct)
        parts.pop(upart, None); parts.pop(upart.replace('worksheets/', 'worksheets/_rels/') + '.rels', None)
        app = parts.get('docProps/app.xml')
        if app:
            a = app.decode('utf-8').replace('<vt:lpstr>Jira Input Update</vt:lpstr>', '')
            a = re.sub(r'(<vt:lpstr>Worksheets</vt:lpstr></vt:variant><vt:variant><vt:i4>)(\d+)', lambda m: m.group(1) + str(int(m.group(2)) - 1), a)
            a = re.sub(r'(<TitlesOfParts><vt:vector size=")(\d+)', lambda m: m.group(1) + str(int(m.group(2)) - 1), a); parts['docProps/app.xml'] = a.encode('utf-8')
        names.remove('Jira Input Update')
    # 4) workbook settings: recalc on open, filter range, open on the Dashboard
    wbx = re.sub(r"('?%s'?!\$A\$1:\$K\$)\d+" % re.escape(target), lambda m: m.group(1) + str(n + 1), wbx)
    wbx = re.sub(r'<calcPr\b([^>]*?)\s*/>', lambda m: '<calcPr' + re.sub(r'\s+fullCalcOnLoad="[^"]*"', '', m.group(1)) + ' fullCalcOnLoad="1"/>', wbx)
    dash_i = names.index('Dashboard') if 'Dashboard' in names else 0
    wbx = re.sub(r'<workbookView\b([^>]*?)/>', lambda m: '<workbookView' + re.sub(r'\s+activeTab="\d+"', '', m.group(1)) + f' activeTab="{dash_i}"/>', wbx)
    parts['xl/workbook.xml'] = wbx.encode('utf-8'); parts['xl/_rels/workbook.xml.rels'] = rels.encode('utf-8'); parts['[Content_Types].xml'] = ct.encode('utf-8')
    # 5) every other sheet: no stale cached numbers, Dashboard selected and scrolled to the top
    for nm, p, _ in sheets:
        if p not in parts or p == tpart: continue
        x = parts[p].decode('utf-8')
        if '<f' in x: x = _strip_cached(x)
        x = re.sub(r'\s+tabSelected="1"', '', x)
        if nm == 'Dashboard': x = re.sub(r'<sheetView\b([^>]*)>', lambda m: '<sheetView tabSelected="1"' + re.sub(r'\s+(?:tabSelected|topLeftCell)="[^"]*"', '', m.group(1)) + '>', x, count=1)
        parts[p] = x.encode('utf-8')
    ssp = 'xl/sharedStrings.xml'
    if ssp in parts:
        s = parts[ssp].decode('utf-8')
        s = s.replace('6. New data: paste over sheet "Jira (7)" keeping the same columns (up to row 2000).', f'6. New data: run jira_reporting.py (double-click) - it fills sheet "{target}" from the newest CSV in the input folder by column name (up to row 2000). Manual paste also works if you keep the same 11 columns.')
        s = s.replace('sheet "Jira (7)"', f'sheet "{target}"'); parts[ssp] = s.encode('utf-8')
    tmp = out_path.with_suffix('.tmp'); out_path.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED) as zout:
        for fn, data in parts.items():
            zi = infos.get(fn)
            if zi is not None: zi = deepcopy(zi); zi.compress_type = zipfile.ZIP_DEFLATED; zout.writestr(zi, data)
            else: zout.writestr(fn, data)
    os.replace(tmp, out_path)
    return {'rows': n, 'base': base.name, 'sheet': target, 'statuses_added': placed, 'columns': [(h, [csv_df.columns[i] for i in ids[:1]] or ['(not in CSV)']) for h, ids in zip(INPUT_HEADS, chosen)]}

# ================================================================= TRACKER WORKBOOK
def sty(ws, widths=None, heat=None):
    ws.freeze_panes = 'A2'; ws.sheet_view.showGridLines = False; ws.auto_filter.ref = ws.dimensions
    for c in ws[1]: c.fill = PatternFill('solid', fgColor=NAVY); c.font = Font(name='Aptos', bold=True, color='FFFFFF', size=10); c.alignment = Alignment(wrap_text=True, vertical='center')
    ws.row_dimensions[1].height = 30
    if widths:
        for c, v in widths.items(): ws.column_dimensions[c].width = v
    else:
        for i in range(1, ws.max_column + 1): ws.column_dimensions[get_column_letter(i)].width = min(38, max(12, max((len(str(ws.cell(r, i).value or '')) for r in range(1, min(ws.max_row, 40) + 1)), default=10) + 2))
    if ws.max_row > 2:   # heat-map only the numeric columns asked for (the old version coloured every text column)
        for L in heat or []: ws.conditional_formatting.add(f'{L}2:{L}{ws.max_row}', ColorScaleRule(start_type='min', start_color='FFFFFF', mid_type='percentile', mid_value=50, mid_color='FFF2CC', end_type='max', end_color='C6EFCE'))
def safe(v):
    if pd.isna(v) if not isinstance(v, (str, date, dict, list)) else False: return None
    return v
def table(ws, heads, rows):
    ws.append(list(heads))
    for r in rows: ws.append([safe(x) for x in r])
def hdr(c, fill=NAVY): c.fill = PatternFill('solid', fgColor=fill); c.font = Font(name='Aptos', bold=True, color='FFFFFF'); c.alignment = Alignment(wrap_text=True, vertical='center', horizontal='center')
def inp(c, fmt=None):
    c.fill = PatternFill('solid', fgColor='FFF2CC'); c.font = Font(name='Aptos', bold=True, color='0000FF'); c.alignment = Alignment(horizontal='center')
    if fmt: c.number_format = fmt

def add_input_reports(wb, raw_df, raw_name, t):
    """'Jira Input' view (same 11 columns as the pivot workbook) + clickable status drill-down."""
    rows, _ = input_rows(raw_df); jira = wb.create_sheet('Jira Input')
    table(jira, INPUT_HEADS, [[(v.to_pydatetime() if isinstance(v, pd.Timestamp) else v) for v in r] for r in rows])
    sty(jira, {'A': 21, 'B': 16, 'C': 70, 'D': 26, 'E': 26, 'F': 14, 'G': 22, 'H': 28, 'I': 24, 'J': 20, 'K': 32})
    for r in range(2, jira.max_row + 1): jira.cell(r, 10).number_format = 'dd-mmm-yyyy hh:mm'
    jira['A1'].comment = Comment('Refreshed from input CSV: ' + raw_name + '. Columns matched by header name; duplicate columns use the first non-blank value.', 'Jira Reporting Automation')
    detail = wb.create_sheet('Jira Status Detail'); detail.sheet_view.showGridLines = False
    summary = wb.create_sheet('Jira Status Summary', 1); summary.sheet_view.showGridLines = False
    summary.append(['Status Group', 'Tickets'])
    groups = ['Open', 'In Progress', 'Done', 'Unmapped']
    for cell in summary[1]: cell.fill = PatternFill('solid', fgColor=NAVY); cell.font = Font(bold=True, color='FFFFFF')
    for group in groups:
        subset = t[t['Status Group'] == group]; start = detail.max_row + 2
        detail.cell(start, 1, 'STATUS GROUP: ' + group + ' | ' + str(len(subset)) + ' tickets').font = Font(bold=True, color='FFFFFF', size=12)
        detail.cell(start, 1).fill = PatternFill('solid', fgColor=NAVY); detail.merge_cells(start_row=start, start_column=1, end_row=start, end_column=len(t.columns))
        for col, h in enumerate(t.columns, 1): detail.cell(start + 1, col, h).font = Font(bold=True, color='FFFFFF'); detail.cell(start + 1, col).fill = PatternFill('solid', fgColor=TEAL)
        for rr, (_, rec) in enumerate(subset.iterrows(), start + 2):
            for col, val in enumerate(rec.tolist(), 1): detail.cell(rr, col, safe(val))
        summary.append([group, len(subset)])
        cell = summary.cell(summary.max_row, 2); cell.hyperlink = f"#'Jira Status Detail'!A{start}"; cell.style = 'Hyperlink'
        cell.fill = PatternFill('solid', fgColor='C6EFCE' if group == 'Done' else ('FFF2CC' if group in ('Open', 'In Progress') else 'EAF1F8'))
    summary.append(['Total', len(t)]); summary.cell(summary.max_row, 1).font = Font(bold=True); summary.cell(summary.max_row, 2).font = Font(bold=True)
    summary.column_dimensions['A'].width = 24; summary.column_dimensions['B'].width = 16; summary.freeze_panes = 'A2'
    for i in range(1, detail.max_column + 1): detail.column_dimensions[get_column_letter(i)].width = min(38, max(13, len(str(t.columns[i - 1])) + 3))
    detail.column_dimensions['B'].width = 18; detail.column_dimensions['C'].width = 65; detail.freeze_panes = 'A2'
    for r in detail.iter_rows():
        for c in r:
            if isinstance(c.value, date): c.number_format = 'dd-mmm-yyyy'
    return [["'Jira Input' view refreshed", raw_name, len(raw_df), 'Same 11 columns as the pivot workbook; matched by header name; duplicate columns use first non-blank value'], ['Jira Status Summary', 'Status Group', len(groups), 'Ticket counts link to complete lists in Jira Status Detail']]

def add_productivity(wb, t, w, TC, prod, rdate, std, mapped):
    """'Daily Productivity' (pick a date / range) and 'Assignee Daily Log' (history). Everything is a live formula on Tickets + Worklogs."""
    ws = wb.create_sheet('Daily Productivity'); ws.sheet_view.showGridLines = False
    prod = prod.assign(_a=prod['Done'] + prod['Hours']).sort_values(['_a', 'Pending', 'Assignee'], ascending=[False, False, True]); N = len(prod); F, L = 10, 9 + N
    A, S, CD, CR = TC['Assignee'], TC['Status Group'], TC['Completed Date'], TC['Created']
    ws['A1'] = 'DAILY PRODUCTIVITY & TIME-LOG EFFICIENCY'; ws['A1'].font = Font(name='Aptos Display', size=20, bold=True, color='FFFFFF'); ws['A1'].fill = PatternFill('solid', fgColor=NAVY); ws.merge_cells('A1:J1'); ws.row_dimensions[1].height = 34
    ws['A2'] = ("Change the yellow cells - everything recalculates. Done / Closed = tickets completed in the period (Completed Date). Pending = assigned tickets created by the end date and not yet completed. "
                "Hours = time logged on the person's assigned tickets (or by the worklog author - see Time basis). Efficiency = hours / (standard hours x working days). "
                "Efficiency reflects logged time only; people who do not log work show 0 - it is not a performance rating.")
    ws.merge_cells('A2:J2'); ws['A2'].alignment = Alignment(wrap_text=True, vertical='top'); ws['A2'].font = Font(name='Aptos', size=9, color=GRAY); ws.row_dimensions[2].height = 50
    for col, lab in zip('ABCDEFG', ['From date', 'To date', 'Standard hours / day', 'Working days (Mon-Fri)', 'Time basis', 'Under target below', 'Above target over']):
        ws[col + '3'] = lab; ws[col + '3'].font = Font(name='Aptos', bold=True, color=GRAY, size=9); ws[col + '3'].alignment = Alignment(wrap_text=True, horizontal='center')
    ws['A4'] = rdate; inp(ws['A4'], 'dd-mmm-yyyy'); ws['B4'] = '=A4'; inp(ws['B4'], 'dd-mmm-yyyy'); ws['C4'] = std; inp(ws['C4'], '0.0')
    ws['D4'] = '=IF($B$4<$A$4,0,MAX(1,NETWORKDAYS($A$4,$B$4)))'; ws['D4'].alignment = Alignment(horizontal='center'); ws['D4'].font = Font(name='Aptos', bold=True)
    ws['E4'] = 'Assigned tickets'; inp(ws['E4']); ws['F4'] = 0.75; inp(ws['F4'], '0%'); ws['G4'] = 1.10; inp(ws['G4'], '0%')
    dv = DataValidation(type='list', formula1='"Assigned tickets,Logged by author"', allow_blank=False); ws.add_data_validation(dv); dv.add(ws['E4'])
    dv2 = DataValidation(type='date', operator='greaterThanOrEqual', formula1='$A$4'); dv2.error = 'To date must be on or after From date.'; ws.add_data_validation(dv2); dv2.add(ws['B4'])
    ws['A4'].comment = Comment('Default = snapshot date of the CSV (latest Updated date). Type any date, or =TODAY(). For a range (week/month) also change To date.', 'Jira Reporting Automation')
    ws['C4'].comment = Comment('Assumption supplied by the requester: 8 working hours per day.', 'Jira Reporting Automation')
    ws['E4'].comment = Comment('Assigned tickets: hours logged on tickets assigned to the person (always available).\nLogged by author: hours logged by the person themselves - needs author names in input/Worklog_Authors.csv.' + ('' if mapped else '\nNo author names are mapped yet, so this option shows 0.'), 'Jira Reporting Automation')
    ws['F4'].comment = Comment('Assumption: below 75% of the standard hours is flagged "Under target". Editable.', 'Jira Reporting Automation'); ws['G4'].comment = Comment('Assumption: above 110% of the standard hours is flagged "Above target". Editable.', 'Jira Reporting Automation')
    for col, lab in zip('ABCDEF', ['Done / Closed', 'Pending (end of period)', 'Completion %', 'Hours logged', 'Team efficiency', 'Active people']):
        ws[col + '5'] = lab; ws[col + '5'].font = Font(name='Aptos', bold=True, color=GRAY, size=9); ws[col + '5'].alignment = Alignment(wrap_text=True, horizontal='center')
    for col, f, fmt in [('A', '=B9', '0'), ('B', '=C9', '0'), ('C', '=E9', '0.0%'), ('D', '=F9', '0.0'), ('E', '=H9', '0.0%'), ('F', f'=SUMPRODUCT(($A${F}:$A${L}<>"(Unassigned)")*((($B${F}:$B${L}>0)+($F${F}:$F${L}>0))>0))', '0')]:
        ws[col + '6'] = f; ws[col + '6'].font = Font(name='Aptos', size=16, bold=True, color=BLUE); ws[col + '6'].fill = PatternFill('solid', fgColor='EAF1F8'); ws[col + '6'].number_format = fmt; ws[col + '6'].alignment = Alignment(horizontal='center')
    ws.row_dimensions[5].height = 26; ws.row_dimensions[6].height = 26; ws.row_dimensions[7].height = 6
    for j, h in enumerate(['Assignee', 'Done / Closed', 'Pending (end of period)', 'Workload (done + pending)', 'Completion %', 'Hours logged', 'Target hours', 'Efficiency vs target', 'Hours per done ticket', 'Time-log check'], 1): ws.cell(8, j, h); hdr(ws.cell(8, j))
    ws.row_dimensions[8].height = 46
    ws['A9'] = 'TEAM TOTAL'; ws['B9'] = f'=SUM(B{F}:B{L})'; ws['C9'] = f'=SUM(C{F}:C{L})'; ws['D9'] = '=B9+C9'; ws['E9'] = '=IF(D9=0,"",B9/D9)'; ws['F9'] = f'=SUM(F{F}:F{L})'
    ws['G9'] = '=$C$4*$D$4*$F$6'; ws['H9'] = '=IF(G9=0,"",F9/G9)'; ws['I9'] = '=IF(B9=0,"",F9/B9)'; ws['G9'].comment = Comment('Team target = active people (done > 0 or hours > 0) x standard hours x working days.', 'Jira Reporting Automation')
    for c in ws[9][:10]: c.font = Font(name='Aptos', bold=True); c.fill = PatternFill('solid', fgColor='DDE6F0')
    for i, name in enumerate(prod['Assignee'], F):
        ws.cell(i, 1, name)
        ws.cell(i, 2, f'=COUNTIFS(Tickets!${A}:${A},$A{i},Tickets!${S}:${S},"Done",Tickets!${CD}:${CD},">="&$A$4,Tickets!${CD}:${CD},"<="&$B$4)')
        ws.cell(i, 3, f'=COUNTIFS(Tickets!${A}:${A},$A{i},Tickets!${CR}:${CR},"<="&$B$4)-COUNTIFS(Tickets!${A}:${A},$A{i},Tickets!${S}:${S},"Done",Tickets!${CD}:${CD},"<="&$B$4)')
        ws.cell(i, 4, f'=B{i}+C{i}'); ws.cell(i, 5, f'=IF(D{i}=0,"",B{i}/D{i})')
        ws.cell(i, 6, f'=IF($E$4="Logged by author",SUMIFS(Worklogs!$G:$G,Worklogs!$E:$E,$A{i},Worklogs!$B:$B,">="&$A$4,Worklogs!$B:$B,"<="&$B$4),SUMIFS(Worklogs!$G:$G,Worklogs!$I:$I,$A{i},Worklogs!$B:$B,">="&$A$4,Worklogs!$B:$B,"<="&$B$4))')
        ws.cell(i, 7, f'=$C$4*$D$4'); ws.cell(i, 8, f'=IF(G{i}=0,"",F{i}/G{i})'); ws.cell(i, 9, f'=IF(B{i}=0,"",F{i}/B{i})')
        ws.cell(i, 10, f'=IF(AND(B{i}=0,F{i}=0),"",IF(F{i}=0,"No time logged",IF(H{i}<$F$4,"Under target",IF(H{i}>$G$4,"Above target","On target"))))')
    for r in range(9, L + 1):
        ws.cell(r, 5).number_format = '0.0%'; ws.cell(r, 8).number_format = '0.0%'; ws.cell(r, 6).number_format = '0.0'; ws.cell(r, 7).number_format = '0.0'; ws.cell(r, 9).number_format = '0.0'
        for c in (2, 3, 4, 5, 6, 7, 8, 9, 10): ws.cell(r, c).alignment = Alignment(horizontal='center')
    rng = f'A{F}:J{L}'
    ws.conditional_formatting.add(rng, FormulaRule(formula=[f'AND($B{F}=0,$C{F}=0,$F{F}=0)'], font=Font(color='A6A6A6')))
    for txt, bg, fg in [('Under target', 'FFF2CC', '9C5700'), ('Above target', 'DDEBF7', '1F4E78'), ('On target', 'E2F0D9', '006100'), ('No time logged', 'FCE4D6', '9C0006')]:
        ws.conditional_formatting.add(f'J{F}:J{L}', FormulaRule(formula=[f'$J{F}="{txt}"'], fill=PatternFill('solid', bgColor=bg, fgColor=bg), font=Font(color=fg, bold=True)))
    ws.auto_filter.ref = f'A8:J{L}'; ws.freeze_panes = 'B9'
    for c, wd in {'A': 28, 'B': 16, 'C': 16, 'D': 17, 'E': 18, 'F': 16, 'G': 16, 'H': 16, 'I': 16, 'J': 22}.items(): ws.column_dimensions[c].width = wd
    ws['A' + str(L + 2)] = 'Rows are ordered by activity on the snapshot date when the report was generated; use the filter arrows to re-sort or hide rows with no activity.'; ws['A' + str(L + 2)].font = Font(italic=True, color=GRAY, size=9)
    ch = BarChart(); ch.type = 'col'; ch.grouping = 'clustered'; ch.title = 'Done vs pending (first 12 rows)'; ch.height = 8; ch.width = 18; ch.style = 10
    ch.add_data(Reference(ws, min_col=2, max_col=3, min_row=8, max_row=min(L, F + 11)), titles_from_data=True); ch.set_categories(Reference(ws, min_col=1, min_row=F, max_row=min(L, F + 11))); ws.add_chart(ch, 'L3')
    # ---- history
    lg = wb.create_sheet('Assignee Daily Log')
    done = t[(t['Status Group'] == 'Done') & t['Completed Date'].notna()]
    pairs = set(zip(done['Completed Date'], done['Assignee'])) | (set(zip(w['Log Date'].dropna(), w['Assignee'])) if len(w) else set())
    pairs = sorted(pairs, key=lambda x: (-pd.Timestamp(x[0]).value, x[1]))
    lg.append(['Date', 'Assignee', 'Done / Closed', 'Pending (end of day)', 'Completion %', 'Hours logged', 'Efficiency vs standard hours', 'Hours per done ticket', 'Time-log check'])
    P = "'Daily Productivity'!"
    for i, (d, n) in enumerate(pairs, 2):
        lg.cell(i, 1, d); lg.cell(i, 2, n)
        lg.cell(i, 3, f'=COUNTIFS(Tickets!${A}:${A},$B{i},Tickets!${S}:${S},"Done",Tickets!${CD}:${CD},$A{i})')
        lg.cell(i, 4, f'=COUNTIFS(Tickets!${A}:${A},$B{i},Tickets!${CR}:${CR},"<="&$A{i})-COUNTIFS(Tickets!${A}:${A},$B{i},Tickets!${S}:${S},"Done",Tickets!${CD}:${CD},"<="&$A{i})')
        lg.cell(i, 5, f'=IF(C{i}+D{i}=0,"",C{i}/(C{i}+D{i}))')
        lg.cell(i, 6, f'=IF({P}$E$4="Logged by author",SUMIFS(Worklogs!$G:$G,Worklogs!$E:$E,$B{i},Worklogs!$B:$B,$A{i}),SUMIFS(Worklogs!$G:$G,Worklogs!$I:$I,$B{i},Worklogs!$B:$B,$A{i}))')
        lg.cell(i, 7, f'=IF({P}$C$4=0,"",F{i}/{P}$C$4)'); lg.cell(i, 8, f'=IF(C{i}=0,"",F{i}/C{i})')
        lg.cell(i, 9, f'=IF(AND(C{i}=0,F{i}=0),"",IF(F{i}=0,"No time logged",IF(G{i}<{P}$F$4,"Under target",IF(G{i}>{P}$G$4,"Above target","On target"))))')
        lg.cell(i, 1).number_format = 'ddd dd-mmm-yyyy'; lg.cell(i, 5).number_format = '0.0%'; lg.cell(i, 6).number_format = '0.0'; lg.cell(i, 7).number_format = '0.0%'; lg.cell(i, 8).number_format = '0.0'
    sty(lg, {'A': 18, 'B': 26, 'C': 14, 'D': 18, 'E': 14, 'F': 14, 'G': 20, 'H': 18, 'I': 20})
    return F, L, len(pairs)

def add_start_here(wb, info, order):
    ws = wb.create_sheet('Start Here'); ws.sheet_view.showGridLines = False
    ws['A1'] = 'JIRA REPORTING - START HERE'; ws['A1'].font = Font(name='Aptos Display', size=20, bold=True, color='FFFFFF'); ws['A1'].fill = PatternFill('solid', fgColor=NAVY); ws.merge_cells('A1:C1'); ws.row_dimensions[1].height = 36
    lines = [('Source CSV', info['csv']), ('Tickets in export', info['tickets']), ('Snapshot date', info['asof'].strftime('%d-%b-%Y')), ('Generated', info['generated']),
             ('How to refresh', 'Put the new Jira CSV in the input folder, then double-click jira_reporting.py (or Run_Reports.bat). All files in outputs/ are rebuilt together from that CSV.')]
    for i, (k, v) in enumerate(lines, 3):
        ws.cell(i, 1, k).font = Font(bold=True, color=GRAY); ws.cell(i, 2, v); ws.merge_cells(start_row=i, start_column=2, end_row=i, end_column=3); ws.cell(i, 2).alignment = Alignment(wrap_text=True, vertical='top', horizontal='left')
    ws.row_dimensions[7].height = 32
    r = 9
    for grp, items in order:
        ws.cell(r, 1, grp).font = Font(bold=True, color='FFFFFF'); ws.cell(r, 1).fill = PatternFill('solid', fgColor=TEAL); ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=3); r += 1
        for name, desc in items:
            c = ws.cell(r, 1, name); c.hyperlink = f"#'{name}'!A1"; c.style = 'Hyperlink'; ws.cell(r, 2, desc); ws.merge_cells(start_row=r, start_column=2, end_row=r, end_column=3); ws.cell(r, 2).alignment = Alignment(wrap_text=True, vertical='top'); r += 1
        r += 1
    ws.column_dimensions['A'].width = 28; ws.column_dimensions['B'].width = 60; ws.column_dimensions['C'].width = 60

def enhance_workbook(wb, t, a, prior_targets, TC, prod, rdate, std, mapped, info):
    """SLA rules, ageing, employee card with productivity, email drafts, charts."""
    PF, PL, nlog = add_productivity(wb, t, info['w'], TC, prod, rdate, std, mapped)
    rules = wb.create_sheet('SLA Rules'); rules.sheet_view.showGridLines = False
    rules['A1'] = 'SLA TARGET CONFIGURATION'; rules['A1'].font = Font(name='Aptos Display', size=18, bold=True, color='FFFFFF'); rules['A1'].fill = PatternFill('solid', fgColor=NAVY); rules.merge_cells('A1:H1')
    rules['A2'] = 'No contractual SLA targets were supplied. Enter confirmed target days by priority; ticket SLA Status formulas recalculate in Excel.'; rules.merge_cells('A2:H2'); rules['A2'].alignment = Alignment(wrap_text=True); rules.row_dimensions[2].height = 32
    for j, h in enumerate(['Priority', 'SLA Target (days)', 'Confirmed by', 'Confirmed date'], 1): c = rules.cell(3, j, h); c.fill = PatternFill('solid', fgColor=NAVY); c.font = Font(bold=True, color='FFFFFF')
    prior_targets = prior_targets or {}
    for i, q in enumerate(['Highest', 'High', 'Medium', 'Low'], 4): rules.cell(i, 1, q); rules.cell(i, 2, prior_targets.get(q)).fill = PatternFill('solid', fgColor='FFF2CC')
    for j, h in enumerate(['Age alert', 'Days', 'Basis'], 6): c = rules.cell(3, j, h); c.fill = PatternFill('solid', fgColor=NAVY); c.font = Font(bold=True, color='FFFFFF')
    for i, (label, days) in enumerate(zip(['Review 1', 'Review 2', 'Review 3'], AGE_ALERTS), 4): rules.cell(i, 6, label); rules.cell(i, 7, days).fill = PatternFill('solid', fgColor='EEF2F7'); rules.cell(i, 8, 'KPI age threshold')
    rules['A9'] = 'The 7 / 15 / 30 day review levels are copied from the reference workbook KPI age limits. They are aging alerts, not SLA targets or breach rules.'; rules.merge_cells('A9:H9'); rules['A9'].alignment = Alignment(wrap_text=True); rules.row_dimensions[9].height = 32
    for c, w_ in {'A': 22, 'B': 22, 'C': 22, 'D': 18, 'F': 18, 'G': 14, 'H': 24}.items(): rules.column_dimensions[c].width = w_
    ticket = wb['Tickets']; headers = TC['_headers']
    G, AS, AG, TG, SL = TC['Status Group'], TC['Assignee'], TC['Age (days)'], TC['SLA Target (days)'], TC['SLA Status']; PRI = TC['Priority']
    for r in range(2, ticket.max_row + 1):
        ticket[f'{TG}{r}'] = f"=IFERROR(VLOOKUP({PRI}{r},'SLA Rules'!$A$4:$B$7,2,FALSE),\"\")"
        ticket[f'{SL}{r}'] = f'=IF({G}{r}="Done","Resolved",IF(OR({TG}{r}="",{TG}{r}=0),"Target not configured",IF({AG}{r}>{TG}{r},"Breached","Within target")))'
    ticket.conditional_formatting.add(f'{SL}2:{SL}{ticket.max_row}', FormulaRule(formula=[f'{SL}2="Breached"'], fill=PatternFill('solid', fgColor='FCE4D6'), font=Font(color='9C0006', bold=True)))
    ticket.conditional_formatting.add(f'{SL}2:{SL}{ticket.max_row}', FormulaRule(formula=[f'{SL}2="Within target"'], fill=PatternFill('solid', fgColor='E2F0D9'), font=Font(color='006100')))
    status = wb.create_sheet('Status Mix'); table(status, ['Status Group', 'Tickets'], [(k, int((t['Status Group'] == k).sum())) for k in ['Open', 'In Progress', 'Done', 'Unmapped']]); sty(status, {'A': 20, 'B': 14})
    buckets = ['0–1 days', '2–3 days', '4–7 days', '8–14 days', '15–29 days', '30–59 days', '60–89 days', '90+ days', 'Age unavailable']
    ag = wb.create_sheet('Ageing'); table(ag, ['Age bucket', 'Open', 'In Progress', 'Done', 'Pending total', '% pending', 'Highest', 'High', 'Medium', 'Low'], [])
    npend = int((t['Status Group'] != 'Done').sum())
    for b in buckets:
        sub = t[t['Age Bucket'] == b]; pending = int((sub['Status Group'] != 'Done').sum())
        ag.append([b, int((sub['Status Group'] == 'Open').sum()), int((sub['Status Group'] == 'In Progress').sum()), int((sub['Status Group'] == 'Done').sum()), pending, pending / npend if npend else 0] + [int(((sub['Status Group'] != 'Done') & (sub['Priority'] == q)).sum()) for q in ['Highest', 'High', 'Medium', 'Low']])
    sty(ag, {'A': 20, 'B': 13, 'C': 16, 'D': 13, 'E': 16, 'F': 15, 'G': 13, 'H': 13, 'I': 13, 'J': 13})
    for r in range(2, ag.max_row + 1): ag.cell(r, 6).number_format = '0.0%'
    ag['A13'] = 'AGE REVIEW THRESHOLDS'; ag['A13'].font = Font(bold=True, color=TEAL)
    for j, h in enumerate(['Review threshold', 'Days', 'Pending tickets above', 'Share of pending'], 1): c = ag.cell(14, j, h); c.fill = PatternFill('solid', fgColor=NAVY); c.font = Font(bold=True, color='FFFFFF')
    for r, (label, rule_row) in enumerate(zip(['Review 1', 'Review 2', 'Review 3'], [4, 5, 6]), 15):
        ag.cell(r, 1, label); ag.cell(r, 2, "='SLA Rules'!G" + str(rule_row))
        ag.cell(r, 3, f'=COUNTIFS(Tickets!${G}:${G},"<>Done",Tickets!${AG}:${AG},">"&B{r})')
        ag.cell(r, 4, f'=IFERROR(C{r}/SUMPRODUCT(--(Tickets!${G}$2:${G}${ticket.max_row}<>"Done")),0)'); ag.cell(r, 4).number_format = '0.0%'   # fixed: the old whole-column COUNTIF counted ~1M blank cells
    agechart = BarChart(); agechart.type = 'bar'; agechart.grouping = 'stacked'; agechart.overlap = 100; agechart.title = 'Pending tickets by age bucket'; agechart.x_axis.title = 'Tickets'; agechart.y_axis.title = 'Age bucket'; agechart.height = 7.5; agechart.width = 15; agechart.style = 12
    agechart.add_data(Reference(ag, min_col=2, max_col=3, min_row=1, max_row=ag.max_row), titles_from_data=True); agechart.set_categories(Reference(ag, min_col=1, min_row=2, max_row=ag.max_row)); ag.add_chart(agechart, 'L2')
    # ---- employee card
    emp = wb.create_sheet('Employee Report Card'); emp.sheet_view.showGridLines = False
    emp['A1'] = 'EMPLOYEE REPORT CARD'; emp['A1'].font = Font(name='Aptos Display', size=20, bold=True, color='FFFFFF'); emp['A1'].fill = PatternFill('solid', fgColor=NAVY); emp.merge_cells('A1:H1')
    emp['A2'] = 'Select employee'; emp['A2'].font = Font(bold=True, color=GRAY); emp['B2'] = str(a.iloc[0]['Assignee']) if len(a) else ''
    wb.defined_names.add(DefinedName('EmployeeList', attr_text="'Assignee Summary'!$A$2:$A$" + str(len(a) + 1)))
    dv = DataValidation(type='list', formula1='=EmployeeList', allow_blank=False); dv.error = 'Select an assignee from the list.'; emp.add_data_validation(dv); dv.add(emp['B2'])
    detail = wb.create_sheet('Employee Detail Library'); detail.sheet_view.showGridLines = False
    idx = wb.create_sheet('Employee Index'); idx.sheet_state = 'hidden'
    idx.append(['Employee', 'All tickets row', 'Completed row', 'Pending row', 'Monthly row', 'Daily row'])
    for cell in idx[1]: cell.font = Font(bold=True, color='FFFFFF'); cell.fill = PatternFill('solid', fgColor=NAVY)
    names = list(a['Assignee'].astype(str)) if len(a) else []
    detail_headers = list(t.columns)
    for name in names:
        sub = t[t['Assignee'].astype(str) == name].copy(); sections = []
        for label, frame in [('All tickets', sub), ('Completed tickets', sub[sub['Status Group'] == 'Done']), ('Pending tickets', sub[sub['Status Group'] != 'Done'])]:
            start = detail.max_row + 2
            detail.cell(start, 1, 'EMPLOYEE: ' + name + ' | ' + label).font = Font(bold=True, color='FFFFFF'); detail.cell(start, 1).fill = PatternFill('solid', fgColor=NAVY)
            detail.merge_cells(start_row=start, start_column=1, end_row=start, end_column=len(detail_headers))
            for j, h in enumerate(detail_headers, 1): detail.cell(start + 1, j, h).font = Font(bold=True, color='FFFFFF'); detail.cell(start + 1, j).fill = PatternFill('solid', fgColor=TEAL)
            for rr, (_, rec) in enumerate(frame.iterrows(), start + 2):
                for j, val in enumerate(rec.tolist(), 1):
                    if val is None or (isinstance(val, float) and pd.isna(val)): val = None
                    elif isinstance(val, pd.Timestamp): val = val.to_pydatetime()
                    detail.cell(rr, j, val)
                    if isinstance(val, date): detail.cell(rr, j).number_format = 'dd-mmm-yyyy'
            sections.append(start + 1)
        trends = []
        for label, fmt in [('Monthly trend', '%Y-%m'), ('Daily trend', '%Y-%m-%d')]:
            created = sub['Created'].dropna().apply(lambda x: x.strftime(fmt)).value_counts().to_dict()
            resolved = sub[sub['Status Group'] == 'Done']['Completed Date'].dropna().apply(lambda x: x.strftime(fmt)).value_counts().to_dict()
            keyset = sorted(set(created) | set(resolved))
            start = detail.max_row + 2; detail.cell(start, 1, 'EMPLOYEE: ' + name + ' | ' + label).font = Font(bold=True, color='FFFFFF'); detail.cell(start, 1).fill = PatternFill('solid', fgColor=NAVY); detail.merge_cells(start_row=start, start_column=1, end_row=start, end_column=3)
            for j, h in enumerate(['Period', 'Created', 'Completed'], 1): detail.cell(start + 1, j, h).font = Font(bold=True, color='FFFFFF'); detail.cell(start + 1, j).fill = PatternFill('solid', fgColor=TEAL)
            for rr, k in enumerate(keyset, start + 2): detail.cell(rr, 1, k); detail.cell(rr, 2, int(created.get(k, 0))); detail.cell(rr, 3, int(resolved.get(k, 0)))
            trends.append(start + 1)
        idx.append([name, *sections, *trends])
    for j in range(1, len(detail_headers) + 1): detail.column_dimensions[get_column_letter(j)].width = min(32, max(13, len(str(detail_headers[j - 1])) + 2))
    for j, wid in {'A': 20, 'B': 56, 'C': 18}.items(): detail.column_dimensions[j].width = max(detail.column_dimensions[j].width or 0, wid)
    EI = "'Employee Index'!"; M = f'MATCH($B$2,{EI}$A:$A,0)'
    cards = [('Tickets', f'=HYPERLINK("#\'Employee Detail Library\'!A"&INDEX({EI}$B:$B,{M}),COUNTIF(Tickets!${AS}:${AS},$B$2))'),
             ('Completed', f'=HYPERLINK("#\'Employee Detail Library\'!A"&INDEX({EI}$C:$C,{M}),COUNTIFS(Tickets!${AS}:${AS},$B$2,Tickets!${G}:${G},"Done"))'),
             ('Pending', f'=HYPERLINK("#\'Employee Detail Library\'!A"&INDEX({EI}$D:$D,{M}),COUNTIFS(Tickets!${AS}:${AS},$B$2,Tickets!${G}:${G},"<>Done"))'), ('Completion rate', '=IFERROR(C5/A5,0)')]
    for i, (lab, formula) in enumerate(cards):
        col = 1 + i * 2; emp.cell(4, col, lab).font = Font(bold=True, color=GRAY); emp.cell(5, col, formula).font = Font(size=17, bold=True, color=BLUE); emp.cell(5, col).fill = PatternFill('solid', fgColor='EAF1F8')
    emp['G5'].number_format = '0.0%'
    emp['A7'] = 'Hours on assigned tickets'; emp['A7'].font = Font(bold=True, color=GRAY); emp['A8'] = '=SUMIFS(Worklogs!$G:$G,Worklogs!$I:$I,$B$2)'; emp['A8'].font = Font(size=16, bold=True, color=TEAL); emp['A8'].number_format = '0.0'
    emp['C7'] = 'Worklog entries on assigned tickets'; emp['C7'].font = Font(bold=True, color=GRAY); emp['C8'] = '=COUNTIF(Worklogs!$I:$I,$B$2)'; emp['C8'].font = Font(size=16, bold=True, color=GOLD)
    emp['E7'] = 'SLA summary'; emp['E7'].font = Font(bold=True, color=GRAY); emp['E8'] = f'=COUNTIFS(Tickets!${AS}:${AS},$B$2,Tickets!${SL}:${SL},"Breached")&" breached; "&COUNTIFS(Tickets!${AS}:${AS},$B$2,Tickets!${SL}:${SL},"Target not configured")&" target unset"'; emp['E8'].font = Font(size=12, bold=True, color=GOLD)
    if mapped: emp['G7'] = 'Hours logged as author'; emp['G7'].font = Font(bold=True, color=GRAY); emp['G8'] = '=SUMIFS(Worklogs!$G:$G,Worklogs!$E:$E,$B$2)'; emp['G8'].font = Font(size=16, bold=True, color=TEAL); emp['G8'].number_format = '0.0'
    emp['A10'] = 'Click Tickets, Completed, or Pending above to open the full list. Detailed month and day activity is available below.'; emp['A10'].font = Font(bold=True, color=TEAL); emp.merge_cells('A10:H10')
    emp['A11'] = f'=HYPERLINK("#\'Employee Detail Library\'!A"&INDEX({EI}$E:$E,{M}),"Open monthwise report")'; emp['C11'] = f'=HYPERLINK("#\'Employee Detail Library\'!A"&INDEX({EI}$F:$F,{M}),"Open daily report")'
    DP = "'Daily Productivity'!"; look = lambda col: f'=IFERROR(INDEX({DP}${col}${PF}:${col}${PL},MATCH($B$2,{DP}$A${PF}:$A${PL},0)),"")'
    emp['A13'] = 'SELECTED PERIOD'; emp['A13'].font = Font(bold=True, color='FFFFFF'); emp['A13'].fill = PatternFill('solid', fgColor=TEAL); emp.merge_cells('A13:H13')
    emp['A14'] = f'="Period: "&TEXT({DP}$A$4,"dd-mmm-yyyy")&IF({DP}$B$4<>{DP}$A$4," to "&TEXT({DP}$B$4,"dd-mmm-yyyy"),"")&"   |   hours basis: "&{DP}$E$4&"   |   change dates in sheet Daily Productivity"'; emp['A14'].font = Font(italic=True, color=GRAY); emp.merge_cells('A14:H14')
    for i, (lab, col, fmt) in enumerate([('Done / Closed', 'B', '0'), ('Pending (end of period)', 'C', '0'), ('Completion %', 'E', '0.0%'), ('Hours logged', 'F', '0.0')]):
        c = 1 + i * 2; emp.cell(15, c, lab).font = Font(bold=True, color=GRAY); emp.cell(16, c, look(col)).font = Font(size=17, bold=True, color=BLUE); emp.cell(16, c).fill = PatternFill('solid', fgColor='EAF1F8'); emp.cell(16, c).number_format = fmt
    for i, (lab, col, fmt) in enumerate([('Efficiency vs standard hours', 'H', '0.0%'), ('Hours per done ticket', 'I', '0.0'), ('Time-log check', 'J', '@')]):
        c = 1 + i * 2; emp.cell(18, c, lab).font = Font(bold=True, color=GRAY); emp.cell(19, c, look(col)).font = Font(size=17, bold=True, color=TEAL); emp.cell(19, c).fill = PatternFill('solid', fgColor='EAF1F8'); emp.cell(19, c).number_format = fmt
    emp.freeze_panes = 'A12'; emp.column_dimensions['A'].width = 27; emp.column_dimensions['B'].width = 40
    for c in range(3, 9): emp.column_dimensions[get_column_letter(c)].width = 20
    emp['B2'].fill = PatternFill('solid', fgColor='FFF2CC'); emp['B2'].font = Font(bold=True, color='1F2937')
    # ---- email drafts
    mail = wb.create_sheet('Email Drafts'); mail.sheet_view.showGridLines = False
    mail.append(['Employee', 'Draft type', 'To (fill from directory)', 'Subject', 'Email body'])
    for cell in mail[1]: cell.font = Font(bold=True, color='FFFFFF'); cell.fill = PatternFill('solid', fgColor=NAVY)
    for name in names:
        if name == '(Unassigned)': continue
        sub = t[t['Assignee'].astype(str) == name]; done = sub[sub['Status Group'] == 'Done']; pending = sub[sub['Status Group'] != 'Done'].sort_values('Age (days)', ascending=False, na_position='last')
        hrs = float(a.loc[a['Assignee'].astype(str) == name, 'Hours_assigned'].iloc[0]) if (a['Assignee'].astype(str) == name).any() else 0.0
        donekeys = ', '.join(done['Issue Key'].astype(str).head(8)) or 'No completed tickets in this export'; pendkeys = ', '.join(pending['Issue Key'].astype(str).head(10)) or 'No pending tickets in this export'
        mail.append([name, 'Appreciation / appraisal', '', 'Appreciation for your Jira delivery', f"Hello {name},\n\nThank you for your work during this reporting period. The current Jira export shows {len(done)} completed ticket(s) out of {len(sub)} assigned ({(len(done) / len(sub) * 100 if len(sub) else 0):.1f}% completion), with {hrs:.1f} hour(s) logged on those tickets. Completed examples: {donekeys}.\n\nPlease review these figures for context and add any accomplishments or work not represented in Jira before using this as an appraisal input.\n\nRegards,\n[Manager name]"])
        mail.append([name, 'Pending action', '', 'Action requested: Jira items pending', f"Hello {name},\n\nPlease review the Jira items currently assigned to you and still not in a Done status. There are {len(pending)} pending item(s) in this export. Oldest items are listed first where age is available: {pendkeys}.\n\nFor each item, please update the Jira status, next action, and due date (if applicable), or note any blocker and the support needed. The export does not define contractual SLA targets, so this message is an action follow-up rather than an SLA breach notice.\n\nRegards,\n[Manager name]"])
    for col, width in {'A': 25, 'B': 27, 'C': 34, 'D': 48, 'E': 110}.items(): mail.column_dimensions[col].width = width
    for rr in range(2, mail.max_row + 1): mail.row_dimensions[rr].height = 128; mail.cell(rr, 5).alignment = Alignment(wrap_text=True, vertical='top')
    if mail.max_row > 1: mail.auto_filter.ref = f'A1:E{mail.max_row}'; mail.freeze_panes = 'A2'
    dash = wb['Dashboard']; dash.add_chart(deepcopy(agechart), 'I30')
    mix = DoughnutChart(); mix.title = 'Ticket status mix'; mix.holeSize = 58; mix.height = 7.5; mix.width = 15; mix.style = 10; mix.add_data(Reference(status, min_col=2, min_row=1, max_row=5), titles_from_data=True); mix.set_categories(Reference(status, min_col=1, min_row=2, max_row=5)); dash.add_chart(mix, 'A30')
    for c in dash._charts: c.style = 13
    # period KPI cards on the Dashboard, linked to Daily Productivity
    dash['J2'] = '="Selected period: "&TEXT(' + DP + '$A$4,"dd-mmm-yyyy")&IF(' + DP + '$B$4<>' + DP + '$A$4," to "&TEXT(' + DP + '$B$4,"dd-mmm-yyyy"),"")'; dash['J2'].font = Font(bold=True, color=TEAL)
    for lab, ref, fmt, rr, cc in [('Done / closed', 'A6', '0', 3, 10), ('Pending (end of period)', 'B6', '0', 3, 12), ('Hours logged', 'D6', '0.0', 6, 10), ('Team efficiency vs 8h', 'E6', '0.0%', 6, 12)]:
        dash.cell(rr, cc, lab).font = Font(bold=True, color=GRAY); dash.cell(rr + 1, cc, '=' + DP + ref).font = Font(size=20, bold=True, color=TEAL); dash.cell(rr + 1, cc).fill = PatternFill('solid', fgColor='EAF1F8'); dash.cell(rr + 1, cc).number_format = fmt
    return names, nlog

def make_xlsx(path, raw_df, raw_name, t, w, p, a, daily, monthly, mapping, quality, prod, rdate, std, info):
    prior_targets = {}
    if Path(path).exists():
        try:
            old = load_workbook(path, data_only=True, read_only=True)
            if 'SLA Rules' in old.sheetnames:
                for row in old['SLA Rules'].iter_rows(min_row=4, max_row=7, min_col=1, max_col=2, values_only=True):
                    if row[0] and row[1] not in (None, ''): prior_targets[str(row[0])] = row[1]
            old.close()
        except Exception: pass
    mapped = bool(len(w) and w['Mapped'].any())
    wb = Workbook(); wb.calculation.fullCalcOnLoad = True; wb.calculation.forceFullCalc = True; wb.calculation.calcMode = 'auto'; dash = wb.active; dash.title = 'Dashboard'; dash.sheet_view.showGridLines = False
    dash['A1'] = 'JIRA REPORTING | CURRENT EXPORT'; dash.merge_cells('A1:H1'); dash['A1'].font = Font(name='Aptos Display', size=20, bold=True, color='FFFFFF'); dash['A1'].fill = PatternFill('solid', fgColor=NAVY); dash.row_dimensions[1].height = 38
    k = [('Tickets', len(t)), ('Done', int((t['Status Group'] == 'Done').sum())), ('Open / active', len(p)), ('Aged >30 days', int(((t['Age (days)'] > 30) & (t['Status Group'] != 'Done')).sum())), ('Worklog entries', len(w)), ('Recorded hours', round(float(w['Hours'].sum()) if len(w) else 0, 1))]
    for i, (label, n) in enumerate(k):
        r = 3 + (i // 3) * 3; c = 1 + (i % 3) * 3; dash.cell(r, c, label).font = Font(bold=True, color=GRAY); dash.cell(r + 1, c, n).font = Font(size=20, bold=True, color=BLUE); dash.cell(r + 1, c).fill = PatternFill('solid', fgColor='EAF1F8')
    dash['A10'] = 'Snapshot reference'; dash['B10'] = ASOF; dash['B10'].number_format = 'dd-mmm-yyyy'; dash['A11'] = 'SLA breach count requires confirmed targets in SLA Rules; age alerts are review flags, not contractual SLAs.'; dash.merge_cells('A11:N11')
    tr = wb.create_sheet('Daily Trend'); table(tr, ['Date', 'Created', 'Completed'], [(d, v['Created'], v['Completed']) for d, v in sorted(daily.items())]); sty(tr, {'A': 16, 'B': 14, 'C': 14}, heat=['B', 'C'])
    mo = wb.create_sheet('Monthly Trend'); table(mo, ['Month', 'Created', 'Completed'], [(k_, v['Created'], v['Completed']) for k_, v in sorted(monthly.items())]); sty(mo, {'A': 16, 'B': 14, 'C': 14}, heat=['B', 'C'])
    ch = LineChart(); ch.title = 'Daily created vs completed'; ch.y_axis.title = 'Tickets'; ch.height = 8; ch.width = 16; ch.style = 13
    if tr.max_row > 1: ch.add_data(Reference(tr, min_col=2, max_col=3, min_row=1, max_row=tr.max_row), titles_from_data=True); ch.set_categories(Reference(tr, min_col=1, min_row=2, max_row=tr.max_row)); dash.add_chart(ch, 'A13')
    ch2 = BarChart(); ch2.type = 'col'; ch2.title = 'Monthly created vs completed'; ch2.y_axis.title = 'Tickets'; ch2.height = 8; ch2.width = 15; ch2.style = 10
    if mo.max_row > 1: ch2.add_data(Reference(mo, min_col=2, max_col=3, min_row=1, max_row=mo.max_row), titles_from_data=True); ch2.set_categories(Reference(mo, min_col=1, min_row=2, max_row=mo.max_row)); dash.add_chart(ch2, 'I13')
    for c in 'ABCDEFGHIJKLMN': dash.column_dimensions[c].width = 15
    t = t.copy()
    def bucket(age):
        if age is None or pd.isna(age): return 'Age unavailable'
        if age <= 1: return '0–1 days'
        if age <= 3: return '2–3 days'
        if age <= 7: return '4–7 days'
        if age <= 14: return '8–14 days'
        if age <= 29: return '15–29 days'
        if age <= 59: return '30–59 days'
        if age <= 89: return '60–89 days'
        return '90+ days'
    t['Age Bucket'] = t['Age (days)'].apply(bucket)
    t['Age Alert'] = t.apply(lambda r: 'Resolved' if r['Status Group'] == 'Done' else ('Age unavailable' if r['Age (days)'] is None or pd.isna(r['Age (days)']) else ('>30 days' if r['Age (days)'] > 30 else ('>15 days' if r['Age (days)'] > 15 else ('>7 days' if r['Age (days)'] > 7 else 'Within 7 days')))), axis=1)
    t['SLA Target (days)'] = None; t['SLA Status'] = ['Resolved' if r['Status Group'] == 'Done' else 'Target not configured' for _, r in t.iterrows()]
    def due_status(r):
        if r['Status Group'] == 'Done': return 'Completed'
        d = r['Due Date']
        if not d or pd.isna(d): return 'No due date'
        if d < ASOF: return 'Overdue due date'
        if (d - ASOF).days <= 3: return 'Due within 3 days'
        return 'Future due date'
    t['Due Date Status'] = t.apply(due_status, axis=1)
    tk = wb.create_sheet('Tickets'); table(tk, list(t.columns), t.itertuples(index=False, name=None)); sty(tk)
    heads = list(t.columns); TC = {h: get_column_letter(i) for i, h in enumerate(heads, 1)}; TC['_headers'] = heads
    pcols = ['Issue Key', 'Summary', 'Assignee', 'Status', 'Priority', 'Age (days)', 'Created', 'Due Date', 'Suggested Action', 'Pending Action', 'Dependency Team', 'Dependency Details', 'Action Taken', 'Follow-up Date', 'Remarks', 'Manual Input Match']
    table(wb.create_sheet('Pending Actions'), pcols, p[pcols].itertuples(index=False, name=None)); sty(wb['Pending Actions'])
    acols = ['Assignee', 'Tickets', 'Done', 'Pending', 'Completion', 'Hours_assigned', 'Entries_assigned', 'Tickets_with_worklogs']; aheads = ['Assignee', 'Tickets', 'Done', 'Pending', 'Completion %', 'Hours on assigned tickets', 'Worklog entries on assigned tickets', 'Tickets with worklogs']
    if mapped: acols += ['Hours_author', 'Entries_author']; aheads += ['Hours logged as author (named)', 'Entries as author (named)']
    asum = wb.create_sheet('Assignee Summary'); table(asum, aheads, a[acols].itertuples(index=False, name=None)); sty(asum, heat=['D'])
    for r in range(2, asum.max_row + 1): asum.cell(r, 5).number_format = '0.0%'; asum.cell(r, 6).number_format = '0.0'
    wcols = ['Issue Key', 'Log Date', 'Date Text', 'Author ID', 'Person', 'Seconds', 'Hours', 'Summary', 'Assignee']
    table(wb.create_sheet('Worklogs'), wcols, w[wcols].itertuples(index=False, name=None) if len(w) else []); sty(wb['Worklogs'])
    ref_notes = [['Reference workbook', 'JIRA_Status_Dynamic_Pivot_v3.xlsx / KPI % age limits', '7, 15, 30', 'Applied as age review flags only; no contractual SLA target durations found'], ['SLA target rules', 'Not supplied', '0 initially configured', 'Priority target cells remain blank until confirmed']]
    ref_notes += add_input_reports(wb, raw_df, raw_name, t)
    src = t[t['Status Group'] == 'Done']['Completed Source'].value_counts()
    ref_notes += [['Completed Date source', k_, int(v), 'Done tickets: Resolved date, else Done Date field, else when the status category last changed'] for k_, v in src.items()]
    ref_notes += [['Status Map', n_, 1, 'Status not in the pivot workbook Status Map - added with the Jira status category'] for n_, _g in info['status_added']]
    nm = int(w[['Author ID', 'Mapped']].drop_duplicates()['Mapped'].sum()) if len(w) else 0; na = int(w['Author ID'].nunique()) if len(w) else 0
    cov = float(w.loc[w['Mapped'], 'Hours'].sum() / w['Hours'].sum()) if len(w) and w['Hours'].sum() else 0
    ref_notes += [['Worklog author names', f'{nm} of {na} author IDs mapped', na, f'{cov:.0%} of logged hours attributed to named authors. Fill input/Worklog_Authors.csv to add names. Productivity defaults to hours on assigned tickets.']]
    ws = wb.create_sheet('Mapping & QA'); table(ws, ['Field / check', 'Source column(s) / row', 'Count', 'Result'], mapping + ref_notes + quality); sty(ws)
    info['w'] = w
    names, nlog = enhance_workbook(wb, t, a, prior_targets, TC, prod, rdate, std, mapped, info)
    order = [('DAILY TRACKING', [('Dashboard', 'KPIs, trends and status mix'), ('Daily Productivity', 'Done/closed, pending, hours logged and efficiency vs 8 hours per assignee - pick any date or range'), ('Employee Report Card', 'One employee: tickets, completion, hours, selected-period productivity'), ('Assignee Daily Log', 'Day-by-day history per assignee')]),
             ('PENDING & FOLLOW-UP', [('Pending Actions', 'Every open ticket with suggested action and note columns (notes are kept on re-run)'), ('Assignee Summary', 'Tickets, done, pending, completion % and hours per assignee'), ('Ageing', 'Pending tickets by age'), ('Email Drafts', 'Copy-ready appreciation / follow-up messages'), ('SLA Rules', 'Enter confirmed SLA days (kept on re-run)')]),
             ('DATA & CHECKS', [('Tickets', 'All tickets, normalised'), ('Worklogs', 'Every worklog entry'), ('Jira Input', 'The 11 pivot columns, matched by header name'), ('Jira Status Summary', 'Counts per status group (click to open list)'), ('Jira Status Detail', 'Full ticket lists per status group'), ('Employee Detail Library', 'Per-employee ticket lists'), ('Daily Trend', 'Created vs completed per day'), ('Monthly Trend', 'Created vs completed per month'), ('Status Mix', 'Status group counts'), ('Mapping & QA', 'Column mapping, assumptions and data checks')])]
    add_start_here(wb, info, order)
    seq = ['Start Here', 'Dashboard', 'Daily Productivity', 'Employee Report Card', 'Assignee Summary', 'Pending Actions', 'Ageing', 'Email Drafts', 'Tickets', 'Worklogs', 'Assignee Daily Log', 'Daily Trend', 'Monthly Trend', 'Status Mix', 'Jira Status Summary', 'Jira Status Detail', 'Employee Detail Library', 'Jira Input', 'SLA Rules', 'Mapping & QA', 'Employee Index']
    wb._sheets = [wb[n] for n in seq] + [s for s in wb._sheets if s.title not in seq]
    colors = {'Start Here': '2563EB', 'Dashboard': '2563EB', 'Daily Productivity': '2563EB', 'Employee Report Card': '2563EB', 'Assignee Daily Log': '2563EB', 'Pending Actions': 'D97706', 'Assignee Summary': 'D97706', 'Ageing': 'D97706', 'Email Drafts': 'D97706', 'SLA Rules': 'D97706'}
    for s in wb._sheets: s.sheet_properties.tabColor = colors.get(s.title, '94A3B8'); s.sheet_view.tabSelected = (s.title == 'Start Here')
    wb.active = 0
    wb.calculation.fullCalcOnLoad = True; wb.calculation.forceFullCalc = True; wb.calculation.calcMode = 'auto'
    for sh in ['Tickets', 'Pending Actions', 'Worklogs', 'Daily Trend', 'Jira Input']:
        for row in wb[sh].iter_rows(min_row=2):
            for c in row:
                if isinstance(c.value, date) and sh != 'Jira Input': c.number_format = 'dd-mmm-yyyy'
    tmp = Path(str(path) + '.tmp'); wb.save(tmp); os.replace(tmp, path)

# ================================================================= DECKS / MARKDOWN / EMAILS
def addtext(slide, text, x, y, w, h, size=16, bold=False, color=NAVY):
    box = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h)); tf = box.text_frame; tf.word_wrap = True; p = tf.paragraphs[0]; p.text = str(text); p.font.name = 'Aptos'; p.font.size = Pt(size); p.font.bold = bold; p.font.color.rgb = RGBColor.from_string(color); return box
def slide(prs, title, sub):
    s = prs.slides.add_slide(prs.slide_layouts[6]); s.background.fill.solid(); s.background.fill.fore_color.rgb = RGBColor.from_string('F3F6FA')
    addtext(s, title, .6, .42, 12, .55, 27, True, NAVY); addtext(s, sub, .62, 1.04, 12, .34, 11, False, GRAY); return s
def metric(s, x, y, n, label, color=BLUE):
    sh = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(2.8), Inches(1.05)); sh.fill.solid(); sh.fill.fore_color.rgb = RGBColor.from_string('FFFFFF'); sh.line.color.rgb = RGBColor.from_string('D9E2EF')
    addtext(s, n, x + .15, y + .12, 2.4, .42, 23, True, color); addtext(s, label, x + .15, y + .62, 2.4, .25, 10, False, GRAY)
def active_rows(prod, n=9):
    p = prod.assign(_a=prod['Done'] + prod['Hours']); act = p[p['_a'] > 0]
    return (act if len(act) else p).sort_values(['_a', 'Pending'], ascending=False).head(n)
def make_synopsis(path, t, w, p, a, monthly, prod, rdate, std):
    prs = Presentation(); prs.slide_width = Inches(13.33); prs.slide_height = Inches(7.5)
    s = prs.slides.add_slide(prs.slide_layouts[6]); s.background.fill.solid(); s.background.fill.fore_color.rgb = RGBColor.from_string(NAVY); addtext(s, 'Jira delivery & workload synopsis', .8, 1.35, 12, .8, 34, True, 'FFFFFF'); addtext(s, f'Current export | Snapshot reference: {ASOF:%d %b %Y}', .85, 2.35, 11, .4, 16, False, 'CBD5E1'); addtext(s, 'Ticket flow, pending actions and recorded worklogs', .85, 5.8, 11, .5, 17, False, 'FFFFFF')
    s = slide(prs, 'Executive snapshot', 'Counts follow the Status Map (Jira status category by default); worklog time is separate from assignee workload.')
    vals = [(len(t), 'Tickets', BLUE), (int((t['Status Group'] == 'Done').sum()), 'Done category', TEAL), (len(p), 'Not in Done category', GOLD), (round(float(w['Hours'].sum()) if len(w) else 0, 1), 'Recorded worklog hours', '475569')]
    for i, (n, l, c) in enumerate(vals): metric(s, .65 + 3.12 * i, 2, n, l, c)
    addtext(s, f'{len(w)} parsed worklog entries from {w["Author ID"].nunique() if len(w) else 0} worklog authors.', .8, 4.1, 11.5, .6, 15)
    s = slide(prs, f'Daily delivery & time log - {rdate:%d %b %Y}', f'Done/closed that day, tickets still pending, hours logged on assigned tickets and efficiency against {std:g} working hours. Time-log based, not a performance rating.' + (f' Export taken {SNAP_TS:%H:%M}, so this day may be incomplete.' if (SNAP_TS is not None and SNAP_TS.date() == rdate) else ''))
    addtext(s, 'Assignee', .8, 1.55, 3, .3, 11, True, GRAY); addtext(s, 'Done / closed', 4.0, 1.55, 1.6, .3, 11, True, GRAY); addtext(s, 'Pending', 5.7, 1.55, 1.3, .3, 11, True, GRAY); addtext(s, 'Completion', 7.0, 1.55, 1.5, .3, 11, True, GRAY); addtext(s, 'Hours', 8.6, 1.55, 1.2, .3, 11, True, GRAY); addtext(s, f'Efficiency vs {std:g}h', 9.8, 1.55, 2.5, .3, 11, True, GRAY)
    y = 1.95
    for _, r in active_rows(prod).iterrows():
        addtext(s, r.Assignee, .8, y, 3.2, .3, 12, True); addtext(s, int(r.Done), 4.0, y, 1.6, .3, 12); addtext(s, int(r.Pending), 5.7, y, 1.3, .3, 12)
        addtext(s, '' if pd.isna(r.Completion) else f'{r.Completion:.0%}', 7.0, y, 1.5, .3, 12); addtext(s, f'{r.Hours:.1f}', 8.6, y, 1.2, .3, 12); addtext(s, '' if pd.isna(r.Efficiency) else f'{r.Efficiency:.0%}', 9.8, y, 2.5, .3, 12); y += .5
    s = slide(prs, 'Monthly ticket flow', 'Completed count uses the Completed Date (Resolved date, else Done Date field, else when the status category changed).')
    months = sorted(monthly); mx = max([max(monthly[k].values()) for k in months] or [1]); x0 = .9; y0 = 1.9; cw = 11.4; ch = 4.0; step = cw / max(len(months), 1)
    for i, k in enumerate(months):
        for j, key in enumerate(['Created', 'Completed']):
            h = ch * monthly[k][key] / mx; sh = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(x0 + i * step + j * .2), Inches(y0 + ch - h), Inches(min(.19, step * .3)), Inches(max(.02, h))); sh.fill.solid(); sh.fill.fore_color.rgb = RGBColor.from_string(BLUE if j == 0 else TEAL); sh.line.fill.background()
        addtext(s, k, x0 + i * step, y0 + ch + .12, step, .25, 8, False, GRAY)
    s = slide(prs, 'Current workload by assignee', 'Ticket assignment and logged effort are separate signals, not performance ratings.')
    y = 1.7
    for _, r in a.head(9).iterrows(): addtext(s, f"{r.Assignee}", .8, y, 2.8, .27, 12, True); addtext(s, f"{int(r.Tickets)} tickets | {int(r.Pending)} pending | {r.Hours_assigned:.1f} h logged on assigned tickets", 3.5, y, 8, .27, 12, False, GRAY); y += .48
    s = slide(prs, 'Coverage and interpretation', 'Data constraints to keep in view during management review.')
    notes = [f'{len(t)} tickets and {len(t.columns)} normalized fields from the current export; the original CSV is preserved unchanged in the package input folder.', f"{int((t['Status Group'] == 'Unmapped').sum())} statuses are unmapped and remain in the not-Done view.", f"{int(t.Created.notna().sum())} created dates and {int(t['Completed Date'].notna().sum())} completed dates support trends.", 'Manual action fields are carried forward by Issue Key from the previous tracker.', 'Hours are attributed to the ticket assignee unless author names are mapped in input/Worklog_Authors.csv.']
    for i, n in enumerate(notes): addtext(s, '• ' + n, .9, 1.75 + i * .85, 11.2, .58, 14)
    prs.save(path)
def make_pending(path, p):
    prs = Presentation(); prs.slide_width = Inches(13.33); prs.slide_height = Inches(7.5)
    s = prs.slides.add_slide(prs.slide_layouts[6]); s.background.fill.solid(); s.background.fill.fore_color.rgb = RGBColor.from_string(NAVY); addtext(s, 'Pending-case action review', .8, 1.5, 12, .8, 34, True, 'FFFFFF'); addtext(s, f'Current export | Snapshot reference: {ASOF:%d %b %Y}', .85, 2.45, 11, .4, 16, False, 'CBD5E1')
    s = slide(prs, 'Pending portfolio', f'Age is measured from Created to {ASOF:%d %b %Y}; due dates are shown separately.')
    vals = [('Open / active', len(p), GOLD), ('Age ≥ 90 days', int((p['Age (days)'] >= 90).sum()), 'B42318'), ('Age 30–89 days', int(p['Age (days)'].between(30, 89).sum()), BLUE), ('Unassigned', int((p.Assignee == '(Unassigned)').sum()), '475569')]
    for i, (l, n, c) in enumerate(vals): metric(s, .65 + 3.12 * i, 2, n, l, c)
    addtext(s, 'Aging is a review signal, not an SLA breach determination. A breach requires a supported due date or approved SLA rule.', .8, 4.35, 11.5, .7, 15)
    s = slide(prs, 'Suggested action mix', 'Prompts are generated from status, due date, and age. Confirm owner and next date before communicating.')
    for i, (act, n) in enumerate(Counter(p['Suggested Action']).most_common(8)): addtext(s, f'{n:>3}  {act}', .9, 1.8 + i * .53, 10, .33, 14, i == 0)
    s = slide(prs, 'Priority cases for discussion', 'Oldest first; confirm business priority and dependency context before escalation.')
    for i, (_, r) in enumerate(p.sort_values('Age (days)', ascending=False).head(7).iterrows()):
        y = 1.7 + i * .65; addtext(s, f"{r['Issue Key']} | {str(r['Summary'])[:90]}", .8, y, 8.8, .3, 11, True); addtext(s, f"{r['Age (days)']}d | {r['Status']} | {r['Assignee']}", 9.7, y, 2.9, .3, 10, False, GRAY)
    s = slide(prs, 'Action capture and follow-up', 'Use Pending Actions tab to record confirmed actions, dependencies, action taken, follow-up date and remarks.')
    for i, x in enumerate(['Keep Issue Key as the stable join key across exports.', 'Fill action fields after confirming with assignee or dependency owner (kept on every refresh).', 'Review due dates separately from age; blank due dates are not breaches.', 'Resolve unmapped statuses in Mapping & QA before finalizing actions.']): addtext(s, '• ' + x, .95, 2 + i * .82, 11, .45, 15)
    prs.save(path)
def make_emails(path, t, p, a):
    with open(path, 'w', encoding='utf-8') as f:
        f.write('# Employee email drafts\n\nDrafts only; personalize and verify before sending. These are factual summaries, not performance assessments.\n\n')
        for _, r in a.iterrows():
            person = r.Assignee
            if person == '(Unassigned)': continue
            tt = t[t.Assignee == person]; done = tt[tt['Status Group'] == 'Done']; open_ = tt[tt['Status Group'] != 'Done']; recent = done.sort_values('Completed Date', ascending=False).head(3)
            f.write(f'## Appreciation draft — {person}\n\n**To:** [add verified email from directory]\n\n**Subject:** Thank you for your Jira contributions\n\nHi {person},\n\nThank you for your contributions reflected in the current Jira export. The snapshot shows {len(done)} assigned tickets in the Done category and {r.Hours_assigned:.1f} hours logged on your assigned tickets. ')
            if len(recent): f.write('Recent completed items include: ' + '; '.join(f"{x['Issue Key']} — {str(x['Summary'])[:85]}" for _, x in recent.iterrows()) + '. ')
            f.write('Please let me know if any attribution or status needs correction.\n\nRegards,\n[Manager]\n\n')
            if len(open_):
                f.write(f'## Action follow-up draft — {person}\n\n**To:** [add verified email from directory]\n\n**Subject:** Follow-up on open Jira items\n\nHi {person},\n\nPlease review these assigned items and update the agreed next action and follow-up date. Suggested actions are prompts; confirm them with the relevant teams.\n\n')
                for _, x in open_.sort_values('Age (days)', ascending=False).head(8).iterrows(): f.write(f"- {x['Issue Key']} — {str(x['Summary'])[:95]} ({x['Status']}, age {x['Age (days)']} days)\n")
                f.write('\nPlease share any dependency, owner, or target date for the tracker.\n\nRegards,\n[Manager]\n\n---\n\n')
def make_reports(out, t, w, p, a, daily, monthly, manual, prod, rdate, std):
    done = int((t['Status Group'] == 'Done').sum()); unmap = int((t['Status Group'] == 'Unmapped').sum())
    old = int((p['Age (days)'] >= 90).sum()); age30 = int(p['Age (days)'].between(30, 89).sum()); matched = int((p['Manual Input Match'] == 'Matched').sum())
    tot = prod[['Done', 'Pending', 'Hours']].sum(); act = int(((prod['Done'] > 0) | (prod['Hours'] > 0))[prod['Assignee'] != '(Unassigned)'].sum()); teff = tot['Hours'] / (std * workdays(rdate, rdate) * act) if act else 0
    lines = ['# Jira management synopsis', '', f'**Snapshot reference:** {ASOF:%d %b %Y}  ', f'**Scope:** {len(t)} current Jira ticket rows; {len(t.columns)} normalized reporting fields.', '',
             '## Current view', '', f'- {done} tickets are in the Done category; {len(p)} are outside Done and remain visible for follow-up.', f'- {old} pending tickets are at least 90 days old; {age30} are 30–89 days old.',
             f'- {len(w)} worklog entries total {w.Hours.sum():.2f} recorded hours.' if len(w) else '- No worklog entries were parsed.', f'- {unmap} statuses are unmapped. Unknown labels stay visible in the pending view.',
             f'- {matched} pending tickets carry notes forward by Issue Key; other manual fields start blank.' if manual else '- No earlier action notes were found; manual fields start blank.', '',
             f'## Daily productivity — {rdate:%d %b %Y}', '', f'- {int(tot["Done"])} tickets done/closed that day; {int(tot["Pending"])} still pending across all assignees; {tot["Hours"]:.1f} hours logged on assigned tickets; team efficiency {teff:.0%} of {std:g} h x {act} active people.',
             '- Efficiency = logged hours / standard hours; it reflects logged time only and is not a performance rating. Change the date in the Daily Productivity sheet.'] + ([f'- The export was taken at {SNAP_TS:%H:%M} on this date, so the day may be incomplete.'] if (SNAP_TS is not None and SNAP_TS.date() == rdate) else []) + ['',
             '| Assignee | Done / closed | Pending | Completion | Hours | Efficiency |', '|---|---:|---:|---:|---:|---:|']
    for _, r in active_rows(prod, 15).iterrows(): lines.append(f"| {r.Assignee} | {int(r.Done)} | {int(r.Pending)} | {'' if pd.isna(r.Completion) else format(r.Completion, '.0%')} | {r.Hours:.1f} | {'' if pd.isna(r.Efficiency) else format(r.Efficiency, '.0%')} |")
    lines += ['', '## Assignee workload signals', '', 'Ticket assignment and recorded worklogs are separate measures. Hours below are logged on tickets assigned to each person.', '', '| Assignee | Tickets | Done | Pending | Hours on assigned tickets |', '|---|---:|---:|---:|---:|']
    for _, r in a.head(8).iterrows(): lines.append(f"| {r.Assignee} | {int(r.Tickets)} | {int(r.Done)} | {int(r.Pending)} | {r.Hours_assigned:.1f} |")
    lines += ['', '## Trend interpretation', '', f"- Creation dates present: {int(t.Created.notna().sum())}; completed dates present: {int(t['Completed Date'].notna().sum())} of {done} Done tickets.",
              '- Completed counts use Resolved date, else the Done Date field, else when the status category last changed (see Mapping & QA for the split).', '- See the Excel Dashboard, Daily Trend, and Monthly Trend tabs for charts and underlying counts.', '',
              '## Limits', '', '- Suggested actions are prompts derived from status, age, or due date; they are not commitments or SLA rulings.', '- Worklog author IDs without a name mapping stay masked; map them in input/Worklog_Authors.csv.', '- No performance score or ranking is calculated.']
    (out / 'Management_Synopsis.md').write_text('\n'.join(lines), encoding='utf-8')
    lines = ['# Pending-case action report', '', f'**Snapshot reference:** {ASOF:%d %b %Y}  ', f'**Pending cases:** {len(p)}  ', f'**Pending cases with carried-forward notes:** {matched}', '',
             'Age is calculated from Created to the snapshot reference. Due dates are separate source fields; age alone does not establish an SLA breach.', '', '## Aging view', '', '| Age band | Tickets |', '|---|---:|', f'| 90+ days | {old} |', f'| 30–89 days | {age30} |',
             f'| Under 30 days | {int((p["Age (days)"] < 30).sum())} |', f'| Age unavailable | {int(p["Age (days)"].isna().sum())} |', '', '## Oldest pending items', '', '| Issue Key | Age | Status | Assignee | Priority | Suggested next step |', '|---|---:|---|---|---|---|']
    for _, r in p.sort_values('Age (days)', ascending=False).head(25).iterrows(): lines.append(f"| {r['Issue Key']} | {r['Age (days)']} | {r['Status']} | {r['Assignee']} | {r['Priority']} | {r['Suggested Action']} |")
    lines += ['', '## Action fields', '', f'{len(p) - matched} current pending cases have no carried-forward note. Type notes in the Pending Actions sheet of the tracker; they are kept on every refresh. Suggested actions are prompts only.']
    (out / 'Pending_Action_Report.md').write_text('\n'.join(lines), encoding='utf-8')

# ================================================================= ONE-CLICK MAIN
def newest(folder, pattern):
    files = [f for f in Path(folder).glob(pattern) if f.is_file() and not f.name.startswith('~$') and f.name.lower() != AUTHOR_FILE.lower()]
    return max(files, key=lambda f: f.stat().st_mtime) if files else None
def main(argv=None):
    global ASOF, SNAP_TS
    ap = argparse.ArgumentParser(description='Refresh every Jira report from the newest CSV in input/ (no arguments needed).')
    ap.add_argument('csv', nargs='?', help='CSV export (default: newest .csv in input/)'); ap.add_argument('--inputs', help='Pending action workbook (default: input/Pending_Action_Inputs*.xlsx)')
    ap.add_argument('--worklog-tracker', help="Workbook with a 'Users' sheet: author ID -> name (default: input/JIRA_Worklog_Tracker*.xlsx)")
    ap.add_argument('--output-dir', default=str(OUTPUT_DIR)); ap.add_argument('--as-of', help='Snapshot date for ticket age, e.g. 2026-10-30. Default: latest Updated date in the CSV.')
    ap.add_argument('--report-date', help='Date for the daily productivity view. Default: snapshot date.'); ap.add_argument('--hours', type=float, default=STD_HOURS, help='Standard working hours per day (default 8).')
    a = ap.parse_args(argv)
    raw = Path(a.csv) if a.csv else newest(INPUT_DIR, '*.csv')
    if not raw or not raw.exists(): raise SystemExit(f'No CSV found. Put the Jira export (.csv) in:\n  {INPUT_DIR}')
    out = Path(a.output_dir); out.mkdir(parents=True, exist_ok=True)
    say('JIRA REPORTING - refreshing all outputs'); say(f'[1/6] Reading {raw.name}')
    df = load_csv(raw); cols, mapping = find_columns(list(df.columns))
    if 'Issue Key' not in cols or 'Summary' not in cols: raise SystemExit('Required Issue Key and Summary headers were not found in the CSV.')
    if a.as_of: ASOF = pd.to_datetime(a.as_of).date()
    elif 'Updated' in cols:
        ds = [dt(x) for x in df.iloc[:, cols['Updated']].tolist()]; ASOF = max([x for x in ds if x] or [date.today()])
        tss = [parse_ts(x) for x in df.iloc[:, cols['Updated']].tolist()]; SNAP_TS = max([x for x in tss if x is not None] or [None])
    else: ASOF = date.today()
    rdate = pd.to_datetime(a.report_date).date() if a.report_date else ASOF; std = a.hours
    say(f'      {len(df)} tickets, {len(df.columns)} columns, snapshot {ASOF:%d-%b-%Y}')
    tracker_path, pivot_path = out / TRACKER_FILE, out / PIVOT_FILE
    base = pivot_base(pivot_path); STATUS_MAP.update(read_status_map(base) if base else {})
    for k in list(STATUS_MAP): STATUS_DISPLAY.setdefault(k, k)
    if base:
        try:
            wb_ = load_workbook(base, read_only=True, data_only=True)
            for r in wb_['Status Map'].iter_rows(min_row=2, max_row=41, max_col=1, values_only=True):
                if r[0]: STATUS_DISPLAY[str(r[0]).strip().lower()] = str(r[0]).strip()
            wb_.close()
        except Exception: pass
    status_added = discover_statuses(df, cols)
    wl = Path(a.worklog_tracker) if a.worklog_tracker else newest(INPUT_DIR, 'JIRA_Worklog_Tracker*.xlsx'); authors = read_authors(wl) | read_author_csv(INPUT_DIR / AUTHOR_FILE)
    mp = Path(a.inputs) if a.inputs else newest(INPUT_DIR, 'Pending_Action_Inputs*.xlsx')
    manual = read_previous_notes(tracker_path) | (read_manual(mp) if mp else {})
    say('[2/6] Building ticket, worklog and productivity tables')
    t, w, p, quality = build(df, cols, manual, authors); ass, daily, monthly = views(t, w, p); prod = productivity(t, w, rdate, rdate, std)
    say(f'      {len(t)} tickets | {int((t["Status Group"] == "Done").sum())} done | {len(p)} pending | {len(w)} worklog entries | {w["Hours"].sum():.1f} h')
    results = []; warns = []
    def step(label, fn):
        try: fn(); results.append((label, True, ''))
        except PermissionError: results.append((label, False, 'file is open in Excel/PowerPoint - close it and run again'))
        except Exception as e: results.append((label, False, f'{type(e).__name__}: {e}')); traceback.print_exc()
    info = {'csv': raw.name, 'tickets': len(t), 'asof': ASOF, 'generated': datetime.now().strftime('%d-%b-%Y %H:%M'), 'status_added': status_added}
    say('[3/6] Tracker workbook'); step(TRACKER_FILE, lambda: make_xlsx(tracker_path, df, raw.name, t, w, p, ass, daily, monthly, mapping, quality, prod, rdate, std, info))
    say('[4/6] Pivot workbook (filling sheet Jira Input by column name)')
    piv = {}
    def do_pivot():
        r = refresh_pivot_workbook(df, pivot_path)
        if r is None: raise FileNotFoundError('No pivot workbook template found (expected template/*.xlsx or the previous output).')
        piv.update(r)
    step(PIVOT_FILE, do_pivot)
    say('[5/6] Decks and markdown reports')
    step('Jira_Management_Synopsis.pptx', lambda: make_synopsis(out / 'Jira_Management_Synopsis.pptx', t, w, p, ass, monthly, prod, rdate, std)); step('Jira_Pending_Actions.pptx', lambda: make_pending(out / 'Jira_Pending_Actions.pptx', p))
    step('Employee_Email_Drafts.md', lambda: make_emails(out / 'Employee_Email_Drafts.md', t, p, ass)); step('Management_Synopsis.md + Pending_Action_Report.md', lambda: make_reports(out, t, w, p, ass, daily, monthly, manual, prod, rdate, std))
    say('[6/6] Worklog author list'); 
    try: write_author_csv(INPUT_DIR / AUTHOR_FILE, w, authors)
    except Exception as e: warns.append(f'Could not update input/{AUTHOR_FILE} ({type(e).__name__}); close it if it is open in Excel.')
    if len(df) > 1999: warns.append('The pivot workbook formulas read up to row 2000; this CSV has more tickets than that.')
    unm = int(w['Author ID'].nunique() - w[['Author ID', 'Mapped']].drop_duplicates()['Mapped'].sum()) if len(w) else 0
    if unm: warns.append(f'{unm} worklog author ID(s) have no name yet. Fill them in input/{AUTHOR_FILE} (see hint column) to enable "Logged by author" hours.')
    if (t['Status Group'] == 'Unmapped').any(): warns.append(f'{int((t["Status Group"] == "Unmapped").sum())} ticket(s) have an unmapped status - see Mapping & QA.')
    say(''); say('RESULT')
    for label, ok, msg in results: say(f'  {"OK    " if ok else "FAILED"} {label}' + (f'  -> {msg}' if msg else ''))
    if piv: say(f"  Pivot 'Jira Input' sheet: {piv['rows']} rows written to sheet '{piv['sheet']}' (base: {piv['base']}); {piv['statuses_added']} new status(es) added to Status Map")
    for wmsg in warns: say(f'  NOTE   {wmsg}')
    say(f'\nOutputs are in: {out}')
    return 0 if all(ok for _, ok, _ in results) else 1
if __name__ == '__main__':
    code = 1
    try: code = main()
    except SystemExit as e: print(e if isinstance(e.code, str) else '', flush=True); code = 1 if e.code else 0
    except Exception: traceback.print_exc()
    if os.name == 'nt' and len(sys.argv) == 1 and not os.environ.get('JIRA_REPORT_NO_PAUSE'): input('\nPress Enter to close...')
    sys.exit(code)
