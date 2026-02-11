namespace Application.DTOs.User;

public record UserDto(
    int Id,
    string Email,
    string UserName,
    string? FirstName,
    string? LastName,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<string> Roles);
