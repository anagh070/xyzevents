import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export default function Navbar() {
  const { user, isAuthenticated, logout } = useAuth();
  const navigate = useNavigate();

  function handleLogout() {
    logout();
    navigate('/login');
  }

  const isOrganiserOrAdmin = user?.role === 'Organiser' || user?.role === 'SuperAdmin';
  const isParticipant = user?.role === 'Participant';
  const isAdmin = user?.role === 'SuperAdmin';

  return (
    <header className="navbar">
      <div className="navbar-links">
        <NavLink to="/events" className="navbar-brand">
          Prasangh Events
        </NavLink>
        <NavLink to="/events">Browse Events</NavLink>
        {isParticipant && <NavLink to="/my-bookings">My Bookings</NavLink>}
        {isOrganiserOrAdmin && <NavLink to="/organiser">Manage Events</NavLink>}
        {isOrganiserOrAdmin && <NavLink to="/dashboard">Dashboard</NavLink>}
        {isAdmin && <NavLink to="/admin/users">Users</NavLink>}
      </div>

      <div className="navbar-user">
        {isAuthenticated ? (
          <>
            <span>
              <strong>{user.name}</strong> <span className="badge">{user.role}</span>
            </span>
            <button type="button" className="btn btn-small" onClick={handleLogout}>
              Logout
            </button>
          </>
        ) : (
          <div className="actions">
            <NavLink to="/login" className="btn btn-small">Login</NavLink>
            <NavLink to="/register" className="btn btn-primary btn-small">Register</NavLink>
          </div>
        )}
      </div>
    </header>
  );
}
