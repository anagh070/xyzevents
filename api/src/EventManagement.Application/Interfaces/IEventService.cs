using EventManagement.Application.Common;
using EventManagement.Application.DTOs;

namespace EventManagement.Application.Interfaces;

public interface IEventService
{
    Task<IReadOnlyList<EventDto>> GetPublicEventsAsync(string? category = null, string? search = null, CancellationToken ct = default);
    Task<IReadOnlyList<EventDto>> GetManagedEventsAsync(Guid actorId, string actorRole, CancellationToken ct = default);
    Task<ServiceResult<EventDto>> GetByIdAsync(Guid id, Guid? actorId, string? actorRole, CancellationToken ct = default);
    Task<ServiceResult<EventDto>> CreateAsync(CreateEventRequest request, Guid organiserId, CancellationToken ct = default);
    Task<ServiceResult<EventDto>> UpdateAsync(Guid id, UpdateEventRequest request, Guid actorId, string actorRole, CancellationToken ct = default);
    Task<ServiceResult<EventDto>> PublishAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default);
    Task<ServiceResult<EventDto>> CancelAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, Guid actorId, string actorRole, CancellationToken ct = default);
}
