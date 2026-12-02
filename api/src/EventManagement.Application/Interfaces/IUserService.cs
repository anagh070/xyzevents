using EventManagement.Application.Common;
using EventManagement.Application.DTOs;

namespace EventManagement.Application.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct = default);
    Task<ServiceResult<UserDto>> UpdateRoleAsync(Guid userId, UpdateUserRoleRequest request, Guid actorId, CancellationToken ct = default);
}
