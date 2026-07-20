namespace BackendChallenge.Api.Models.Dtos.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTimeOffset ExpiresAt { get; set; }

    public UserProfileResponse User { get; set; } = null!;
}