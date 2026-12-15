#!/usr/bin/env python3
"""
JIRA Status Dynamic Pivot V4 — Manager Edition
Reads Jira Input.csv → Output_V2/JIRA_Pivot_V4_Manager.xlsx
TAT: Operational Issue = 3 days, Defect/Bug = 6 days
"""
import sys, os, re, warnings
from datetime import date, datetime, timedelta
from pathlib import Path
from functools import lru_cache
from collections import defaultdict

import numpy as np
import pandas as pd
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side, GradientFill
from openpyxl.utils import get_column_letter
from openpyxl.formatting.rule import ColorScaleRule, FormulaRule
from openpyxl.chart import BarChart, LineChart, PieChart, Reference
from openpyxl.chart.label import DataLabelList

warnings.filterwarnings("ignore")
sys.stdout.reconfigure(encoding="utf-8", errors="replace")

# ── Paths ─────────────────────────────────────────────────────────────────────
BASE      = Path(__file__).resolve().parent
INPUT_CSV = BASE / "input" / "Jira Input.csv"
OUT_DIR   = BASE / "Output_V2"
OUT_FILE  = OUT_DIR / "JIRA_Pivot_V4_Manager.xlsx"

# ── Palette ───────────────────────────────────────────────────────────────────
NAVY    = "17324D"
BLUE    = "2563EB"
TEAL    = "0F766E"
GOLD    = "D97706"
RED     = "DC2626"
GREEN   = "16A34A"
GRAY    = "64748B"
ORANGE  = "EA580C"
PURPLE  = "7C3AED"
LTBLUE  = "EFF6FF"
LTGREEN = "F0FDF4"
LTRED   = "FEF2F2"
LTGOLD  = "FFFBEB"
WHITE   = "FFFFFF"

# ── TAT thresholds by issue type ──────────────────────────────────────────────
TAT_THRESHOLDS = {
    "operational issue": 3,
    "defect/bug":        6,
    "defect":            6,
    "bug":               6,
}
DEFAULT_TAT = 3

DONE_STATUSES = {"done", "closed", "not required", "released", "qa done", "rejected"}

STATUS_MAP = {
    "to do": "Open", "new": "Open", "reopened": "Open", "pending": "Open",
    "in progress": "In Progress", "resolution in progress": "In Progress",
    "fix in progress": "In Progress", "dev in progress": "In Progress",
    "qa in progress": "In Progress", "under qa validation": "In Progress",
    "ready for qa": "In Progress", "in analysis": "In Progress", "on hold": "In Progress",
    "done": "Done", "closed": "Done", "not required": "Done",
    "released": "Done", "qa done": "Done", "rejected": "Done",
}

AGE_BUCKETS = [(0, 7, "0–7 days"), (7, 15, "8–15 days"),
               (15, 30, "16–30 days"), (30, 60, "31–60 days"),
               (60, 90, "61–90 days"), (90, 9999, "90+ days")]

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
    if not s or s in ("-", "None", "nan", ""): return None
    for f in _FMTS:
        try: return pd.Timestamp(datetime.strptime(s, f))
        except ValueError: pass
    try:
        v = pd.to_datetime(s, dayfirst=True)
        return None if pd.isna(v) else pd.Timestamp(v)
    except Exception: return None

def to_date(x):
    ts = parse_ts(str(x))
    return ts.date() if ts else None

def workdays(start, end):
    if not start or not end or end < start: return 0
    return max(0, int(np.busday_count(start, end + timedelta(days=1))))

def tat_threshold(issue_type):
    return TAT_THRESHOLDS.get(str(issue_type).lower().strip(), DEFAULT_TAT)

def status_group(status):
    return STATUS_MAP.get(str(status).lower().strip(), "Open")

def age_bucket(days):
    if days is None: return "Unknown"
    for lo, hi, label in AGE_BUCKETS:
        if lo <= days < hi: return label
    return "90+ days"

def say(msg=""): print(msg, flush=True)

# ── Load CSV ──────────────────────────────────────────────────────────────────
def load_csv():
    for enc in ("utf-8-sig", "utf-8", "cp1252"):
        try:
            df = pd.read_csv(INPUT_CSV, dtype=str, keep_default_na=False, encoding=enc)
            df.columns = [c.strip() for c in df.columns]
            return df
        except UnicodeDecodeError:
            pass
    raise ValueError(f"Cannot decode {INPUT_CSV}")

def gcol(df, *names):
    nh = {c.lower().strip(): c for c in df.columns}
    for n in names:
        if n.lower().strip() in nh: return nh[n.lower().strip()]
    return None

def gval(row, df, *names):
    c = gcol(df, *names)
    return str(row[c]).strip() if c and c in row.index else ""

# ── Build master ──────────────────────────────────────────────────────────────
def build_master(df, asof):
    rows = []
    for _, s in df.iterrows():
        g = lambda *n: gval(s, df, *n)
        key        = g("Issue key")
        if not key: continue
        issue_type = g("Issue Type")
        status     = g("Status")
        assignee   = g("Assignee") or "(Unassigned)"
        priority   = g("Priority")
        reporter   = g("Reporter")
        app        = g("Custom field (Application)")
        pkg        = g("Custom field (Package)")
        root_cause = g("Custom field (Root Cause Category)")
        summary    = g("Summary")
        created_s  = g("Created")
        resolved_s = g("Resolved")
        done_s     = g("Custom field (Done Date)")
        sc_chg     = g("Status category changed")
        due_s      = g("Due date", "Due Date")
        updated_s  = g("Updated")
        status_cat = g("Status category", "Status Category")
        sprint     = g("Sprint")
        month_yr   = g("Custom field (Month /Year)", "Custom field (Month)")

        created  = to_date(created_s)
        resolved = to_date(resolved_s) or to_date(done_s) or to_date(sc_chg)
        due      = to_date(due_s)
        updated  = to_date(updated_s)

        sg = status_group(status)
        threshold = tat_threshold(issue_type)
        end = resolved if (sg == "Done" and resolved) else asof
        tat = workdays(created, end) if created else None
        is_critical = (sg != "Done") and (tat is not None) and (tat > threshold)
        age = (asof - created).days if created else None

        if sg == "Done":
            tat_flag = "Done"
        elif is_critical:
            tat_flag = "CRITICAL"
        else:
            tat_flag = "OK"

        if sg == "Done":
            due_status = "Completed"
        elif not due:
            due_status = "No Due Date"
        elif due < asof:
            due_status = "Overdue"
        elif (due - asof).days <= threshold:
            due_status = f"Due Soon"
        else:
            due_status = "Future"

        rows.append({
            "Issue Key":    key,
            "Issue Type":   issue_type,
            "Summary":      summary,
            "Assignee":     assignee,
            "Reporter":     reporter,
            "Priority":     priority,
            "Status":       status,
            "Status Group": sg,
            "Application":  app,
            "Package":      pkg,
            "Root Cause":   root_cause,
            "Sprint":       sprint,
            "Month/Year":   month_yr,
            "Created":      created,
            "Resolved":     resolved,
            "Due Date":     due,
            "Updated":      updated,
            "Age (days)":   age,
            "Age Bucket":   age_bucket(age),
            "TAT (days)":   tat,
            "TAT Threshold":threshold,
            "TAT Flag":     tat_flag,
            "Due Status":   due_status,
        })
    return pd.DataFrame(rows)

# ═══════════════════════════════════════════════════════════════════════════════
# EXCEL HELPERS
# ═══════════════════════════════════════════════════════════════════════════════

def thin_border():
    s = Side(style="thin", color="D1D5DB")
    return Border(left=s, right=s, top=s, bottom=s)

def hdr(ws, values, fill=NAVY, fc=WHITE, height=26):
    ws.append(values)
    r = ws.max_row
    for i in range(1, len(values)+1):
        c = ws.cell(r, i)
        c.fill = PatternFill("solid", fgColor=fill)
        c.font = Font(name="Aptos", bold=True, color=fc, size=10)
        c.alignment = Alignment(wrap_text=True, vertical="center", horizontal="center")
        c.border = thin_border()
    ws.row_dimensions[r].height = height

def style_data_row(ws, row_num, alt=False):
    fill = PatternFill("solid", fgColor="F8FAFC" if alt else WHITE)
    for c in ws[row_num]:
        c.fill = fill
        c.font = Font(name="Aptos", size=9)
        c.alignment = Alignment(vertical="center", wrap_text=False)
        c.border = thin_border()

def autofit(ws, max_w=55):
    for i in range(1, ws.max_column+1):
        col = get_column_letter(i)
        vals = [str(ws.cell(r, i).value or "") for r in range(1, min(ws.max_row, 60)+1)]
        ws.column_dimensions[col].width = min(max_w, max(10, max((len(v) for v in vals), default=10)+2))

def set_widths(ws, widths):
    for col, w in widths.items():
        ws.column_dimensions[col].width = w

def safe(v):
    if v is None: return ""
    if isinstance(v, float) and np.isnan(v): return ""
    if isinstance(v, pd.Timestamp): return v.to_pydatetime()
    if isinstance(v, date) and not isinstance(v, datetime): return v
    return v

def write_df(ws, df, fill=NAVY, style_rows=True):
    hdr(ws, list(df.columns), fill=fill)
    for ri, (_, row) in enumerate(df.iterrows(), 2):
        ws.append([safe(v) for v in row])
        if style_rows:
            style_data_row(ws, ri, alt=(ri % 2 == 0))
        for ci in range(1, len(df.columns)+1):
            v = ws.cell(ri, ci).value
            if isinstance(v, (date, datetime)):
                ws.cell(ri, ci).number_format = "dd-mmm-yyyy"

def freeze_filter(ws, cell="A2"):
    ws.freeze_panes = cell
    ws.sheet_view.showGridLines = False
    if ws.max_row > 1:
        ws.auto_filter.ref = ws.dimensions

def kpi_card(ws, row, col, label, value, color=BLUE, label_color=GRAY):
    lc = ws.cell(row, col, label)
    lc.font = Font(name="Aptos", size=9, color=label_color, bold=False)
    lc.alignment = Alignment(horizontal="center", vertical="bottom")
    lc.fill = PatternFill("solid", fgColor="F1F5F9")

    vc = ws.cell(row+1, col, value)
    vc.font = Font(name="Aptos Display", size=24, bold=True, color=color)
    vc.alignment = Alignment(horizontal="center", vertical="center")
    vc.fill = PatternFill("solid", fgColor="F1F5F9")

    ws.row_dimensions[row].height = 18
    ws.row_dimensions[row+1].height = 38

def section_title(ws, row, col, text, span=1, fill=NAVY, fc=WHITE):
    c = ws.cell(row, col, text)
    c.font = Font(name="Aptos Display", size=11, bold=True, color=fc)
    c.fill = PatternFill("solid", fgColor=fill)
    c.alignment = Alignment(horizontal="left", vertical="center", indent=1)
    ws.row_dimensions[row].height = 22
    if span > 1:
        ws.merge_cells(start_row=row, start_column=col, end_row=row, end_column=col+span-1)

def tat_heatmap(ws, col_letter, start_row, end_row):
    rng = f"{col_letter}{start_row}:{col_letter}{end_row}"
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{col_letter}{start_row}="CRITICAL"'],
        fill=PatternFill("solid", fgColor="FCE4D6"),
        font=Font(color="9C0006", bold=True, name="Aptos", size=9)
    ))
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{col_letter}{start_row}="Done"'],
        fill=PatternFill("solid", fgColor="E2F0D9"),
        font=Font(color="006100", name="Aptos", size=9)
    ))
    ws.conditional_formatting.add(rng, FormulaRule(
        formula=[f'{col_letter}{start_row}="OK"'],
        fill=PatternFill("solid", fgColor="EAF1F8"),
        font=Font(color="1F4E78", name="Aptos", size=9)
    ))

# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 1 — DASHBOARD
# ═══════════════════════════════════════════════════════════════════════════════

def build_dashboard(wb, t, asof):
    ws = wb.active
    ws.title = "Dashboard"
    ws.sheet_view.showGridLines = False

    # ── Banner ────────────────────────────────────────────────────────────────
    ws.merge_cells("A1:N1")
    c = ws["A1"]
    c.value = "  JIRA L3 Support — Manager Dashboard"
    c.font = Font(name="Aptos Display", size=20, bold=True, color=WHITE)
    c.fill = PatternFill("solid", fgColor=NAVY)
    c.alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 44

    ws.merge_cells("A2:N2")
    total = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] != "Done").sum())
    critical_n = int((t["TAT Flag"] == "CRITICAL").sum())
    inprog_n   = int((t["Status Group"] == "In Progress").sum())
    open_n     = int((t["Status Group"] == "Open").sum())
    pct_done   = done_n / total * 100 if total else 0

    sub = ws["A2"]
    sub.value = (f"  As of {asof:%d %b %Y}   |   {total:,} issues   |   "
                 f"TAT: Operational Issue ≤3 days, Defect/Bug ≤6 days   |   "
                 f"Critical = Pending exceeding TAT threshold")
    sub.font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    sub.fill = PatternFill("solid", fgColor="F1F5F9")
    ws.row_dimensions[2].height = 20

    # ── KPI row ───────────────────────────────────────────────────────────────
    ws.row_dimensions[3].height = 8  # spacer

    kpis = [
        ("TOTAL ISSUES",    total,      BLUE,   2),
        ("OPEN",            open_n,     ORANGE, 4),
        ("IN PROGRESS",     inprog_n,   TEAL,   6),
        ("DONE",            done_n,     GREEN,  8),
        ("% COMPLETED",     f"{pct_done:.1f}%", PURPLE, 10),
        ("CRITICAL (TAT⚠)", critical_n, RED,    12),
    ]
    for label, val, color, col in kpis:
        kpi_card(ws, 4, col, label, val, color)
        ws.merge_cells(start_row=4, start_column=col, end_row=4, end_column=col+1)
        ws.merge_cells(start_row=5, start_column=col, end_row=5, end_column=col+1)

    ws.row_dimensions[6].height = 10  # spacer

    # ── Status × Application matrix ───────────────────────────────────────────
    section_title(ws, 7, 2, "  Status × Application Matrix", span=12)

    apps = sorted(t["Application"].replace("", "(Blank)").unique())
    statuses = ["Open", "In Progress", "Done"]

    ws.cell(8, 2, "Application").font = Font(name="Aptos", bold=True, size=9, color=WHITE)
    ws.cell(8, 2).fill = PatternFill("solid", fgColor=TEAL)
    ws.cell(8, 2).alignment = Alignment(horizontal="center", vertical="center")
    ws.cell(8, 2).border = thin_border()
    ws.row_dimensions[8].height = 22

    for ci, sg in enumerate(statuses + ["Total"], 3):
        c = ws.cell(8, ci, sg)
        c.font = Font(name="Aptos", bold=True, size=9, color=WHITE)
        c.fill = PatternFill("solid", fgColor={"Open": ORANGE, "In Progress": TEAL, "Done": GREEN, "Total": NAVY}.get(sg, NAVY))
        c.alignment = Alignment(horizontal="center", vertical="center")
        c.border = thin_border()

    t2 = t.copy()
    t2["Application"] = t2["Application"].replace("", "(Blank)")
    pivot = t2.groupby(["Application", "Status Group"]).size().unstack(fill_value=0)
    for sg in statuses:
        if sg not in pivot.columns: pivot[sg] = 0
    pivot["Total"] = pivot[statuses].sum(axis=1)
    pivot = pivot.sort_values("Total", ascending=False)

    for ri, (app, row) in enumerate(pivot.iterrows(), 9):
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        c = ws.cell(ri, 2, str(app)[:40])
        c.font = Font(name="Aptos", size=9, bold=True)
        c.fill = PatternFill("solid", fgColor=bg)
        c.alignment = Alignment(vertical="center", indent=1)
        c.border = thin_border()
        for ci, sg in enumerate(statuses + ["Total"], 3):
            v = int(row.get(sg, 0))
            cell = ws.cell(ri, ci, v)
            cell.font = Font(name="Aptos", size=9,
                             bold=(sg == "Total"),
                             color=RED if (sg == "Total" and v > 0 and row.get("Done", 0)/v < 0.5) else "000000")
            cell.fill = PatternFill("solid", fgColor=bg)
            cell.alignment = Alignment(horizontal="center", vertical="center")
            cell.border = thin_border()
        ws.row_dimensions[ri].height = 18

    # Totals row
    tr = 9 + len(pivot)
    ws.cell(tr, 2, "TOTAL").font = Font(name="Aptos", bold=True, size=9, color=WHITE)
    ws.cell(tr, 2).fill = PatternFill("solid", fgColor=NAVY)
    ws.cell(tr, 2).border = thin_border()
    for ci, sg in enumerate(statuses + ["Total"], 3):
        v = int(pivot[sg].sum())
        c = ws.cell(tr, ci, v)
        c.font = Font(name="Aptos", bold=True, size=9, color=WHITE)
        c.fill = PatternFill("solid", fgColor=NAVY)
        c.alignment = Alignment(horizontal="center")
        c.border = thin_border()
    ws.row_dimensions[tr].height = 20

    # ── Priority × Status matrix ──────────────────────────────────────────────
    pr_start = tr + 2
    section_title(ws, pr_start, 2, "  Priority × Status Matrix", span=6)
    priorities = ["Highest", "High", "Medium", "Low"]
    pr_colors  = {"Highest": RED, "High": ORANGE, "Medium": GOLD, "Low": GREEN}

    ws.cell(pr_start+1, 2, "Priority").font = Font(name="Aptos", bold=True, size=9, color=WHITE)
    ws.cell(pr_start+1, 2).fill = PatternFill("solid", fgColor=NAVY)
    ws.cell(pr_start+1, 2).border = thin_border()
    ws.row_dimensions[pr_start+1].height = 20
    for ci, sg in enumerate(statuses + ["Total"], 3):
        c = ws.cell(pr_start+1, ci, sg)
        c.font = Font(name="Aptos", bold=True, size=9, color=WHITE)
        c.fill = PatternFill("solid", fgColor={"Open": ORANGE, "In Progress": TEAL, "Done": GREEN, "Total": NAVY}.get(sg, NAVY))
        c.alignment = Alignment(horizontal="center")
        c.border = thin_border()

    pr_pivot = t.groupby(["Priority", "Status Group"]).size().unstack(fill_value=0)
    for sg in statuses:
        if sg not in pr_pivot.columns: pr_pivot[sg] = 0
    pr_pivot["Total"] = pr_pivot[statuses].sum(axis=1)

    all_pris = [p for p in priorities if p in pr_pivot.index] + \
               [p for p in pr_pivot.index if p not in priorities]
    for ri, pri in enumerate(all_pris, pr_start+2):
        row = pr_pivot.loc[pri]
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        c = ws.cell(ri, 2, pri)
        c.font = Font(name="Aptos", size=9, bold=True, color=pr_colors.get(pri, "000000"))
        c.fill = PatternFill("solid", fgColor=bg)
        c.alignment = Alignment(vertical="center", indent=1)
        c.border = thin_border()
        for ci, sg in enumerate(statuses + ["Total"], 3):
            v = int(row.get(sg, 0))
            cell = ws.cell(ri, ci, v)
            cell.font = Font(name="Aptos", size=9)
            cell.fill = PatternFill("solid", fgColor=bg)
            cell.alignment = Alignment(horizontal="center")
            cell.border = thin_border()
        ws.row_dimensions[ri].height = 18

    # ── Column widths ─────────────────────────────────────────────────────────
    ws.column_dimensions["A"].width = 2
    ws.column_dimensions["B"].width = 32
    for col in ["C", "D", "E", "F"]:
        ws.column_dimensions[col].width = 14
    for col in ["G", "H", "I", "J", "K", "L", "M", "N"]:
        ws.column_dimensions[col].width = 14

    return pivot

# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 2 — KPI %
# ═══════════════════════════════════════════════════════════════════════════════

def build_kpi_sheet(wb, t, asof):
    ws = wb.create_sheet("KPI %")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:H1")
    ws["A1"] = "  KPI Performance Report"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 36

    ws.merge_cells("A2:H2")
    ws["A2"] = f"  Snapshot: {asof:%d-%b-%Y}  |  TAT: Operational Issue ≤3d, Defect/Bug ≤6d"
    ws["A2"].font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    ws["A2"].fill = PatternFill("solid", fgColor="F1F5F9")
    ws.row_dimensions[2].height = 18

    total = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] != "Done").sum())
    critical_n = int((t["TAT Flag"] == "CRITICAL").sum())
    op_issues  = t[t["Issue Type"].str.lower().str.strip() == "operational issue"]
    defects    = t[t["Issue Type"].str.lower().str.strip().isin(["defect/bug","defect","bug"])]
    op_crit    = int((op_issues["TAT Flag"] == "CRITICAL").sum())
    def_crit   = int((defects["TAT Flag"] == "CRITICAL").sum())

    kpis = [
        ("Completion Rate (Done / Total)",          done_n,     total,      0.75, "Higher"),
        ("Pending Rate (Pending / Total)",           pending_n,  total,      0.25, "Lower"),
        ("Critical Rate (Critical / Pending)",       critical_n, pending_n,  0.10, "Lower"),
        ("Op Issue Critical Rate (>3d / Op Pending)",op_crit,   max(len(op_issues[op_issues["Status Group"]!="Done"]),1), 0.10, "Lower"),
        ("Defect Critical Rate (>6d / Def Pending)", def_crit,  max(len(defects[defects["Status Group"]!="Done"]),1),    0.10, "Lower"),
    ]

    ws.row_dimensions[3].height = 8
    hdr(ws, ["KPI", "Numerator", "Denominator", "Actual %", "Target %", "Direction", "Status", "Gap"], fill=NAVY, height=24)
    ws.row_dimensions[4].height = 24

    for ri, (label, num, den, target, direction) in enumerate(kpis, 5):
        actual = num / den if den else 0
        if direction == "Higher":
            status = "✓ On Track" if actual >= target else "✗ Below Target"
            gap = actual - target
        else:
            status = "✓ On Track" if actual <= target else "✗ Above Target"
            gap = target - actual

        row_data = [label, num, den, actual, target, direction, status, gap]
        ws.append(row_data)
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, 9):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center", horizontal="center" if ci > 1 else "left", indent=1 if ci == 1 else 0)
        ws.cell(ri, 4).number_format = "0.0%"
        ws.cell(ri, 5).number_format = "0.0%"
        ws.cell(ri, 8).number_format = "+0.0%;-0.0%"
        # Status colour
        sc = ws.cell(ri, 7)
        if "On Track" in str(sc.value):
            sc.font = Font(name="Aptos", size=9, color="006100", bold=True)
            sc.fill = PatternFill("solid", fgColor="E2F0D9")
        else:
            sc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            sc.fill = PatternFill("solid", fgColor="FCE4D6")
        ws.row_dimensions[ri].height = 20

    # ── Issue Type breakdown ──────────────────────────────────────────────────
    ws.row_dimensions[10].height = 10
    section_title(ws, 11, 1, "  Issue Type Breakdown", span=8, fill=TEAL)
    hdr(ws, ["Issue Type", "Total", "Done", "Pending", "Critical", "% Done", "Avg TAT Done (d)", "Avg TAT Pending (d)"], fill=TEAL, height=22)

    it_grp = t.groupby("Issue Type")
    for ri, (it, grp) in enumerate(sorted(it_grp, key=lambda x: -len(x[1])), 13):
        done_g    = grp[grp["Status Group"] == "Done"]
        pend_g    = grp[grp["Status Group"] != "Done"]
        crit_g    = pend_g[pend_g["TAT Flag"] == "CRITICAL"]
        avg_done  = done_g["TAT (days)"].dropna().mean()
        avg_pend  = pend_g["TAT (days)"].dropna().mean()
        pct       = len(done_g)/len(grp)*100 if len(grp) else 0
        row_data  = [it, len(grp), len(done_g), len(pend_g), len(crit_g),
                     pct/100, round(avg_done,1) if not pd.isna(avg_done) else "",
                     round(avg_pend,1) if not pd.isna(avg_pend) else ""]
        ws.append(row_data)
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, 9):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center", horizontal="center" if ci > 1 else "left", indent=1 if ci == 1 else 0)
        ws.cell(ri, 6).number_format = "0.0%"
        ws.row_dimensions[ri].height = 18

    set_widths(ws, {"A": 38, "B": 12, "C": 12, "D": 12, "E": 12, "F": 12, "G": 18, "H": 20})
    freeze_filter(ws, "A3")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 3 — ASSIGNEE REPORT
# ═══════════════════════════════════════════════════════════════════════════════

def build_assignee_report(wb, t, asof):
    ws = wb.create_sheet("Assignee Report")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:P1")
    ws["A1"] = "  Assignee Performance Report"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 36

    ws.merge_cells("A2:P2")
    ws["A2"] = (f"  Sorted by Critical tickets (desc). "
                f"TAT: Operational Issue ≤3d, Defect/Bug ≤6d. Snapshot: {asof:%d-%b-%Y}")
    ws["A2"].font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    ws["A2"].fill = PatternFill("solid", fgColor="F1F5F9")
    ws.row_dimensions[2].height = 18

    cols = ["Assignee", "Total", "Open", "In Progress", "Done", "% Done",
            "Pending", "Critical", "Avg TAT Done (d)", "Avg TAT Pending (d)",
            "Max TAT Pending (d)", "Oldest Pending (d)", "Avg Age Pending (d)",
            "Op Issues", "Defects", "Performance"]
    hdr(ws, cols, fill=NAVY, height=26)

    rows = []
    for name, grp in t.groupby("Assignee"):
        done_g  = grp[grp["Status Group"] == "Done"]
        pend_g  = grp[grp["Status Group"] != "Done"]
        open_g  = grp[grp["Status Group"] == "Open"]
        inp_g   = grp[grp["Status Group"] == "In Progress"]
        crit_g  = pend_g[pend_g["TAT Flag"] == "CRITICAL"]
        op_g    = grp[grp["Issue Type"].str.lower().str.strip() == "operational issue"]
        def_g   = grp[grp["Issue Type"].str.lower().str.strip().isin(["defect/bug","defect","bug"])]
        avg_done = done_g["TAT (days)"].dropna().mean()
        avg_pend = pend_g["TAT (days)"].dropna().mean()
        max_pend = pend_g["TAT (days)"].dropna().max()
        oldest   = pend_g["Age (days)"].dropna().max()
        avg_age  = pend_g["Age (days)"].dropna().mean()
        pct      = len(done_g)/len(grp) if len(grp) else 0
        perf = ("⚠ Has Critical" if len(crit_g) > 0
                else ("✓ All Done" if len(pend_g) == 0 else "● Active"))
        rows.append([
            name, len(grp), len(open_g), len(inp_g), len(done_g), pct,
            len(pend_g), len(crit_g),
            round(avg_done,1) if not pd.isna(avg_done) else "",
            round(avg_pend,1) if not pd.isna(avg_pend) else "",
            int(max_pend) if not pd.isna(max_pend) else "",
            int(oldest) if not pd.isna(oldest) else "",
            round(avg_age,1) if not pd.isna(avg_age) else "",
            len(op_g), len(def_g), perf
        ])

    rows.sort(key=lambda x: (-x[7], -x[6]))  # sort by critical desc, pending desc

    for ri, row in enumerate(rows, 4):
        ws.append(row)
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, len(cols)+1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.cell(ri, 6).number_format = "0.0%"
        # Performance colour
        pc = ws.cell(ri, 16)
        if "Critical" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            pc.fill = PatternFill("solid", fgColor="FCE4D6")
        elif "All Done" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="006100", bold=True)
            pc.fill = PatternFill("solid", fgColor="E2F0D9")
        # Critical count colour
        cc = ws.cell(ri, 8)
        if isinstance(cc.value, int) and cc.value > 0:
            cc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            cc.fill = PatternFill("solid", fgColor="FCE4D6")
        ws.row_dimensions[ri].height = 18

    # Critical heatmap on col H (8)
    if ws.max_row > 3:
        ws.conditional_formatting.add(
            f"H4:H{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE")
        )

    set_widths(ws, {"A": 26, "B": 8, "C": 8, "D": 12, "E": 8, "F": 10,
                    "G": 10, "H": 10, "I": 18, "J": 20, "K": 18,
                    "L": 16, "M": 18, "N": 12, "O": 10, "P": 16})
    freeze_filter(ws, "A3")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 4 — AGEING
# ═══════════════════════════════════════════════════════════════════════════════

def build_ageing(wb, t, asof):
    ws = wb.create_sheet("Ageing")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:H1")
    ws["A1"] = "  Pending Ticket Ageing Analysis"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 36

    ws["A2"] = "Report date (age = this date − created):"
    ws["A2"].font = Font(name="Aptos", size=10, color=GRAY)
    ws["C2"] = asof
    ws["C2"].number_format = "dd-mmm-yyyy"
    ws["C2"].font = Font(name="Aptos", size=10, bold=True, color=NAVY)
    ws.row_dimensions[2].height = 20

    pending = t[t["Status Group"] != "Done"].copy()

    # ── Bucket summary ────────────────────────────────────────────────────────
    ws.row_dimensions[3].height = 8
    section_title(ws, 4, 1, "  Pending Issues by Age Bucket", span=6, fill=TEAL)
    hdr(ws, ["Age Bucket", "Count", "% of Pending", "Critical", "Avg TAT (d)", "Top Assignee"], fill=TEAL, height=22)

    bucket_data = pending.groupby("Age Bucket")
    total_pend = len(pending)
    bucket_order = [b[2] for b in AGE_BUCKETS]

    for ri, bucket in enumerate(bucket_order, 6):
        grp = pending[pending["Age Bucket"] == bucket]
        if len(grp) == 0: continue
        crit = int((grp["TAT Flag"] == "CRITICAL").sum())
        avg_tat = grp["TAT (days)"].dropna().mean()
        top_asgn = grp["Assignee"].value_counts().index[0] if len(grp) else ""
        pct = len(grp)/total_pend if total_pend else 0

        ws.append([bucket, len(grp), pct, crit,
                   round(avg_tat,1) if not pd.isna(avg_tat) else "", top_asgn])
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, 7):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center", horizontal="center" if ci > 1 else "left", indent=1 if ci == 1 else 0)
        ws.cell(ri, 3).number_format = "0.0%"
        # Age bucket colour coding
        bc = ws.cell(ri, 1)
        if "90+" in bucket:
            bc.fill = PatternFill("solid", fgColor="FCE4D6")
            bc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
        elif "31–60" in bucket or "61–90" in bucket:
            bc.fill = PatternFill("solid", fgColor="FFEB9C")
            bc.font = Font(name="Aptos", size=9, color="9C5700", bold=True)
        ws.row_dimensions[ri].height = 18

    # ── Assignee × Bucket pivot ───────────────────────────────────────────────
    pivot_start = 6 + len(bucket_order) + 2
    section_title(ws, pivot_start, 1, "  Assignee × Age Bucket Pivot", span=8, fill=NAVY)
    hdr(ws, ["Assignee"] + bucket_order + ["Total Pending"], fill=NAVY, height=22)

    asgn_bucket = pending.groupby(["Assignee", "Age Bucket"]).size().unstack(fill_value=0)
    for b in bucket_order:
        if b not in asgn_bucket.columns: asgn_bucket[b] = 0
    asgn_bucket["Total Pending"] = asgn_bucket[bucket_order].sum(axis=1)
    asgn_bucket = asgn_bucket.sort_values("Total Pending", ascending=False)

    for ri, (name, row) in enumerate(asgn_bucket.iterrows(), pivot_start+2):
        ws.append([name] + [int(row.get(b, 0)) for b in bucket_order] + [int(row["Total Pending"])])
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, len(bucket_order)+3):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center", horizontal="center" if ci > 1 else "left", indent=1 if ci == 1 else 0)
        ws.row_dimensions[ri].height = 18

    set_widths(ws, {"A": 26, "B": 12, "C": 14, "D": 12, "E": 14, "F": 22,
                    "G": 12, "H": 12, "I": 12, "J": 12, "K": 14})
    freeze_filter(ws, "A3")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 5 — OLDEST PENDING
# ═══════════════════════════════════════════════════════════════════════════════

def build_oldest_pending(wb, t, asof):
    ws = wb.create_sheet("Oldest Pending")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:M1")
    ws["A1"] = "  Oldest Pending Issues — Top 100 (Manager Action Required)"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=RED)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 36

    ws.merge_cells("A2:M2")
    ws["A2"] = "  Colours: 90+ days = Red, 31–90 days = Amber, 8–30 days = Yellow. Pending = not Done."
    ws["A2"].font = Font(name="Aptos", size=10, italic=True, color=GRAY)
    ws["A2"].fill = PatternFill("solid", fgColor="FEF2F2")
    ws.row_dimensions[2].height = 18

    pending = t[t["Status Group"] != "Done"].copy()
    pending = pending.sort_values("Age (days)", ascending=False, na_position="last").head(100)

    cols = ["#", "Issue Key", "Summary", "Assignee", "Issue Type", "Priority",
            "Status", "Application", "Package", "Created", "Age (days)", "Age Bucket", "TAT Flag"]
    hdr(ws, cols, fill=RED, height=24)

    for ri, (_, row) in enumerate(pending.iterrows(), 4):
        age = row["Age (days)"]
        ws.append([ri-3, row["Issue Key"], str(row["Summary"])[:100],
                   row["Assignee"], row["Issue Type"], row["Priority"],
                   row["Status"], row["Application"], row["Package"],
                   safe(row["Created"]), age, row["Age Bucket"], row["TAT Flag"]])

        # Row colour by age
        if isinstance(age, (int, float)) and not pd.isna(age):
            if age >= 90:
                bg = "FCE4D6"
            elif age >= 31:
                bg = "FFEB9C"
            elif age >= 8:
                bg = "FFFFE0"
            else:
                bg = WHITE
        else:
            bg = WHITE

        for ci in range(1, len(cols)+1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci in (3, 4, 5, 7, 8, 9) else "center")
        ws.cell(ri, 10).number_format = "dd-mmm-yyyy"
        ws.row_dimensions[ri].height = 18

    tat_heatmap(ws, "M", 4, ws.max_row)
    set_widths(ws, {"A": 5, "B": 12, "C": 55, "D": 22, "E": 18, "F": 12,
                    "G": 22, "H": 22, "I": 20, "J": 14, "K": 12, "L": 14, "M": 12})
    freeze_filter(ws, "B3")

# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 6 — MONTHLY REPORT
# ═══════════════════════════════════════════════════════════════════════════════

def build_monthly_report(wb, t, asof):
    ws = wb.create_sheet("Monthly Report")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:L1")
    ws["A1"] = "  Monthly Report — Issues by Month Created (Last 12 Months)"
    ws["A1"].font = Font(name="Aptos Display", size=16, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 36

    # Window: last 12 months
    window_start = date(asof.year - 1 if asof.month < 12 else asof.year,
                        (asof.month % 12) + 1, 1)

    t2 = t.copy()
    t2["Month"] = t2["Created"].apply(lambda d: d.strftime("%Y-%m") if d else "Unknown")

    months_all = sorted(t2["Month"].unique())
    months = [m for m in months_all if m >= window_start.strftime("%Y-%m")]

    cols = ["Month", "Created", "Open", "In Progress", "Done", "% Done",
            "Pending", "% Pending", "Critical", "Avg TAT Done (d)", "Avg TAT Pending (d)", "Highest Priority Active"]
    hdr(ws, cols, fill=NAVY, height=24)

    for ri, month in enumerate(months, 3):
        grp = t2[t2["Month"] == month]
        done_g  = grp[grp["Status Group"] == "Done"]
        pend_g  = grp[grp["Status Group"] != "Done"]
        open_g  = grp[grp["Status Group"] == "Open"]
        inp_g   = grp[grp["Status Group"] == "In Progress"]
        crit_g  = pend_g[pend_g["TAT Flag"] == "CRITICAL"]
        avg_done = done_g["TAT (days)"].dropna().mean()
        avg_pend = pend_g["TAT (days)"].dropna().mean()
        pct_done = len(done_g)/len(grp) if len(grp) else 0
        pct_pend = len(pend_g)/len(grp) if len(grp) else 0
        # Highest priority active
        pri_order = {"Highest": 0, "High": 1, "Medium": 2, "Low": 3}
        if len(pend_g):
            hp = pend_g["Priority"].map(lambda x: pri_order.get(x, 99)).idxmin()
            highest_pri = pend_g.loc[hp, "Priority"] if hp in pend_g.index else ""
        else:
            highest_pri = "—"

        ws.append([month, len(grp), len(open_g), len(inp_g), len(done_g),
                   pct_done, len(pend_g), pct_pend, len(crit_g),
                   round(avg_done,1) if not pd.isna(avg_done) else "",
                   round(avg_pend,1) if not pd.isna(avg_pend) else "",
                   highest_pri])
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, len(cols)+1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center", horizontal="center" if ci > 1 else "left", indent=1 if ci == 1 else 0)
        ws.cell(ri, 6).number_format = "0.0%"
        ws.cell(ri, 8).number_format = "0.0%"
        ws.row_dimensions[ri].height = 18

    # Critical heatmap
    if ws.max_row > 2:
        ws.conditional_formatting.add(
            f"I3:I{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE")
        )

    # Bar chart: Monthly Done vs Pending
    if ws.max_row > 2:
        ch = BarChart()
        ch.type = "col"; ch.grouping = "clustered"
        ch.title = "Monthly: Done vs Pending vs Critical"
        ch.y_axis.title = "Tickets"; ch.height = 10; ch.width = 22; ch.style = 10
        ch.add_data(Reference(ws, min_col=5, max_col=5, min_row=2, max_row=ws.max_row), titles_from_data=True)
        ch.add_data(Reference(ws, min_col=7, max_col=7, min_row=2, max_row=ws.max_row), titles_from_data=True)
        ch.add_data(Reference(ws, min_col=9, max_col=9, min_row=2, max_row=ws.max_row), titles_from_data=True)
        ch.set_categories(Reference(ws, min_col=1, min_row=3, max_row=ws.max_row))
        ws.add_chart(ch, f"A{ws.max_row + 3}")

    set_widths(ws, {"A": 12, "B": 10, "C": 10, "D": 12, "E": 10, "F": 10,
                    "G": 10, "H": 12, "I": 10, "J": 18, "K": 20, "L": 20})
    freeze_filter(ws, "A2")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 7 — TAT ANALYSIS (Issue-Type Aware)
# ═══════════════════════════════════════════════════════════════════════════════

def build_tat_analysis(wb, t, asof):
    ws = wb.create_sheet("TAT Analysis")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:O1")
    ws["A1"] = "  TAT Analysis — Operational Issue ≤3 days | Defect/Bug ≤6 days"
    ws["A1"].font = Font(name="Aptos Display", size=14, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=RED)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 32

    cols = ["Issue Key", "Summary", "Issue Type", "Assignee", "Priority", "Status",
            "Status Group", "Application", "Created", "Resolved", "Due Date",
            "Age (days)", "TAT (days)", "TAT Threshold", "TAT Flag"]
    hdr(ws, cols, fill=RED, height=24)

    t_sorted = t.sort_values(["TAT Flag", "TAT (days)"],
                              key=lambda x: x.map({"CRITICAL": 0, "OK": 1, "Done": 2}).fillna(1) if x.name == "TAT Flag" else x,
                              ascending=[True, False], na_position="last")

    for ri, (_, row) in enumerate(t_sorted.iterrows(), 3):
        ws.append([row["Issue Key"], str(row["Summary"])[:80], row["Issue Type"],
                   row["Assignee"], row["Priority"], row["Status"], row["Status Group"],
                   row["Application"], safe(row["Created"]), safe(row["Resolved"]),
                   safe(row["Due Date"]), row["Age (days)"], row["TAT (days)"],
                   row["TAT Threshold"], row["TAT Flag"]])
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        for ci in range(1, len(cols)+1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci in (2, 4) else "center")
        for ci in (9, 10, 11):
            ws.cell(ri, ci).number_format = "dd-mmm-yyyy"
        ws.row_dimensions[ri].height = 18

    if ws.max_row > 2:
        tat_heatmap(ws, "O", 3, ws.max_row)
        ws.conditional_formatting.add(
            f"M3:M{ws.max_row}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           mid_type="percentile", mid_value=50, mid_color="FFEB9C",
                           end_type="max", end_color="FFC7CE")
        )

    set_widths(ws, {"A": 12, "B": 52, "C": 20, "D": 22, "E": 12, "F": 22,
                    "G": 14, "H": 22, "I": 14, "J": 14, "K": 14,
                    "L": 12, "M": 12, "N": 14, "O": 12})
    freeze_filter(ws, "A2")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 8 — PIVOT (Application × Status)
# ═══════════════════════════════════════════════════════════════════════════════

def build_pivot_sheet(wb, t):
    ws = wb.create_sheet("Pivot")
    ws.sheet_view.showGridLines = False

    ws.merge_cells("A1:K1")
    ws["A1"] = "  JIRA Status — Dynamic Pivot  (Application × Status)"
    ws["A1"].font = Font(name="Aptos Display", size=14, bold=True, color=WHITE)
    ws["A1"].fill = PatternFill("solid", fgColor=NAVY)
    ws["A1"].alignment = Alignment(vertical="center")
    ws.row_dimensions[1].height = 32

    t2 = t.copy()
    t2["Application"] = t2["Application"].replace("", "(Blank)")

    all_statuses = sorted(t2["Status"].unique())
    pivot = t2.groupby(["Application", "Status"]).size().unstack(fill_value=0)
    for s in all_statuses:
        if s not in pivot.columns: pivot[s] = 0
    pivot = pivot[sorted(pivot.columns)]
    pivot["TOTAL"] = pivot.sum(axis=1)
    pivot = pivot.sort_values("TOTAL", ascending=False)

    # Header
    hdr(ws, ["Application"] + list(pivot.columns), fill=NAVY, height=24)

    for ri, (app, row) in enumerate(pivot.iterrows(), 3):
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else WHITE
        ws.append([str(app)] + [int(v) for v in row])
        for ci in range(1, len(pivot.columns)+2):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9, bold=(ci == len(pivot.columns)+1))
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = thin_border()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.row_dimensions[ri].height = 18

    # Totals row
    tr = 3 + len(pivot)
    ws.cell(tr, 1, "TOTAL").font = Font(name="Aptos", bold=True, size=9, color=WHITE)
    ws.cell(tr, 1).fill = PatternFill("solid", fgColor=NAVY)
    ws.cell(tr, 1).border = thin_border()
    for ci, col in enumerate(pivot.columns, 2):
        v = int(pivot[col].sum())
        c = ws.cell(tr, ci, v)
        c.font = Font(name="Aptos", bold=True, size=9, color=WHITE)
        c.fill = PatternFill("solid", fgColor=NAVY)
        c.alignment = Alignment(horizontal="center")
        c.border = thin_border()
    ws.row_dimensions[tr].height = 20

    ws.column_dimensions["A"].width = 30
    for i in range(2, len(pivot.columns)+2):
        ws.column_dimensions[get_column_letter(i)].width = max(12, len(str(pivot.columns[i-2]))+2)
    freeze_filter(ws, "B2")


# ═══════════════════════════════════════════════════════════════════════════════
# SHEET 9 — ALL TICKETS (raw data)
# ═══════════════════════════════════════════════════════════════════════════════

def build_all_tickets(wb, t):
    ws = wb.create_sheet("All Tickets")
    ws.sheet_view.showGridLines = False
    write_df(ws, t, fill=GRAY)
    set_widths(ws, {"A": 12, "B": 18, "C": 52, "D": 22, "E": 18, "F": 12,
                    "G": 22, "H": 14, "I": 22, "J": 20, "K": 18,
                    "L": 10, "M": 14, "N": 14, "O": 14, "P": 14,
                    "Q": 12, "R": 12, "S": 12, "T": 12, "U": 12, "V": 12, "W": 16})
    freeze_filter(ws, "A2")


# ═══════════════════════════════════════════════════════════════════════════════
# MAIN
# ═══════════════════════════════════════════════════════════════════════════════

def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    say("=" * 60)
    say("JIRA PIVOT V4 — MANAGER EDITION")
    say("=" * 60)

    say(f"\n[1/4] Loading: {INPUT_CSV.name}")
    df = load_csv()
    say(f"      {len(df)} rows, {len(df.columns)} columns")

    # Snapshot date = max Updated date in CSV
    upd_col = next((c for c in df.columns if c.lower().strip() == "updated"), None)
    if upd_col:
        dates = [to_date(v) for v in df[upd_col] if v]
        asof = max([d for d in dates if d], default=date.today())
    else:
        asof = date.today()
    say(f"      Snapshot date: {asof:%d-%b-%Y}")

    say("\n[2/4] Building master table with TAT (Op Issue=3d, Defect=6d)")
    t = build_master(df, asof)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] != "Done").sum())
    critical_n = int((t["TAT Flag"] == "CRITICAL").sum())
    say(f"      {len(t)} tickets | Done: {done_n} | Pending: {pending_n} | Critical: {critical_n}")

    say("\n[3/4] Building workbook sheets")
    wb = Workbook()
    wb.calculation.fullCalcOnLoad = True

    build_dashboard(wb, t, asof)       ; say("      ✓ Dashboard")
    build_kpi_sheet(wb, t, asof)       ; say("      ✓ KPI %")
    build_assignee_report(wb, t, asof) ; say("      ✓ Assignee Report")
    build_ageing(wb, t, asof)          ; say("      ✓ Ageing")
    build_oldest_pending(wb, t, asof)  ; say("      ✓ Oldest Pending")
    build_monthly_report(wb, t, asof)  ; say("      ✓ Monthly Report")
    build_tat_analysis(wb, t, asof)    ; say("      ✓ TAT Analysis")
    build_pivot_sheet(wb, t)           ; say("      ✓ Pivot")
    build_all_tickets(wb, t)           ; say("      ✓ All Tickets")

    # Tab colours
    tab_colors = {
        "Dashboard":       "17324D",
        "KPI %":           "7C3AED",
        "Assignee Report": "D97706",
        "Ageing":          "EA580C",
        "Oldest Pending":  "DC2626",
        "Monthly Report":  "0F766E",
        "TAT Analysis":    "DC2626",
        "Pivot":           "2563EB",
        "All Tickets":     "64748B",
    }
    for s in wb._sheets:
        s.sheet_properties.tabColor = tab_colors.get(s.title, "94A3B8")

    wb.active = 0

    say(f"\n[4/4] Saving: {OUT_FILE.name}")
    tmp = OUT_FILE.with_suffix(".tmp")
    wb.save(tmp)
    os.replace(tmp, OUT_FILE)
    say(f"      Saved: {OUT_FILE}")

    say("\n" + "=" * 60)
    say("JIRA PIVOT V4 — COMPLETE")
    say(f"Output: {OUT_FILE}")
    say("=" * 60)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        import traceback; traceback.print_exc()
    if os.name == "nt" and not os.environ.get("JIRA_REPORT_NO_PAUSE"):
        input("\nPress Enter to close...")
