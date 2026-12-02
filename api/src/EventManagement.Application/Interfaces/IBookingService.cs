using EventManagement.Application.Common;
using EventManagement.Application.DTOs;

namespace EventManagement.Application.Interfaces;

public interface IBookingService
{
    Task<ServiceResult<BookingDto>> BookSeatAsync(Guid eventId, Guid participantId, CancellationToken ct = default);
    Task<ServiceResult<BookingDto>> CancelBookingAsync(Guid bookingId, Guid actorId, string actorRole, CancellationToken ct = default);
    Task<IReadOnlyList<BookingDto>> GetMyBookingsAsync(Guid participantId, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<EventBookingParticipantDto>>> GetEventBookingsAsync(Guid eventId, Guid actorId, string actorRole, CancellationToken ct = default);
}
