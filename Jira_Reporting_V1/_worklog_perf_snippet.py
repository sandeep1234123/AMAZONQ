
# ═══════════════════════════════════════════════════════════════════════════════
# WORKLOG PERFORMANCE — helpers
# ═══════════════════════════════════════════════════════════════════════════════

def _build_uid_name_map(jira_df):
    """
    Map Log Work user_ids to display names using a voting strategy:
    - Tickets with a single logger → that logger = assignee (strong signal, weight 10)
    - Tickets with multiple loggers → each logger gets 1 vote for the assignee
    Returns dict {user_id: name}
    """
    from collections import defaultdict
    votes = defaultdict(lambda: defaultdict(int))
    log_cols = [c for c in jira_df.columns if c.startswith("Log Work")]

    for _, row in jira_df.iterrows():
        assignee = str(row.get("Assignee", "")).strip()
        if not assignee or assignee == "nan":
            continue
        loggers = set()
        for c in log_cols:
            v = str(row.get(c, "")).strip()
            if not v:
                continue
            parts = v.split(";")
            if len(parts) >= 3:
                uid = parts[2].strip()
                if uid:
                    loggers.add(uid)
        weight = 10 if len(loggers) == 1 else 1
        for uid in loggers:
            votes[uid][assignee] += weight

    return {uid: max(name_votes, key=name_votes.get)
            for uid, name_votes in votes.items()}


def _parse_log_entries(jira_df, uid_map):
    """
    Parse all Log Work columns into a flat DataFrame of log entries.
    Columns: issue_key, issue_type, status, status_group, assignee,
             log_date, logger_name, hours, seconds
    """
    log_cols = [c for c in jira_df.columns if c.startswith("Log Work")]
    done_statuses_set = DONE_STATUSES  # reuse global

    entries = []
    for _, row in jira_df.iterrows():
        issue_key  = str(row.get("Issue key", "")).strip()
        issue_type = str(row.get("Issue Type", "")).strip()
        status     = str(row.get("Status", "")).strip()
        assignee   = str(row.get("Assignee", "")).strip() or "(Unassigned)"
        sg = "Done" if norm(status) in done_statuses_set else "Pending"

        for c in log_cols:
            v = str(row.get(c, "")).strip()
            if not v:
                continue
            parts = v.split(";")
            if len(parts) < 3:
                continue
            date_s  = parts[1].strip()
            uid     = parts[2].strip()
            secs    = int(parts[3].strip()) if len(parts) > 3 and parts[3].strip().isdigit() else 0
            if not uid:
                continue
            name = uid_map.get(uid, f"User_{uid[:8]}")
            log_dt = to_date(date_s)
            entries.append({
                "issue_key":   issue_key,
                "issue_type":  issue_type,
                "status":      status,
                "status_group": sg,
                "assignee":    assignee,
                "log_date":    log_dt,
                "log_month":   log_dt.strftime("%Y-%m") if log_dt else "Unknown",
                "logger_name": name,
                "hours":       round(secs / 3600, 2),
                "entries":     1,
            })
    return pd.DataFrame(entries) if entries else pd.DataFrame()


# ═══════════════════════════════════════════════════════════════════════════════
# WORKLOG PERFORMANCE SHEET
# ═══════════════════════════════════════════════════════════════════════════════

def add_worklog_performance(wb, t, jira_df, asof):
    """
    Adds 'Worklog Performance' sheet to wb.
    Shows per-employee: log hours, log entries, tickets done, tickets pending,
    monthly trend, and charts.
    """
    uid_map = _build_uid_name_map(jira_df)
    logs    = _parse_log_entries(jira_df, uid_map)

    if logs.empty:
        ws = wb.create_sheet("Worklog Performance")
        ws["A1"] = "No worklog data found in CSV."
        return

    ws = wb.create_sheet("Worklog Performance")
    ws.sheet_view.showGridLines = False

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

    # ── Section 1: Per-employee summary ──────────────────────────────────────
    ws.row_dimensions[3].height = 8
    _sec(ws, 4, "  Employee Performance Summary  (Worklogs + Ticket Status)", span=16, fill=NAVY)

    summary_cols = [
        "Employee", "Log Entries", "Total Hours",
        "Avg Hours/Entry", "Tickets Worked On",
        "Done Tickets", "Pending Tickets",
        "Done Hours", "Pending Hours",
        "% Hours on Done", "Avg TAT Done (d)",
        "Avg TAT Pending (d)", "Critical Pending",
        "Last Log Date", "Performance"
    ]
    hdr_row(ws, summary_cols, fill=NAVY, height=26)

    # Build per-employee stats
    emp_rows = []
    for emp, grp in logs.groupby("logger_name"):
        done_grp    = grp[grp["status_group"] == "Done"]
        pend_grp    = grp[grp["status_group"] == "Pending"]
        tickets_worked = grp["issue_key"].nunique()
        done_tickets   = done_grp["issue_key"].nunique()
        pend_tickets   = pend_grp["issue_key"].nunique()
        total_h        = round(grp["hours"].sum(), 2)
        done_h         = round(done_grp["hours"].sum(), 2)
        pend_h         = round(pend_grp["hours"].sum(), 2)
        avg_h_entry    = round(total_h / len(grp), 2) if len(grp) else 0
        pct_done_h     = round(done_h / total_h * 100, 1) if total_h else 0
        last_log       = grp["log_date"].dropna().max()

        # TAT from master table for tickets this employee worked on
        worked_keys = set(grp["issue_key"].unique())
        t_worked    = t[t["Issue Key"].isin(worked_keys)]
        t_done_w    = t_worked[t_worked["Status Group"] == "Done"]
        t_pend_w    = t_worked[t_worked["Status Group"] != "Done"]
        t_crit_w    = t_pend_w[t_pend_w["TAT Critical"] == "CRITICAL"]
        avg_tat_done = t_done_w["TAT (days)"].dropna().mean()
        avg_tat_pend = t_pend_w["TAT (days)"].dropna().mean()

        perf = ("⚠ Has Critical" if len(t_crit_w) > 0
                else ("✓ All Done" if pend_tickets == 0 else "● Active"))

        emp_rows.append([
            emp, len(grp), total_h, avg_h_entry, tickets_worked,
            done_tickets, pend_tickets, done_h, pend_h, pct_done_h / 100,
            round(avg_tat_done, 1) if not pd.isna(avg_tat_done) else "",
            round(avg_tat_pend, 1) if not pd.isna(avg_tat_pend) else "",
            len(t_crit_w), last_log, perf
        ])

    emp_rows.sort(key=lambda x: (-x[2], -x[5]))  # sort by total hours desc, done desc

    data_start = 6
    for ri, row in enumerate(emp_rows, data_start):
        ws.append(row)
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else "FFFFFF"
        for ci in range(1, len(summary_cols) + 1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = _thin()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.cell(ri, 10).number_format = "0.0%"
        if isinstance(ws.cell(ri, 14).value, date):
            ws.cell(ri, 14).number_format = "dd-mmm-yyyy"
        # Performance colour
        pc = ws.cell(ri, 15)
        if "Critical" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            pc.fill = PatternFill("solid", fgColor="FCE4D6")
        elif "All Done" in str(pc.value):
            pc.font = Font(name="Aptos", size=9, color="006100", bold=True)
            pc.fill = PatternFill("solid", fgColor="E2F0D9")
        # Critical count colour
        cc = ws.cell(ri, 13)
        if isinstance(cc.value, int) and cc.value > 0:
            cc.font = Font(name="Aptos", size=9, color="9C0006", bold=True)
            cc.fill = PatternFill("solid", fgColor="FCE4D6")
        ws.row_dimensions[ri].height = 18

    data_end = data_start + len(emp_rows) - 1

    # Totals row
    tr = data_end + 1
    ws.cell(tr, 1, "TOTAL").font = Font(name="Aptos", bold=True, size=9, color="FFFFFF")
    ws.cell(tr, 1).fill = PatternFill("solid", fgColor=NAVY)
    ws.cell(tr, 1).border = _thin()
    for ci, col_idx_v in [(2, 1), (3, 2), (5, 4), (6, 5), (7, 6), (8, 7), (9, 8)]:
        v = sum(r[col_idx_v] for r in emp_rows if isinstance(r[col_idx_v], (int, float)))
        c = ws.cell(tr, ci, round(v, 2))
        c.font = Font(name="Aptos", bold=True, size=9, color="FFFFFF")
        c.fill = PatternFill("solid", fgColor=NAVY)
        c.alignment = Alignment(horizontal="center")
        c.border = _thin()
    ws.row_dimensions[tr].height = 20

    # Heatmap: Total Hours (col C)
    if data_end >= data_start:
        ws.conditional_formatting.add(
            f"C{data_start}:C{data_end}",
            ColorScaleRule(start_type="min", start_color="EFF6FF",
                           end_type="max", end_color="1D4ED8")
        )
        # Done tickets heatmap (col F)
        ws.conditional_formatting.add(
            f"F{data_start}:F{data_end}",
            ColorScaleRule(start_type="min", start_color="F0FDF4",
                           end_type="max", end_color="15803D")
        )
        # Critical heatmap (col M)
        ws.conditional_formatting.add(
            f"M{data_start}:M{data_end}",
            ColorScaleRule(start_type="min", start_color="F0FDF4",
                           end_type="max", end_color="DC2626")
        )

    # ── Chart 1: Hours Logged per Employee (bar) ──────────────────────────────
    # Write chart data to a hidden helper sheet
    ch_ws = wb.create_sheet("_WL_ChartData")
    ch_ws.sheet_state = "hidden"
    ch_ws.append(["Employee", "Total Hours", "Done Hours", "Pending Hours",
                  "Done Tickets", "Pending Tickets", "Critical"])
    for row in emp_rows:
        ch_ws.append([row[0], row[2], row[7], row[8], row[5], row[6], row[12]])

    n = len(emp_rows)

    # Hours bar chart
    ch1 = BarChart()
    ch1.type = "bar"; ch1.grouping = "clustered"
    ch1.title = "Hours Logged: Done vs Pending per Employee"
    ch1.y_axis.title = "Employee"; ch1.x_axis.title = "Hours"
    ch1.height = max(8, min(14, n * 0.55)); ch1.width = 18; ch1.style = 10
    ch1.add_data(Reference(ch_ws, min_col=3, max_col=4, min_row=1, max_row=n + 1),
                 titles_from_data=True)
    ch1.set_categories(Reference(ch_ws, min_col=1, min_row=2, max_row=n + 1))
    ws.add_chart(ch1, f"A{tr + 3}")

    # Tickets done vs pending bar chart
    ch2 = BarChart()
    ch2.type = "bar"; ch2.grouping = "clustered"
    ch2.title = "Tickets: Done vs Pending per Employee"
    ch2.y_axis.title = "Employee"; ch2.x_axis.title = "Tickets"
    ch2.height = max(8, min(14, n * 0.55)); ch2.width = 18; ch2.style = 10
    ch2.add_data(Reference(ch_ws, min_col=5, max_col=6, min_row=1, max_row=n + 1),
                 titles_from_data=True)
    ch2.set_categories(Reference(ch_ws, min_col=1, min_row=2, max_row=n + 1))
    ws.add_chart(ch2, f"J{tr + 3}")

    # ── Section 2: Monthly worklog trend per employee ─────────────────────────
    mo_start = tr + 3 + max(8, min(14, n * 0.55)) // 1 + 22
    mo_start = int(mo_start)

    _sec(ws, mo_start, "  Monthly Worklog Trend — Hours Logged per Employee per Month",
         span=16, fill=TEAL)

    months = sorted(logs["log_month"].unique())
    mo_cols = ["Employee"] + months + ["Total Hours", "Total Entries"]
    hdr_row(ws, mo_cols, fill=TEAL, height=22)

    mo_pivot = logs.groupby(["logger_name", "log_month"])["hours"].sum().unstack(fill_value=0)
    mo_entries = logs.groupby(["logger_name", "log_month"]).size().unstack(fill_value=0)
    for m in months:
        if m not in mo_pivot.columns: mo_pivot[m] = 0
    mo_pivot["Total Hours"]   = mo_pivot[months].sum(axis=1)
    mo_pivot["Total Entries"] = mo_entries[months].sum(axis=1) if months else 0
    mo_pivot = mo_pivot.sort_values("Total Hours", ascending=False)

    mo_data_start = mo_start + 2
    for ri, (emp, row) in enumerate(mo_pivot.iterrows(), mo_data_start):
        ws.append([emp] + [round(row.get(m, 0), 1) for m in months]
                  + [round(row["Total Hours"], 1), int(row.get("Total Entries", 0))])
        alt = ri % 2 == 0
        bg = "F8FAFC" if alt else "FFFFFF"
        for ci in range(1, len(mo_cols) + 1):
            c = ws.cell(ri, ci)
            c.font = Font(name="Aptos", size=9)
            c.fill = PatternFill("solid", fgColor=bg)
            c.border = _thin()
            c.alignment = Alignment(vertical="center",
                                    horizontal="left" if ci == 1 else "center",
                                    indent=1 if ci == 1 else 0)
        ws.row_dimensions[ri].height = 18

    mo_data_end = mo_data_start + len(mo_pivot) - 1

    # Monthly hours heatmap across month columns
    if mo_data_end >= mo_data_start and len(months) > 0:
        mo_col_start = get_column_letter(2)
        mo_col_end   = get_column_letter(1 + len(months))
        ws.conditional_formatting.add(
            f"{mo_col_start}{mo_data_start}:{mo_col_end}{mo_data_end}",
            ColorScaleRule(start_type="min", start_color="F0F9FF",
                           mid_type="percentile", mid_value=50, mid_color="93C5FD",
                           end_type="max", end_color="1D4ED8")
        )

    # Monthly stacked bar chart
    if mo_data_end >= mo_data_start and len(months) > 0:
        # Write monthly totals to hidden sheet
        mo_ch_ws = wb.create_sheet("_WL_MoData")
        mo_ch_ws.sheet_state = "hidden"
        mo_ch_ws.append(["Month"] + list(mo_pivot.index))
        for m in months:
            mo_ch_ws.append([m] + [round(mo_pivot.loc[emp, m], 1)
                                    for emp in mo_pivot.index])

        ch3 = BarChart()
        ch3.type = "col"; ch3.grouping = "stacked"
        ch3.title = "Monthly Hours Logged per Employee (Stacked)"
        ch3.y_axis.title = "Hours"; ch3.x_axis.title = "Month"
        ch3.height = 12; ch3.width = 22; ch3.style = 10
        ch3.add_data(
            Reference(mo_ch_ws, min_col=2, max_col=len(mo_pivot) + 1,
                      min_row=1, max_row=len(months) + 1),
            titles_from_data=True
        )
        ch3.set_categories(
            Reference(mo_ch_ws, min_col=1, min_row=2, max_row=len(months) + 1)
        )
        ws.add_chart(ch3, f"A{mo_data_end + 3}")

    # ── Column widths ─────────────────────────────────────────────────────────
    ws.column_dimensions["A"].width = 26
    for i in range(2, len(summary_cols) + 1):
        ws.column_dimensions[get_column_letter(i)].width = 14
    ws.column_dimensions[get_column_letter(14)].width = 16  # Last Log Date

    ws.freeze_panes = "A5"
    ws.auto_filter.ref = f"A5:O{data_end}"


def _sec(ws, row, text, span=10, fill=NAVY):
    ws.cell(row, 1, text)
    ws.cell(row, 1).font = Font(name="Aptos Display", size=11, bold=True, color="FFFFFF")
    ws.cell(row, 1).fill = PatternFill("solid", fgColor=fill)
    ws.cell(row, 1).alignment = Alignment(horizontal="left", vertical="center", indent=1)
    ws.row_dimensions[row].height = 22
    if span > 1:
        ws.merge_cells(start_row=row, start_column=1, end_row=row, end_column=span)


def _thin():
    s = Side(style="thin", color="D1D5DB")
    return Border(left=s, right=s, top=s, bottom=s)
