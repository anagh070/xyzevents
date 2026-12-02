using System.Data;
using EventManagement.Application.Common;
using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<BookingDto>> BookSeatAsync(Guid eventId, Guid participantId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == participantId, ct);
        if (user is null)
        {
            return ServiceResult<BookingDto>.Unauthorized("User account not found.");
        }

        if (user.Role != UserRole.Participant)
        {
            return ServiceResult<BookingDto>.Forbidden("Only Participants can book seats.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct);
        if (ev is null)
        {
            return ServiceResult<BookingDto>.NotFound("Event not found.");
        }

        if (ev.Status != EventStatus.Published)
        {
            return ServiceResult<BookingDto>.Fail("Event is not open for booking.");
        }

        var alreadyBooked = await _db.Bookings.AnyAsync(
            b => b.EventId == eventId && b.UserId == participantId && b.Status == BookingStatus.Active,
            ct);

        if (alreadyBooked)
        {
            return ServiceResult<BookingDto>.Conflict("already booked");
        }

        if (ev.SeatsBooked >= ev.Capacity)
        {
            return ServiceResult<BookingDto>.Conflict("event full");
        }

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = ev.Id,
            UserId = participantId,
            Status = BookingStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        ev.SeatsBooked += 1;
        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return ServiceResult<BookingDto>.Conflict("already booked");
        }

        return ServiceResult<BookingDto>.Created(new BookingDto(
            booking.Id,
            ev.Id,
            ev.Title,
            ev.Date,
            ev.Venue,
            ev.Status.ToString(),
            user.Id,
            user.Name,
            user.Email,
            booking.Status.ToString(),
            booking.CreatedAt,
            booking.CancelledAt));
    }

    public async Task<ServiceResult<BookingDto>> CancelBookingAsync(Guid bookingId, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var booking = await _db.Bookings
            .Include(b => b.Event)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);

        if (booking is null || booking.Event is null || booking.User is null)
        {
            return ServiceResult<BookingDto>.NotFound("Booking not found.");
        }

        var isBookingOwner = booking.UserId == actorId;
        var isAdmin = string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);
        var isEventOwner = booking.Event.OrganiserId == actorId;

        if (!isBookingOwner && !isAdmin && !isEventOwner)
        {
            return ServiceResult<BookingDto>.Forbidden("You do not have permission to cancel this booking.");
        }

        if (booking.Status == BookingStatus.Active)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            booking.Event.SeatsBooked = Math.Max(0, booking.Event.SeatsBooked - 1);

            await _db.SaveChangesAsync(ct);
        }

        await tx.CommitAsync(ct);

        return ServiceResult<BookingDto>.Ok(new BookingDto(
            booking.Id,
            booking.Event.Id,
            booking.Event.Title,
            booking.Event.Date,
            booking.Event.Venue,
            booking.Event.Status.ToString(),
            booking.User.Id,
            booking.User.Name,
            booking.User.Email,
            booking.Status.ToString(),
            booking.CreatedAt,
            booking.CancelledAt));
    }

    public async Task<IReadOnlyList<BookingDto>> GetMyBookingsAsync(Guid participantId, CancellationToken ct = default)
    {
        return await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.UserId == participantId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookingDto(
                b.Id,
                b.EventId,
                b.Event!.Title,
                b.Event.Date,
                b.Event.Venue,
                b.Event.Status.ToString(),
                b.UserId,
                b.User!.Name,
                b.User.Email,
                b.Status.ToString(),
                b.CreatedAt,
                b.CancelledAt))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<IReadOnlyList<EventBookingParticipantDto>>> GetEventBookingsAsync(Guid eventId, Guid actorId, string actorRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct);
        if (ev is null)
        {
            return ServiceResult<IReadOnlyList<EventBookingParticipantDto>>.NotFound("Event not found.");
        }

        var isAdmin = string.Equals(actorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);
        if (!isAdmin && ev.OrganiserId != actorId)
        {
            return ServiceResult<IReadOnlyList<EventBookingParticipantDto>>.Forbidden("You do not have permission to view bookings for this event.");
        }

        var rows = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.EventId == eventId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new EventBookingParticipantDto(
                b.Id,
                b.UserId,
                b.User!.Name,
                b.User.Email,
                b.Status.ToString(),
                b.CreatedAt,
                b.CancelledAt))
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<EventBookingParticipantDto>>.Ok(rows);
    }
}
