using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Users;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);

    // Read-only, with Profile included, for the admin user-management screen.
    Task<IEnumerable<User>> GetAllWithProfileAsync();
    Task<IEnumerable<User>> GetPendingApprovalAsync();
}