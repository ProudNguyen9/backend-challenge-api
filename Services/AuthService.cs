using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace BackendChallenge.Api.Services.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;


    public AuthService(
        IUserRepository userRepository,
        ILogger<AuthService> logger,
        IPasswordHasher<User> passwordHasher,
        IOptions<JwtSettings> jwtOptions)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<UserProfileResponse> RegisterAsync(
     RegisterRequest request,
     CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        var emailExists = await _userRepository.ExistsByEmailAsync(
            email,
            cancellationToken);

        if (emailExists)
        {
            throw new AppException(
                "Email is already registered.",
                StatusCodes.Status409Conflict);
        }

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            Phone = NormalizePhone(request.Phone)
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        await _userRepository.AddAsync(
            user,
            cancellationToken);

        try
        {
            await _userRepository.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgresException
                  && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new AppException(
                "Email is already registered.",
                StatusCodes.Status409Conflict);
        }

        return MapToProfile(user);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        var user = await _userRepository.GetByEmailWithRolesAsync(
            email,
            cancellationToken);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning(
                "Login failed for email {Email}. Reason: user not found or inactive.",
                email);

            throw new AppException(
                "Invalid email or password.",
                StatusCodes.Status401Unauthorized);
        }


        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Login failed for email {Email}. Reason: invalid password.",
                email);

            throw new AppException(
                "Invalid email or password.",
                StatusCodes.Status401Unauthorized);
        }


        if (verificationResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            user.UpdatedAt = DateTimeOffset.UtcNow;

            await _userRepository.SaveChangesAsync(
                cancellationToken);
        }

        var roles = user.UserRoles
            .Select(userRole => userRole.Role.Name)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct()
            .ToList();

        var (accessToken, expiresAt) =
            GenerateAccessToken(user, roles);

        var refreshToken = GenerateRefreshToken();
        var refreshTokenExpiresAt = DateTimeOffset.UtcNow.AddDays(
            _jwtSettings.RefreshTokenExpireDays);

        await _userRepository.AddRefreshTokenAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = HashRefreshToken(refreshToken),
                ExpiresAt = refreshTokenExpiresAt
            },
            cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            User = MapToProfile(user)
        };
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new AppException(
                "Refresh token is required.",
                StatusCodes.Status400BadRequest);
        }

        var tokenHash = HashRefreshToken(request.RefreshToken);
        var user = await _userRepository.GetByRefreshTokenHashWithRolesAsync(
            tokenHash,
            cancellationToken);

        var existingRefreshToken = user?.RefreshTokens.SingleOrDefault(
            token => token.TokenHash == tokenHash);

        if (user is null || existingRefreshToken is null || !existingRefreshToken.IsActive || !user.IsActive)
        {
            throw new AppException(
                "Invalid refresh token.",
                StatusCodes.Status401Unauthorized);
        }

        var newRefreshToken = GenerateRefreshToken();
        var newRefreshTokenHash = HashRefreshToken(newRefreshToken);
        var newRefreshTokenExpiresAt = DateTimeOffset.UtcNow.AddDays(
            _jwtSettings.RefreshTokenExpireDays);

        existingRefreshToken.RevokedAt = DateTimeOffset.UtcNow;
        existingRefreshToken.ReplacedByTokenHash = newRefreshTokenHash;
        existingRefreshToken.RevokeReason = "Rotated by refresh token flow.";

        await _userRepository.AddRefreshTokenAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = newRefreshTokenHash,
                ExpiresAt = newRefreshTokenExpiresAt
            },
            cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles
            .Select(userRole => userRole.Role.Name)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct()
            .ToList();

        var (accessToken, expiresAt) = GenerateAccessToken(user, roles);

        return new AuthResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            RefreshToken = newRefreshToken,
            RefreshTokenExpiresAt = newRefreshTokenExpiresAt,
            User = MapToProfile(user)
        };
    }

    public async Task RevokeRefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new AppException(
                "Refresh token is required.",
                StatusCodes.Status400BadRequest);
        }

        var tokenHash = HashRefreshToken(request.RefreshToken);
        var user = await _userRepository.GetByRefreshTokenHashWithRolesAsync(
            tokenHash,
            cancellationToken);

        var refreshToken = user?.RefreshTokens.SingleOrDefault(
            token => token.TokenHash == tokenHash);

        if (refreshToken is null || !refreshToken.IsActive)
        {
            throw new AppException(
                "Invalid refresh token.",
                StatusCodes.Status401Unauthorized);
        }

        refreshToken.RevokedAt = DateTimeOffset.UtcNow;
        refreshToken.RevokeReason = "Revoked by user logout flow.";

        await _userRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserProfileResponse> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetProfileByIdAsync(
            userId,
            cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        return MapToProfile(user);
    }

    private (string AccessToken, DateTimeOffset ExpiresAt)
        GenerateAccessToken(
            User user,
            IEnumerable<string> roles)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(
            _jwtSettings.ExpireMinutes);

        var claims = new List<Claim>
        {
            new(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()),

            new(
                ClaimTypes.Email,
                user.Email),

            new(
                ClaimTypes.Name,
                user.FullName),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(
                ClaimTypes.Role,
                role));
        }

        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.Key));

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        var jwtToken = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler()
            .WriteToken(jwtToken);

        return (accessToken, expiresAt);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static string? NormalizePhone(string? phone)
    {
        return string.IsNullOrWhiteSpace(phone)
            ? null
            : phone.Trim();
    }

    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    private static string HashRefreshToken(string refreshToken)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(refreshToken);
        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }

    private static UserProfileResponse MapToProfile(User user)
    {
        return new UserProfileResponse
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            Roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Distinct()
                .ToList()
        };
    }


}
