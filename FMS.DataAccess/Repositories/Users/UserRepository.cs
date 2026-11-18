using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Users;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(FmsContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email) =>
        await _dbSet.FirstOrDefaultAsync(u => u.Email == email);

    public async Task<User?> GetByUsernameAsync(string username) =>
        await _dbSet.FirstOrDefaultAsync(u => u.Username == username);

    public async Task<IEnumerable<User>> GetAllWithProfileAsync() =>
        await _dbSet
            .AsNoTracking()
            .Include(u => u.Profile)
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<User>> GetPendingApprovalAsync() =>
        await _dbSet
            .AsNoTracking()
            .Include(u => u.Profile)
            .Where(u => !u.IsApproved)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync();
}