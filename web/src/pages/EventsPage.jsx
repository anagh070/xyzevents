import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api/client';
import { useAuth } from '../context/AuthContext';

export default function EventsPage() {
  const { isAuthenticated, user } = useAuth();
  const [events, setEvents] = useState([]);
  const [bookedEventIds, setBookedEventIds] = useState(new Set());
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [bookingId, setBookingId] = useState(null);

  const isParticipant = user?.role === 'Participant';

  async function loadData() {
    setLoading(true);
    setError('');
    try {
      const evs = await api.getPublicEvents({ search, category });
      setEvents(evs);

      if (isAuthenticated && isParticipant) {
        const myBookings = await api.getMyBookings();
        const activeIds = new Set(
          myBookings.filter((b) => b.status === 'Active').map((b) => b.eventId)
        );
        setBookedEventIds(activeIds);
      } else {
        setBookedEventIds(new Set());
      }
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, user?.role]);

  async function handleFilter(e) {
    e.preventDefault();
    await loadData();
  }

  async function handleBook(eventId) {
    setError('');
    setMessage('');
    setBookingId(eventId);
    try {
      await api.bookSeat(eventId);
      setMessage('Seat booked successfully!');
      await loadData();
    } catch (err) {
      setError(err.message);
    } finally {
      setBookingId(null);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>Upcoming Events</h1>
      </div>

      <form className="filter-bar" onSubmit={handleFilter}>
        <input
          type="text"
          placeholder="Search title, venue..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="">All Categories</option>
          <option value="Conference">Conference</option>
          <option value="Workshop">Workshop</option>
          <option value="Webinar">Webinar</option>
          <option value="Hackathon">Hackathon</option>
          <option value="Training">Training</option>
          <option value="Cultural">Cultural</option>
        </select>
        <button type="submit" className="btn">Filter</button>
      </form>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      {loading ? (
        <p>Loading events...</p>
      ) : events.length === 0 ? (
        <div className="card">
          <p className="muted">No events found.</p>
        </div>
      ) : (
        <div className="events-grid">
          {events.map((ev) => {
            const isCancelled = ev.status === 'Cancelled';
            const isFull = ev.seatsLeft <= 0;
            const alreadyBooked = bookedEventIds.has(ev.id);

            return (
              <div key={ev.id} className="card">
                <div className="actions" style={{ justifyContent: 'space-between', marginBottom: '0.5rem' }}>
                  <span className={`badge badge-${ev.status.toLowerCase()}`}>{ev.status}</span>
                  {ev.category && <span className="badge">{ev.category}</span>}
                </div>

                <h3>{ev.title}</h3>
                {ev.description && <p>{ev.description}</p>}

                <p className="event-meta">
                  <strong>Date:</strong> {new Date(ev.date).toLocaleString()}
                </p>
                <p className="event-meta">
                  <strong>Venue:</strong> {ev.venue}
                </p>
                <p className="event-meta">
                  <strong>Seats:</strong> {ev.seatsBooked} / {ev.capacity} booked ({ev.seatsLeft} left)
                </p>

                <div style={{ marginTop: '0.85rem' }}>
                  {!isAuthenticated ? (
                    <Link to="/login" className="btn btn-primary btn-small">
                      Login to Book
                    </Link>
                  ) : !isParticipant ? (
                    <span className="muted" style={{ fontSize: '0.85rem' }}>
                      Switch to a Participant account to book seats.
                    </span>
                  ) : isCancelled ? (
                    <button type="button" className="btn btn-small" disabled>
                      Event Cancelled
                    </button>
                  ) : alreadyBooked ? (
                    <button type="button" className="btn btn-small" disabled>
                      Already Booked
                    </button>
                  ) : isFull ? (
                    <button type="button" className="btn btn-small" disabled>
                      Event Full
                    </button>
                  ) : (
                    <button
                      type="button"
                      className="btn btn-primary btn-small"
                      disabled={bookingId === ev.id}
                      onClick={() => handleBook(ev.id)}
                    >
                      {bookingId === ev.id ? 'Booking...' : 'Book Seat'}
                    </button>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
