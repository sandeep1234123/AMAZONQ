import openpyxl, sys
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
wb = openpyxl.load_workbook(r'outputs\JIRA_Status_Dynamic_Pivot_v3_Updated.xlsx', read_only=True, data_only=True)
for sn in wb.sheetnames:
    ws = wb[sn]
    rows = []
    for i, row in enumerate(ws.iter_rows(min_row=1, max_row=5, values_only=True)):
        rows.append(row)
        if i >= 4: break
    print(f'\n=== {sn} (max_row={ws.max_row}, max_col={ws.max_column}) ===', flush=True)
    for r in rows:
        safe = tuple(str(v).encode('ascii','replace').decode() if isinstance(v,str) else v for v in (r or ()))
        print(safe, flush=True)
wb.close()
