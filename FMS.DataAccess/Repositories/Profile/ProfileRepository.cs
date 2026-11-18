using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Profiles;

public class ProfileRepository : IProfileRepository
{
    private readonly FmsContext _context;

    public ProfileRepository(FmsContext context)
    {
        _context = context;
    }

    public async Task<Profile?> GetByUserIdAsync(int userId) =>
        await _context.Profiles
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task<Profile?> GetTrackedByUserIdAsync(int userId) =>
        await _context.Profiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task AddAsync(Profile profile) =>
        await _context.Profiles.AddAsync(profile);

    public void Update(Profile profile) =>
        _context.Profiles.Update(profile);

    public async Task SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}