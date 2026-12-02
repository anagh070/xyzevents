const TOKEN_KEY = 'ems_token';
const USER_KEY = 'ems_user';

export function getStoredToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredUser() {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function saveAuth(token, user) {
  localStorage.setItem(TOKEN_KEY, token);
  localStorage.setItem(USER_KEY, JSON.stringify(user));
}

export function clearAuth() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

async function request(path, options = {}) {
  const token = getStoredToken();
  const headers = {
    'Content-Type': 'application/json',
    ...(options.headers || {})
  };

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  const res = await fetch(path, { ...options, headers });
  const text = await res.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { error: text };
    }
  }

  if (!res.ok) {
    const validationErrors = data?.errors
      ? Object.values(data.errors).flat().join(' ')
      : null;
    const message = data?.error || validationErrors || data?.title || `Request failed (${res.status})`;
    const err = new Error(message);
    err.status = res.status;
    throw err;
  }

  return data;
}

export const api = {
  // Auth
  register: (payload) => request('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),
  login: (payload) => request('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),

  // Events
  getPublicEvents: (params = {}) => {
    const qs = new URLSearchParams();
    if (params.category) qs.set('category', params.category);
    if (params.search) qs.set('search', params.search);
    const query = qs.toString();
    return request(`/api/events${query ? `?${query}` : ''}`);
  },
  getManagedEvents: () => request('/api/events/manage'),
  getEventById: (id) => request(`/api/events/${id}`),
  createEvent: (payload) => request('/api/events', { method: 'POST', body: JSON.stringify(payload) }),
  updateEvent: (id, payload) => request(`/api/events/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  publishEvent: (id) => request(`/api/events/${id}/publish`, { method: 'POST' }),
  cancelEvent: (id) => request(`/api/events/${id}/cancel`, { method: 'POST' }),
  deleteEvent: (id) => request(`/api/events/${id}`, { method: 'DELETE' }),

  // Bookings
  bookSeat: (eventId) => request(`/api/events/${eventId}/bookings`, { method: 'POST' }),
  cancelBooking: (bookingId) => request(`/api/bookings/${bookingId}`, { method: 'DELETE' }),
  getMyBookings: () => request('/api/me/bookings'),
  getEventBookings: (eventId) => request(`/api/events/${eventId}/bookings`),

  // Users (SuperAdmin)
  getUsers: () => request('/api/users'),
  updateUserRole: (userId, role) => request(`/api/users/${userId}/role`, { method: 'PUT', body: JSON.stringify({ role }) }),

  // Reports
  getReportSummary: () => request('/api/reports/summary')
};
