using System.ComponentModel.DataAnnotations;

namespace EventManagement.Application.DTOs;

public record UserDto(Guid Id, string Name, string Email, string Role);

public record UpdateUserRoleRequest([Required] string Role);
