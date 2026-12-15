import pandas as pd, sys
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')
log_cols = [c for c in df.columns if 'log' in c.lower()]
print('Log cols:', log_cols)
print()
# Show non-empty log work values
for c in log_cols[:3]:
    non_empty = df[df[c] != ''][c].head(3)
    print(f'\n--- {c} ---')
    for v in non_empty:
        print(repr(v))

# Also check comment cols for user info
comment_cols = [c for c in df.columns if 'comment' in c.lower()]
print('\nComment cols count:', len(comment_cols))
for c in comment_cols[:2]:
    non_empty = df[df[c] != ''][c].head(2)
    print(f'\n--- {c} ---')
    for v in non_empty:
        print(repr(v[:200]))
