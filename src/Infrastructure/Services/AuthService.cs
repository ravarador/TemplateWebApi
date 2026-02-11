using System.Security.Claims;
using Application.Common.Models;
using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user == null || !user.IsActive)
        {
            _logger.LogWarning("Login failed for email {Email}: user not found or inactive", request.Email);
            return Result<LoginResponse>.Failure("Invalid email or password.");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Login failed for email {Email}: invalid password", request.Email);
            return Result<LoginResponse>.Failure("Invalid email or password.");
        }

        var roles = await GetUserRoleNamesAsync(user.Id, cancellationToken);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await CreateRefreshTokenAsync(user, ipAddress, cancellationToken);

        _logger.LogInformation("User {UserId} logged in from {Ip}", user.Id, ipAddress);
        return Result<LoginResponse>.Success(new LoginResponse(
            accessToken,
            refreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes)));
    }

    public async Task<Result<LoginResponse>> RegisterAsync(RegisterRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (await _userRepository.GetByEmailAsync(request.Email, cancellationToken) != null)
            return Result<LoginResponse>.Failure("Email is already registered.");

        if (await _userRepository.GetByUserNameAsync(request.UserName, cancellationToken) != null)
            return Result<LoginResponse>.Failure("UserName is already taken.");

        var user = new User
        {
            Email = request.Email,
            UserName = request.UserName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, BCrypt.Net.BCrypt.GenerateSalt(12)),
            FirstName = request.FirstName,
            LastName = request.LastName,
            IsActive = true,
            EmailConfirmed = false
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var roles = new List<string>();
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var refreshToken = await CreateRefreshTokenAsync(user, ipAddress, cancellationToken);

        _logger.LogInformation("New user registered: {UserId} from {Ip}", user.Id, ipAddress);
        return Result<LoginResponse>.Success(new LoginResponse(
            accessToken,
            refreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes)));
    }

    public async Task<Result<LoginResponse>> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var principal = _tokenService.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal == null)
            return Result<LoginResponse>.Failure("Invalid access token.");

        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (refreshToken == null || !refreshToken.IsActive)
            return Result<LoginResponse>.Failure("Invalid or expired refresh token.");

        if (refreshToken.UserId != int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!))
            return Result<LoginResponse>.Failure("Refresh token does not belong to this user.");

        refreshToken.RevokedAt = DateTime.UtcNow;
        refreshToken.RevokedByIp = ipAddress;
        await _refreshTokenRepository.UpdateAsync(refreshToken, cancellationToken);

        var user = await _userRepository.GetByIdWithRolesAsync(refreshToken.UserId, cancellationToken);
        if (user == null || !user.IsActive)
            return Result<LoginResponse>.Failure("User not found or inactive.");

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var newAccessToken = _tokenService.GenerateAccessToken(user, roles);
        var newRefreshToken = await CreateRefreshTokenAsync(user, ipAddress, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Refresh token used for user {UserId}", user.Id);
        return Result<LoginResponse>.Success(new LoginResponse(
            newAccessToken,
            newRefreshToken.Token,
            DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes)));
    }

    public async Task RevokeTokenAsync(string token, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(token, cancellationToken);
        if (refreshToken == null || !refreshToken.IsActive)
            return;

        refreshToken.RevokedAt = DateTime.UtcNow;
        refreshToken.RevokedByIp = ipAddress;
        await _refreshTokenRepository.UpdateAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Refresh token revoked for user {UserId}", refreshToken.UserId);
    }

    private async Task<List<string>> GetUserRoleNamesAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, cancellationToken);
        return user?.UserRoles.Select(ur => ur.Role.Name).ToList() ?? new List<string>();
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(User user, string? ipAddress, CancellationToken cancellationToken)
    {
        var refreshToken = new RefreshToken
        {
            Token = _tokenService.GenerateRefreshToken(),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedByIp = ipAddress
        };
        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return refreshToken;
    }
}
