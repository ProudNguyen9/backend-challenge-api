namespace BackendChallenge.Api.Models.DTOs.Auth;

public class UserProfileResponse
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<string> Roles { get; set; } = [];
}