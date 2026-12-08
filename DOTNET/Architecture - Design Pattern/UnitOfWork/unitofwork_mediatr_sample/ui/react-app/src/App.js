import React, { useEffect, useState } from 'react';
import axios from 'axios';

function App() {
  const [logs, setLogs] = useState([]);
  const [form, setForm] = useState({ tableName: '', action: '', userId: '', details: '' });

  useEffect(() => {
    fetchLogs();
  }, []);

  const fetchLogs = async () => {
    try {
      const res = await axios.get('/api/audit');
      setLogs(res.data);
    } catch (err) {
      console.error(err);
      alert('Failed to fetch logs. Ensure API is running.');
    }
  };

  const createLog = async (e) => {
    e.preventDefault();
    try {
      await axios.post('/api/audit', {
        tableName: form.tableName,
        action: form.action,
        userId: form.userId,
        details: form.details
      });
      setForm({ tableName: '', action: '', userId: '', details: '' });
      fetchLogs();
    } catch (err) {
      console.error(err);
      alert('Create failed');
    }
  };

  return (
    <div style={{ padding: 20 }}>
      <h1>Audit Logs</h1>
      <form onSubmit={createLog} style={{ marginBottom: 20 }}>
        <input placeholder="Table" value={form.tableName} onChange={e=>setForm({...form, tableName:e.target.value})} />{' '}
        <input placeholder="Action" value={form.action} onChange={e=>setForm({...form, action:e.target.value})} />{' '}
        <input placeholder="UserId" value={form.userId} onChange={e=>setForm({...form, userId:e.target.value})} />{' '}
        <input placeholder="Details" value={form.details} onChange={e=>setForm({...form, details:e.target.value})} />{' '}
        <button type="submit">Create</button>
      </form>
      <table border="1" cellPadding="8">
        <thead><tr><th>Timestamp</th><th>Table</th><th>Action</th><th>User</th><th>Details</th></tr></thead>
        <tbody>
          {logs.map(l => (
            <tr key={l.id}>
              <td>{new Date(l.timestamp).toLocaleString()}</td>
              <td>{l.tableName}</td>
              <td>{l.action}</td>
              <td>{l.userId}</td>
              <td>{l.details}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export default App;
