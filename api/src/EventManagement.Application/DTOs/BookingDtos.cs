namespace EventManagement.Application.DTOs;

public record BookingDto(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventDate,
    string Venue,
    string EventStatus,
    Guid UserId,
    string UserName,
    string UserEmail,
    string Status,
    DateTime CreatedAt,
    DateTime? CancelledAt);

public record EventBookingParticipantDto(
    Guid BookingId,
    Guid UserId,
    string Name,
    string Email,
    string Status,
    DateTime CreatedAt,
    DateTime? CancelledAt);
