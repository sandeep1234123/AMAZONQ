import pandas as pd, sys, re
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

# Log Work format: "description;date;user_id;seconds"
log_cols = [c for c in df.columns if c.startswith('Log Work')]
print(f'Log Work columns: {len(log_cols)}')

# Parse all log entries to get unique user IDs
user_ids = set()
for c in log_cols:
    for v in df[c]:
        if v.strip():
            parts = v.split(';')
            if len(parts) >= 3:
                uid = parts[2].strip()
                if uid:
                    user_ids.add(uid)

print(f'Unique user IDs in logs: {len(user_ids)}')
print('Sample IDs:', list(user_ids)[:5])

# Check Assignee Id and Reporter Id columns
print('\nAssignee Id sample:')
print(df['Assignee Id'].dropna().head(5).tolist() if 'Assignee Id' in df.columns else 'NOT FOUND')
print('\nReporter Id sample:')
print(df['Reporter Id'].dropna().head(5).tolist() if 'Reporter Id' in df.columns else 'NOT FOUND')

# Build user_id -> name map from Assignee/Reporter
id_to_name = {}
if 'Assignee Id' in df.columns and 'Assignee' in df.columns:
    for _, row in df.iterrows():
        uid = str(row.get('Assignee Id','')).strip()
        name = str(row.get('Assignee','')).strip()
        if uid and name and uid != 'nan' and name != 'nan':
            id_to_name[uid] = name
if 'Reporter Id' in df.columns and 'Reporter' in df.columns:
    for _, row in df.iterrows():
        uid = str(row.get('Reporter Id','')).strip()
        name = str(row.get('Reporter','')).strip()
        if uid and name and uid != 'nan' and name != 'nan':
            id_to_name[uid] = name

print(f'\nID->Name map size: {len(id_to_name)}')
# Check how many log user IDs can be resolved
resolved = sum(1 for uid in user_ids if uid in id_to_name)
print(f'Log user IDs resolved: {resolved}/{len(user_ids)}')
print('\nUnresolved IDs:', [uid for uid in list(user_ids)[:10] if uid not in id_to_name])

# Show sample mapping
print('\nSample resolved:')
for uid in list(user_ids)[:5]:
    print(f'  {uid} -> {id_to_name.get(uid, "UNKNOWN")}')
