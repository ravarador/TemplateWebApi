namespace Application.DTOs.Role;

public record CreateRoleRequest(string Name, string? Description = null);
