namespace Application.DTOs;

// Response body for POST /auth/token.
public record TokenResponse
{
    public string Token { get; init; } = string.Empty;
    public int ExpiresIn { get; init; }
}
