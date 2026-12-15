import sys, pandas as pd, re
from collections import defaultdict
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

log_cols = [c for c in df.columns if c.startswith('Log Work')]

# Strategy: for each ticket, collect all user_ids that logged work
# Then map user_id -> name using the ticket's assignee as a hint
# If a ticket has only ONE logger, that logger = assignee
# Build a frequency map: user_id -> {name: count}

uid_name_votes = defaultdict(lambda: defaultdict(int))

for idx, row in df.iterrows():
    assignee = str(row.get('Assignee','')).strip()
    if not assignee: continue
    
    loggers = set()
    for c in log_cols:
        v = str(row.get(c,'')).strip()
        if not v: continue
        parts = v.split(';')
        if len(parts) >= 3:
            uid = parts[2].strip()
            if uid: loggers.add(uid)
    
    if len(loggers) == 1:
        uid = list(loggers)[0]
        uid_name_votes[uid][assignee] += 10  # strong signal: sole logger = assignee
    elif len(loggers) > 1:
        for uid in loggers:
            uid_name_votes[uid][assignee] += 1  # weak signal

# Resolve: pick highest vote name per uid
uid_to_name = {}
for uid, votes in uid_name_votes.items():
    best = max(votes, key=votes.get)
    uid_to_name[uid] = best

print('UID -> Name mapping:')
for uid, name in sorted(uid_to_name.items(), key=lambda x: x[1]):
    votes = uid_name_votes[uid]
    print(f'  {uid[:36]} -> {name:30s} (votes: {dict(votes)})')

# Now parse all log entries with resolved names
entries = []
for idx, row in df.iterrows():
    issue_key  = row.get('Issue key','')
    issue_type = row.get('Issue Type','')
    status     = row.get('Status','')
    assignee   = str(row.get('Assignee','')).strip() or '(Unassigned)'
    for c in log_cols:
        v = str(row.get(c,'')).strip()
        if not v: continue
        parts = v.split(';')
        if len(parts) >= 3:
            date_s  = parts[1].strip()
            user_id = parts[2].strip()
            secs    = parts[3].strip() if len(parts) > 3 else '0'
            try: secs_int = int(secs)
            except: secs_int = 0
            name = uid_to_name.get(user_id, f'User_{user_id[:8]}')
            entries.append({
                'issue_key': issue_key, 'issue_type': issue_type,
                'status': status, 'assignee': assignee,
                'log_date': date_s, 'user_id': user_id,
                'logger_name': name,
                'seconds': secs_int, 'hours': round(secs_int/3600, 2),
            })

el = pd.DataFrame(entries)
print(f'\nTotal entries: {len(el)}')
print('\nHours by logger_name:')
print(el.groupby('logger_name')['hours'].sum().sort_values(ascending=False).to_string())
print('\nEntry count by logger_name:')
print(el.groupby('logger_name').size().sort_values(ascending=False).to_string())
