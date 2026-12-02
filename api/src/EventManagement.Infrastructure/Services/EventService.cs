using EventManagement.Application.Common;
using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class EventService : IEventService
{
    private readonly AppDbContext _db;

    public EventService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EventDto>> GetPublicEventsAsync(string? category = null, string? search = null, CancellationToken ct = default)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .Where(e => e.Status == EventStatus.Published || e.Status == EventStatus.Cancelled);

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim().ToLower();
            query = query.Where(e => e.Category != null && e.Category.ToLower() == cat);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Title.ToLower().Contains(term) ||
                e.Venue.ToLower().Contains(term) ||
                (e.Description != null && e.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(e => e.Date)
            .Select(e => ToDto(e))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EventDto>> GetManagedEventsAsync(Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .AsQueryable();

        if (!string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => e.OrganiserId == actorId);
        }

        return await query
            .OrderByDescending(e => e.Date)
            .Select(e => ToDto(e))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<EventDto>> GetByIdAsync(Guid id, Guid? actorId, string? actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Organiser)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (ev is null)
        {
            return ServiceResult<EventDto>.NotFound("Event not found.");
        }

        if (ev.Status == EventStatus.Draft)
        {
            var isAdmin = string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);
            var isOwner = actorId.HasValue && ev.OrganiserId == actorId.Value;
            if (!isAdmin && !isOwner)
            {
                return ServiceResult<EventDto>.Forbidden("Draft events are only visible to their organiser or Super Admin.");
            }
        }

        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> CreateAsync(CreateEventRequest request, Guid organiserId, CancellationToken ct = default)
    {
        if (request.Date.ToUniversalTime() <= DateTime.UtcNow)
        {
            return ServiceResult<EventDto>.Fail("Event date must be in the future.");
        }

        var organiser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == organiserId, ct);
        if (organiser is null)
        {
            return ServiceResult<EventDto>.Unauthorized("Organiser account not found.");
        }

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim(),
            Date = request.Date.ToUniversalTime(),
            Venue = request.Venue.Trim(),
            Capacity = request.Capacity,
            SeatsBooked = 0,
            Status = EventStatus.Draft,
            OrganiserId = organiserId
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<EventDto>.Created(ToDto(ev, organiser.Name));
    }

    public async Task<ServiceResult<EventDto>> UpdateAsync(Guid id, UpdateEventRequest request, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.Include(e => e.Organiser).FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null)
        {
            return ServiceResult<EventDto>.NotFound("Event not found.");
        }

        if (!CanManageEvent(ev, actorId, actorRole))
        {
            return ServiceResult<EventDto>.Forbidden("You do not have permission to edit this event.");
        }

        if (request.Capacity < ev.SeatsBooked)
        {
            return ServiceResult<EventDto>.Fail($"Capacity cannot be less than current active bookings ({ev.SeatsBooked}).");
        }

        ev.Title = request.Title.Trim();
        ev.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        ev.Category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        ev.Date = request.Date.ToUniversalTime();
        ev.Venue = request.Venue.Trim();
        ev.Capacity = request.Capacity;

        await _db.SaveChangesAsync(ct);
        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> PublishAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.Include(e => e.Organiser).FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null)
        {
            return ServiceResult<EventDto>.NotFound("Event not found.");
        }

        if (!CanManageEvent(ev, actorId, actorRole))
        {
            return ServiceResult<EventDto>.Forbidden("You do not have permission to publish this event.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            return ServiceResult<EventDto>.Fail("Cancelled events cannot be published.");
        }

        ev.Status = EventStatus.Published;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<EventDto>> CancelAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.Include(e => e.Organiser).FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null)
        {
            return ServiceResult<EventDto>.NotFound("Event not found.");
        }

        if (!CanManageEvent(ev, actorId, actorRole))
        {
            return ServiceResult<EventDto>.Forbidden("You do not have permission to cancel this event.");
        }

        ev.Status = EventStatus.Cancelled;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<EventDto>.Ok(ToDto(ev));
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null)
        {
            return ServiceResult<bool>.NotFound("Event not found.");
        }

        if (!CanManageEvent(ev, actorId, actorRole))
        {
            return ServiceResult<bool>.Forbidden("You do not have permission to delete this event.");
        }

        var hasActiveBookings = ev.SeatsBooked > 0 ||
            await _db.Bookings.AnyAsync(b => b.EventId == id && b.Status == BookingStatus.Active, ct);

        if (hasActiveBookings)
        {
            return ServiceResult<bool>.Conflict("Cannot delete an event with active bookings. Cancel it instead.");
        }

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<bool>.Ok(true);
    }

    private static bool CanManageEvent(Event ev, Guid actorId, string actorRole) =>
        string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase) ||
        ev.OrganiserId == actorId;

    private static EventDto ToDto(Event ev, string? organiserName = null) => new(
        ev.Id,
        ev.Title,
        ev.Description,
        ev.Category,
        ev.Date,
        ev.Venue,
        ev.Capacity,
        ev.SeatsBooked,
        Math.Max(0, ev.Capacity - ev.SeatsBooked),
        ev.Status.ToString(),
        ev.OrganiserId,
        organiserName ?? ev.Organiser?.Name ?? string.Empty);
}
