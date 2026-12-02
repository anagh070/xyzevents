import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api/client';
import { useAuth } from '../context/AuthContext';

const emptyForm = {
  title: '',
  category: 'Conference',
  description: '',
  date: '',
  venue: '',
  capacity: 50
};

function toLocalInputValue(isoDate) {
  const d = new Date(isoDate);
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export default function OrganiserEventsPage() {
  const { user } = useAuth();
  const [events, setEvents] = useState([]);
  const [form, setForm] = useState(emptyForm);
  const [editingId, setEditingId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  async function loadEvents() {
    setLoading(true);
    setError('');
    try {
      const data = await api.getManagedEvents();
      setEvents(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadEvents();
  }, []);

  function startEdit(ev) {
    setEditingId(ev.id);
    setForm({
      title: ev.title,
      category: ev.category || 'Conference',
      description: ev.description || '',
      date: toLocalInputValue(ev.date),
      venue: ev.venue,
      capacity: ev.capacity
    });
    setError('');
    setMessage('');
  }

  function cancelEdit() {
    setEditingId(null);
    setForm(emptyForm);
  }

  async function handleSubmit(e) {
    e.preventDefault();
    setError('');
    setMessage('');
    setSubmitting(true);

    const payload = {
      title: form.title,
      category: form.category,
      description: form.description,
      date: new Date(form.date).toISOString(),
      venue: form.venue,
      capacity: Number(form.capacity)
    };

    try {
      if (editingId) {
        await api.updateEvent(editingId, payload);
        setMessage('Event updated.');
      } else {
        await api.createEvent(payload);
        setMessage('Draft event created. Publish it to make it visible to participants.');
      }
      setEditingId(null);
      setForm(emptyForm);
      await loadEvents();
    } catch (err) {
      setError(err.message);
    } finally {
      setSubmitting(false);
    }
  }

  async function handleAction(actionFn, successMsg) {
    setError('');
    setMessage('');
    try {
      await actionFn();
      setMessage(successMsg);
      await loadEvents();
    } catch (err) {
      setError(err.message);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>{user?.role === 'SuperAdmin' ? 'Manage All Events' : 'My Events'}</h1>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <div className="card">
        <h2>{editingId ? 'Edit Event' : 'Create New Event'}</h2>
        <form onSubmit={handleSubmit}>
          <div className="form-row">
            <div className="form-group">
              <label htmlFor="title">Title</label>
              <input
                id="title"
                type="text"
                required
                maxLength={150}
                value={form.title}
                onChange={(e) => setForm({ ...form, title: e.target.value })}
                placeholder="e.g. .NET Architecture Workshop"
              />
            </div>

            <div className="form-group">
              <label htmlFor="category">Category</label>
              <select
                id="category"
                value={form.category}
                onChange={(e) => setForm({ ...form, category: e.target.value })}
              >
                <option value="Conference">Conference</option>
                <option value="Workshop">Workshop</option>
                <option value="Webinar">Webinar</option>
                <option value="Hackathon">Hackathon</option>
                <option value="Training">Training</option>
                <option value="Cultural">Cultural</option>
              </select>
            </div>
          </div>

          <div className="form-row">
            <div className="form-group">
              <label htmlFor="date">Date &amp; Time</label>
              <input
                id="date"
                type="datetime-local"
                required
                value={form.date}
                onChange={(e) => setForm({ ...form, date: e.target.value })}
              />
            </div>

            <div className="form-group">
              <label htmlFor="venue">Venue</label>
              <input
                id="venue"
                type="text"
                required
                maxLength={200}
                value={form.venue}
                onChange={(e) => setForm({ ...form, venue: e.target.value })}
                placeholder="e.g. Bengaluru Auditorium / MS Teams"
              />
            </div>

            <div className="form-group">
              <label htmlFor="capacity">Capacity</label>
              <input
                id="capacity"
                type="number"
                required
                min={1}
                value={form.capacity}
                onChange={(e) => setForm({ ...form, capacity: e.target.value })}
              />
            </div>
          </div>

          <div className="form-group">
            <label htmlFor="description">Description</label>
            <textarea
              id="description"
              rows={2}
              maxLength={2000}
              value={form.description}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
              placeholder="Optional summary of the event"
            />
          </div>

          <div className="actions">
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Saving...' : editingId ? 'Save Changes' : 'Create Draft'}
            </button>
            {editingId && (
              <button type="button" className="btn" onClick={cancelEdit}>
                Cancel Edit
              </button>
            )}
          </div>
        </form>
      </div>

      <div className="card table-wrap">
        <h2>Events List</h2>
        {loading ? (
          <p>Loading events...</p>
        ) : events.length === 0 ? (
          <p className="muted">No events created yet.</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Category</th>
                <th>Date</th>
                <th>Venue</th>
                <th>Status</th>
                <th>Seats</th>
                {user?.role === 'SuperAdmin' && <th>Organiser</th>}
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => (
                <tr key={ev.id}>
                  <td>{ev.title}</td>
                  <td>{ev.category || '—'}</td>
                  <td>{new Date(ev.date).toLocaleString()}</td>
                  <td>{ev.venue}</td>
                  <td>
                    <span className={`badge badge-${ev.status.toLowerCase()}`}>{ev.status}</span>
                  </td>
                  <td>
                    {ev.seatsBooked} / {ev.capacity}
                  </td>
                  {user?.role === 'SuperAdmin' && <td>{ev.organiserName}</td>}
                  <td>
                    <div className="actions">
                      <button type="button" className="btn btn-small" onClick={() => startEdit(ev)}>
                        Edit
                      </button>
                      {ev.status === 'Draft' && (
                        <button
                          type="button"
                          className="btn btn-primary btn-small"
                          onClick={() => handleAction(() => api.publishEvent(ev.id), 'Event published.')}
                        >
                          Publish
                        </button>
                      )}
                      {ev.status !== 'Cancelled' && (
                        <button
                          type="button"
                          className="btn btn-danger btn-small"
                          onClick={() => handleAction(() => api.cancelEvent(ev.id), 'Event cancelled.')}
                        >
                          Cancel Event
                        </button>
                      )}
                      {ev.seatsBooked === 0 && (
                        <button
                          type="button"
                          className="btn btn-small"
                          onClick={() => handleAction(() => api.deleteEvent(ev.id), 'Event deleted.')}
                        >
                          Delete
                        </button>
                      )}
                      <Link to={`/organiser/events/${ev.id}/bookings`} className="btn btn-small">
                        Participants
                      </Link>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
