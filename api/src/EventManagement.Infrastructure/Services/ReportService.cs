using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var isAdmin = string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);

        var eventsQuery = _db.Events.AsNoTracking().AsQueryable();
        if (!isAdmin)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == actorId);
        }

        var events = await eventsQuery
            .OrderBy(e => e.Date)
            .Select(e => new EventReportRowDto(
                e.Id,
                e.Title,
                e.Status.ToString(),
                e.Date,
                e.Capacity,
                e.SeatsBooked,
                Math.Max(0, e.Capacity - e.SeatsBooked)))
            .ToListAsync(ct);

        int totalUsers;
        if (isAdmin)
        {
            totalUsers = await _db.Users.CountAsync(ct);
        }
        else
        {
            var eventIds = events.Select(e => e.EventId).ToList();
            totalUsers = await _db.Bookings
                .Where(b => eventIds.Contains(b.EventId) && b.Status == BookingStatus.Active)
                .Select(b => b.UserId)
                .Distinct()
                .CountAsync(ct);
        }

        var totalEvents = events.Count;
        var publishedEvents = events.Count(e => e.Status == nameof(EventStatus.Published));
        var totalActiveBookings = events.Sum(e => e.SeatsBooked);

        return new DashboardSummaryDto(
            totalUsers,
            totalEvents,
            publishedEvents,
            totalActiveBookings,
            events);
    }
}
