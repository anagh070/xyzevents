namespace EventManagement.Application.DTOs;

public record EventReportRowDto(
    Guid EventId,
    string Title,
    string Status,
    DateTime Date,
    int Capacity,
    int SeatsBooked,
    int SeatsLeft);

public record DashboardSummaryDto(
    int TotalUsers,
    int TotalEvents,
    int PublishedEvents,
    int TotalActiveBookings,
    IReadOnlyList<EventReportRowDto> Events);
