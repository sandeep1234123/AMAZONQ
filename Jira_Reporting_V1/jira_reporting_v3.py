"""
============================================================
 GENUS PULSE — JIRA REPORTING SUITE  V3 (Enhanced)
 - Dashboard sheet with KPI cards + charts
 - Monthly Report (month-wise Created/Done/Pending/Breached)
 - Daily Report (daily Created/Done trend)
 - Merged data from multiple V3 runs into ONE Excel
 - Action-oriented PowerPoint deck
============================================================
"""

import sys, os, re, warnings
from datetime import datetime, date
from pathlib import Path

import pandas as pd
import numpy as np

warnings.filterwarnings("ignore")

BASE        = Path(__file__).parent
INPUT_DIR   = BASE / "input"
OUTPUT_DIR  = BASE / "Output_V3"
CSV_PATH    = INPUT_DIR / "Jira Input.csv"
AUTHORS_CSV = INPUT_DIR / "Worklog_Authors.csv"

OUTPUT_DIR.mkdir(exist_ok=True)

SNAPSHOT_DATE = date.today()

# ── TAT SLA (business days) ──────────────────────────────────
TAT_SLA = {
    "Operational Issue": 3,
    "Defect/Bug":        6,
    "Epic":              15,
    "Story":             10,
    "Task":              5,
    "Sub-task":          3,
}
DEFAULT_SLA = 5

# ── Status grouping ──────────────────────────────────────────
DONE_STATUSES    = {"done", "closed", "resolved", "completed", "won't do",
                    "not required", "declined", "rejected", "fix in progress"}
PENDING_STATUSES = {"to do", "open", "new", "reopened", "in progress",
                    "in review", "blocked", "on hold", "under discussion"}

# ── Colour palette ───────────────────────────────────────────
C_NAVY   = "1F4E79"
C_BLUE   = "2563EB"
C_GREEN  = "16A34A"
C_GOLD   = "D97706"
C_RED    = "C00000"
C_TEAL   = "0F766E"
C_PURPLE = "7030A0"
C_ORANGE = "C55A11"
C_GRAY   = "64748B"
C_WHITE  = "FFFFFF"

def say(msg): print(msg, flush=True)

def normalise_status(s):
    if pd.isna(s): return "Unknown"
    return str(s).strip()

def status_group(s):
    sl = str(s).strip().lower()
    if sl in DONE_STATUSES:    return "Done"
    if sl in PENDING_STATUSES: return "Pending"
    return "Other"

def parse_date(val):
    if pd.isna(val) or str(val).strip() in ("", "nan"): return pd.NaT
    for fmt in ("%d/%b/%y %I:%M %p", "%d/%b/%y", "%Y-%m-%d %H:%M:%S",
                "%Y-%m-%d", "%d-%b-%Y", "%d/%m/%Y"):
        try:
            return pd.to_datetime(str(val).strip(), format=fmt)
        except Exception:
            pass
    try:
        return pd.to_datetime(str(val).strip(), infer_datetime_format=True)
    except Exception:
        return pd.NaT

def business_days(start, end):
    if pd.isna(start) or pd.isna(end): return np.nan
    try:
        s = pd.Timestamp(start).date()
        e = pd.Timestamp(end).date()
        if e < s: return 0.0
        return float(np.busday_count(s, e))
    except Exception:
        return np.nan

def tat_status(days, sla):
    if pd.isna(days): return "No Date"
    if days <= sla:   return "Within SLA"
    return "Breached"

def get_sla(issue_type):
    for k, v in TAT_SLA.items():
        if str(issue_type).strip().lower() == k.lower():
            return v
    return DEFAULT_SLA

WORKLOG_RE = re.compile(
    r"(\d{2}/\w+/\d{2,4}[^;]*);([0-9a-f\-]{36}|ug:[0-9a-f\-]+);(\d+)",
    re.IGNORECASE
)

def parse_worklogs(cell):
    if pd.isna(cell): return []
    results = []
    for m in WORKLOG_RE.finditer(str(cell)):
        results.append((m.group(1).strip(), m.group(2).strip(), int(m.group(3))))
    return results

def total_worklog_hours(cell):
    logs = parse_worklogs(cell)
    return round(sum(s for _, _, s in logs) / 3600, 2) if logs else 0.0

def worklog_count(cell):
    return len(parse_worklogs(cell))

def find_logwork_cols(df):
    return [c for c in df.columns if str(c).strip().lower().startswith("log work")]


# ── Load CSV ─────────────────────────────────────────────────
def load_csv():
    say(f"[1/7] Loading CSV: {CSV_PATH.name}")
    df = pd.read_csv(CSV_PATH, low_memory=False, dtype=str)
    df.columns = [str(c).strip() for c in df.columns]
    say(f"      {len(df)} rows, {len(df.columns)} columns")
    return df

def load_authors():
    say(f"[2/7] Loading worklog authors: {AUTHORS_CSV.name}")
    if not AUTHORS_CSV.exists():
        say("      WARNING: Worklog_Authors.csv not found — author names will be IDs")
        return {}
    df = pd.read_csv(AUTHORS_CSV, dtype=str)
    df.columns = [str(c).strip() for c in df.columns]
    mapping = {}
    id_col   = df.columns[0]
    name_col = df.columns[1]
    for _, row in df.iterrows():
        aid  = str(row[id_col]).strip()
        name = str(row[name_col]).strip()
        if aid and name and name.lower() not in ("nan", ""):
            mapping[aid] = name
    say(f"      {len(mapping)} author mappings loaded")
    return mapping

# ── Build Master Table ───────────────────────────────────────
MASTER_COLS = [
    "Issue Key", "Summary", "Issue Type", "Status", "Status Group",
    "Assignee", "Reporter", "Priority", "Project", "Resolution",
    "Root Cause", "RCA Description", "Aging Bucket", "SLA Impact",
    "Created Date", "Updated Date", "Resolved Date",
    "SLA Days", "TAT (Days)", "TAT Status",
    "Worklog Hours", "Worklog Entries", "Worklog Authors",
    "Has Worklog", "Worklog Done", "Worklog Pending",
]

def build_master(df, author_map):
    say("[3/7] Building master ticket table …")

    def col(candidates):
        for c in candidates:
            if c in df.columns: return c
        return None

    c_key        = col(["Issue key"])
    c_summary    = col(["Summary"])
    c_type       = col(["Issue Type"])
    c_status     = col(["Status"])
    c_assignee   = col(["Assignee"])
    c_reporter   = col(["Reporter"])
    c_priority   = col(["Priority"])
    c_created    = col(["Created"])
    c_updated    = col(["Updated"])
    c_resolved   = col(["Resolved"])
    c_project    = col(["Project name"])
    c_resolution = col(["Resolution"])
    c_root_cause = col(["Custom field (Root Cause Category)"])
    c_rca_desc   = col(["Custom field (RCA Description)"])
    c_aging      = col(["Custom field (Aging Bucket)"])
    c_sla_impact = col(["Custom field (Impact on SLA)"])
    c_done_date  = col(["Custom field (Done Date)"])

    lw_cols = find_logwork_cols(df)

    def clean(v): return "" if str(v).lower() in ("nan", "none", "") else str(v)

    rows = []
    for _, r in df.iterrows():
        issue_key  = clean(r.get(c_key, ""))   if c_key   else ""
        if not issue_key: continue

        summary    = clean(r.get(c_summary, ""))  if c_summary  else ""
        issue_type = clean(r.get(c_type, ""))     if c_type     else ""
        status_raw = clean(r.get(c_status, ""))   if c_status   else ""
        assignee   = clean(r.get(c_assignee, "")) if c_assignee else "Unassigned"
        reporter   = clean(r.get(c_reporter, "")) if c_reporter else ""
        priority   = clean(r.get(c_priority, "")) if c_priority else ""
        project    = clean(r.get(c_project, ""))  if c_project  else ""
        resolution = clean(r.get(c_resolution,""))if c_resolution else ""
        root_cause = clean(r.get(c_root_cause,""))if c_root_cause else ""
        rca_desc   = clean(r.get(c_rca_desc, "")) if c_rca_desc  else ""
        aging      = clean(r.get(c_aging, ""))    if c_aging     else ""
        sla_impact = clean(r.get(c_sla_impact,""))if c_sla_impact else ""

        assignee = assignee or "Unassigned"

        created_dt  = parse_date(r.get(c_created))   if c_created  else pd.NaT
        updated_dt  = parse_date(r.get(c_updated))   if c_updated  else pd.NaT
        resolved_dt = parse_date(r.get(c_resolved))  if c_resolved else pd.NaT
        done_dt     = parse_date(r.get(c_done_date)) if c_done_date else pd.NaT

        close_dt = resolved_dt
        if pd.isna(close_dt): close_dt = done_dt

        sg       = status_group(status_raw)
        sla_days = get_sla(issue_type)

        if sg == "Done" and not pd.isna(close_dt) and not pd.isna(created_dt):
            tat_days = business_days(created_dt, close_dt)
        elif sg == "Pending" and not pd.isna(created_dt):
            tat_days = business_days(created_dt, pd.Timestamp(SNAPSHOT_DATE))
        else:
            tat_days = np.nan

        tat_st = tat_status(tat_days, sla_days)

        total_hrs  = 0.0
        total_logs = 0
        wl_authors = []
        for lc in lw_cols:
            cell = r.get(lc, "")
            total_hrs  += total_worklog_hours(cell)
            total_logs += worklog_count(cell)
            for _, aid, _ in parse_worklogs(cell):
                name = author_map.get(aid, aid)
                if name not in wl_authors:
                    wl_authors.append(name)

        has_worklog = total_logs > 0
        wl_done     = has_worklog and sg == "Done"
        wl_pending  = has_worklog and sg == "Pending"

        rows.append({
            "Issue Key":       issue_key,
            "Summary":         summary[:120],
            "Issue Type":      issue_type,
            "Status":          status_raw,
            "Status Group":    sg,
            "Assignee":        assignee,
            "Reporter":        reporter,
            "Priority":        priority,
            "Project":         project,
            "Resolution":      resolution,
            "Root Cause":      root_cause,
            "RCA Description": rca_desc,
            "Aging Bucket":    aging,
            "SLA Impact":      sla_impact,
            "Created Date":    created_dt,
            "Updated Date":    updated_dt,
            "Resolved Date":   resolved_dt,
            "SLA Days":        sla_days,
            "TAT (Days)":      round(tat_days, 1) if not pd.isna(tat_days) else "",
            "TAT Status":      tat_st,
            "Worklog Hours":   total_hrs,
            "Worklog Entries": total_logs,
            "Worklog Authors": ", ".join(wl_authors),
            "Has Worklog":     "Yes" if has_worklog else "No",
            "Worklog Done":    "Yes" if wl_done    else "No",
            "Worklog Pending": "Yes" if wl_pending else "No",
        })

    if not rows:
        return pd.DataFrame(columns=MASTER_COLS)
    t = pd.DataFrame(rows, columns=MASTER_COLS)
    done_cnt    = (t["Status Group"] == "Done").sum()
    pending_cnt = (t["Status Group"] == "Pending").sum()
    say(f"      {len(t)} tickets | Done: {done_cnt} | Pending: {pending_cnt}")
    return t


# ── Excel styling helpers ────────────────────────────────────
def style_header(ws, df, header_color=C_NAVY):
    from openpyxl.styles import PatternFill, Font, Alignment, Border, Side
    from openpyxl.utils import get_column_letter
    fill   = PatternFill("solid", fgColor=header_color)
    font   = Font(bold=True, color=C_WHITE, size=10)
    align  = Alignment(horizontal="center", vertical="center", wrap_text=True)
    border = Border(bottom=Side(style="thin", color="DDDDDD"),
                    right =Side(style="thin", color="DDDDDD"))
    for cell in ws[1]:
        cell.fill = fill; cell.font = font
        cell.alignment = align; cell.border = border
    for i, col in enumerate(df.columns, 1):
        max_len = max(len(str(col)),
                      df[col].astype(str).str.len().max() if len(df) else 0)
        ws.column_dimensions[get_column_letter(i)].width = min(max_len + 4, 50)
    ws.freeze_panes = "A2"
    ws.auto_filter.ref = ws.dimensions

def color_tat(ws, df):
    from openpyxl.styles import PatternFill
    if "TAT Status" not in df.columns: return
    col_idx = list(df.columns).index("TAT Status") + 1
    colors  = {"Within SLA": "C6EFCE", "Breached": "FFC7CE", "No Date": "EDEDED"}
    for row_i, val in enumerate(df["TAT Status"], 2):
        ws.cell(row=row_i, column=col_idx).fill = PatternFill(
            "solid", fgColor=colors.get(str(val), "FFFFFF"))

def color_status_group(ws, df):
    from openpyxl.styles import PatternFill
    if "Status Group" not in df.columns: return
    col_idx = list(df.columns).index("Status Group") + 1
    colors  = {"Done": "C6EFCE", "Pending": "FFEB9C", "Other": "EDEDED"}
    for row_i, val in enumerate(df["Status Group"], 2):
        ws.cell(row=row_i, column=col_idx).fill = PatternFill(
            "solid", fgColor=colors.get(str(val), "FFFFFF"))

def color_priority(ws, df):
    from openpyxl.styles import PatternFill, Font
    if "Priority" not in df.columns: return
    col_idx = list(df.columns).index("Priority") + 1
    colors  = {"Critical": ("FFE0E0", "9C0006"), "High": ("FFECC7", "833C00"),
               "Medium": ("FFF2CC", "7F6000"), "Low": ("EBF3E8", "375623")}
    for row_i, val in enumerate(df["Priority"], 2):
        cfg = colors.get(str(val), None)
        if cfg:
            ws.cell(row=row_i, column=col_idx).fill = PatternFill("solid", fgColor=cfg[0])
            ws.cell(row=row_i, column=col_idx).font = Font(color=cfg[1], bold=True, size=9)

# ── Merge multiple V3 Excel files ───────────────────────────
def merge_existing_v3_files():
    """Load all existing V3 xlsx files and merge Master Tickets sheets."""
    files = sorted(OUTPUT_DIR.glob("Jira_V3_Report_*.xlsx"))
    if not files:
        return None
    frames = []
    for f in files:
        try:
            df = pd.read_excel(f, sheet_name="Master Tickets", dtype=str)
            df["_source_file"] = f.stem
            frames.append(df)
            say(f"      Merged: {f.name} ({len(df)} rows)")
        except Exception as e:
            say(f"      WARNING: Could not read {f.name}: {e}")
    if not frames:
        return None
    merged = pd.concat(frames, ignore_index=True)
    # Deduplicate by Issue Key — keep latest (last file wins)
    if "Issue Key" in merged.columns:
        merged = merged.drop_duplicates(subset=["Issue Key"], keep="last")
    merged = merged.drop(columns=["_source_file"], errors="ignore")
    say(f"      Total after merge+dedup: {len(merged)} rows")
    return merged


# ── Dashboard Sheet ──────────────────────────────────────────
def build_dashboard(wb, t):
    from openpyxl.styles import PatternFill, Font, Alignment, Border, Side
    from openpyxl.chart import BarChart, PieChart, Reference
    from openpyxl.chart.series import DataPoint
    from openpyxl.utils import get_column_letter

    ws = wb.create_sheet("Dashboard", 0)
    ws.sheet_view.showGridLines = False

    def fill(color): return PatternFill("solid", fgColor=color)
    def font(color, size=10, bold=False): return Font(color=color, size=size, bold=bold)
    def align(h="center", v="center", wrap=False):
        return Alignment(horizontal=h, vertical=v, wrap_text=wrap)
    def thin_border(color="DDDDDD"):
        s = Side(style="thin", color=color)
        return Border(left=s, right=s, top=s, bottom=s)

    # ── Title banner ─────────────────────────────────────────
    ws.merge_cells("A1:R1")
    ws["A1"] = "  GENUS PULSE — JIRA V3 CONSOLIDATED REPORT DASHBOARD"
    ws["A1"].font      = Font(name="Calibri", size=18, bold=True, color=C_WHITE)
    ws["A1"].fill      = fill(C_NAVY)
    ws["A1"].alignment = align("left", "center")
    ws.row_dimensions[1].height = 42

    ws.merge_cells("A2:R2")
    ws["A2"] = f"  Snapshot: {SNAPSHOT_DATE}  |  TAT SLA: Op Issue=3d | Defect/Bug=6d | Story=10d | Epic=15d | Task=5d"
    ws["A2"].font      = Font(name="Calibri", size=10, italic=True, color="444444")
    ws["A2"].fill      = fill("EBF3FB")
    ws["A2"].alignment = align("left", "center")
    ws.row_dimensions[2].height = 20

    # ── KPI Cards (row 4-6) ──────────────────────────────────
    total      = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] == "Pending").sum())
    other_n    = total - done_n - pending_n
    breached_n = int((t["TAT Status"] == "Breached").sum())
    within_n   = int((t["TAT Status"] == "Within SLA").sum())
    critical_p = int((t["Priority"].str.lower() == "critical").sum()) if "Priority" in t.columns else 0
    high_p     = int((t["Priority"].str.lower() == "high").sum()) if "Priority" in t.columns else 0

    kpis = [
        ("A", "Total Tickets",   total,      C_NAVY,   "D6E4F0"),
        ("C", "Done",            done_n,     C_GREEN,  "E2F0D9"),
        ("E", "Pending",         pending_n,  C_GOLD,   "FFF2CC"),
        ("G", "Breached SLA",    breached_n, C_RED,    "FCE4D6"),
        ("I", "Within SLA",      within_n,   C_TEAL,   "E2EFDA"),
        ("K", "Critical Priority",critical_p,C_PURPLE, "EAD1DC"),
        ("M", "High Priority",   high_p,     C_ORANGE, "FCE4D6"),
    ]

    ws.row_dimensions[3].height = 8
    ws.row_dimensions[4].height = 22
    ws.row_dimensions[5].height = 36
    ws.row_dimensions[6].height = 18
    ws.row_dimensions[7].height = 8

    for col_letter, label, value, accent, bg in kpis:
        end_col = get_column_letter(ord(col_letter) - 64 + 1)
        ws.merge_cells(f"{col_letter}4:{end_col}4")
        ws.merge_cells(f"{col_letter}5:{end_col}5")
        ws.merge_cells(f"{col_letter}6:{end_col}6")

        lc = ws[f"{col_letter}4"]
        lc.value = label
        lc.font  = Font(name="Calibri", size=9, bold=True, color="555555")
        lc.fill  = fill(bg)
        lc.alignment = align("center", "center")
        lc.border = thin_border(accent)

        vc = ws[f"{col_letter}5"]
        vc.value = value
        vc.font  = Font(name="Calibri", size=22, bold=True, color=accent)
        vc.fill  = fill(bg)
        vc.alignment = align("center", "center")
        vc.border = thin_border(accent)

        pct = f"{value/total*100:.1f}%" if total else "0%"
        pc = ws[f"{col_letter}6"]
        pc.value = pct
        pc.font  = Font(name="Calibri", size=9, color="777777")
        pc.fill  = fill(bg)
        pc.alignment = align("center", "center")
        pc.border = thin_border(accent)

    # ── Chart data (hidden area starting col P) ──────────────
    # Status group pie data
    ws["P1"] = "Status Group"; ws["Q1"] = "Count"
    ws["P2"] = "Done";         ws["Q2"] = done_n
    ws["P3"] = "Pending";      ws["Q3"] = pending_n
    ws["P4"] = "Other";        ws["Q4"] = other_n

    # TAT bar data
    ws["P6"] = "TAT Status";   ws["Q6"] = "Count"
    ws["P7"] = "Within SLA";   ws["Q7"] = within_n
    ws["P8"] = "Breached";     ws["Q8"] = breached_n
    ws["P9"] = "No Date";      ws["Q9"] = total - within_n - breached_n

    # Priority bar data
    prio_counts = t["Priority"].value_counts() if "Priority" in t.columns else pd.Series()
    ws["P11"] = "Priority"; ws["Q11"] = "Count"
    for i, (prio, cnt) in enumerate(prio_counts.items(), 12):
        ws[f"P{i}"] = prio; ws[f"Q{i}"] = int(cnt)
    prio_end = 11 + len(prio_counts)

    # Issue type bar data
    type_counts = t["Issue Type"].value_counts() if "Issue Type" in t.columns else pd.Series()
    ws["P21"] = "Issue Type"; ws["Q21"] = "Count"
    for i, (it, cnt) in enumerate(type_counts.items(), 22):
        ws[f"P{i}"] = it; ws[f"Q{i}"] = int(cnt)
    type_end = 21 + len(type_counts)

    # ── Pie chart: Status Group ──────────────────────────────
    pie = PieChart()
    pie.title  = "Ticket Status Distribution"
    pie.style  = 10
    pie.width  = 12; pie.height = 10
    pie.dataLabels = None
    labels = Reference(ws, min_col=16, min_row=2, max_row=4)
    data   = Reference(ws, min_col=17, min_row=1, max_row=4)
    pie.add_data(data, titles_from_data=True)
    pie.set_categories(labels)
    # Colour slices
    slice_colors = ["C6EFCE", "FFEB9C", "EDEDED"]
    for i, color in enumerate(slice_colors):
        pt = DataPoint(idx=i)
        pt.graphicalProperties.solidFill = color
        pie.series[0].dPt.append(pt)
    ws.add_chart(pie, "A8")

    # ── Bar chart: TAT Status ────────────────────────────────
    bar1 = BarChart()
    bar1.type     = "col"
    bar1.grouping = "clustered"
    bar1.title    = "TAT SLA Compliance"
    bar1.style    = 10
    bar1.width    = 12; bar1.height = 10
    bar1.y_axis.title = "Tickets"
    bar1.add_data(Reference(ws, min_col=17, min_row=6, max_row=9), titles_from_data=True)
    bar1.set_categories(Reference(ws, min_col=16, min_row=7, max_row=9))
    ws.add_chart(bar1, "G8")

    # ── Bar chart: Priority breakdown ────────────────────────
    if prio_end > 12:
        bar2 = BarChart()
        bar2.type     = "bar"
        bar2.grouping = "clustered"
        bar2.title    = "Tickets by Priority"
        bar2.style    = 10
        bar2.width    = 12; bar2.height = 10
        bar2.x_axis.title = "Count"
        bar2.add_data(Reference(ws, min_col=17, min_row=11, max_row=prio_end), titles_from_data=True)
        bar2.set_categories(Reference(ws, min_col=16, min_row=12, max_row=prio_end))
        ws.add_chart(bar2, "A28")

    # ── Bar chart: Issue Type ────────────────────────────────
    if type_end > 22:
        bar3 = BarChart()
        bar3.type     = "bar"
        bar3.grouping = "clustered"
        bar3.title    = "Tickets by Issue Type"
        bar3.style    = 10
        bar3.width    = 12; bar3.height = 10
        bar3.x_axis.title = "Count"
        bar3.add_data(Reference(ws, min_col=17, min_row=21, max_row=type_end), titles_from_data=True)
        bar3.set_categories(Reference(ws, min_col=16, min_row=22, max_row=type_end))
        ws.add_chart(bar3, "G28")

    # Column widths
    for c in "ABCDEFGHIJKLMNO":
        ws.column_dimensions[c].width = 14
    ws.column_dimensions["P"].width = 20
    ws.column_dimensions["Q"].width = 12

    say("      Dashboard sheet built")
    return ws


# ── Monthly Report Sheet ─────────────────────────────────────
def build_monthly_report(wb, t):
    from openpyxl.styles import PatternFill, Font, Alignment
    from openpyxl.chart import BarChart, LineChart, Reference
    from openpyxl.utils import get_column_letter
    from openpyxl.formatting.rule import ColorScaleRule

    ws = wb.create_sheet("Monthly Report")
    ws.sheet_view.showGridLines = False

    # Build monthly aggregation
    t2 = t.copy()
    t2["_created_month"] = pd.to_datetime(t2["Created Date"], errors="coerce").dt.to_period("M").astype(str)
    t2["_resolved_month"] = pd.to_datetime(t2["Resolved Date"], errors="coerce").dt.to_period("M").astype(str)

    all_months = sorted(set(
        list(t2["_created_month"].dropna().unique()) +
        list(t2["_resolved_month"].dropna().unique())
    ))
    all_months = [m for m in all_months if m not in ("NaT", "nan", "")]

    rows = []
    for m in all_months:
        created  = t2[t2["_created_month"] == m]
        resolved = t2[t2["_resolved_month"] == m]
        pending  = t2[(t2["_created_month"] <= m) & (t2["Status Group"] == "Pending")]
        breached = created[created["TAT Status"] == "Breached"]
        within   = created[created["TAT Status"] == "Within SLA"]
        rows.append({
            "Month":          m,
            "Created":        len(created),
            "Resolved/Done":  len(resolved[resolved["Status Group"] == "Done"]),
            "Pending":        int((t2["Status Group"] == "Pending").sum()),
            "Breached SLA":   len(breached),
            "Within SLA":     len(within),
            "Critical Priority": int((created["Priority"].str.lower() == "critical").sum()) if "Priority" in created.columns else 0,
            "High Priority":  int((created["Priority"].str.lower() == "high").sum()) if "Priority" in created.columns else 0,
            "Avg TAT (Days)": round(pd.to_numeric(created["TAT (Days)"], errors="coerce").mean(), 1),
            "Worklog Hours":  round(pd.to_numeric(created["Worklog Hours"], errors="coerce").sum(), 1),
        })

    df_mo = pd.DataFrame(rows)

    # Title
    ws.merge_cells("A1:J1")
    ws["A1"] = "  MONTHLY REPORT — Ticket Volume, SLA & TAT Trend"
    ws["A1"].font      = Font(name="Calibri", size=14, bold=True, color=C_WHITE)
    ws["A1"].fill      = PatternFill("solid", fgColor=C_TEAL)
    ws["A1"].alignment = Alignment(horizontal="left", vertical="center")
    ws.row_dimensions[1].height = 32

    # Header row
    headers = list(df_mo.columns)
    ws.append([""] * len(headers))  # spacer
    ws.append(headers)
    hdr_row = 3
    for i, h in enumerate(headers, 1):
        c = ws.cell(hdr_row, i)
        c.value = h
        c.font  = Font(bold=True, color=C_WHITE, size=10)
        c.fill  = PatternFill("solid", fgColor=C_TEAL)
        c.alignment = Alignment(horizontal="center", vertical="center")
    ws.row_dimensions[hdr_row].height = 22

    # Data rows
    DATA_START = 4
    for ri, row in df_mo.iterrows():
        ws.append(list(row))
        r_idx = DATA_START + ri
        bg = "F0FAFA" if ri % 2 == 0 else "FFFFFF"
        for ci in range(1, len(headers) + 1):
            c = ws.cell(r_idx, ci)
            c.fill = PatternFill("solid", fgColor=bg)
            c.alignment = Alignment(horizontal="center", vertical="center")
            c.font = Font(size=10)
        ws.row_dimensions[r_idx].height = 18

    DATA_END = DATA_START + len(df_mo) - 1

    # Totals row
    if len(df_mo) > 0:
        tr = DATA_END + 1
        ws.cell(tr, 1, "TOTAL").font = Font(bold=True, color=C_WHITE, size=10)
        ws.cell(tr, 1).fill = PatternFill("solid", fgColor=C_TEAL)
        ws.cell(tr, 1).alignment = Alignment(horizontal="center")
        for ci, col_name in enumerate(headers[1:], 2):
            if col_name == "Avg TAT (Days)":
                val = round(df_mo[col_name].mean(), 1)
            else:
                val = df_mo[col_name].sum() if col_name != "Pending" else int((t["Status Group"] == "Pending").sum())
            c = ws.cell(tr, ci, val)
            c.font = Font(bold=True, color=C_WHITE, size=10)
            c.fill = PatternFill("solid", fgColor=C_TEAL)
            c.alignment = Alignment(horizontal="center")
        ws.row_dimensions[tr].height = 20

    # Conditional formatting on Breached SLA
    if DATA_END >= DATA_START:
        ws.conditional_formatting.add(
            f"E{DATA_START}:E{DATA_END}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE"))
        ws.conditional_formatting.add(
            f"I{DATA_START}:I{DATA_END}",
            ColorScaleRule(start_type="min", start_color="FFFFFF",
                           end_type="max", end_color="BDD7EE"))

    # Column widths
    col_widths = [14, 10, 14, 10, 14, 12, 18, 14, 14, 14]
    for i, w in enumerate(col_widths, 1):
        ws.column_dimensions[get_column_letter(i)].width = w

    ws.freeze_panes = "A4"
    ws.auto_filter.ref = f"A3:J{DATA_END}"

    # ── Chart: Monthly Created vs Done vs Breached ────────────
    # Write chart data to hidden columns
    ws["L3"] = "Month"; ws["M3"] = "Created"; ws["N3"] = "Resolved/Done"; ws["O3"] = "Breached SLA"
    for i, row in df_mo.iterrows():
        ws.cell(4 + i, 12, row["Month"])
        ws.cell(4 + i, 13, row["Created"])
        ws.cell(4 + i, 14, row["Resolved/Done"])
        ws.cell(4 + i, 15, row["Breached SLA"])
    chart_end = 4 + len(df_mo) - 1

    bar = BarChart()
    bar.type     = "col"
    bar.grouping = "clustered"
    bar.title    = "Monthly: Created vs Resolved vs Breached SLA"
    bar.style    = 10
    bar.width    = 22; bar.height = 12
    bar.y_axis.title = "Ticket Count"
    bar.add_data(Reference(ws, min_col=13, max_col=15, min_row=3, max_row=chart_end), titles_from_data=True)
    bar.set_categories(Reference(ws, min_col=12, min_row=4, max_row=chart_end))
    ws.add_chart(bar, f"A{DATA_END + 4}")

    # ── Line chart: Avg TAT trend ─────────────────────────────
    ws["L2"] = "Month"; ws["M2"] = "Avg TAT"
    for i, row in df_mo.iterrows():
        ws.cell(3 + i, 12, row["Month"])
        ws.cell(3 + i, 13, row["Avg TAT (Days)"])

    line = LineChart()
    line.title  = "Monthly Average TAT Trend (Days)"
    line.style  = 13
    line.width  = 22; line.height = 10
    line.y_axis.title = "Avg TAT (Days)"
    line.add_data(Reference(ws, min_col=13, min_row=2, max_row=2 + len(df_mo)), titles_from_data=True)
    line.set_categories(Reference(ws, min_col=12, min_row=3, max_row=2 + len(df_mo)))
    ws.add_chart(line, f"L{DATA_END + 4}")

    say("      Monthly Report sheet built")
    return df_mo


# ── Daily Report Sheet ───────────────────────────────────────
def build_daily_report(wb, t):
    from openpyxl.styles import PatternFill, Font, Alignment
    from openpyxl.chart import BarChart, LineChart, Reference
    from openpyxl.utils import get_column_letter
    from openpyxl.formatting.rule import ColorScaleRule

    ws = wb.create_sheet("Daily Report")
    ws.sheet_view.showGridLines = False

    t2 = t.copy()
    t2["_created_day"]  = pd.to_datetime(t2["Created Date"],  errors="coerce").dt.date
    t2["_resolved_day"] = pd.to_datetime(t2["Resolved Date"], errors="coerce").dt.date

    all_days = sorted(set(
        list(t2["_created_day"].dropna().unique()) +
        list(t2["_resolved_day"].dropna().unique())
    ))

    rows = []
    for d in all_days:
        created  = t2[t2["_created_day"] == d]
        resolved = t2[(t2["_resolved_day"] == d) & (t2["Status Group"] == "Done")]
        breached = created[created["TAT Status"] == "Breached"]
        rows.append({
            "Date":           str(d),
            "Day":            pd.Timestamp(d).strftime("%a"),
            "Created":        len(created),
            "Resolved/Done":  len(resolved),
            "Net (Created-Done)": len(created) - len(resolved),
            "Breached SLA":   len(breached),
            "Critical Priority": int((created["Priority"].str.lower() == "critical").sum()) if "Priority" in created.columns else 0,
        })

    df_day = pd.DataFrame(rows)

    # Title
    ws.merge_cells("A1:G1")
    ws["A1"] = "  DAILY REPORT — Day-wise Ticket Activity"
    ws["A1"].font      = Font(name="Calibri", size=14, bold=True, color=C_WHITE)
    ws["A1"].fill      = PatternFill("solid", fgColor=C_PURPLE)
    ws["A1"].alignment = Alignment(horizontal="left", vertical="center")
    ws.row_dimensions[1].height = 32

    headers = list(df_day.columns)
    ws.append([""] * len(headers))
    ws.append(headers)
    hdr_row = 3
    for i, h in enumerate(headers, 1):
        c = ws.cell(hdr_row, i)
        c.value = h
        c.font  = Font(bold=True, color=C_WHITE, size=10)
        c.fill  = PatternFill("solid", fgColor=C_PURPLE)
        c.alignment = Alignment(horizontal="center", vertical="center")
    ws.row_dimensions[hdr_row].height = 22

    DATA_START = 4
    for ri, row in df_day.iterrows():
        ws.append(list(row))
        r_idx = DATA_START + ri
        # Weekend highlight
        is_weekend = row["Day"] in ("Sat", "Sun")
        bg = "FFF0F0" if is_weekend else ("F5F0FF" if ri % 2 == 0 else "FFFFFF")
        for ci in range(1, len(headers) + 1):
            c = ws.cell(r_idx, ci)
            c.fill = PatternFill("solid", fgColor=bg)
            c.alignment = Alignment(horizontal="center", vertical="center")
            c.font = Font(size=9)
        ws.row_dimensions[r_idx].height = 16

    DATA_END = DATA_START + len(df_day) - 1

    # Conditional formatting
    if DATA_END >= DATA_START:
        ws.conditional_formatting.add(
            f"C{DATA_START}:C{DATA_END}",
            ColorScaleRule(start_type="min", start_color="FFFFFF",
                           end_type="max", end_color="2563EB"))
        ws.conditional_formatting.add(
            f"F{DATA_START}:F{DATA_END}",
            ColorScaleRule(start_type="min", start_color="C6EFCE",
                           end_type="max", end_color="FFC7CE"))

    col_widths = [14, 6, 10, 14, 18, 14, 18]
    for i, w in enumerate(col_widths, 1):
        ws.column_dimensions[get_column_letter(i)].width = w

    ws.freeze_panes = "A4"
    ws.auto_filter.ref = f"A3:G{DATA_END}"

    # ── Chart: Daily Created vs Done ─────────────────────────
    ws["I3"] = "Date"; ws["J3"] = "Created"; ws["K3"] = "Resolved/Done"
    for i, row in df_day.iterrows():
        ws.cell(4 + i, 9,  row["Date"])
        ws.cell(4 + i, 10, row["Created"])
        ws.cell(4 + i, 11, row["Resolved/Done"])
    chart_end = 4 + len(df_day) - 1

    line = LineChart()
    line.title  = "Daily Created vs Resolved Trend"
    line.style  = 13
    line.width  = 24; line.height = 12
    line.y_axis.title = "Tickets"
    line.add_data(Reference(ws, min_col=10, max_col=11, min_row=3, max_row=chart_end), titles_from_data=True)
    line.set_categories(Reference(ws, min_col=9, min_row=4, max_row=chart_end))
    ws.add_chart(line, f"A{DATA_END + 4}")

    # ── Bar chart: Net daily flow ─────────────────────────────
    ws["I2"] = "Date"; ws["J2"] = "Net"
    for i, row in df_day.iterrows():
        ws.cell(3 + i, 9,  row["Date"])
        ws.cell(3 + i, 10, row["Net (Created-Done)"])

    bar = BarChart()
    bar.type     = "col"
    bar.grouping = "clustered"
    bar.title    = "Daily Net Ticket Flow (Created - Done)"
    bar.style    = 10
    bar.width    = 24; bar.height = 10
    bar.y_axis.title = "Net Tickets"
    bar.add_data(Reference(ws, min_col=10, min_row=2, max_row=2 + len(df_day)), titles_from_data=True)
    bar.set_categories(Reference(ws, min_col=9, min_row=3, max_row=2 + len(df_day)))
    ws.add_chart(bar, f"L{DATA_END + 4}")

    say("      Daily Report sheet built")
    return df_day


# ── Analytical Sheet Builders ────────────────────────────────
def sheet_master(t):
    return t.copy()

def sheet_status_count(t):
    pivot = (t.groupby("Status").size().reset_index(name="Count")
               .sort_values("Count", ascending=False))
    pivot["Status Group"] = pivot["Status"].apply(status_group)
    pivot["% of Total"]   = (pivot["Count"] / len(t) * 100).round(1).astype(str) + "%"
    return pivot

def sheet_issuetype_summary(t):
    grp   = t.groupby(["Issue Type", "Status Group", "TAT Status"]).size().reset_index(name="Count")
    pivot = grp.pivot_table(index=["Issue Type", "Status Group"],
                            columns="TAT Status", values="Count",
                            fill_value=0).reset_index()
    pivot.columns.name = None
    num_cols = [c for c in pivot.columns if c not in ["Issue Type", "Status Group"]]
    pivot["Total"] = pivot[num_cols].sum(axis=1)
    return pivot

def sheet_tat_detail(t):
    cols = ["Issue Key", "Summary", "Issue Type", "Status", "Status Group",
            "Assignee", "Priority", "Created Date", "Resolved Date",
            "SLA Days", "TAT (Days)", "TAT Status", "Root Cause", "SLA Impact"]
    return t[[c for c in cols if c in t.columns]].copy()

def sheet_pending_detail(t):
    pend = t[t["Status Group"] == "Pending"].copy()
    pend = pend.sort_values("TAT (Days)", ascending=False)
    cols = ["Issue Key", "Summary", "Issue Type", "Status", "Assignee",
            "Priority", "Created Date", "SLA Days", "TAT (Days)", "TAT Status",
            "Worklog Hours", "Worklog Entries", "Has Worklog",
            "Root Cause", "SLA Impact", "Aging Bucket"]
    return pend[[c for c in cols if c in pend.columns]]

def sheet_assignee_summary(t):
    grp = t.groupby("Assignee").agg(
        Total_Tickets   = ("Issue Key",       "count"),
        Done            = ("Status Group",    lambda x: (x == "Done").sum()),
        Pending         = ("Status Group",    lambda x: (x == "Pending").sum()),
        Breached_TAT    = ("TAT Status",      lambda x: (x == "Breached").sum()),
        Within_SLA      = ("TAT Status",      lambda x: (x == "Within SLA").sum()),
        Total_WL_Hours  = ("Worklog Hours",   "sum"),
        WL_Entries      = ("Worklog Entries", "sum"),
        Has_Worklog_Cnt = ("Has Worklog",     lambda x: (x == "Yes").sum()),
    ).reset_index()
    grp["Pending %"]    = (grp["Pending"]      / grp["Total_Tickets"] * 100).round(1)
    grp["Breach %"]     = (grp["Breached_TAT"] / grp["Total_Tickets"] * 100).round(1)
    grp["WL Coverage%"] = (grp["Has_Worklog_Cnt"] / grp["Total_Tickets"] * 100).round(1)
    return grp.sort_values("Pending", ascending=False)

def sheet_assignee_pending(t):
    pend = t[t["Status Group"] == "Pending"].copy()
    cols = ["Assignee", "Issue Key", "Summary", "Issue Type", "Status",
            "Priority", "Created Date", "SLA Days", "TAT (Days)", "TAT Status",
            "Worklog Hours", "Has Worklog", "Root Cause", "SLA Impact"]
    pend = pend[[c for c in cols if c in pend.columns]]
    return pend.sort_values(["Assignee", "TAT (Days)"], ascending=[True, False])

def sheet_root_cause(t):
    rc = t[t["Root Cause"].str.strip() != ""].copy()
    if rc.empty:
        return pd.DataFrame(columns=["Root Cause", "Count", "Breached", "Breach %"])
    grp = rc.groupby("Root Cause").agg(
        Count    = ("Issue Key",    "count"),
        Breached = ("TAT Status",   lambda x: (x == "Breached").sum()),
        Pending  = ("Status Group", lambda x: (x == "Pending").sum()),
    ).reset_index()
    grp["Breach %"]  = (grp["Breached"] / grp["Count"] * 100).round(1)
    grp["Pending %"] = (grp["Pending"]  / grp["Count"] * 100).round(1)
    return grp.sort_values("Count", ascending=False)

def sheet_delay_analysis(t):
    breach = t[t["TAT Status"] == "Breached"].copy()
    cols   = ["Issue Key", "Summary", "Issue Type", "Status", "Status Group",
              "Assignee", "Priority", "Created Date", "Resolved Date",
              "SLA Days", "TAT (Days)", "Root Cause", "RCA Description",
              "SLA Impact", "Aging Bucket", "Worklog Hours", "Has Worklog"]
    breach = breach[[c for c in cols if c in breach.columns]]
    return breach.sort_values("TAT (Days)", ascending=False)

def sheet_worklog_summary(t):
    grp = t.groupby(["Assignee", "Status Group"]).agg(
        Tickets    = ("Issue Key",      "count"),
        WL_Hours   = ("Worklog Hours",  "sum"),
        WL_Entries = ("Worklog Entries","sum"),
    ).reset_index()
    pivot = grp.pivot_table(index="Assignee",
                            columns="Status Group",
                            values=["Tickets", "WL_Hours"],
                            fill_value=0).reset_index()
    pivot.columns = ["_".join(str(c) for c in col).strip("_")
                     if isinstance(col, tuple) else col
                     for col in pivot.columns]
    return pivot

def sheet_priority_summary(t):
    grp   = t.groupby(["Priority", "Status Group"]).size().reset_index(name="Count")
    pivot = grp.pivot_table(index="Priority", columns="Status Group",
                            values="Count", fill_value=0).reset_index()
    pivot.columns.name = None
    num_cols = [c for c in pivot.columns if c != "Priority"]
    pivot["Total"] = pivot[num_cols].sum(axis=1)
    return pivot.sort_values("Total", ascending=False)


# ── Write Excel ──────────────────────────────────────────────
def write_excel(t, out_path):
    say(f"[5/7] Writing Excel: {out_path.name}")
    from openpyxl import Workbook, load_workbook

    HEADER_COLORS = {
        "Master Tickets":      C_NAVY,
        "Status Count":        "375623",
        "IssueType Summary":   C_PURPLE,
        "TAT Detail":          C_ORANGE,
        "Pending Tickets":     "833C00",
        "Assignee Summary":    C_NAVY,
        "Assignee Pending":    C_RED,
        "Root Cause Analysis": C_PURPLE,
        "Delay Analysis":      C_RED,
        "Worklog Summary":     "375623",
        "Priority Summary":    C_NAVY,
    }

    TAB_COLORS = {
        "Dashboard":           "2563EB",
        "Monthly Report":      "0F766E",
        "Daily Report":        "7030A0",
        "Master Tickets":      "1F4E79",
        "Status Count":        "375623",
        "IssueType Summary":   "7030A0",
        "TAT Detail":          "C55A11",
        "Pending Tickets":     "833C00",
        "Assignee Summary":    "1F4E79",
        "Assignee Pending":    "C00000",
        "Root Cause Analysis": "7030A0",
        "Delay Analysis":      "C00000",
        "Worklog Summary":     "375623",
        "Priority Summary":    "1F4E79",
    }

    analytical_sheets = {
        "Master Tickets":      sheet_master(t),
        "Status Count":        sheet_status_count(t),
        "IssueType Summary":   sheet_issuetype_summary(t),
        "TAT Detail":          sheet_tat_detail(t),
        "Pending Tickets":     sheet_pending_detail(t),
        "Assignee Summary":    sheet_assignee_summary(t),
        "Assignee Pending":    sheet_assignee_pending(t),
        "Root Cause Analysis": sheet_root_cause(t),
        "Delay Analysis":      sheet_delay_analysis(t),
        "Worklog Summary":     sheet_worklog_summary(t),
        "Priority Summary":    sheet_priority_summary(t),
    }

    # Write analytical sheets via pandas ExcelWriter
    with pd.ExcelWriter(out_path, engine="openpyxl") as writer:
        for name, df in analytical_sheets.items():
            if df is None or df.empty:
                pd.DataFrame({"Info": ["No data"]}).to_excel(
                    writer, sheet_name=name[:31], index=False)
                continue
            for col in df.select_dtypes(include=["datetime64[ns]", "datetimetz"]).columns:
                df[col] = df[col].dt.strftime("%d-%b-%Y").fillna("")
            df.to_excel(writer, sheet_name=name[:31], index=False)

    # Post-process: add Dashboard, Monthly, Daily + styling
    wb = load_workbook(out_path)

    # Style analytical sheets
    for name, df in analytical_sheets.items():
        sname = name[:31]
        if sname not in wb.sheetnames: continue
        ws = wb[sname]
        if df is None or df.empty: continue
        style_header(ws, df, HEADER_COLORS.get(name, C_NAVY))
        color_tat(ws, df)
        color_status_group(ws, df)
        color_priority(ws, df)

    # Add Dashboard (inserted at position 0)
    build_dashboard(wb, t)

    # Add Monthly Report
    build_monthly_report(wb, t)

    # Add Daily Report
    build_daily_report(wb, t)

    # Reorder: Dashboard first, then Monthly, Daily, then analytical
    desired_order = (
        ["Dashboard", "Monthly Report", "Daily Report"] +
        [n[:31] for n in analytical_sheets.keys()]
    )
    existing = wb.sheetnames
    ordered  = [s for s in desired_order if s in existing]
    ordered += [s for s in existing if s not in ordered]
    for i, name in enumerate(ordered):
        wb.move_sheet(name, offset=wb.sheetnames.index(name) - i)

    # Tab colours
    for ws in wb.worksheets:
        color = TAB_COLORS.get(ws.title, "94A3B8")
        ws.sheet_properties.tabColor = color

    wb.active = wb["Dashboard"]
    wb.save(out_path)
    say(f"      {len(wb.sheetnames)} sheets written")


# ── PowerPoint: Action-Oriented Deck ────────────────────────
def write_pptx(t, df_mo, out_path):
    say(f"[6/7] Writing PowerPoint: {out_path.name}")
    try:
        from pptx import Presentation
        from pptx.util import Inches, Pt
        from pptx.dml.color import RGBColor
        from pptx.enum.shapes import MSO_SHAPE_TYPE
        import pptx.shapes.autoshape as _as
    except ImportError:
        say("      WARNING: python-pptx not installed — skipping PPTX")
        return

    from pptx.util import Inches as I, Pt as P
    from pptx.dml.color import RGBColor as RGB
    from pptx.enum.text import PP_ALIGN

    prs = Presentation()
    prs.slide_width  = I(13.33)
    prs.slide_height = I(7.5)

    BLANK = prs.slide_layouts[6]

    def rgb(hex_str):
        h = hex_str.lstrip("#")
        return RGB(int(h[0:2],16), int(h[2:4],16), int(h[4:6],16))

    def add_rect(slide, x, y, w, h, fill_hex, line_hex=None):
        from pptx.util import Emu
        shape = slide.shapes.add_shape(1, I(x), I(y), I(w), I(h))  # 1=RECTANGLE
        shape.fill.solid()
        shape.fill.fore_color.rgb = rgb(fill_hex)
        if line_hex:
            shape.line.color.rgb = rgb(line_hex)
        else:
            shape.line.fill.background()
        return shape

    def add_text(slide, text, x, y, w, h, size=12, bold=False,
                 color="FFFFFF", align="left", italic=False):
        box = slide.shapes.add_textbox(I(x), I(y), I(w), I(h))
        tf  = box.text_frame
        tf.word_wrap = True
        p   = tf.paragraphs[0]
        p.text = str(text)
        p.font.name   = "Calibri"
        p.font.size   = P(size)
        p.font.bold   = bold
        p.font.italic = italic
        p.font.color.rgb = rgb(color)
        if align == "center":
            p.alignment = PP_ALIGN.CENTER
        elif align == "right":
            p.alignment = PP_ALIGN.RIGHT
        return box

    def slide_bg(slide, hex_color):
        bg = slide.background
        bg.fill.solid()
        bg.fill.fore_color.rgb = rgb(hex_color)

    # ── Slide 1: Title ───────────────────────────────────────
    s1 = prs.slides.add_slide(BLANK)
    slide_bg(s1, C_NAVY)
    add_rect(s1, 0, 5.8, 13.33, 1.7, "162D45")
    add_text(s1, "GENUS PULSE", 0.8, 1.2, 12, 0.7, 14, False, "7EC8E3", "left")
    add_text(s1, "JIRA V3 CONSOLIDATED REPORT", 0.8, 1.9, 12, 1.1, 36, True, "FFFFFF", "left")
    add_text(s1, f"Snapshot Date: {SNAPSHOT_DATE}  |  Action-Oriented Executive Summary",
             0.8, 3.1, 12, 0.5, 14, False, "94A3B8", "left")
    add_text(s1, "TAT SLA: Op Issue=3d | Defect/Bug=6d | Story=10d | Epic=15d | Task=5d",
             0.8, 3.7, 12, 0.4, 11, False, "64748B", "left")
    add_text(s1, f"Generated: {datetime.now():%d-%b-%Y %H:%M}",
             0.8, 6.2, 6, 0.4, 10, False, "94A3B8", "left")

    # ── Slide 2: Executive KPI Snapshot ─────────────────────
    s2 = prs.slides.add_slide(BLANK)
    slide_bg(s2, "F8FAFC")
    add_rect(s2, 0, 0, 13.33, 1.1, C_NAVY)
    add_text(s2, "EXECUTIVE SNAPSHOT", 0.4, 0.18, 12, 0.7, 22, True, "FFFFFF")
    add_text(s2, f"Snapshot: {SNAPSHOT_DATE}", 10.0, 0.25, 3, 0.5, 11, False, "94A3B8", "right")

    total      = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] == "Pending").sum())
    breached_n = int((t["TAT Status"] == "Breached").sum())
    within_n   = int((t["TAT Status"] == "Within SLA").sum())
    critical_p = int((t["Priority"].str.lower() == "critical").sum()) if "Priority" in t.columns else 0

    kpis = [
        (0.3,  total,      "Total Tickets",    C_NAVY,   "D6E4F0"),
        (2.55, done_n,     "Done",             C_GREEN,  "E2F0D9"),
        (4.8,  pending_n,  "Pending",          C_GOLD,   "FFF2CC"),
        (7.05, breached_n, "Breached SLA",     C_RED,    "FCE4D6"),
        (9.3,  within_n,   "Within SLA",       C_TEAL,   "E2EFDA"),
        (11.1, critical_p, "Critical Priority",C_PURPLE, "EAD1DC"),
    ]
    for x, val, label, accent, bg in kpis:
        add_rect(s2, x, 1.3, 2.0, 1.6, bg, accent)
        add_text(s2, str(val), x+0.1, 1.4, 1.8, 0.8, 28, True, accent, "center")
        add_text(s2, label,    x+0.1, 2.2, 1.8, 0.5, 9,  False, "555555", "center")
        pct = f"{val/total*100:.1f}%" if total else "0%"
        add_text(s2, pct,      x+0.1, 2.65, 1.8, 0.3, 9, False, "888888", "center")

    # Completion rate bar
    comp_pct = done_n / total if total else 0
    add_rect(s2, 0.3, 3.2, 12.7, 0.25, "E2E8F0")
    add_rect(s2, 0.3, 3.2, 12.7 * comp_pct, 0.25, C_GREEN)
    add_text(s2, f"Completion Rate: {comp_pct*100:.1f}%  ({done_n} of {total} tickets resolved)",
             0.3, 3.5, 12, 0.4, 11, True, C_NAVY)

    # Top 5 pending assignees
    top_pend = (t[t["Status Group"] == "Pending"]
                .groupby("Assignee").size()
                .sort_values(ascending=False).head(5))
    add_text(s2, "TOP ASSIGNEES WITH PENDING WORK", 0.3, 4.0, 8, 0.4, 11, True, C_NAVY)
    max_p = top_pend.max() if len(top_pend) else 1
    for i, (name, cnt) in enumerate(top_pend.items()):
        y = 4.5 + i * 0.42
        bar_w = 5.0 * cnt / max_p
        add_rect(s2, 2.5, y, bar_w, 0.3, C_GOLD if cnt < 10 else C_RED)
        add_text(s2, str(name)[:30], 0.3, y, 2.1, 0.32, 10, False, "333333")
        add_text(s2, str(cnt), 2.5 + bar_w + 0.1, y, 0.8, 0.32, 10, True, C_RED)

    # ── Slide 3: Monthly Trend ───────────────────────────────
    s3 = prs.slides.add_slide(BLANK)
    slide_bg(s3, "F8FAFC")
    add_rect(s3, 0, 0, 13.33, 1.1, C_TEAL)
    add_text(s3, "MONTHLY TICKET TREND", 0.4, 0.18, 12, 0.7, 22, True, "FFFFFF")

    if df_mo is not None and len(df_mo) > 0:
        months = list(df_mo["Month"].astype(str))
        created_vals  = list(df_mo["Created"].astype(int))
        resolved_vals = list(df_mo["Resolved/Done"].astype(int))
        breached_vals = list(df_mo["Breached SLA"].astype(int))

        max_val = max(max(created_vals, default=1), 1)
        x0, y0, chart_w, chart_h = 0.5, 1.4, 12.0, 4.5
        n = len(months)
        step = chart_w / max(n, 1)
        bar_w = min(0.18, step * 0.28)

        # Axes
        add_rect(s3, x0, y0, 0.02, chart_h, "CCCCCC")
        add_rect(s3, x0, y0 + chart_h, chart_w, 0.02, "CCCCCC")

        for i, m in enumerate(months):
            bx = x0 + i * step
            for j, (vals, color) in enumerate([(created_vals, C_BLUE),
                                                (resolved_vals, C_GREEN),
                                                (breached_vals, C_RED)]):
                h = chart_h * vals[i] / max_val
                if h < 0.02: continue
                add_rect(s3, bx + j * (bar_w + 0.02), y0 + chart_h - h, bar_w, h, color)
            add_text(s3, m[-7:], bx, y0 + chart_h + 0.05, step, 0.3, 7, False, "555555", "center")

        # Legend
        for j, (label, color) in enumerate([("Created", C_BLUE),
                                             ("Resolved", C_GREEN),
                                             ("Breached", C_RED)]):
            add_rect(s3, 0.5 + j * 2.5, 6.3, 0.25, 0.2, color)
            add_text(s3, label, 0.8 + j * 2.5, 6.28, 2.0, 0.25, 10, False, "333333")

        # Monthly summary table
        add_text(s3, "Month-wise Summary", 8.5, 1.3, 4.5, 0.4, 11, True, C_NAVY)
        headers_mo = ["Month", "Created", "Done", "Breached"]
        for ci, h in enumerate(headers_mo):
            add_rect(s3, 8.5 + ci * 1.1, 1.75, 1.05, 0.3, C_TEAL)
            add_text(s3, h, 8.5 + ci * 1.1, 1.75, 1.05, 0.3, 8, True, "FFFFFF", "center")
        for ri, row in df_mo.tail(8).iterrows():
            ry = 2.1 + (ri - max(0, len(df_mo) - 8)) * 0.32
            bg_row = "F0FAFA" if ri % 2 == 0 else "FFFFFF"
            for ci, val in enumerate([row["Month"], row["Created"],
                                       row["Resolved/Done"], row["Breached SLA"]]):
                add_rect(s3, 8.5 + ci * 1.1, ry, 1.05, 0.3, bg_row, "DDDDDD")
                add_text(s3, str(val), 8.5 + ci * 1.1, ry, 1.05, 0.3, 8, False, "333333", "center")

    # ── Slide 4: Assignee Action Board ──────────────────────
    s4 = prs.slides.add_slide(BLANK)
    slide_bg(s4, "F8FAFC")
    add_rect(s4, 0, 0, 13.33, 1.1, C_RED)
    add_text(s4, "ASSIGNEE ACTION BOARD — PENDING & BREACHED", 0.4, 0.18, 12, 0.7, 20, True, "FFFFFF")
    add_text(s4, f"Action Required: {int((t['Status Group']=='Pending').sum())} pending | {breached_n} breached SLA",
             0.4, 0.72, 10, 0.35, 11, False, "FFCCCC")

    asgn_df = sheet_assignee_summary(t).head(12)
    headers_a = ["Assignee", "Total", "Done", "Pending", "Breached", "Breach%"]
    col_x = [0.3, 4.2, 5.5, 6.8, 8.1, 9.4]
    col_w = [3.8, 1.2, 1.2, 1.2, 1.2, 1.2]

    for ci, (h, x, w) in enumerate(zip(headers_a, col_x, col_w)):
        add_rect(s4, x, 1.2, w, 0.32, C_RED)
        add_text(s4, h, x, 1.2, w, 0.32, 9, True, "FFFFFF", "center")

    for ri, (_, row) in enumerate(asgn_df.iterrows()):
        ry = 1.55 + ri * 0.36
        bg_row = "FFF5F5" if row.get("Breached_TAT", 0) > 0 else ("F8FAFC" if ri % 2 == 0 else "FFFFFF")
        vals = [row["Assignee"], row["Total_Tickets"], row["Done"],
                row["Pending"], row.get("Breached_TAT", 0),
                f"{row.get('Breach %', 0):.1f}%"]
        for ci, (val, x, w) in enumerate(zip(vals, col_x, col_w)):
            add_rect(s4, x, ry, w, 0.33, bg_row, "EEEEEE")
            color = C_RED if ci == 4 and int(row.get("Breached_TAT", 0)) > 0 else "333333"
            add_text(s4, str(val)[:35], x, ry, w, 0.33, 9, ci == 4 and int(row.get("Breached_TAT", 0)) > 0, color, "center" if ci > 0 else "left")

    # ── Slide 5: Top Pending Tickets ─────────────────────────
    s5 = prs.slides.add_slide(BLANK)
    slide_bg(s5, "F8FAFC")
    add_rect(s5, 0, 0, 13.33, 1.1, C_ORANGE)
    add_text(s5, "TOP PENDING TICKETS — OLDEST FIRST (IMMEDIATE ACTION REQUIRED)", 0.4, 0.18, 12, 0.7, 18, True, "FFFFFF")

    top_pend_t = (t[t["Status Group"] == "Pending"]
                  .sort_values("TAT (Days)", ascending=False).head(10))
    headers_t = ["Issue Key", "Summary", "Assignee", "Priority", "TAT Days", "TAT Status"]
    col_x2 = [0.3, 1.9, 7.5, 9.3, 10.7, 11.9]
    col_w2 = [1.5, 5.5, 1.7, 1.3, 1.1, 1.3]

    for ci, (h, x, w) in enumerate(zip(headers_t, col_x2, col_w2)):
        add_rect(s5, x, 1.2, w, 0.32, C_ORANGE)
        add_text(s5, h, x, 1.2, w, 0.32, 9, True, "FFFFFF", "center")

    for ri, (_, row) in enumerate(top_pend_t.iterrows()):
        ry = 1.55 + ri * 0.46
        is_breach = str(row.get("TAT Status", "")) == "Breached"
        bg_row = "FFF0E8" if is_breach else ("F8FAFC" if ri % 2 == 0 else "FFFFFF")
        tat_val = row.get("TAT (Days)", "")
        vals = [row.get("Issue Key",""), str(row.get("Summary",""))[:65],
                str(row.get("Assignee",""))[:22], row.get("Priority",""),
                str(tat_val), row.get("TAT Status","")]
        for ci, (val, x, w) in enumerate(zip(vals, col_x2, col_w2)):
            add_rect(s5, x, ry, w, 0.43, bg_row, "EEEEEE")
            color = C_RED if ci == 5 and is_breach else "333333"
            add_text(s5, str(val), x, ry, w, 0.43, 8, is_breach and ci == 5, color,
                     "left" if ci in (0, 1, 2) else "center")

    # ── Slide 6: Recommended Actions ────────────────────────
    s6 = prs.slides.add_slide(BLANK)
    slide_bg(s6, "F8FAFC")
    add_rect(s6, 0, 0, 13.33, 1.1, C_GREEN)
    add_text(s6, "RECOMMENDED ACTIONS", 0.4, 0.18, 12, 0.7, 22, True, "FFFFFF")
    add_text(s6, f"Based on {SNAPSHOT_DATE} snapshot — {breached_n} breached | {pending_n} pending",
             0.4, 0.72, 10, 0.35, 11, False, "CCFFCC")

    actions = [
        (C_RED,    f"CRITICAL: Review all {breached_n} SLA-breached tickets immediately — update status or add blocker note."),
        (C_ORANGE, f"HIGH: {pending_n} pending tickets need assignee action — set target completion dates in Jira."),
        (C_GOLD,   f"MEDIUM: {critical_p} Critical-priority tickets open — escalate if blocked."),
        (C_TEAL,   "PROCESS: Tickets with no worklog entries need time-logging — enforce daily log updates."),
        (C_BLUE,   "REVIEW: Monthly trend shows volume vs capacity — flag months where Created > Done."),
        (C_PURPLE, "GOVERNANCE: Root cause analysis sheet identifies repeat failure patterns — address systemic issues."),
        (C_NAVY,   "REPORTING: Re-run jira_reporting_v3.py after Jira updates to refresh all dashboards."),
    ]

    for i, (color, text) in enumerate(actions):
        y = 1.3 + i * 0.75
        add_rect(s6, 0.3, y, 0.08, 0.45, color)
        add_rect(s6, 0.5, y, 12.5, 0.45, "FFFFFF", "EEEEEE")
        add_text(s6, text, 0.65, y + 0.05, 12.2, 0.38, 11, False, "222222")

    prs.save(out_path)
    say(f"      PowerPoint saved: {out_path.name}")


# ── PowerPoint: Action-Oriented Deck ────────────────────────
def write_pptx(t, df_mo, out_path):
    say(f"[6/7] Writing PowerPoint: {out_path.name}")
    try:
        from pptx import Presentation
        from pptx.util import Inches, Pt
        from pptx.dml.color import RGBColor
    except ImportError:
        say("      WARNING: python-pptx not installed — skipping PPTX")
        return

    from pptx.util import Inches as I, Pt as P
    from pptx.dml.color import RGBColor as RGB
    from pptx.enum.text import PP_ALIGN

    prs = Presentation()
    prs.slide_width  = I(13.33)
    prs.slide_height = I(7.5)
    BLANK = prs.slide_layouts[6]

    def rgb(h):
        h = h.lstrip("#")
        return RGB(int(h[0:2],16), int(h[2:4],16), int(h[4:6],16))

    def add_rect(slide, x, y, w, h, fill_hex, line_hex=None):
        shape = slide.shapes.add_shape(1, I(x), I(y), I(w), I(h))
        shape.fill.solid()
        shape.fill.fore_color.rgb = rgb(fill_hex)
        if line_hex:
            shape.line.color.rgb = rgb(line_hex)
        else:
            shape.line.fill.background()
        return shape

    def add_text(slide, text, x, y, w, h, size=12, bold=False,
                 color="FFFFFF", align="left", italic=False):
        box = slide.shapes.add_textbox(I(x), I(y), I(w), I(h))
        tf  = box.text_frame
        tf.word_wrap = True
        p   = tf.paragraphs[0]
        p.text = str(text)
        p.font.name   = "Calibri"
        p.font.size   = P(size)
        p.font.bold   = bold
        p.font.italic = italic
        p.font.color.rgb = rgb(color)
        if align == "center":
            p.alignment = PP_ALIGN.CENTER
        elif align == "right":
            p.alignment = PP_ALIGN.RIGHT
        return box

    def slide_bg(slide, hex_color):
        bg = slide.background
        bg.fill.solid()
        bg.fill.fore_color.rgb = rgb(hex_color)

    total      = len(t)
    done_n     = int((t["Status Group"] == "Done").sum())
    pending_n  = int((t["Status Group"] == "Pending").sum())
    breached_n = int((t["TAT Status"] == "Breached").sum())
    within_n   = int((t["TAT Status"] == "Within SLA").sum())
    critical_p = int((t["Priority"].str.lower() == "critical").sum()) if "Priority" in t.columns else 0

    # ── Slide 1: Title ───────────────────────────────────────
    s1 = prs.slides.add_slide(BLANK)
    slide_bg(s1, C_NAVY)
    add_rect(s1, 0, 5.8, 13.33, 1.7, "162D45")
    add_text(s1, "GENUS PULSE", 0.8, 1.2, 12, 0.6, 14, False, "7EC8E3")
    add_text(s1, "JIRA V3 CONSOLIDATED REPORT", 0.8, 1.85, 12, 1.0, 34, True, "FFFFFF")
    add_text(s1, f"Snapshot: {SNAPSHOT_DATE}  |  Action-Oriented Executive Summary",
             0.8, 3.0, 12, 0.5, 14, False, "94A3B8")
    add_text(s1, "TAT SLA: Op Issue=3d | Defect/Bug=6d | Story=10d | Epic=15d | Task=5d",
             0.8, 3.55, 12, 0.4, 11, False, "64748B")
    add_text(s1, f"Generated: {datetime.now():%d-%b-%Y %H:%M}",
             0.8, 6.2, 6, 0.4, 10, False, "94A3B8")

    # ── Slide 2: Executive KPI Snapshot ─────────────────────
    s2 = prs.slides.add_slide(BLANK)
    slide_bg(s2, "F8FAFC")
    add_rect(s2, 0, 0, 13.33, 1.1, C_NAVY)
    add_text(s2, "EXECUTIVE SNAPSHOT", 0.4, 0.18, 10, 0.7, 22, True, "FFFFFF")
    add_text(s2, f"Snapshot: {SNAPSHOT_DATE}", 10.0, 0.25, 3.0, 0.5, 11, False, "94A3B8", "right")

    kpis = [
        (0.3,  total,      "Total Tickets",     C_NAVY,   "D6E4F0"),
        (2.55, done_n,     "Done",              C_GREEN,  "E2F0D9"),
        (4.8,  pending_n,  "Pending",           C_GOLD,   "FFF2CC"),
        (7.05, breached_n, "Breached SLA",      C_RED,    "FCE4D6"),
        (9.3,  within_n,   "Within SLA",        C_TEAL,   "E2EFDA"),
        (11.1, critical_p, "Critical Priority", C_PURPLE, "EAD1DC"),
    ]
    for x, val, label, accent, bg in kpis:
        add_rect(s2, x, 1.3, 2.0, 1.6, bg, accent)
        add_text(s2, str(val), x+0.1, 1.4, 1.8, 0.8, 28, True, accent, "center")
        add_text(s2, label,    x+0.1, 2.2, 1.8, 0.5, 9,  False, "555555", "center")
        pct = f"{val/total*100:.1f}%" if total else "0%"
        add_text(s2, pct,      x+0.1, 2.65, 1.8, 0.3, 9, False, "888888", "center")

    comp_pct = done_n / total if total else 0
    add_rect(s2, 0.3, 3.2, 12.7, 0.22, "E2E8F0")
    if comp_pct > 0:
        add_rect(s2, 0.3, 3.2, 12.7 * comp_pct, 0.22, C_GREEN)
    add_text(s2, f"Completion Rate: {comp_pct*100:.1f}%  ({done_n} of {total} tickets resolved)",
             0.3, 3.5, 12, 0.4, 11, True, C_NAVY)

    top_pend = (t[t["Status Group"] == "Pending"]
                .groupby("Assignee").size()
                .sort_values(ascending=False).head(5))
    add_text(s2, "TOP ASSIGNEES WITH PENDING WORK", 0.3, 4.05, 8, 0.4, 11, True, C_NAVY)
    max_p = top_pend.max() if len(top_pend) else 1
    for i, (name, cnt) in enumerate(top_pend.items()):
        y = 4.55 + i * 0.42
        bar_w = 5.0 * cnt / max_p
        add_rect(s2, 2.5, y, max(bar_w, 0.05), 0.3, C_GOLD if cnt < 10 else C_RED)
        add_text(s2, str(name)[:30], 0.3, y, 2.1, 0.32, 10, False, "333333")
        add_text(s2, str(cnt), 2.5 + bar_w + 0.1, y, 0.8, 0.32, 10, True, C_RED)

    # ── Slide 3: Monthly Trend ───────────────────────────────
    s3 = prs.slides.add_slide(BLANK)
    slide_bg(s3, "F8FAFC")
    add_rect(s3, 0, 0, 13.33, 1.1, C_TEAL)
    add_text(s3, "MONTHLY TICKET TREND", 0.4, 0.18, 12, 0.7, 22, True, "FFFFFF")

    if df_mo is not None and len(df_mo) > 0:
        months       = list(df_mo["Month"].astype(str))
        created_vals = list(df_mo["Created"].astype(int))
        done_vals    = list(df_mo["Resolved/Done"].astype(int))
        breach_vals  = list(df_mo["Breached SLA"].astype(int))
        max_val      = max(max(created_vals, default=1), 1)

        x0, y0, chart_w, chart_h = 0.5, 1.4, 7.5, 4.2
        n    = len(months)
        step = chart_w / max(n, 1)
        bw   = min(0.16, step * 0.26)

        add_rect(s3, x0, y0, 0.02, chart_h, "CCCCCC")
        add_rect(s3, x0, y0 + chart_h, chart_w, 0.02, "CCCCCC")

        for i, m in enumerate(months):
            bx = x0 + i * step
            for j, (vals, color) in enumerate([(created_vals, C_BLUE),
                                                (done_vals,    C_GREEN),
                                                (breach_vals,  C_RED)]):
                h = chart_h * vals[i] / max_val
                if h < 0.02: continue
                add_rect(s3, bx + j*(bw+0.02), y0 + chart_h - h, bw, h, color)
            add_text(s3, m[-7:], bx, y0+chart_h+0.05, step, 0.28, 7, False, "555555", "center")

        for j, (lbl, col) in enumerate([("Created", C_BLUE), ("Done", C_GREEN), ("Breached", C_RED)]):
            add_rect(s3, 0.5 + j*2.2, 6.3, 0.22, 0.18, col)
            add_text(s3, lbl, 0.76 + j*2.2, 6.28, 1.8, 0.25, 10, False, "333333")

        # Summary table on right
        add_text(s3, "Month Summary", 8.4, 1.3, 4.5, 0.4, 11, True, C_NAVY)
        for ci, h in enumerate(["Month", "Created", "Done", "Breached"]):
            add_rect(s3, 8.4 + ci*1.2, 1.75, 1.15, 0.3, C_TEAL)
            add_text(s3, h, 8.4 + ci*1.2, 1.75, 1.15, 0.3, 8, True, "FFFFFF", "center")
        for ri, row in enumerate(df_mo.tail(8).itertuples()):
            ry  = 2.1 + ri * 0.34
            bg2 = "F0FAFA" if ri % 2 == 0 else "FFFFFF"
            for ci, val in enumerate([row.Month, row.Created,
                                       getattr(row, "Resolved/Done", 0),
                                       getattr(row, "Breached SLA", 0)]):
                add_rect(s3, 8.4 + ci*1.2, ry, 1.15, 0.32, bg2, "DDDDDD")
                add_text(s3, str(val), 8.4 + ci*1.2, ry, 1.15, 0.32, 8, False, "333333", "center")

    # ── Slide 4: Assignee Action Board ──────────────────────
    s4 = prs.slides.add_slide(BLANK)
    slide_bg(s4, "F8FAFC")
    add_rect(s4, 0, 0, 13.33, 1.1, C_RED)
    add_text(s4, "ASSIGNEE ACTION BOARD — PENDING & BREACHED SLA", 0.4, 0.18, 12, 0.7, 20, True, "FFFFFF")
    add_text(s4, f"{pending_n} pending | {breached_n} breached SLA — assign owners and set deadlines",
             0.4, 0.72, 10, 0.35, 11, False, "FFCCCC")

    asgn_df = sheet_assignee_summary(t).head(12)
    hdrs_a  = ["Assignee", "Total", "Done", "Pending", "Breached", "Breach%"]
    col_x   = [0.3, 4.2, 5.5, 6.8, 8.1, 9.4]
    col_w   = [3.8, 1.2, 1.2, 1.2, 1.2, 1.2]

    for ci, (h, x, w) in enumerate(zip(hdrs_a, col_x, col_w)):
        add_rect(s4, x, 1.2, w, 0.32, C_RED)
        add_text(s4, h, x, 1.2, w, 0.32, 9, True, "FFFFFF", "center")

    for ri, (_, row) in enumerate(asgn_df.iterrows()):
        ry     = 1.55 + ri * 0.36
        breach = int(row.get("Breached_TAT", 0))
        bg_row = "FFF5F5" if breach > 0 else ("F8FAFC" if ri % 2 == 0 else "FFFFFF")
        vals   = [row["Assignee"], row["Total_Tickets"], row["Done"],
                  row["Pending"], breach, f"{row.get('Breach %', 0):.1f}%"]
        for ci, (val, x, w) in enumerate(zip(vals, col_x, col_w)):
            add_rect(s4, x, ry, w, 0.33, bg_row, "EEEEEE")
            color = C_RED if ci == 4 and breach > 0 else "333333"
            add_text(s4, str(val)[:35], x, ry, w, 0.33, 9,
                     ci == 4 and breach > 0, color,
                     "left" if ci == 0 else "center")

    # ── Slide 5: Top Pending Tickets ─────────────────────────
    s5 = prs.slides.add_slide(BLANK)
    slide_bg(s5, "F8FAFC")
    add_rect(s5, 0, 0, 13.33, 1.1, C_ORANGE)
    add_text(s5, "TOP PENDING TICKETS — OLDEST FIRST (IMMEDIATE ACTION REQUIRED)",
             0.4, 0.18, 12, 0.7, 18, True, "FFFFFF")

    top_t   = (t[t["Status Group"] == "Pending"]
               .sort_values("TAT (Days)", ascending=False).head(10))
    hdrs_t  = ["Issue Key", "Summary", "Assignee", "Priority", "TAT Days", "Status"]
    col_x2  = [0.3, 1.9, 7.5, 9.3, 10.7, 11.9]
    col_w2  = [1.5, 5.5, 1.7, 1.3, 1.1,  1.3]

    for ci, (h, x, w) in enumerate(zip(hdrs_t, col_x2, col_w2)):
        add_rect(s5, x, 1.2, w, 0.32, C_ORANGE)
        add_text(s5, h, x, 1.2, w, 0.32, 9, True, "FFFFFF", "center")

    for ri, (_, row) in enumerate(top_t.iterrows()):
        ry        = 1.57 + ri * 0.46
        is_breach = str(row.get("TAT Status", "")) == "Breached"
        bg_row    = "FFF0E8" if is_breach else ("F8FAFC" if ri % 2 == 0 else "FFFFFF")
        vals      = [row.get("Issue Key",""), str(row.get("Summary",""))[:65],
                     str(row.get("Assignee",""))[:22], row.get("Priority",""),
                     str(row.get("TAT (Days)","")), row.get("TAT Status","")]
        for ci, (val, x, w) in enumerate(zip(vals, col_x2, col_w2)):
            add_rect(s5, x, ry, w, 0.43, bg_row, "EEEEEE")
            color = C_RED if ci == 5 and is_breach else "333333"
            add_text(s5, str(val), x, ry, w, 0.43, 8,
                     is_breach and ci == 5, color,
                     "left" if ci in (0,1,2) else "center")

    # ── Slide 6: Recommended Actions ────────────────────────
    s6 = prs.slides.add_slide(BLANK)
    slide_bg(s6, "F8FAFC")
    add_rect(s6, 0, 0, 13.33, 1.1, C_GREEN)
    add_text(s6, "RECOMMENDED ACTIONS", 0.4, 0.18, 12, 0.7, 22, True, "FFFFFF")
    add_text(s6, f"Based on {SNAPSHOT_DATE} snapshot — {breached_n} breached | {pending_n} pending",
             0.4, 0.72, 10, 0.35, 11, False, "CCFFCC")

    actions = [
        (C_RED,    f"CRITICAL: Review all {breached_n} SLA-breached tickets — update status or add blocker note in Jira."),
        (C_ORANGE, f"HIGH: {pending_n} pending tickets need assignee action — set target completion dates."),
        (C_GOLD,   f"MEDIUM: {critical_p} Critical-priority tickets open — escalate if blocked."),
        (C_TEAL,   "PROCESS: Tickets with no worklog entries need time-logging — enforce daily log updates."),
        (C_BLUE,   "REVIEW: Monthly trend — flag months where Created > Done (backlog growing)."),
        (C_PURPLE, "GOVERNANCE: Root Cause Analysis sheet identifies repeat failure patterns — fix systemic issues."),
        (C_NAVY,   "REPORTING: Re-run jira_reporting_v3.py after Jira updates to refresh all dashboards."),
    ]
    for i, (color, text) in enumerate(actions):
        y = 1.3 + i * 0.75
        add_rect(s6, 0.3, y, 0.08, 0.45, color)
        add_rect(s6, 0.5, y, 12.5, 0.45, "FFFFFF", "EEEEEE")
        add_text(s6, text, 0.65, y+0.05, 12.2, 0.38, 11, False, "222222")

    prs.save(out_path)
    say(f"      PowerPoint saved: {out_path.name}")


# ── Main ─────────────────────────────────────────────────────
def main():
    say("=" * 60)
    say(" GENUS PULSE — JIRA REPORTING V3 (Enhanced)")
    say(" Dashboard + Monthly + Daily + Merged + PPTX")
    say("=" * 60)

    df         = load_csv()
    author_map = load_authors()
    t          = build_master(df, author_map)

    # Merge with any existing V3 Excel files
    say("[4/7] Checking for existing V3 files to merge …")
    merged_t = merge_existing_v3_files()
    if merged_t is not None and len(merged_t) > 0:
        say(f"      Merging current run ({len(t)}) with historical ({len(merged_t)}) …")
        # Convert merged_t date columns back to datetime
        for col in ["Created Date", "Updated Date", "Resolved Date"]:
            if col in merged_t.columns:
                merged_t[col] = pd.to_datetime(merged_t[col], errors="coerce")
        # Combine: current run takes priority (drop dupes keeping current)
        combined = pd.concat([merged_t, t], ignore_index=True)
        if "Issue Key" in combined.columns:
            combined = combined.drop_duplicates(subset=["Issue Key"], keep="last")
        # Re-cast numeric columns
        for col in ["TAT (Days)", "Worklog Hours", "Worklog Entries", "SLA Days"]:
            if col in combined.columns:
                combined[col] = pd.to_numeric(combined[col], errors="coerce")
        t_final = combined.reset_index(drop=True)
        say(f"      Final merged dataset: {len(t_final)} tickets")
    else:
        t_final = t
        say("      No prior V3 files found — using current run only")

    say("[5/7] Preparing output paths …")
    ts       = datetime.now().strftime("%Y%m%d_%H%M")
    xl_path  = OUTPUT_DIR / f"Jira_V3_Report_{ts}.xlsx"
    ppt_path = OUTPUT_DIR / f"Jira_V3_Report_{ts}.pptx"
    md_path  = OUTPUT_DIR / f"V3_Summary_{ts}.md"

    write_excel(t_final, xl_path)

    # Build monthly df for PPTX
    t2 = t_final.copy()
    t2["_cm"] = pd.to_datetime(t2["Created Date"],  errors="coerce").dt.to_period("M").astype(str)
    t2["_rm"] = pd.to_datetime(t2["Resolved Date"], errors="coerce").dt.to_period("M").astype(str)
    all_months = sorted(set(
        list(t2["_cm"].dropna().unique()) + list(t2["_rm"].dropna().unique())
    ))
    all_months = [m for m in all_months if m not in ("NaT","nan","")]
    mo_rows = []
    for m in all_months:
        cr = t2[t2["_cm"] == m]
        rs = t2[t2["_rm"] == m]
        mo_rows.append({
            "Month":         m,
            "Created":       len(cr),
            "Resolved/Done": len(rs[rs["Status Group"] == "Done"]),
            "Breached SLA":  int((cr["TAT Status"] == "Breached").sum()),
        })
    df_mo = pd.DataFrame(mo_rows) if mo_rows else None

    write_pptx(t_final, df_mo, ppt_path)

    say("[7/7] Writing summary markdown …")
    total   = len(t_final)
    done    = int((t_final["Status Group"] == "Done").sum())
    pending = int((t_final["Status Group"] == "Pending").sum())
    breach  = int((t_final["TAT Status"]   == "Breached").sum())
    within  = int((t_final["TAT Status"]   == "Within SLA").sum())

    lines = [
        "# JIRA V3 Consolidated Report",
        f"**Snapshot:** {SNAPSHOT_DATE}  |  **Generated:** {datetime.now():%d-%b-%Y %H:%M}",
        f"**Total Tickets:** {total}  (merged from all V3 runs)",
        "",
        "## Status Summary",
        "| Group | Count | % |",
        "|-------|-------|---|",
        f"| Done    | {done}    | {done/total*100:.1f}% |" if total else "| Done | 0 | 0% |",
        f"| Pending | {pending} | {pending/total*100:.1f}% |" if total else "| Pending | 0 | 0% |",
        "",
        "## TAT Summary",
        "| TAT Status  | Count |",
        "|-------------|-------|",
        f"| Within SLA  | {within} |",
        f"| Breached    | {breach} |",
        f"| No Date     | {total-within-breach} |",
        "",
        "## SLA by Issue Type",
        "| Issue Type | SLA Days |",
        "|------------|----------|",
    ]
    for k, v in TAT_SLA.items():
        lines.append(f"| {k} | {v} |")
    lines += [
        "",
        "## Output Files",
        f"- `{xl_path.name}` — Excel: Dashboard + Monthly + Daily + 11 analytical sheets",
        f"- `{ppt_path.name}` — PowerPoint: 6-slide action-oriented deck",
        f"- `{md_path.name}` — This summary",
        "",
        "*Generated by jira_reporting_v3.py*",
    ]
    md_path.write_text("\n".join(lines), encoding="utf-8")

    say("")
    say("=" * 60)
    say(" V3 REPORT COMPLETE")
    say(f" Excel  : {xl_path}")
    say(f" PPTX   : {ppt_path}")
    say(f" Summary: {md_path}")
    say("=" * 60)
    return 0

if __name__ == "__main__":
    code = main()
    sys.exit(code)
