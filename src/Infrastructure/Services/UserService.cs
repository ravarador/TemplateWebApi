using Application.Common.Models;
using Application.DTOs.User;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<PagedResult<UserDto>>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _userRepository.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return Result<PagedResult<UserDto>>.Success(new PagedResult<UserDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<Result<UserDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(id, cancellationToken);
        if (user == null)
            return Result<UserDto>.Failure("User not found.");
        return Result<UserDto>.Success(MapToDto(user));
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (await _userRepository.GetByEmailAsync(request.Email, cancellationToken) != null)
            return Result<UserDto>.Failure("Email is already registered.");

        if (await _userRepository.GetByUserNameAsync(request.UserName, cancellationToken) != null)
            return Result<UserDto>.Failure("UserName is already taken.");

        var user = new User
        {
            Email = request.Email,
            UserName = request.UserName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, BCrypt.Net.BCrypt.GenerateSalt(12)),
            FirstName = request.FirstName,
            LastName = request.LastName,
            IsActive = request.IsActive
        };

        if (request.RoleIds?.Count > 0)
        {
            foreach (var roleId in request.RoleIds)
            {
                var role = await _roleRepository.GetByIdAsync(roleId, cancellationToken);
                if (role != null)
                    user.UserRoles.Add(new UserRole { User = user, Role = role });
            }
        }

        await _userRepository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User created: {UserId}", user.Id);
        var created = await _userRepository.GetByIdWithRolesAsync(user.Id, cancellationToken);
        return Result<UserDto>.Success(MapToDto(created!));
    }

    public async Task<Result<UserDto>> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(id, cancellationToken);
        if (user == null)
            return Result<UserDto>.Failure("User not found.");

        if (request.Email != null && request.Email != user.Email)
        {
            if (await _userRepository.GetByEmailAsync(request.Email, cancellationToken) != null)
                return Result<UserDto>.Failure("Email is already in use.");
            user.Email = request.Email;
        }
        if (request.UserName != null && request.UserName != user.UserName)
        {
            if (await _userRepository.GetByUserNameAsync(request.UserName, cancellationToken) != null)
                return Result<UserDto>.Failure("UserName is already in use.");
            user.UserName = request.UserName;
        }
        if (request.FirstName != null) user.FirstName = request.FirstName;
        if (request.LastName != null) user.LastName = request.LastName;
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;

        if (request.RoleIds != null)
        {
            user.UserRoles.Clear();
            foreach (var roleId in request.RoleIds)
            {
                var role = await _roleRepository.GetByIdAsync(roleId, cancellationToken);
                if (role != null)
                    user.UserRoles.Add(new UserRole { User = user, Role = role });
            }
        }

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("User updated: {UserId}", id);
        var updated = await _userRepository.GetByIdWithRolesAsync(id, cancellationToken);
        return Result<UserDto>.Success(MapToDto(updated!));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
            return Result.Failure("User not found.");

        await _userRepository.DeleteAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("User deleted: {UserId}", id);
        return Result.Success();
    }

    private static UserDto MapToDto(User user) => new(
        user.Id,
        user.Email,
        user.UserName,
        user.FirstName,
        user.LastName,
        user.IsActive,
        user.CreatedAt,
        user.UserRoles.Select(ur => ur.Role.Name).ToList().AsReadOnly());
}
