import sys, openpyxl
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
wb = openpyxl.load_workbook(r'Output_V2\Jira_V2_Tracker.xlsx', read_only=True, data_only=True)
ws = wb['Assignee TAT Summary']
print('Columns:', [ws.cell(1, i).value for i in range(1, ws.max_column+1)])
print(f'\nRows: {ws.max_row}')
print('\nTop 10 rows:')
for row in ws.iter_rows(min_row=2, max_row=11, values_only=True):
    print(row)
print('\nNote row:')
for row in ws.iter_rows(min_row=ws.max_row, max_row=ws.max_row, values_only=True):
    print(str(row[0])[:120] if row[0] else row)
wb.close()
