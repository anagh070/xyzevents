import { useEffect, useState } from 'react';
import { api } from '../api/client';
import { useAuth } from '../context/AuthContext';

export default function DashboardPage() {
  const { user } = useAuth();
  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    async function load() {
      setLoading(true);
      setError('');
      try {
        const data = await api.getReportSummary();
        setSummary(data);
      } catch (err) {
        setError(err.message);
      } finally {
        setLoading(false);
      }
    }
    load();
  }, []);

  return (
    <div>
      <div className="page-header">
        <h1>Reports &amp; Dashboard</h1>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {loading ? (
        <p>Loading dashboard...</p>
      ) : summary ? (
        <>
          <div className="stats-grid">
            <div className="stat-box">
              <div className="stat-label">
                {user?.role === 'SuperAdmin' ? 'Total Users' : 'Unique Participants'}
              </div>
              <div className="stat-value">{summary.totalUsers}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Total Events</div>
              <div className="stat-value">{summary.totalEvents}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Published Events</div>
              <div className="stat-value">{summary.publishedEvents}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Total Active Bookings</div>
              <div className="stat-value">{summary.totalActiveBookings}</div>
            </div>
          </div>

          <div className="card table-wrap">
            <h2>Per-Event Capacity Report</h2>
            {summary.events.length === 0 ? (
              <p className="muted">No events to report yet.</p>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Event Title</th>
                    <th>Status</th>
                    <th>Date</th>
                    <th>Seats Booked</th>
                    <th>Capacity</th>
                    <th>Seats Left</th>
                  </tr>
                </thead>
                <tbody>
                  {summary.events.map((ev) => (
                    <tr key={ev.eventId}>
                      <td>{ev.title}</td>
                      <td>
                        <span className={`badge badge-${ev.status.toLowerCase()}`}>{ev.status}</span>
                      </td>
                      <td>{new Date(ev.date).toLocaleString()}</td>
                      <td>{ev.seatsBooked}</td>
                      <td>{ev.capacity}</td>
                      <td>{ev.seatsLeft}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      ) : null}
    </div>
  );
}
