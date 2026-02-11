namespace Application.DTOs.Auth;

public record RegisterRequest(
    string Email,
    string UserName,
    string Password,
    string? FirstName = null,
    string? LastName = null);
