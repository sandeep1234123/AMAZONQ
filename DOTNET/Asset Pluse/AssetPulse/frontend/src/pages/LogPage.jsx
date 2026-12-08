export default function LogPage({ type, title }) {
  return (
    <div style={{ padding: '2rem', color: '#f1f5f9' }}>
      <h2 style={{ fontSize: 22, fontWeight: 700, marginBottom: '1rem' }}>{title}</h2>
      <p style={{ color: '#94a3b8' }}>Log type: {type}</p>
    </div>
  )
}
