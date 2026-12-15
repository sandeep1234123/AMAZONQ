import sys, pandas as pd, re
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

log_cols = [c for c in df.columns if c.startswith('Log Work')]
print(f'Log Work columns ({len(log_cols)}): {log_cols}')

# Parse ALL log entries
entries = []
for idx, row in df.iterrows():
    issue_key  = row.get('Issue key','')
    issue_type = row.get('Issue Type','')
    status     = row.get('Status','')
    assignee   = row.get('Assignee','')
    for c in log_cols:
        v = str(row.get(c,'')).strip()
        if not v: continue
        parts = v.split(';')
        # format: "description;date;user_id;seconds"
        if len(parts) >= 3:
            desc    = parts[0].strip()
            date_s  = parts[1].strip() if len(parts) > 1 else ''
            user_id = parts[2].strip() if len(parts) > 2 else ''
            secs    = parts[3].strip() if len(parts) > 3 else '0'
            try: secs_int = int(secs)
            except: secs_int = 0
            entries.append({
                'issue_key': issue_key,
                'issue_type': issue_type,
                'status': status,
                'assignee': assignee,
                'log_date': date_s,
                'user_id': user_id,
                'seconds': secs_int,
                'hours': round(secs_int/3600, 2),
                'desc': desc
            })

print(f'\nTotal log entries: {len(entries)}')
el = pd.DataFrame(entries)
print(f'Unique user_ids in logs: {el["user_id"].nunique()}')
print('\nAll unique user_ids:')
for uid in sorted(el['user_id'].unique()):
    print(f'  {uid}')

print('\nSample entries:')
print(el.head(10).to_string())

print('\nLog hours by user_id:')
print(el.groupby('user_id')['hours'].sum().sort_values(ascending=False).to_string())

print('\nLog entry count by user_id:')
print(el.groupby('user_id').size().sort_values(ascending=False).to_string())

# Check Watchers columns for name mapping
watcher_cols = [c for c in df.columns if 'watchers' in c.lower() and 'id' not in c.lower()]
watcher_id_cols = [c for c in df.columns if 'watchers id' in c.lower()]
print(f'\nWatcher name cols: {watcher_cols}')
print(f'Watcher ID cols: {watcher_id_cols}')
# Sample watcher name vs id
for nc, ic in zip(watcher_cols[:3], watcher_id_cols[:3]):
    pairs = df[(df[nc]!='') & (df[ic]!='')][[nc,ic]].head(5)
    print(f'\n{nc} vs {ic}:')
    print(pairs.to_string())
