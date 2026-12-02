using EventManagement.Application.Common;
using EventManagement.Application.DTOs;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public AuthService(AppDbContext db, IPasswordHasher<User> hasher, IJwtTokenGenerator jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<AuthResponse>.Fail("Name is required.");
        }

        var exists = await _db.Users.AnyAsync(u => u.Email == email, ct);
        if (exists)
        {
            return ServiceResult<AuthResponse>.Conflict("An account with this email already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            Role = UserRole.Participant
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var token = _jwt.GenerateToken(user);
        var dto = new UserDto(user.Id, user.Name, user.Email, user.Role.ToString());
        return ServiceResult<AuthResponse>.Created(new AuthResponse(token, dto));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            return ServiceResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return ServiceResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        var token = _jwt.GenerateToken(user);
        var dto = new UserDto(user.Id, user.Name, user.Email, user.Role.ToString());
        return ServiceResult<AuthResponse>.Ok(new AuthResponse(token, dto));
    }
}
