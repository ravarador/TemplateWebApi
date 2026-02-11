using Application.Common.Models;
using Application.DTOs.Role;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RoleService> _logger;

    public RoleService(
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        ILogger<RoleService> logger)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<PagedResult<RoleDto>>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _roleRepository.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return Result<PagedResult<RoleDto>>.Success(new PagedResult<RoleDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<Result<RoleDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null)
            return Result<RoleDto>.Failure("Role not found.");
        return Result<RoleDto>.Success(MapToDto(role));
    }

    public async Task<Result<IReadOnlyList<RoleDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<RoleDto>>.Success(roles.Select(MapToDto).ToList().AsReadOnly());
    }

    public async Task<Result<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        if (await _roleRepository.GetByNameAsync(request.Name, cancellationToken) != null)
            return Result<RoleDto>.Failure("Role with this name already exists.");

        var role = new Role { Name = request.Name, Description = request.Description };
        await _roleRepository.AddAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Role created: {RoleId} - {Name}", role.Id, role.Name);
        return Result<RoleDto>.Success(MapToDto(role));
    }

    public async Task<Result<RoleDto>> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null)
            return Result<RoleDto>.Failure("Role not found.");

        if (request.Name != null)
        {
            var existing = await _roleRepository.GetByNameAsync(request.Name, cancellationToken);
            if (existing != null && existing.Id != id)
                return Result<RoleDto>.Failure("Role with this name already exists.");
            role.Name = request.Name;
        }
        if (request.Description != null)
            role.Description = request.Description;

        await _roleRepository.UpdateAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Role updated: {RoleId}", id);
        var updated = await _roleRepository.GetByIdAsync(id, cancellationToken);
        return Result<RoleDto>.Success(MapToDto(updated!));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = await _roleRepository.GetByIdAsync(id, cancellationToken);
        if (role == null)
            return Result.Failure("Role not found.");

        await _roleRepository.DeleteAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Role deleted: {RoleId}", id);
        return Result.Success();
    }

    private static RoleDto MapToDto(Role role) => new(role.Id, role.Name, role.Description, role.CreatedAt);
}
