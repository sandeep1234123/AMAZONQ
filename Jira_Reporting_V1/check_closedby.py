import pandas as pd, sys
sys.stdout.reconfigure(encoding='utf-8', errors='replace')
df = pd.read_csv('input/Jira Input.csv', dtype=str, keep_default_na=False, encoding='utf-8-sig')

done_statuses = {"done","closed","not required","released","qa done","rejected"}
done_df = df[df['Status'].str.lower().str.strip().isin(done_statuses)].copy()
print(f'Total rows: {len(df)}, Done rows: {len(done_df)}')

closed_by = done_df['Custom field (Closed By)'].str.strip()
print(f'\nClosed By filled: {(closed_by != "").sum()} / {len(done_df)}')
print(f'Closed By empty:  {(closed_by == "").sum()} / {len(done_df)}')

print('\nTop Closed By values:')
print(closed_by[closed_by != ''].value_counts().head(15).to_string())

print('\nTop Assignee values (done tickets):')
print(done_df['Assignee'].str.strip().value_counts().head(15).to_string())

# Check Status Category Changed column for who changed it
sc_col = 'Status category changed'
if sc_col in df.columns:
    print(f'\nStatus category changed sample (done):')
    print(done_df[sc_col].head(5).tolist())
