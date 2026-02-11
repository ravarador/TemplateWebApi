namespace Application.DTOs.User;

public record UpdateUserRequest(
    string? Email,
    string? UserName,
    string? FirstName,
    string? LastName,
    bool? IsActive,
    IList<int>? RoleIds);
