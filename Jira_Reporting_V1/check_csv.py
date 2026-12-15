import sys, pandas as pd
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig', nrows=2)
print('COLS:', list(df.columns))
print('TYPES:', df.iloc[0][['Issue Type','Status','Assignee','Priority']].to_dict())
