using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IUserRepository
{
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken cancellationToken = default);

    Task<User?> GetProfileByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<User?> GetByRefreshTokenHashWithRolesAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken = default);

    Task AddRefreshTokenAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken = default);


    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

}
