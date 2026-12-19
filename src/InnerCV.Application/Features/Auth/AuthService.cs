using FluentValidation;
using InnerCV.Application.Common.Exceptions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Constants;
using InnerCV.Domain.Entities;
using InnerCV.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Application.Features.Auth;

public sealed record RegisterRequest(string FullName, string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record UpdatePreferredThemeRequest(string? PreferredTheme);

public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string? PreferredTheme);

public sealed record AuthResponse(string Token, UserProfileDto User);

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(160);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default);
    Task<UserProfileDto> UpdatePreferredThemeAsync(Guid userId, string? themeId, CancellationToken ct = default);
}

public sealed class AuthService(
    IApplicationDbContext db,
    IJwtTokenGenerator jwtGenerator,
    IPasswordHasherService passwordHasher) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await db.Users.AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Role = UserRole.User
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return new AuthResponse(jwtGenerator.GenerateToken(user), MapUser(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct)
            ?? throw new UnauthorizedAppException("Invalid email or password.");

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        return new AuthResponse(jwtGenerator.GenerateToken(user), MapUser(user));
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User account was not found.");

        return MapUser(user);
    }

    public async Task<UserProfileDto> UpdatePreferredThemeAsync(Guid userId, string? themeId, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User account was not found.");

        if (!string.IsNullOrWhiteSpace(themeId) && !ThemeIds.All.Contains(themeId.Trim()))
        {
            throw new ValidationAppException($"Unsupported theme '{themeId}'.");
        }

        user.PreferredTheme = string.IsNullOrWhiteSpace(themeId) ? null : themeId.Trim().ToLowerInvariant();
        await db.SaveChangesAsync(ct);

        return MapUser(user);
    }

    private static UserProfileDto MapUser(User user) =>
        new(user.Id, user.FullName, user.Email, user.Role.ToString(), user.PreferredTheme);
}
