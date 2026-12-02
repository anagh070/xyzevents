import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api } from '../api/client';

export default function EventBookingsPage() {
  const { id } = useParams();
  const [event, setEvent] = useState(null);
  const [participants, setParticipants] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  async function loadData() {
    setLoading(true);
    setError('');
    try {
      const [ev, rows] = await Promise.all([
        api.getEventById(id),
        api.getEventBookings(id)
      ]);
      setEvent(ev);
      setParticipants(rows);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  async function handleCancelBooking(bookingId) {
    setError('');
    setMessage('');
    try {
      await api.cancelBooking(bookingId);
      setMessage('Participant booking cancelled.');
      await loadData();
    } catch (err) {
      setError(err.message);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>Event Participants</h1>
        <Link to="/organiser" className="btn btn-small">
          Back to Manage Events
        </Link>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p>Loading participants...</p>
      ) : (
        <>
          {event && (
            <div className="card">
              <h2>{event.title}</h2>
              <p className="event-meta">
                <strong>Date:</strong> {new Date(event.date).toLocaleString()} | <strong>Venue:</strong> {event.venue} |{' '}
                <strong>Seats:</strong> {event.seatsBooked} / {event.capacity} ({event.seatsLeft} left)
              </p>
            </div>
          )}

          <div className="card table-wrap">
            {participants.length === 0 ? (
              <p className="muted">No registrations for this event yet.</p>
            ) : (
              <table>
                <thead>
                  <tr>
                    <th>Participant Name</th>
                    <th>Email</th>
                    <th>Status</th>
                    <th>Booked At</th>
                    <th>Cancelled At</th>
                    <th>Action</th>
                  </tr>
                </thead>
                <tbody>
                  {participants.map((p) => (
                    <tr key={p.bookingId}>
                      <td>{p.name}</td>
                      <td>{p.email}</td>
                      <td>
                        <span className={`badge badge-${p.status.toLowerCase()}`}>{p.status}</span>
                      </td>
                      <td>{new Date(p.createdAt).toLocaleString()}</td>
                      <td>{p.cancelledAt ? new Date(p.cancelledAt).toLocaleString() : '—'}</td>
                      <td>
                        {p.status === 'Active' ? (
                          <button
                            type="button"
                            className="btn btn-danger btn-small"
                            onClick={() => handleCancelBooking(p.bookingId)}
                          >
                            Cancel Booking
                          </button>
                        ) : (
                          <span className="muted">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}
    </div>
  );
}
