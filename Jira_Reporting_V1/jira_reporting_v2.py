#!/usr/bin/env python3
"""
JIRA REPORTING V2 - ONE CLICK
Merges Jira Input.csv + Additional/ folder data.
Outputs to Output_V2/ with TAT, critical flags, email docs, graphs.
Run: python jira_reporting_v2.py   OR   Run_Reports_V2.bat
"""
import argparse, os, re, sys, traceback, warnings
from copy import deepcopy
from collections import defaultdict
from datetime import date, datetime, timedelta
from functools import lru_cache
from pathlib import Path

import numpy as np
import pandas as pd
from openpyxl import Workbook, load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.chart import BarChart, LineChart, Reference
from openpyxl.chart.series import SeriesLabel
from openpyxl.formatting.rule import ColorScaleRule, FormulaRule, CellIsRule
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE

warnings.filterwarnings("ignore")

# ── Paths ────────────────────────────────────────────────────────────────────
BASE        = Path(__file__).resolve().parent
INPUT_DIR   = BASE / "input"
ADD_DIR     = BASE / "Additional"
OUTPUT_V2   = BASE / "Output_V2"

# ── Colours ──────────────────────────────────────────────────────────────────
NAVY   = "17324D"
BLUE   = "2563EB"
TEAL   = "0F766E"
GOLD   = "D97706"
RED    = "DC2626"
GREEN  = "16A34A"
GRAY   = "64748B"
ORANGE = "EA580C"

# ── TAT config ───────────────────────────────────────────────────────────────
TAT_THRESHOLD_DAYS = 3          # default (Operational Issue)
TAT_THRESHOLDS = {
    "operational issue": 3,
    "defect/bug": 6,
    "defect": 6,
    "bug": 6,
}
DONE_STATUSES = {
    "done", "closed", "not required", "released", "qa done"
}

def get_tat_threshold(issue_type):
    return TAT_THRESHOLDS.get(str(issue_type).lower().strip(), TAT_THRESHOLD_DAYS)

# ── Date formats ─────────────────────────────────────────────────────────────
_FMTS = (
    "%d/%b/%y %I:%M %p", "%d/%b/%Y %I:%M %p",
    "%d/%b/%y %H:%M",    "%d/%b/%Y %H:%M",
    "%d/%b/%y",          "%d/%b/%Y",
    "%Y-%m-%d %H:%M:%S", "%Y-%m-%d %H:%M", "%Y-%m-%d",
    "%d-%m-%Y %H:%M",    "%d-%m-%Y",
    "%d/%m/%Y %H:%M",    "%d/%m/%Y",
)

@lru_cache(maxsize=None)
def parse_ts(s):
    s = str(s).strip()
    if not s or s in ("-", "None", "nan"): return None
    for f in _FMTS:
        try: return pd.Timestamp(datetime.strptime(s, f))
        except ValueError: pass
    try:
        v = pd.to_datetime(s, dayfirst=True)
        return None if pd.isna(v) else pd.Timestamp(v)
    except Exception: return None

def to_date(x):
    ts = parse_ts(str(x))
    return ts.date() if ts is not None else None

def say(msg=""): print(msg, flush=True)

def load_csv(path):
    for enc in ("utf-8-sig", "utf-8", "cp1252"):
        try:
            return pd.read_csv(path, dtype=str, keep_default_na=False, encoding=enc)
        except UnicodeDecodeError:
            pass
    raise ValueError(f"Cannot decode {path}")

def norm(x):
    return re.sub(r"[^a-z0-9]+", " ", str(x).lower()).strip()

def col_idx(df, *names):
    """Return first column index matching any of the given names (case-insensitive)."""
    nh = [norm(c) for c in df.columns]
    for name in names:
        n = norm(name)
        for i, h in enumerate(nh):
            if h == n: return i
    return None

def get_col(row, df, *names):
    i = col_idx(df, *names)
    return str(row.iloc[i]).strip() if i is not None else ""

# ── DONE detection ────────────────────────────────────────────────────────────
def is_done(status):
    return norm(status) in DONE_STATUSES

# ── Working days (Mon-Fri) ────────────────────────────────────────────────────
def workdays(start, end):
    if not start or not end or end < start: return 0
    return max(0, int(np.busday_count(start, end + timedelta(days=1))))

# ── TAT calculation ───────────────────────────────────────────────────────────
def calc_tat(created, resolved, status, asof, tat_threshold=None):
    """
    TAT = working days from Created to Resolved (if Done) or to asof (if pending).
    Returns (tat_days, tat_label, is_critical)
    """
    if tat_threshold is None: tat_threshold = TAT_THRESHOLD_DAYS
    if not created: return None, "No Created date", False
    end = resolved if (is_done(status) and resolved) else asof
    tat = workdays(created, end)
    critical = (not is_done(status)) and (tat > tat_threshold)
    if is_done(status):
        label = f"{tat}d (Resolved)"
    elif critical:
        label = f"{tat}d ⚠ CRITICAL (>{tat_threshold}d)"
    else:
        label = f"{tat}d (Pending)"
    return tat, label, critical

# ═══════════════════════════════════════════════════════════════════════════════
# PART 2 — DATA LOADING & MERGE
# ═══════════════════════════════════════════════════════════════════════════════

def load_additional_xlsx(add_dir):
    """Load all .xlsx files from Additional/ and return as dict {filename: df}."""
    result = {}
    for f in sorted(Path(add_dir).glob("*.xlsx")):
        if f.name.startswith("~$"): continue
        try:
            xl = pd.ExcelFile(f, engine="openpyxl")
            for sheet in xl.sheet_names:
                try:
                    df = xl.parse(sheet, dtype=str, keep_default_na=False)
                    df.columns = [str(c).strip() for c in df.columns]
                    key = f"{f.stem}__{sheet}"
                    result[key] = df
                    say(f"  Additional: {f.name} / {sheet} → {len(df)} rows, {len(df.columns)} cols")
                except Exception as e:
                    say(f"  WARNING: Could not read {f.name}/{sheet}: {e}")
        except Exception as e:
            say(f"  WARNING: Could not open {f.name}: {e}")
    return result

def build_master(jira_df, asof):
    """
    Build master ticket DataFrame from Jira CSV with all key fields + TAT.
    """
    rows = []
    for _, s in jira_df.iterrows():
        g = lambda *names: get_col(s, jira_df, *names)

        key        = g("Issue key", "Issue Key")
        summary    = g("Summary")
        status     = g("Status")
        assignee   = g("Assignee") or "(Unassigned)"
        issue_type = g("Issue Type", "Issue type")
        priority   = g("Priority")
        project    = g("Project name", "Project key", "Project")
        reporter   = g("Reporter")
        closed_by  = g("Custom field (Closed By)") or ""
        created_s  = g("Created")
        resolved_s = g("Resolved")
        due_s      = g("Due date", "Due Date")
        updated_s  = g("Updated")
        status_cat = g("Status category", "Status Category")
        done_date  = g("Custom field (Done Date)")
        sc_changed = g("Status category changed")
        sprint     = g("Sprint")
        app        = g("Custom field (Application)")
        pkg        = g("Custom field (Package)")
        root_cause = g("Custom field (Root Cause Category)")
        month_yr   = g("Custom field (Month /Year)", "Custom field (Month)")

        if not key: continue

        created  = to_date(created_s)
        resolved = to_date(resolved_s) or to_date(done_date) or to_date(sc_changed)
        due      = to_date(due_s)
        updated  = to_date(updated_s)

        # Status group
        sc_norm = norm(status_cat)
        st_norm = norm(status)
        if sc_norm == "done" or st_norm in DONE_STATUSES:
            status_group = "Done"
        elif sc_norm in ("in progress", "inprogress") or st_norm in {
            "in progress", "resolution in progress", "fix in progress",
            "dev in progress", "qa in progress", "under qa validation",
            "ready for qa", "in analysis", "on hold"
        }:
            status_group = "In Progress"
        elif st_norm in ("to do", "open", "new", "reopened", "pending"):
            status_group = "Open"
        else:
            status_group = "Open"

        # Age
        age = (asof - created).days if created else None

        # TAT
        tat_days, tat_label, is_critical = calc_tat(created, resolved, status, asof, tat_threshold=get_tat_threshold(issue_type))

        # Due date status
        if status_group == "Done":
            due_status = "Completed"
        elif not due:
            due_status = "No due date"
        elif due < asof:
            due_status = "Overdue"
        elif (due - asof).days <= TAT_THRESHOLD_DAYS:
            due_status = f"Due within {TAT_THRESHOLD_DAYS}d"
        else:
            due_status = "Future"

        rows.append({
            "Issue Key":       key,
            "Summary":         summary,
            "Issue Type":      issue_type,
            "Status":          status,
            "Status Group":    status_group,
            "Assignee":        assignee,
            "Closed By":       closed_by if closed_by else assignee,
            "Reporter":        reporter,
            "Priority":        priority,
            "Project":         project,
            "Sprint":          sprint,
            "Application":     app,
            "Package":         pkg,
            "Root Cause":      root_cause,
            "Month/Year":      month_yr,
            "Created":         created,
            "Resolved":        resolved,
            "Due Date":        due,
            "Updated":         updated,
            "Age (days)":      age,
            "TAT (days)":      tat_days,
            "TAT Label":       tat_label,
            "TAT Critical":    "CRITICAL" if is_critical else ("Done" if status_group == "Done" else "OK"),
            "Due Date Status": due_status,
        })

    MASTER_COLS = [
        "Issue Key", "Summary", "Issue Type", "Status", "Status Group",
        "Assignee", "Closed By", "Reporter", "Priority", "Project",
        "Sprint", "Application", "Package", "Root Cause", "Month/Year",
        "Created", "Resolved", "Due Date", "Updated", "Age (days)",
        "TAT (days)", "TAT Label", "TAT Critical", "Due Date Status",
    ]
    if not rows:
        return pd.DataFrame(columns=MASTER_COLS)
    return pd.DataFrame(rows, columns=MASTER_COLS)

# ═══════════════════════════════════════════════════════════════════════════════
# PART 3 — EXCEL HELPERS
# ═══════════════════════════════════════════════════════════════════════════════

def hdr_row(ws, values, fill=NAVY, font_color="FFFFFF", height=28):
    ws.append(values)
    r = ws.max_row
    for i, _ in enumerate(values, 1):
        c = ws.cell(r, i)
        c.fill = PatternFill("solid", fgColor=fill)
        c.font = Font(name="Aptos", bold=True, color=font_color, size=10)
        c.alignment = Alignment(wrap_text=True, vertical="center", horizontal="center")
    ws.row_dimensions[r].height = height

def style_sheet(ws, col_widths=None):
    ws.sheet_view.showGridLines = False
    ws.freeze_panes = "A2"
    if ws.max_row > 1:
        ws.auto_filter.ref = ws.dimensions
    if col_widths:
        for col, w in col_widths.items():
            ws.column_dimensions[col].width = w
    else:
        for i in range(1, ws.max_column + 1):
            vals = [str(ws.cell(r, i).value or "") for r in range(1, min(ws.max_row, 50) + 1)]
            ws.column_dimensions[get_column_letter(i)].width = min(40, max(10, max((len(v) for v in vals), default=10) + 2))

def safe_val(v):
    if v is None: return None
    if isinstance(v, float) and np.isnan(v): return None
    if isinstance(v, pd.Timestamp): return v.to_pydatetime()
    return v

def write_df(ws, df, fill=NAVY):
    hdr_row(ws, list(df.columns), fill=fill)
    for _, row in df.iterrows():
        ws.append([safe_val(v) for v in row])
    for r in ws.iter_rows(min_row=2):
        for c in r:
            if isinstance(c.value, (date, datetime)):
                c.number_format = "dd-mmm-yyyy"

def add_tat_heatmap(ws, tat_col_letter, start_row, end_row):
    """Red = CRITICAL, Amber = >1 day, Green = <=1 day for TAT Critical column."""
    rng = f"{tat_col_letter}{start_row}:{tat_col_letter}{end_row}"
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{tat_col_letter}{start_row}="CRITICAL"'],
        fill=PatternFill("solid", fgColor="FCE4D6"),
        font=Font(color="9C0006", bold=True)
    ))
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{tat_col_letter}{start_row}="Done"'],
        fill=PatternFill("solid", fgColor="E2F0D9"),
        font=Font(color="006100")
    ))
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{tat_col_letter}{start_row}="OK"'],
        fill=PatternFill("solid", fgColor="EAF1F8"),
        font=Font(color="1F4E78")
    ))

# ═══════════════════════════════════════════════════════════════════════════════
# PART 4 — MAIN TRACKER WORKBOOK (Output_V2/Jira_V2_Tracker.xlsx)
# ═══════════════════════════════════════════════════════════════════════════════

def build_tracker(t, asof, out_path, additional_data):
    wb = Workbook()
    wb.calculation.fullCalcOnLoad = True

    # ── Sheet order ──────────────────────────────────────────────────────────
    dash   = wb.active; dash.title = "Dashboard"
    dash.sheet_view.showGridLines = False

    # ── Dashboard KPIs ───────────────────────────────────────────────────────
    dash["A1"] = "GENUS PULSE — JIRA V2 REPORTING DASHBOARD"
    dash["A1"].font = Font(name="Aptos Display", size=22, bold=True, color="FFFFFF")
    dash["A1"].fill = PatternFill("solid", fgColor=NAVY)
    dash.merge_cells("A1:L1")
    dash.row_dimensions[1].height = 40

    dash["A2"] = f"Snapshot: {asof:%d-%b-%Y}  |  TAT: Operational Issue >{TAT_THRESHOLD_DAYS}d = CRITICAL, Defect/Bug >6d = CRITICAL"
    dash["A2"].font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    dash.merge_cells("A2:L2")

    total      = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] != "Done").sum())
    critical_n = int((t["TAT Critical"] == "CRITICAL").sum())
    inprog_n   = int((t["Status Group"] == "In Progress").sum())
    open_n     = int((t["Status Group"] == "Open").sum())

    kpis = [
        ("Total Tickets",         total,      BLUE),
        ("Done",                  done_n,     GREEN),
        ("Pending",               pending_n,  GOLD),
        ("CRITICAL (TAT⚠)",       critical_n, RED),
        ("In Progress",           inprog_n,   TEAL),
        ("Open",                  open_n,     ORANGE),
    ]
    for i, (label, val, color) in enumerate(kpis):
        col = 1 + i * 2
        dash.cell(4, col, label).font = Font(bold=True, color=GRAY, size=9)
        dash.cell(4, col).alignment = Alignment(horizontal="center")
        c = dash.cell(5, col, val)
        c.font = Font(size=22, bold=True, color=color)
        c.fill = PatternFill("solid", fgColor="F8FAFC")
        c.alignment = Alignment(horizontal="center")
        dash.merge_cells(start_row=4, start_column=col, end_row=4, end_column=col+1)
        dash.merge_cells(start_row=5, start_column=col, end_row=5, end_column=col+1)
    dash.row_dimensions[4].height = 20
    dash.row_dimensions[5].height = 36

    # ── Monthly trend chart data ─────────────────────────────────────────────
    monthly = {}
    for _, r in t.iterrows():
        if r["Created"]:
            k = r["Created"].strftime("%Y-%m")
            monthly.setdefault(k, {"Created": 0, "Done": 0, "Critical": 0})
            monthly[k]["Created"] += 1
        if r["Status Group"] == "Done" and r["Resolved"]:
            k = r["Resolved"].strftime("%Y-%m")
            monthly.setdefault(k, {"Created": 0, "Done": 0, "Critical": 0})
            monthly[k]["Done"] += 1
        if r["TAT Critical"] == "CRITICAL":
            if r["Created"]:
                k = r["Created"].strftime("%Y-%m")
                monthly.setdefault(k, {"Created": 0, "Done": 0, "Critical": 0})
                monthly[k]["Critical"] += 1

    mo_ws = wb.create_sheet("Monthly Trend")
    hdr_row(mo_ws, ["Month", "Created", "Done", "Critical"])
    for k in sorted(monthly):
        mo_ws.append([k, monthly[k]["Created"], monthly[k]["Done"], monthly[k]["Critical"]])
    style_sheet(mo_ws, {"A": 14, "B": 12, "C": 12, "D": 12})

    # Monthly bar chart
    if mo_ws.max_row > 1:
        ch = BarChart()
        ch.type = "col"; ch.grouping = "clustered"
        ch.title = "Monthly: Created vs Done vs Critical"
        ch.y_axis.title = "Tickets"; ch.height = 10; ch.width = 20; ch.style = 10
        ch.add_data(Reference(mo_ws, min_col=2, max_col=4, min_row=1, max_row=mo_ws.max_row), titles_from_data=True)
        ch.set_categories(Reference(mo_ws, min_col=1, min_row=2, max_row=mo_ws.max_row))
        dash.add_chart(ch, "A7")

    # ── Daily trend ──────────────────────────────────────────────────────────
    daily = {}
    for _, r in t.iterrows():
        if r["Created"]:
            k = r["Created"]
            daily.setdefault(k, {"Created": 0, "Done": 0})
            daily[k]["Created"] += 1
        if r["Status Group"] == "Done" and r["Resolved"]:
            k = r["Resolved"]
            daily.setdefault(k, {"Created": 0, "Done": 0})
            daily[k]["Done"] += 1

    dy_ws = wb.create_sheet("Daily Trend")
    hdr_row(dy_ws, ["Date", "Created", "Done"])
    for k in sorted(daily):
        dy_ws.append([k, daily[k]["Created"], daily[k]["Done"]])
    for r in dy_ws.iter_rows(min_row=2, max_col=1):
        for c in r: c.number_format = "dd-mmm-yyyy"
    style_sheet(dy_ws, {"A": 16, "B": 12, "C": 12})

    if dy_ws.max_row > 1:
        ch2 = LineChart()
        ch2.title = "Daily Created vs Done"
        ch2.y_axis.title = "Tickets"; ch2.height = 8; ch2.width = 18; ch2.style = 13
        ch2.add_data(Reference(dy_ws, min_col=2, max_col=3, min_row=1, max_row=dy_ws.max_row), titles_from_data=True)
        ch2.set_categories(Reference(dy_ws, min_col=1, min_row=2, max_row=dy_ws.max_row))
        dash.add_chart(ch2, "A22")

    for c in "ABCDEFGHIJKL":
        dash.column_dimensions[c].width = 16

    return wb, monthly, daily

# ═══════════════════════════════════════════════════════════════════════════════
# PART 5 — TAT ANALYSIS + ASSIGNEE + PENDING SHEETS
# ═══════════════════════════════════════════════════════════════════════════════

def add_tat_sheet(wb, t):
    ws = wb.create_sheet("TAT Analysis")
    ws.sheet_view.showGridLines = False

    cols = ["Issue Key","Summary","Assignee","Issue Type","Priority","Status",
            "Status Group","Created","Resolved","Due Date","Age (days)",
            "TAT (days)","TAT Label","TAT Critical","Due Date Status"]
    hdr_row(ws, cols)

    for _, r in t.iterrows():
        ws.append([safe_val(r.get(c)) for c in cols])

    # Heatmap on TAT Critical column (col 14 = N)
    if ws.max_row > 1:
        add_tat_heatmap(ws, "N", 2, ws.max_row)

    # Heatmap on TAT (days) col 12 = L
    ws.conditional_formatting.add(
        f"L2:L{ws.max_row}",
        ColorScaleRule(start_type="min", start_color="C6EFCE",
                       mid_type="num", mid_value=TAT_THRESHOLD_DAYS, mid_color="FFEB9C",
                       end_type="max", end_color="FFC7CE")
    )

    style_sheet(ws, {"A":14,"B":50,"C":22,"D":18,"E":12,"F":22,
                     "G":14,"H":14,"I":14,"J":14,"K":12,
                     "L":12,"M":22,"N":14,"O":16})
    ws.freeze_panes = "A2"
    return ws


def add_assignee_tat(wb, t, asof):
    ws = wb.create_sheet("Assignee TAT Summary")
    ws.sheet_view.showGridLines = False

    # Done tickets: group by Closed By (the user who actually closed the ticket)
    # Pending tickets: group by Assignee (the person responsible)
    done_tickets    = t[t["Status Group"] == "Done"]
    pending_tickets = t[t["Status Group"] != "Done"]

    # Collect all unique names across both dimensions
    all_names = sorted(
        set(t["Assignee"].unique()) | set(done_tickets["Closed By"].unique())
    )

    rows = []
    for name in all_names:
        # Done = tickets closed BY this person
        done    = done_tickets[done_tickets["Closed By"] == name]
        # Pending/Critical = tickets ASSIGNED TO this person
        pending = pending_tickets[pending_tickets["Assignee"] == name]
        critical= pending[pending["TAT Critical"] == "CRITICAL"]
        # Total assigned = all tickets where Assignee = name
        total_assigned = t[t["Assignee"] == name]

        if len(done) == 0 and len(pending) == 0:
            continue

        avg_tat_done    = done["TAT (days)"].dropna().mean()
        avg_tat_pending = pending["TAT (days)"].dropna().mean()
        max_tat_pending = pending["TAT (days)"].dropna().max()

        rows.append({
            "Assignee":              name,
            "Total Assigned":        len(total_assigned),
            "Done (Closed By User)": len(done),
            "Pending (Assigned To)": len(pending),
            "Critical (TAT⚠)":       len(critical),
            "Avg TAT Done (days)":   round(avg_tat_done, 1) if not pd.isna(avg_tat_done) else None,
            "Avg TAT Pending (d)":   round(avg_tat_pending, 1) if not pd.isna(avg_tat_pending) else None,
            "Max TAT Pending (d)":   int(max_tat_pending) if not pd.isna(max_tat_pending) else None,
            "Completion %":          round(len(done) / max(len(total_assigned), 1) * 100, 1),
            "Performance":           "⚠ Has Critical" if len(critical) > 0 else ("✓ On Track" if len(pending) == 0 else "● Active"),
        })

    df_a = pd.DataFrame(rows).sort_values(["Critical (TAT⚠)", "Pending (Assigned To)"], ascending=False)
    hdr_row(ws, list(df_a.columns))
    for _, r in df_a.iterrows():
        ws.append([safe_val(v) for v in r])

    # Note row explaining the logic
    note_row = ws.max_row + 1
    ws.cell(note_row, 1, "Note: 'Done (Closed By User)' counts tickets where this person is the Closed By user. "
                         "'Pending (Assigned To)' counts tickets currently assigned to this person that are not Done.")
    ws.cell(note_row, 1).font = Font(name="Aptos", size=9, italic=True, color=GRAY)
    ws.merge_cells(start_row=note_row, start_column=1, end_row=note_row, end_column=10)

    # Heatmap critical column (E)
    if ws.max_row > 1:
        ws.conditional_formatting.add(
            f"E2:E{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE")
        )
        ws.conditional_formatting.add(
            f"J2:J{ws.max_row}",
            FormulaRule(formula=['$J2="⚠ Has Critical"'],
                        fill=PatternFill("solid", fgColor="FCE4D6"),
                        font=Font(color="9C0006", bold=True))
        )
        ws.conditional_formatting.add(
            f"J2:J{ws.max_row}",
            FormulaRule(formula=['$J2="✓ On Track"'],
                        fill=PatternFill("solid", fgColor="E2F0D9"),
                        font=Font(color="006100", bold=True))
        )

    # Bar chart: Critical per assignee
    ch = BarChart()
    ch.type = "bar"; ch.title = "Critical Pending Tickets per Assignee"
    ch.y_axis.title = "Assignee"; ch.x_axis.title = "Critical Tickets"
    ch.height = 10; ch.width = 16; ch.style = 10
    ch.add_data(Reference(ws, min_col=5, max_col=5, min_row=1, max_row=ws.max_row-1), titles_from_data=True)
    ch.set_categories(Reference(ws, min_col=1, min_row=2, max_row=ws.max_row-1))
    ws.add_chart(ch, "L2")

    style_sheet(ws, {"A":24,"B":16,"C":22,"D":22,"E":16,"F":20,"G":20,"H":20,"I":14,"J":16})
    return df_a


def add_pending_critical(wb, t):
    ws = wb.create_sheet("Pending & Critical")
    ws.sheet_view.showGridLines = False

    pending = t[t["Status Group"] != "Done"].copy()
    pending = pending.sort_values(["TAT Critical", "TAT (days)"],
                                  ascending=[True, False],
                                  key=lambda x: x.map(lambda v: (0 if v == "CRITICAL" else 1, v)) if x.name == "TAT Critical" else x)

    cols = ["Issue Key","Summary","Assignee","Priority","Status","Issue Type",
            "Created","Due Date","Age (days)","TAT (days)","TAT Label","TAT Critical","Due Date Status"]
    hdr_row(ws, cols)

    for _, r in pending.iterrows():
        ws.append([safe_val(r.get(c)) for c in cols])

    if ws.max_row > 1:
        add_tat_heatmap(ws, "L", 2, ws.max_row)
        ws.conditional_formatting.add(
            f"L2:L{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           mid_type="num", mid_value=TAT_THRESHOLD_DAYS, mid_color="FFEB9C",
                           end_type="max", end_color="FFC7CE")
        )

    style_sheet(ws, {"A":14,"B":50,"C":22,"D":12,"E":22,"F":18,
                     "G":14,"H":14,"I":12,"J":12,"K":22,"L":14,"M":16})
    return pending


def add_additional_sheets(wb, additional_data):
    """Add each Additional/ sheet as a separate tab."""
    for key, df in additional_data.items():
        sheet_name = key[:31].replace("/", "-").replace("\\", "-")
        ws = wb.create_sheet(sheet_name)
        ws.sheet_view.showGridLines = False
        write_df(ws, df, fill=TEAL)
        style_sheet(ws)
        say(f"  Added sheet: {sheet_name} ({len(df)} rows)")


def add_monthly_performance(wb, t):
    """Monthly performance sheet: per assignee per month — done, pending, critical, avg TAT."""
    ws = wb.create_sheet("Monthly Performance")
    ws.sheet_view.showGridLines = False

    rows = []
    for _, r in t.iterrows():
        if r["Created"]:
            rows.append({
                "Month":      r["Created"].strftime("%Y-%m"),
                "Assignee":   r["Assignee"],
                "Status Group": r["Status Group"],
                "TAT (days)": r["TAT (days)"],
                "TAT Critical": r["TAT Critical"],
            })

    if not rows:
        ws["A1"] = "No data"
        return

    df = pd.DataFrame(rows)
    summary = df.groupby(["Month", "Assignee"]).agg(
        Total=("Status Group", "count"),
        Done=("Status Group", lambda x: (x == "Done").sum()),
        Pending=("Status Group", lambda x: (x != "Done").sum()),
        Critical=("TAT Critical", lambda x: (x == "CRITICAL").sum()),
        Avg_TAT=("TAT (days)", lambda x: round(x.dropna().mean(), 1) if x.dropna().any() else None),
    ).reset_index()
    summary.columns = ["Month","Assignee","Total","Done","Pending","Critical","Avg TAT (days)"]
    summary = summary.sort_values(["Month","Critical"], ascending=[True, False])

    hdr_row(ws, list(summary.columns))
    for _, r in summary.iterrows():
        ws.append([safe_val(v) for v in r])

    if ws.max_row > 1:
        ws.conditional_formatting.add(
            f"F2:F{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE")
        )

    style_sheet(ws, {"A":12,"B":24,"C":10,"D":10,"E":10,"F":12,"G":16})

    # Monthly performance line chart
    months = sorted(summary["Month"].unique())
    mo_totals = summary.groupby("Month")[["Done","Pending","Critical"]].sum().reset_index()
    ch = BarChart()
    ch.type = "col"; ch.grouping = "stacked"
    ch.title = "Monthly Performance: Done vs Pending vs Critical"
    ch.height = 10; ch.width = 20; ch.style = 10

    mo_ws2 = wb.create_sheet("Monthly Perf Data")
    mo_ws2.sheet_state = "hidden"
    hdr_row(mo_ws2, ["Month","Done","Pending","Critical"])
    for _, r in mo_totals.iterrows():
        mo_ws2.append([r["Month"], int(r["Done"]), int(r["Pending"]), int(r["Critical"])])

    ch.add_data(Reference(mo_ws2, min_col=2, max_col=4, min_row=1, max_row=mo_ws2.max_row), titles_from_data=True)
    ch.set_categories(Reference(mo_ws2, min_col=1, min_row=2, max_row=mo_ws2.max_row))
    ws.add_chart(ch, "I2")

# ═══════════════════════════════════════════════════════════════════════════════
# PART 5b — WORKLOG PERFORMANCE SHEET
# ═══════════════════════════════════════════════════════════════════════════════

def _build_uid_name_map(jira_df):
    """
    Map Log Work user_ids to display names via voting:
    - Single logger on a ticket → that logger = assignee (weight 10)
    - Multiple loggers → each gets weight 1 for the assignee
    """
    from collections import defaultdict
    votes = defaultdict(lambda: defaultdict(int))
    log_cols = [c for c in jira_df.columns if c.startswith("Log Work")]
    for _, row in jira_df.iterrows():
        assignee = str(row.get("Assignee", "")).strip()
        if not assignee or assignee == "nan": continue
        loggers = set()
        for c in log_cols:
            v = str(row.get(c, "")).strip()
            if not v: continue
            parts = v.split(";")
            if len(parts) >= 3:
                uid = parts[2].strip()
                if uid: loggers.add(uid)
        weight = 10 if len(loggers) == 1 else 1
        for uid in loggers:
            votes[uid][assignee] += weight
    return {uid: max(nv, key=nv.get) for uid, nv in votes.items()}


def _parse_log_entries(jira_df, uid_map):
    """Parse all Log Work columns into a flat DataFrame of log entries."""
    log_cols = [c for c in jira_df.columns if c.startswith("Log Work")]
    entries = []
    for _, row in jira_df.iterrows():
        issue_key  = str(row.get("Issue key", "")).strip()
        issue_type = str(row.get("Issue Type", "")).strip()
        status     = str(row.get("Status", "")).strip()
        assignee   = str(row.get("Assignee", "")).strip() or "(Unassigned)"
        sg = "Done" if norm(status) in DONE_STATUSES else "Pending"
        for c in log_cols:
            v = str(row.get(c, "")).strip()
            if not v: continue
            parts = v.split(";")
            if len(parts) < 3: continue
            date_s = parts[1].strip()
            uid    = parts[2].strip()
            secs   = int(parts[3].strip()) if len(parts) > 3 and parts[3].strip().isdigit() else 0
            if not uid: continue
            name   = uid_map.get(uid, f"User_{uid[:8]}")
            log_dt = to_date(date_s)
            entries.append({
                "issue_key":    issue_key,
                "issue_type":   issue_type,
                "status":       status,
                "status_group": sg,
                "assignee":     assignee,
                "log_date":     log_dt,
                "log_month":    log_dt.strftime("%Y-%m") if log_dt else "Unknown",
                "logger_name":  name,
                "hours":        round(secs / 3600, 2),
            })
    return pd.DataFrame(entries) if entries else pd.DataFrame()


def _thin_b():
    s = Side(style="thin", color="D1D5DB")
    return Border(left=s, right=s, top=s, bottom=s)


def _sec_title(ws, row, text, span=16, fill=NAVY):
    ws.cell(row, 1, text)
    ws.cell(row, 1).font = Font(name="Aptos Display", size=11, bold=True, color="FFFFFF")
    ws.cell(row, 1).fill = PatternFill("solid", fgColor=fill)
    ws.cell(row, 1).alignment = Alignment(horizontal="left", vertical="center", indent=1)
    ws.row_dimensions[row].height = 22
    if span > 1:
        ws.merge_cells(start_row=row, start_column=1, end_row=row, end_column=span)


def add_worklog_performance(wb, t, jira_df, asof):
    uid_map = _build_uid_name_map(jira_df)
    logs    = _parse_log_entries(jira_df, uid_map)

    ws = wb.create_sheet("Worklog Performance")
    ws.sheet_view.showGridLines = False

    if logs.empty:
        ws["A1"] = "No worklog data found in CSV."
        return

    # ── Banner ────────────────────────────────────────────────────────────────
    ws.merge_cells("A1:P1")
    ws["A1"] = "  Employee Worklog Performance — Hours Logged vs Tickets Done / Pending"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color="FFFFFF")
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 38

    ws.merge_cells("A2:P2")
    ws["A2"] = (f"  Snapshot: {asof:%d-%b-%Y}  |  "
                f"Total log entries: {len(logs):,}  |  "
                f"Total hours logged: {logs['hours'].sum():.1f}h  |  "
                f"Employees with worklogs: {logs['logger_name'].nunique()}")
    ws["A2"].font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    ws["A2"].fill = PatternFill("solid", fgColor="F1F5F9")
    ws.row_dimensions[2].height = 18
    ws.row_dimensions[3].height = 8

    # ── Section 1: Per-employee summary ──────────────────────────────────────
    _sec_title(ws, 4, "  Employee Performance Summary  (Worklogs + Ticket Status)", span=16)

    summary_cols = [
        "Employee", "Log Entries", "Total Hours",
        "Avg Hrs/Entry", "Tickets Worked",
        "Done Tickets", "Pending Tickets",
        "Done Hours", "Pending Hours",
        "% Hrs on Done", "Avg TAT Done (d)",
        "Avg TAT Pending (d)", "Critical Pending",
        "Last Log Date", "Performance"
    ]
    hdr_row(ws, summary_cols, fill=NAVY, height=26)

    emp_rows = []
    for emp, grp in logs.groupby("logger_name"):
        done_grp = grp[grp["status_group"] == "Done"]
        pend_grp = grp[grp["status_group"] == "Pending"]
        total_h  = round(grp["hours"].sum(), 2)
        done_h   = round(done_grp["hours"].sum(), 2)
        pend_h   = round(pend_grp["hours"].sum(), 2)
        pct_done = round(done_h / total_h * 100, 1) if total_h else 0
        last_log = grp["log_date"].dropna().max()

        worked_keys = set(grp["issue_key"].unique())
        t_w  = t[t["Issue Key"].isin(worked_keys)]
        t_d  = t_w[t_w["Status Group"] == "Done"]
        t_p  = t_w[t_w["Status Group"] != "Done"]
        t_c  = t_p[t_p["TAT Critical"] == "CRITICAL"]
        avg_tat_d = t_d["TAT (days)"].dropna().mean()
        avg_tat_p = t_p["TAT (days)"].dropna().mean()

        perf = ("\u26a0 Has Critical" if len(t_c) > 0
                else ("\u2713 All Done" if len(t_p) == 0 else "\u25cf Active"))

        emp_rows.append([
            emp, len(grp), total_h,
            round(total_h / len(grp), 2) if len(grp) else 0,
            len(worked_keys),
            t_d["Issue Key"].nunique(), t_p["Issue Key"].nunique(),
            done_h, pend_h, pct_done / 100,
            round(avg_tat_d, 1) if not pd.isna(avg_tat_d) else "",
            round(avg_tat_p, 1) if not pd.isna(avg_tat_p) else "",
            len(t_c), last_log, perf
        ])

    emp_rows.sort(key=lambda x: (-x[2], -x[5]))

    DATA_START = 6
    for ri, row in enumerate(emp_rows, DATA_START):
        ws.append(row)
        alt = ri % 2 == 0
        bg  = "F8FAFC" if alt else "FFFFFF"
        for ci in range(1, len(summary_cols) + 1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = _thin_b()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.cell(ri, 10).number_format = "0.0%"
        if isinstance(ws.cell(ri, 14).value, date):
            ws.cell(ri, 14).number_format = "dd-mmm-yyyy"
        pc = ws.cell(ri, 15)
        if "Critical" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            pc.fill = PatternFill("solid", fgColor="FCE4D6")
        elif "All Done" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="006100", bold=True)
            pc.fill = PatternFill("solid", fgColor="E2F0D9")
        cc = ws.cell(ri, 13)
        if isinstance(cc.value, int) and cc.value > 0:
            cc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            cc.fill = PatternFill("solid", fgColor="FCE4D6")
        ws.row_dimensions[ri].height = 18

    DATA_END = DATA_START + len(emp_rows) - 1

    # Totals row
    tr = DATA_END + 1
    for ci, label in [(1, "TOTAL")]:
        ws.cell(tr, ci, label).font = Font(name="Aptos", bold=True, size=9, color="FFFFFF")
        ws.cell(tr, ci).fill = PatternFill("solid", fgColor=NAVY)
        ws.cell(tr, ci).border = _thin_b()
    for ci, idx in [(2, 1), (3, 2), (5, 4), (6, 5), (7, 6), (8, 7), (9, 8)]:
        v = sum(r[idx] for r in emp_rows if isinstance(r[idx], (int, float)))
        c = ws.cell(tr, ci, round(v, 2))
        c.font = Font(name="Aptos", bold=True, size=9, color="FFFFFF")
        c.fill = PatternFill("solid", fgColor=NAVY)
        c.alignment = Alignment(horizontal="center")
        c.border = _thin_b()
    ws.row_dimensions[tr].height = 20

    # Heatmaps on summary table
    if DATA_END >= DATA_START:
        ws.conditional_formatting.add(
            f"C{DATA_START}:C{DATA_END}",
            ColorScaleRule(start_type="min", start_color="EFF6FF",
                           end_type="max", end_color="1D4ED8"))
        ws.conditional_formatting.add(
            f"F{DATA_START}:F{DATA_END}",
            ColorScaleRule(start_type="min", start_color="F0FDF4",
                           end_type="max", end_color="15803D"))
        ws.conditional_formatting.add(
            f"M{DATA_START}:M{DATA_END}",
            ColorScaleRule(start_type="min", start_color="F0FDF4",
                           end_type="max", end_color="DC2626"))

    # ── Chart data helper sheet ───────────────────────────────────────────────
    n = len(emp_rows)
    ch_ws = wb.create_sheet("_WL_ChartData")
    ch_ws.sheet_state = "hidden"
    ch_ws.append(["Employee", "Total Hours", "Done Hours", "Pending Hours",
                  "Done Tickets", "Pending Tickets", "Critical"])
    for row in emp_rows:
        ch_ws.append([row[0], row[2], row[7], row[8], row[5], row[6], row[12]])

    # Chart 1: Hours Done vs Pending per employee
    ch1 = BarChart()
    ch1.type = "bar"; ch1.grouping = "clustered"
    ch1.title = "Hours Logged: Done vs Pending per Employee"
    ch1.y_axis.title = "Employee"; ch1.x_axis.title = "Hours"
    ch1.height = max(8, min(16, n * 0.6)); ch1.width = 18; ch1.style = 10
    ch1.add_data(Reference(ch_ws, min_col=3, max_col=4, min_row=1, max_row=n + 1),
                 titles_from_data=True)
    ch1.set_categories(Reference(ch_ws, min_col=1, min_row=2, max_row=n + 1))
    ws.add_chart(ch1, f"A{tr + 3}")

    # Chart 2: Tickets Done vs Pending per employee
    ch2 = BarChart()
    ch2.type = "bar"; ch2.grouping = "clustered"
    ch2.title = "Tickets: Done vs Pending per Employee"
    ch2.y_axis.title = "Employee"; ch2.x_axis.title = "Tickets"
    ch2.height = max(8, min(16, n * 0.6)); ch2.width = 18; ch2.style = 10
    ch2.add_data(Reference(ch_ws, min_col=5, max_col=6, min_row=1, max_row=n + 1),
                 titles_from_data=True)
    ch2.set_categories(Reference(ch_ws, min_col=1, min_row=2, max_row=n + 1))
    ws.add_chart(ch2, f"J{tr + 3}")

    # ── Section 2: Monthly worklog trend ─────────────────────────────────────
    chart_rows = max(8, min(16, n * 0.6))
    MO_START = tr + 3 + int(chart_rows) + 4

    _sec_title(ws, MO_START,
               "  Monthly Worklog Trend — Hours Logged per Employee per Month",
               span=16, fill=TEAL)

    months = sorted(m for m in logs["log_month"].unique() if m != "Unknown")
    mo_cols = ["Employee"] + months + ["Total Hours", "Total Entries"]
    hdr_row(ws, mo_cols, fill=TEAL, height=22)

    mo_pivot = logs.groupby(["logger_name", "log_month"])["hours"].sum().unstack(fill_value=0)
    mo_cnt   = logs.groupby(["logger_name", "log_month"]).size().unstack(fill_value=0)
    for m in months:
        if m not in mo_pivot.columns: mo_pivot[m] = 0
        if m not in mo_cnt.columns:   mo_cnt[m]   = 0
    mo_pivot["Total Hours"]   = mo_pivot[months].sum(axis=1)
    mo_pivot["Total Entries"] = mo_cnt[months].sum(axis=1)
    mo_pivot = mo_pivot.sort_values("Total Hours", ascending=False)

    MO_DATA_START = MO_START + 2
    for ri, (emp, row) in enumerate(mo_pivot.iterrows(), MO_DATA_START):
        ws.append([emp] + [round(row.get(m, 0), 1) for m in months]
                  + [round(row["Total Hours"], 1), int(row.get("Total Entries", 0))])
        alt = ri % 2 == 0
        bg  = "F8FAFC" if alt else "FFFFFF"
        for ci in range(1, len(mo_cols) + 1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = _thin_b()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.row_dimensions[ri].height = 18

    MO_DATA_END = MO_DATA_START + len(mo_pivot) - 1

    # Monthly heatmap
    if MO_DATA_END >= MO_DATA_START and months:
        mc_start = get_column_letter(2)
        mc_end   = get_column_letter(1 + len(months))
        ws.conditional_formatting.add(
            f"{mc_start}{MO_DATA_START}:{mc_end}{MO_DATA_END}",
            ColorScaleRule(start_type="min", start_color="F0F9FF",
                           mid_type="percentile", mid_value=50, mid_color="93C5FD",
                           end_type="max", end_color="1D4ED8"))

    # Chart 3: Monthly stacked hours
    if months:
        mo_ch = wb.create_sheet("_WL_MoData")
        mo_ch.sheet_state = "hidden"
        mo_ch.append(["Month"] + list(mo_pivot.index))
        for m in months:
            mo_ch.append([m] + [round(mo_pivot.loc[e, m], 1) for e in mo_pivot.index])

        ch3 = BarChart()
        ch3.type = "col"; ch3.grouping = "stacked"
        ch3.title = "Monthly Hours Logged per Employee (Stacked)"
        ch3.y_axis.title = "Hours"; ch3.x_axis.title = "Month"
        ch3.height = 12; ch3.width = 22; ch3.style = 10
        ch3.add_data(
            Reference(mo_ch, min_col=2, max_col=len(mo_pivot) + 1,
                      min_row=1, max_row=len(months) + 1),
            titles_from_data=True)
        ch3.set_categories(
            Reference(mo_ch, min_col=1, min_row=2, max_row=len(months) + 1))
        ws.add_chart(ch3, f"A{MO_DATA_END + 3}")

    # ── Column widths ─────────────────────────────────────────────────────────
    ws.column_dimensions["A"].width = 26
    for i in range(2, len(summary_cols) + 1):
        ws.column_dimensions[get_column_letter(i)].width = 14
    ws.column_dimensions[get_column_letter(14)].width = 16
    ws.freeze_panes = "A5"
    ws.auto_filter.ref = f"A5:O{DATA_END}"


# ═══════════════════════════════════════════════════════════════════════════════
# PART 6 — EMAIL WORD DOCUMENTS
# ═══════════════════════════════════════════════════════════════════════════════

def _try_import_docx():
    try:
        from docx import Document
        from docx.shared import Pt, RGBColor as DRGBColor, Inches as DInches
        from docx.enum.text import WD_ALIGN_PARAGRAPH
        return Document, Pt, DRGBColor, DInches, WD_ALIGN_PARAGRAPH
    except ImportError:
        return None

def _heading(doc, text, level=1, color=None):
    p = doc.add_heading(text, level=level)
    if color:
        for run in p.runs:
            run.font.color.rgb = color
    return p

def _para(doc, text, bold=False, italic=False, color=None, size=None):
    p = doc.add_paragraph()
    run = p.add_run(text)
    run.bold = bold
    run.italic = italic
    if color: run.font.color.rgb = color
    if size:  run.font.size = size
    return p

def _table_in_doc(doc, headers, rows, Pt_cls):
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.style = "Table Grid"
    hdr_cells = table.rows[0].cells
    for i, h in enumerate(headers):
        hdr_cells[i].text = str(h)
        for run in hdr_cells[i].paragraphs[0].runs:
            run.bold = True
            run.font.size = Pt_cls(9)
    for ri, row in enumerate(rows, 1):
        for ci, val in enumerate(row):
            table.rows[ri].cells[ci].text = str(val if val is not None else "")
            for run in table.rows[ri].cells[ci].paragraphs[0].runs:
                run.font.size = Pt_cls(9)


def make_email_docs(t, asof, out_dir):
    """
    Generate two Word documents:
    1. Individual_Pending_Emails.docx  — one section per assignee
    2. Group_Pending_Email.docx        — single group email
    """
    imp = _try_import_docx()
    if imp is None:
        say("  NOTE: python-docx not installed — skipping Word email docs. Run: pip install python-docx")
        _make_email_md(t, asof, out_dir)
        return

    Document, Pt_cls, DRGBColor, DInches, WD_ALIGN = imp

    pending = t[t["Status Group"] != "Done"].copy()
    pending = pending.sort_values("TAT (days)", ascending=False, na_position="last")

    # ── 1. Individual emails ─────────────────────────────────────────────────
    doc_ind = Document()
    doc_ind.core_properties.title = "Genus Pulse — Individual Pending Task Emails"

    _heading(doc_ind, "Genus Pulse — Individual Pending Task Emails", level=1)
    _para(doc_ind, f"Generated: {datetime.now():%d-%b-%Y %H:%M}  |  Snapshot: {asof:%d-%b-%Y}  |  TAT Threshold: {TAT_THRESHOLD_DAYS} working days", italic=True)
    _para(doc_ind, "Instructions: Fill in the TO email address for each assignee. Review and personalise before sending.", bold=True)
    doc_ind.add_page_break()

    assignees = [a for a in sorted(pending["Assignee"].unique()) if a != "(Unassigned)"]

    for name in assignees:
        grp = pending[pending["Assignee"] == name]
        critical = grp[grp["TAT Critical"] == "CRITICAL"]
        done_all = t[(t["Assignee"] == name) & (t["Status Group"] == "Done")]

        _heading(doc_ind, f"Email: {name}", level=2)

        # Email header block
        meta = doc_ind.add_table(rows=4, cols=2)
        meta.style = "Table Grid"
        for ri, (label, val) in enumerate([
            ("To:", f"[{name}'s email address — fill from directory]"),
            ("CC:", "[Manager / Team Lead]"),
            ("Subject:", f"Action Required: Pending Jira Tasks — {name} — {asof:%d-%b-%Y}"),
            ("Date:", f"{datetime.now():%d-%b-%Y}"),
        ]):
            meta.rows[ri].cells[0].text = label
            meta.rows[ri].cells[1].text = val
            for run in meta.rows[ri].cells[0].paragraphs[0].runs:
                run.bold = True; run.font.size = Pt_cls(10)
            for run in meta.rows[ri].cells[1].paragraphs[0].runs:
                run.font.size = Pt_cls(10)

        doc_ind.add_paragraph()

        # Body
        body_lines = [
            f"Dear {name},",
            "",
            f"This is a friendly reminder regarding your pending Jira tasks as of {asof:%d-%b-%Y}.",
            "",
            f"Summary:",
            f"  • Total assigned tickets:  {len(t[t['Assignee']==name])}",
            f"  • Completed (Done):         {len(done_all)}",
            f"  • Pending:                  {len(grp)}",
            f"  • CRITICAL (TAT > {TAT_THRESHOLD_DAYS} days): {len(critical)}",
            "",
        ]
        if len(critical) > 0:
            body_lines += [
                f"⚠ CRITICAL ITEMS (TAT exceeds {TAT_THRESHOLD_DAYS} working days):",
                "Please prioritise these immediately and update the Jira status or add a comment with the next action.",
                "",
            ]

        for line in body_lines:
            _para(doc_ind, line)

        # Critical table
        if len(critical) > 0:
            crit_rows = [(r["Issue Key"], str(r["Summary"])[:80],
                          r["Status"], r["Priority"],
                          r["TAT (days)"], r["TAT Label"])
                         for _, r in critical.head(10).iterrows()]
            _table_in_doc(doc_ind,
                          ["Issue Key","Summary","Status","Priority","TAT (days)","TAT Label"],
                          crit_rows, Pt_cls)
            doc_ind.add_paragraph()

        # All pending table
        _para(doc_ind, "All Pending Items:", bold=True)
        pend_rows = [(r["Issue Key"], str(r["Summary"])[:70],
                      r["Status"], r["Priority"],
                      r["TAT (days)"], r["TAT Critical"])
                     for _, r in grp.head(15).iterrows()]
        _table_in_doc(doc_ind,
                      ["Issue Key","Summary","Status","Priority","TAT (days)","TAT Status"],
                      pend_rows, Pt_cls)

        _para(doc_ind, "")
        _para(doc_ind, "Please update each ticket with the current status, next action, and expected completion date.")
        _para(doc_ind, "If any item is blocked, please note the dependency and the support required.")
        _para(doc_ind, "")
        _para(doc_ind, "Thank you for your prompt attention.")
        _para(doc_ind, "")
        _para(doc_ind, "Regards,")
        _para(doc_ind, "[Manager Name]")
        _para(doc_ind, "[Team / Department]")
        doc_ind.add_page_break()

    ind_path = out_dir / "Individual_Pending_Emails.docx"
    doc_ind.save(ind_path)
    say(f"  Saved: {ind_path.name}")

    # ── 2. Group email ───────────────────────────────────────────────────────
    doc_grp = Document()
    doc_grp.core_properties.title = "Genus Pulse — Group Pending Task Email"

    _heading(doc_grp, "Genus Pulse — Group Pending Task Email", level=1)
    _para(doc_grp, f"Generated: {datetime.now():%d-%b-%Y %H:%M}  |  Snapshot: {asof:%d-%b-%Y}", italic=True)
    doc_grp.add_paragraph()

    # Email header
    meta = doc_grp.add_table(rows=4, cols=2)
    meta.style = "Table Grid"
    all_names = ", ".join(assignees[:8]) + (" ..." if len(assignees) > 8 else "")
    for ri, (label, val) in enumerate([
        ("To:", "[Team Distribution List / All Assignees]"),
        ("CC:", "[Manager] [Team Lead]"),
        ("Subject:", f"Team Action Required: Pending Jira Tasks — {asof:%d-%b-%Y}"),
        ("Date:", f"{datetime.now():%d-%b-%Y}"),
    ]):
        meta.rows[ri].cells[0].text = label
        meta.rows[ri].cells[1].text = val
        for run in meta.rows[ri].cells[0].paragraphs[0].runs:
            run.bold = True; run.font.size = Pt_cls(10)
        for run in meta.rows[ri].cells[1].paragraphs[0].runs:
            run.font.size = Pt_cls(10)

    doc_grp.add_paragraph()

    total_pending  = len(pending)
    total_critical = int((pending["TAT Critical"] == "CRITICAL").sum())

    grp_lines = [
        "Dear Team,",
        "",
        f"Please find below the summary of pending Jira tasks as of {asof:%d-%b-%Y}.",
        f"TAT threshold is {TAT_THRESHOLD_DAYS} working days. Items exceeding this are marked CRITICAL.",
        "",
        f"Team Summary:",
        f"  • Total pending tickets:      {total_pending}",
        f"  • CRITICAL (TAT > {TAT_THRESHOLD_DAYS} days):  {total_critical}",
        f"  • Assignees with pending work: {len(assignees)}",
        "",
        "Please review your assigned items, update the Jira status, and add a comment with the next action.",
        "For CRITICAL items, please provide an update by end of day.",
        "",
    ]
    for line in grp_lines:
        _para(doc_grp, line)

    # Assignee summary table
    _para(doc_grp, "Assignee Summary:", bold=True)
    asgn_rows = []
    for name in assignees:
        grp2 = pending[pending["Assignee"] == name]
        crit2 = grp2[grp2["TAT Critical"] == "CRITICAL"]
        asgn_rows.append((name, len(grp2), len(crit2),
                          f"{grp2['TAT (days)'].dropna().mean():.1f}d" if grp2["TAT (days)"].dropna().any() else "—"))
    _table_in_doc(doc_grp,
                  ["Assignee","Pending","Critical","Avg TAT"],
                  asgn_rows, Pt_cls)

    doc_grp.add_paragraph()
    _para(doc_grp, "Top Critical Items (all assignees):", bold=True)
    top_crit = pending[pending["TAT Critical"] == "CRITICAL"].head(20)
    crit_rows2 = [(r["Issue Key"], str(r["Summary"])[:65],
                   r["Assignee"], r["Status"],
                   r["TAT (days)"], r["Priority"])
                  for _, r in top_crit.iterrows()]
    _table_in_doc(doc_grp,
                  ["Issue Key","Summary","Assignee","Status","TAT (days)","Priority"],
                  crit_rows2, Pt_cls)

    doc_grp.add_paragraph()
    _para(doc_grp, "Please ensure all items are updated in Jira with the latest status and next action.")
    _para(doc_grp, "")
    _para(doc_grp, "Regards,")
    _para(doc_grp, "[Manager Name]")
    _para(doc_grp, "[Team / Department]")

    grp_path = out_dir / "Group_Pending_Email.docx"
    doc_grp.save(grp_path)
    say(f"  Saved: {grp_path.name}")


def _make_email_md(t, asof, out_dir):
    """Fallback: write emails as Markdown if python-docx not available."""
    pending = t[t["Status Group"] != "Done"].copy()
    pending = pending.sort_values("TAT (days)", ascending=False, na_position="last")
    lines = [f"# Genus Pulse — Pending Task Emails\n",
             f"**Snapshot:** {asof:%d-%b-%Y}  |  **TAT Threshold:** {TAT_THRESHOLD_DAYS} days\n",
             "_Install python-docx for Word format: pip install python-docx_\n\n---\n"]

    for name in sorted(pending["Assignee"].unique()):
        if name == "(Unassigned)": continue
        grp = pending[pending["Assignee"] == name]
        critical = grp[grp["TAT Critical"] == "CRITICAL"]
        lines += [f"## {name}\n",
                  f"**To:** [{name}'s email]  **Subject:** Pending Jira Tasks — {asof:%d-%b-%Y}\n",
                  f"Pending: {len(grp)}  |  Critical: {len(critical)}\n"]
        if len(critical):
            lines.append("**CRITICAL items:**\n")
            for _, r in critical.head(8).iterrows():
                lines.append(f"- {r['Issue Key']} — {str(r['Summary'])[:80]} ({r['TAT Label']})\n")
        lines.append("\n---\n")

    (out_dir / "Pending_Emails.md").write_text("\n".join(lines), encoding="utf-8")
    say("  Saved: Pending_Emails.md (Markdown fallback)")

# ═══════════════════════════════════════════════════════════════════════════════
# PART 7 — APPRECIATION EMAIL DOC
# ═══════════════════════════════════════════════════════════════════════════════

def make_appreciation_doc(t, asof, out_dir):
    imp = _try_import_docx()
    if imp is None:
        return  # already warned in make_email_docs

    Document, Pt_cls, DRGBColor, DInches, WD_ALIGN = imp
    doc = Document()
    doc.core_properties.title = "Genus Pulse — Performance Appreciation Emails"

    _heading(doc, "Genus Pulse — Performance Appreciation Emails", level=1)
    _para(doc, f"Generated: {datetime.now():%d-%b-%Y %H:%M}  |  Snapshot: {asof:%d-%b-%Y}", italic=True)
    _para(doc, "Personalise before sending. These are factual summaries, not performance ratings.", bold=True)
    doc.add_page_break()

    done_tickets = t[t["Status Group"] == "Done"]

    for name, grp in done_tickets.groupby("Assignee"):
        if name == "(Unassigned)": continue
        all_assigned = t[t["Assignee"] == name]
        pending = all_assigned[all_assigned["Status Group"] != "Done"]
        avg_tat = grp["TAT (days)"].dropna().mean()
        recent = grp.sort_values("Resolved", ascending=False).head(5)

        _heading(doc, f"Appreciation: {name}", level=2)

        meta = doc.add_table(rows=3, cols=2)
        meta.style = "Table Grid"
        for ri, (label, val) in enumerate([
            ("To:", f"[{name}'s email address]"),
            ("Subject:", f"Appreciation — Jira Delivery — {asof:%d-%b-%Y}"),
            ("CC:", "[Manager]"),
        ]):
            meta.rows[ri].cells[0].text = label
            meta.rows[ri].cells[1].text = val
            for run in meta.rows[ri].cells[0].paragraphs[0].runs:
                run.bold = True; run.font.size = Pt_cls(10)
            for run in meta.rows[ri].cells[1].paragraphs[0].runs:
                run.font.size = Pt_cls(10)

        doc.add_paragraph()

        body = [
            f"Dear {name},",
            "",
            f"Thank you for your contributions reflected in the current Jira export (snapshot: {asof:%d-%b-%Y}).",
            "",
            f"Highlights:",
            f"  • Completed tickets:  {len(grp)} of {len(all_assigned)} assigned ({len(grp)/len(all_assigned)*100:.1f}% completion)",
            f"  • Average TAT (done): {avg_tat:.1f} working days" if not pd.isna(avg_tat) else "  • Average TAT: N/A",
            f"  • Pending items:      {len(pending)}",
            "",
            "Recent completed items:",
        ]
        for line in body:
            _para(doc, line)

        rec_rows = [(r["Issue Key"], str(r["Summary"])[:80], str(r["Resolved"] or ""))
                    for _, r in recent.iterrows()]
        _table_in_doc(doc, ["Issue Key","Summary","Resolved"], rec_rows, Pt_cls)

        doc.add_paragraph()
        _para(doc, "Please let me know if any attribution or status needs correction.")
        _para(doc, "")
        _para(doc, "Regards,")
        _para(doc, "[Manager Name]")
        doc.add_page_break()

    path = out_dir / "Appreciation_Emails.docx"
    doc.save(path)
    say(f"  Saved: {path.name}")


# ═══════════════════════════════════════════════════════════════════════════════
# PART 8 — POWERPOINT DECK
# ═══════════════════════════════════════════════════════════════════════════════

def _addtext_ppt(slide, text, x, y, w, h, size=14, bold=False, color=NAVY):
    from pptx.util import Inches as PI, Pt as PPt
    from pptx.dml.color import RGBColor as PRGB
    box = slide.shapes.add_textbox(PI(x), PI(y), PI(w), PI(h))
    tf = box.text_frame; tf.word_wrap = True
    p = tf.paragraphs[0]; p.text = str(text)
    p.font.name = "Aptos"; p.font.size = PPt(size)
    p.font.bold = bold; p.font.color.rgb = PRGB.from_string(color)

def make_pptx(t, asof, out_dir, monthly):
    prs = Presentation()
    prs.slide_width  = Inches(13.33)
    prs.slide_height = Inches(7.5)

    def new_slide(title, subtitle=""):
        s = prs.slides.add_slide(prs.slide_layouts[6])
        s.background.fill.solid()
        s.background.fill.fore_color.rgb = RGBColor.from_string("F3F6FA")
        _addtext_ppt(s, title,    0.5, 0.3, 12, 0.6, 24, True, NAVY)
        _addtext_ppt(s, subtitle, 0.5, 1.0, 12, 0.4, 11, False, GRAY)
        return s

    def kpi_box(s, x, y, val, label, color=BLUE):
        sh = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE,
                                Inches(x), Inches(y), Inches(2.6), Inches(1.0))
        sh.fill.solid(); sh.fill.fore_color.rgb = RGBColor.from_string("FFFFFF")
        sh.line.color.rgb = RGBColor.from_string("D9E2EF")
        _addtext_ppt(s, val,   x+0.15, y+0.08, 2.2, 0.45, 22, True, color)
        _addtext_ppt(s, label, x+0.15, y+0.58, 2.2, 0.28, 10, False, GRAY)

    # Title slide
    s0 = prs.slides.add_slide(prs.slide_layouts[6])
    s0.background.fill.solid()
    s0.background.fill.fore_color.rgb = RGBColor.from_string(NAVY)
    _addtext_ppt(s0, "Genus Pulse — Jira V2 Report", 0.8, 1.5, 12, 0.9, 34, True, "FFFFFF")
    _addtext_ppt(s0, f"Snapshot: {asof:%d-%b-%Y}  |  Op Issue >3d = CRITICAL  |  Defect/Bug >6d = CRITICAL", 0.85, 2.6, 11, 0.4, 16, False, "CBD5E1")
    _addtext_ppt(s0, "Critical = Pending ticket exceeding issue-type TAT threshold", 0.85, 5.8, 11, 0.4, 14, False, "FFFFFF")

    # Executive snapshot
    total      = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] != "Done").sum())
    critical_n = int((t["TAT Critical"] == "CRITICAL").sum())

    s1 = new_slide("Executive Snapshot", f"Snapshot: {asof:%d-%b-%Y}")
    kpi_box(s1, 0.5,  2.0, total,      "Total Tickets",       BLUE)
    kpi_box(s1, 3.3,  2.0, done_n,     "Done",                GREEN)
    kpi_box(s1, 6.1,  2.0, pending_n,  "Pending",             GOLD)
    kpi_box(s1, 8.9,  2.0, critical_n, f"Critical (TAT>{TAT_THRESHOLD_DAYS}d)", RED)
    _addtext_ppt(s1, f"TAT: Operational Issue >3 working days = CRITICAL  |  Defect/Bug >6 working days = CRITICAL", 0.5, 4.2, 12, 0.4, 12, False, GRAY)

    # Monthly trend slide
    s2 = new_slide("Monthly Ticket Flow", "Created vs Done vs Critical per month")
    months = sorted(monthly.keys())
    if months:
        mx = max(max(v.values()) for v in monthly.values()) or 1
        x0, y0, cw, ch_h = 0.8, 1.8, 11.5, 4.0
        step = cw / max(len(months), 1)
        for i, k in enumerate(months):
            for j, (key2, color2) in enumerate([("Created", BLUE), ("Done", GREEN), ("Critical", RED)]):
                h = ch_h * monthly[k].get(key2, 0) / mx
                if h < 0.02: continue
                sh = s2.shapes.add_shape(
                    MSO_SHAPE.RECTANGLE,
                    Inches(x0 + i*step + j*0.18), Inches(y0 + ch_h - h),
                    Inches(min(0.16, step*0.28)), Inches(max(0.02, h))
                )
                sh.fill.solid(); sh.fill.fore_color.rgb = RGBColor.from_string(color2)
                sh.line.fill.background()
            _addtext_ppt(s2, k, x0 + i*step, y0 + ch_h + 0.1, step, 0.25, 7, False, GRAY)
        _addtext_ppt(s2, "■ Created", 0.5, 6.5, 2, 0.3, 10, False, BLUE)
        _addtext_ppt(s2, "■ Done",    2.5, 6.5, 2, 0.3, 10, False, GREEN)
        _addtext_ppt(s2, "■ Critical",4.5, 6.5, 2, 0.3, 10, False, RED)

    # Assignee critical slide
    s3 = new_slide("Critical Pending by Assignee", f"TAT > {TAT_THRESHOLD_DAYS} working days")
    pending = t[t["Status Group"] != "Done"]
    by_asgn = pending.groupby("Assignee").agg(
        Pending=("Issue Key","count"),
        Critical=("TAT Critical", lambda x: (x=="CRITICAL").sum())
    ).sort_values("Critical", ascending=False).head(10)

    y = 1.6
    for name, row in by_asgn.iterrows():
        bar_w = min(6.0, row["Critical"] / max(by_asgn["Critical"].max(), 1) * 6.0)
        if bar_w > 0:
            sh = s3.shapes.add_shape(MSO_SHAPE.RECTANGLE,
                                     Inches(3.5), Inches(y), Inches(bar_w), Inches(0.32))
            sh.fill.solid(); sh.fill.fore_color.rgb = RGBColor.from_string(RED if row["Critical"] > 0 else TEAL)
            sh.line.fill.background()
        _addtext_ppt(s3, str(name)[:28], 0.4, y, 3.0, 0.32, 11, True)
        _addtext_ppt(s3, f"{int(row['Critical'])} critical / {int(row['Pending'])} pending",
                     9.8, y, 3.0, 0.32, 10, False, GRAY)
        y += 0.46

    # Top critical items slide
    s4 = new_slide("Top Critical Items", f"Pending tickets with TAT > {TAT_THRESHOLD_DAYS} working days (oldest first)")
    top = t[t["TAT Critical"] == "CRITICAL"].sort_values("TAT (days)", ascending=False).head(8)
    y = 1.6
    for _, r in top.iterrows():
        _addtext_ppt(s4, f"{r['Issue Key']}  |  {str(r['Summary'])[:70]}", 0.5, y, 9.5, 0.28, 10, True)
        _addtext_ppt(s4, f"{r['Assignee']}  |  {r['TAT Label']}  |  {r['Priority']}", 0.5, y+0.3, 9.5, 0.25, 9, False, GRAY)
        y += 0.65

    # Action slide
    s5 = new_slide("Recommended Actions", "Steps to resolve critical and pending items")
    actions = [
        f"1. Review all {critical_n} CRITICAL tickets (TAT > {TAT_THRESHOLD_DAYS} days) — update status or add blocker note in Jira.",
        "2. Assignees with critical items: provide update by end of day.",
        "3. Items with no due date: agree and set a due date in Jira.",
        "4. Overdue items: confirm new target date with assignee and stakeholder.",
        "5. Use Individual_Pending_Emails.docx to notify each assignee directly.",
        "6. Use Group_Pending_Email.docx for team-wide communication.",
        "7. Re-run Run_Reports_V2.bat after updates to refresh all reports.",
    ]
    for i, a in enumerate(actions):
        _addtext_ppt(s5, a, 0.6, 1.6 + i*0.68, 12, 0.5, 13)

    path = out_dir / "Jira_V2_Report.pptx"
    prs.save(path)
    say(f"  Saved: {path.name}")


# ═══════════════════════════════════════════════════════════════════════════════
# PART 9 — MAIN ENTRY POINT
# ═══════════════════════════════════════════════════════════════════════════════

def newest_csv(folder):
    """Return Jira Input.csv if present, else the largest (most rows) CSV, else newest."""
    folder = Path(folder)
    # Prefer the canonical Jira export file
    preferred = folder / "Jira Input.csv"
    if preferred.exists():
        return preferred
    files = [f for f in folder.glob("*.csv")
             if f.is_file() and not f.name.startswith("~$")
             and f.name.lower() != "worklog_authors.csv"]
    if not files:
        # last resort — any csv
        files = [f for f in folder.glob("*.csv")
                 if f.is_file() and not f.name.startswith("~$")]
    return max(files, key=lambda f: f.stat().st_size) if files else None


def main():
    ap = argparse.ArgumentParser(description="Jira Reporting V2 — TAT + Additional merge")
    ap.add_argument("csv", nargs="?", help="Jira CSV (default: newest in input/)")
    ap.add_argument("--as-of", help="Snapshot date e.g. 2026-10-30")
    ap.add_argument("--output-dir", default=str(OUTPUT_V2))
    args = ap.parse_args()

    raw = Path(args.csv) if args.csv else newest_csv(INPUT_DIR)
    if not raw or not raw.exists():
        raise SystemExit(f"No CSV found in {INPUT_DIR}")

    out = Path(args.output_dir)
    out.mkdir(parents=True, exist_ok=True)

    say("=" * 60)
    say("JIRA REPORTING V2 — Starting")
    say("=" * 60)

    # ── 1. Load CSV ──────────────────────────────────────────────────────────
    say(f"\n[1/7] Loading CSV: {raw.name}")
    jira_df = load_csv(raw)
    # Guard: if this CSV has no Issue key column it's the wrong file
    if not any(norm(c) in ("issue key", "issuekey") for c in jira_df.columns):
        # Try to find Jira Input.csv explicitly
        fallback = INPUT_DIR / "Jira Input.csv"
        if fallback.exists() and fallback != raw:
            say(f"      WARNING: {raw.name} has no Issue key — switching to Jira Input.csv")
            raw = fallback
            jira_df = load_csv(raw)
        else:
            raise SystemExit(
                f"ERROR: {raw.name} does not look like a Jira export (no 'Issue key' column).\n"
                f"Place your Jira CSV export as 'input/Jira Input.csv' and re-run."
            )
    say(f"      {len(jira_df)} rows, {len(jira_df.columns)} columns")

    # ── 2. Snapshot date ─────────────────────────────────────────────────────
    if args.as_of:
        asof = pd.to_datetime(args.as_of).date()
    else:
        upd_col = next((i for i, c in enumerate(jira_df.columns) if norm(c) == "updated"), None)
        if upd_col is not None:
            dates = [to_date(v) for v in jira_df.iloc[:, upd_col] if v]
            asof = max([d for d in dates if d], default=date.today())
        else:
            asof = date.today()
    say(f"      Snapshot date: {asof:%d-%b-%Y}")

    # ── 3. Load Additional/ ──────────────────────────────────────────────────
    say(f"\n[2/7] Loading Additional/ folder: {ADD_DIR}")
    additional_data = load_additional_xlsx(ADD_DIR)
    say(f"      {len(additional_data)} sheet(s) loaded")

    # ── 4. Build master ──────────────────────────────────────────────────────
    say("\n[3/7] Building master ticket table with TAT")
    t = build_master(jira_df, asof)
    say(f"      {len(t)} tickets | Done: {int((t['Status Group']=='Done').sum())} | "
        f"Pending: {int((t['Status Group']!='Done').sum())} | "
        f"Critical: {int((t['TAT Critical']=='CRITICAL').sum())}")

    # ── 5. Build Excel tracker ───────────────────────────────────────────────
    say("\n[4/7] Building Excel tracker (Output_V2/Jira_V2_Tracker.xlsx)")
    wb, monthly, daily = build_tracker(t, asof, out / "Jira_V2_Tracker.xlsx", additional_data)

    # All tickets sheet
    tk_ws = wb.create_sheet("All Tickets")
    write_df(tk_ws, t)
    style_sheet(tk_ws)

    # TAT Analysis
    add_tat_sheet(wb, t)

    # Assignee TAT Summary
    add_assignee_tat(wb, t, asof)

    # Pending & Critical
    add_pending_critical(wb, t)

    # Monthly Performance
    add_monthly_performance(wb, t)

    # Worklog Performance
    say("      Building Worklog Performance sheet...")
    add_worklog_performance(wb, t, jira_df, asof)

    # Additional data sheets
    add_additional_sheets(wb, additional_data)

    # Sheet tab colours
    colors = {
        "Dashboard":           "2563EB",
        "TAT Analysis":        "DC2626",
        "Pending & Critical":  "EA580C",
        "Assignee TAT Summary":"D97706",
        "Worklog Performance":  "7C3AED",
        "Monthly Trend":       "0F766E",
        "Daily Trend":         "0F766E",
        "All Tickets":         "64748B",
    }
    for s in wb._sheets:
        s.sheet_properties.tabColor = colors.get(s.title, "94A3B8")

    wb.active = 0
    tracker_path = out / "Jira_V2_Tracker.xlsx"
    tmp = tracker_path.with_suffix(".tmp")
    wb.save(tmp); os.replace(tmp, tracker_path)
    say(f"  Saved: {tracker_path.name}")

    # ── 6. Email Word docs ───────────────────────────────────────────────────
    say("\n[5/7] Generating email Word documents")
    make_email_docs(t, asof, out)
    make_appreciation_doc(t, asof, out)

    # ── 7. PowerPoint deck ───────────────────────────────────────────────────
    say("\n[6/7] Generating PowerPoint deck")
    make_pptx(t, asof, out, monthly)

    # ── 8. Summary markdown ──────────────────────────────────────────────────
    say("\n[7/7] Writing summary report")
    pending = t[t["Status Group"] != "Done"]
    critical = pending[pending["TAT Critical"] == "CRITICAL"]
    lines = [
        "# Jira V2 Report Summary",
        f"**Snapshot:** {asof:%d-%b-%Y}  |  **TAT:** Operational Issue >3d = CRITICAL, Defect/Bug >6d = CRITICAL",
        f"**Generated:** {datetime.now():%d-%b-%Y %H:%M}",
        "",
        "## Key Metrics",
        f"| Metric | Count |",
        f"|---|---:|",
        f"| Total Tickets | {len(t)} |",
        f"| Done | {int((t['Status Group']=='Done').sum())} |",
        f"| Pending | {len(pending)} |",
        f"| CRITICAL (TAT>{TAT_THRESHOLD_DAYS}d) | {len(critical)} |",
        f"| In Progress | {int((t['Status Group']=='In Progress').sum())} |",
        "",
        "## Critical Pending (Top 20)",
        "| Issue Key | Assignee | TAT | Priority | Status |",
        "|---|---|---:|---|---|",
    ]
    for _, r in critical.sort_values("TAT (days)", ascending=False).head(20).iterrows():
        lines.append(f"| {r['Issue Key']} | {r['Assignee']} | {r['TAT (days)']}d | {r['Priority']} | {r['Status']} |")

    lines += [
        "",
        "## Output Files",
        f"- `Jira_V2_Tracker.xlsx` — Full tracker with TAT, charts, monthly performance",
        f"- `Individual_Pending_Emails.docx` — Per-assignee pending task emails",
        f"- `Group_Pending_Email.docx` — Team-wide pending task email",
        f"- `Appreciation_Emails.docx` — Performance appreciation emails",
        f"- `Jira_V2_Report.pptx` — Executive summary deck",
        "",
        "## Done Status Definition",
        "Done, Closed, Not Required, Released, QA Done",
    ]
    (out / "V2_Summary.md").write_text("\n".join(lines), encoding="utf-8")
    say(f"  Saved: V2_Summary.md")

    say("\n" + "=" * 60)
    say("JIRA REPORTING V2 — COMPLETE")
    say(f"All outputs in: {out}")
    say("=" * 60)
    return 0


if __name__ == "__main__":
    code = 1
    try:
        code = main()
    except SystemExit as e:
        print(e if isinstance(e.code, str) else "", flush=True)
        code = 1 if e.code else 0
    except Exception:
        traceback.print_exc()
    if os.name == "nt" and len(sys.argv) == 1 and not os.environ.get("JIRA_REPORT_NO_PAUSE"):
        input("\nPress Enter to close...")
    sys.exit(code)
