import { useEffect, useState } from 'react';
import { api } from '../api/client';

export default function MyBookingsPage() {
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [cancellingId, setCancellingId] = useState(null);

  async function loadBookings() {
    setLoading(true);
    setError('');
    try {
      const data = await api.getMyBookings();
      setBookings(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadBookings();
  }, []);

  async function handleCancel(bookingId) {
    setError('');
    setMessage('');
    setCancellingId(bookingId);
    try {
      await api.cancelBooking(bookingId);
      setMessage('Booking cancelled. The seat is now available.');
      await loadBookings();
    } catch (err) {
      setError(err.message);
    } finally {
      setCancellingId(null);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>My Bookings</h1>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p>Loading your bookings...</p>
      ) : bookings.length === 0 ? (
        <div className="card">
          <p className="muted">You have not booked any events yet.</p>
        </div>
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Event</th>
                <th>Event Date</th>
                <th>Venue</th>
                <th>Event Status</th>
                <th>Booking Status</th>
                <th>Booked On</th>
                <th>Cancelled On</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.id}>
                  <td>{b.eventTitle}</td>
                  <td>{new Date(b.eventDate).toLocaleString()}</td>
                  <td>{b.venue}</td>
                  <td>
                    <span className={`badge badge-${b.eventStatus.toLowerCase()}`}>{b.eventStatus}</span>
                  </td>
                  <td>
                    <span className={`badge badge-${b.status.toLowerCase()}`}>{b.status}</span>
                  </td>
                  <td>{new Date(b.createdAt).toLocaleString()}</td>
                  <td>{b.cancelledAt ? new Date(b.cancelledAt).toLocaleString() : '—'}</td>
                  <td>
                    {b.status === 'Active' ? (
                      <button
                        type="button"
                        className="btn btn-danger btn-small"
                        disabled={cancellingId === b.id}
                        onClick={() => handleCancel(b.id)}
                      >
                        {cancellingId === b.id ? 'Cancelling...' : 'Cancel'}
                      </button>
                    ) : (
                      <span className="muted">—</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
