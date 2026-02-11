namespace Application.DTOs.User;

public record CreateUserRequest(
    string Email,
    string UserName,
    string Password,
    string? FirstName = null,
    string? LastName = null,
    bool IsActive = true,
    IList<int>? RoleIds = null);
