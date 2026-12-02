using EventManagement.Application.DTOs;

namespace EventManagement.Application.Interfaces;

public interface IReportService
{
    Task<DashboardSummaryDto> GetSummaryAsync(Guid actorId, string actorRole, CancellationToken ct = default);
}
