using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Profiles;

public interface IProfileRepository
{
    // Read-only, for display (GET /me) — includes the User navigation, no tracking.
    Task<Profile?> GetByUserIdAsync(int userId);

    // Tracked, for update scenarios (PUT /me, image upload/delete).
    Task<Profile?> GetTrackedByUserIdAsync(int userId);

    Task AddAsync(Profile profile);
    void Update(Profile profile);
    Task SaveChangesAsync();
}