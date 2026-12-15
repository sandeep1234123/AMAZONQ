import pandas as pd, sys, re
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

# Get all log work user IDs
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

print('Log user IDs:', sorted(log_user_ids))

# Find ALL Id columns
id_cols = [c for c in df.columns if c.lower().endswith(' id') or c.lower().endswith('id)') or 'id' in c.lower()]
print(f'\nAll ID-like columns ({len(id_cols)}):')
for c in id_cols:
    non_empty = df[df[c] != ''][c].head(2).tolist()
    if non_empty:
        print(f'  {c}: {non_empty}')

# Check Watchers Id columns
watcher_id_cols = [c for c in df.columns if 'watchers id' in c.lower()]
print(f'\nWatcher ID cols: {watcher_id_cols}')
for c in watcher_id_cols[:3]:
    non_empty = df[df[c] != ''][c].head(3).tolist()
    print(f'  {c}: {non_empty}')
