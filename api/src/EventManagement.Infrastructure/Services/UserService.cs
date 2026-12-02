using EventManagement.Application.Common;
using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Role.ToString()))
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<UserDto>> UpdateRoleAsync(Guid userId, UpdateUserRoleRequest request, Guid actorId, CancellationToken ct = default)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var newRole))
        {
            return ServiceResult<UserDto>.Fail("Invalid role. Allowed roles: SuperAdmin, Organiser, Participant.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return ServiceResult<UserDto>.NotFound("User not found.");
        }

        if (user.Role == UserRole.SuperAdmin && newRole != UserRole.SuperAdmin)
        {
            var otherAdmins = await _db.Users.CountAsync(u => u.Role == UserRole.SuperAdmin && u.Id != userId, ct);
            if (otherAdmins == 0)
            {
                return ServiceResult<UserDto>.Fail("Cannot remove the last SuperAdmin account.");
            }
        }

        user.Role = newRole;
        await _db.SaveChangesAsync(ct);

        return ServiceResult<UserDto>.Ok(new UserDto(user.Id, user.Name, user.Email, user.Role.ToString()));
    }
}
