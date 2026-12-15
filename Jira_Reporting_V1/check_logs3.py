import pandas as pd, sys, re
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

# Log Work user IDs are short UUIDs, Assignee IDs have "712020:" prefix
# Check if stripping prefix helps
log_cols = [c for c in df.columns if c.startswith('Log Work')]
log_user_ids = set()
for c in log_cols:
    for v in df[c]:
        if v.strip():
            parts = v.split(';')
            if len(parts) >= 3:
                uid = parts[2].strip()
                if uid:
                    log_user_ids.add(uid)

# Build map stripping "712020:" prefix
id_to_name = {}
for id_col, name_col in [('Assignee Id','Assignee'),('Reporter Id','Reporter'),('Creator Id','Creator')]:
    if id_col in df.columns and name_col in df.columns:
        for _, row in df.iterrows():
            uid = str(row.get(id_col,'')).strip()
            name = str(row.get(name_col,'')).strip()
            if uid and name and uid not in ('nan',''):
                # store both with and without prefix
                id_to_name[uid] = name
                stripped = re.sub(r'^712020:', '', uid)
                id_to_name[stripped] = name

print(f'ID map size: {len(id_to_name)}')
resolved = {uid: id_to_name[uid] for uid in log_user_ids if uid in id_to_name}
print(f'Resolved: {len(resolved)}/{len(log_user_ids)}')
print('Resolved map:', resolved)
print('\nStill unresolved:', [uid for uid in log_user_ids if uid not in id_to_name])

# Check Closed By Id
closed_id_col = 'Custom field (Closed By)Id'
closed_col = 'Custom field (Closed By)'
if closed_id_col in df.columns:
    sample = df[df[closed_id_col] != ''][[closed_id_col, closed_col]].head(5)
    print('\nClosed By Id sample:')
    print(sample.to_string())
