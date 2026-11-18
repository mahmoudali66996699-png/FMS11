using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace FMS.DataAccess.Repositories.Category
{
    public class CategoryRepository : GenericRepository<RoomCategory>, ICategoryRepository
    {
        public CategoryRepository(FmsContext context) : base(context) { }

        public Task<bool> FloorExistsAsync(int floorId) =>
            _context.Floors.AnyAsync(f => f.Id == floorId);

        public async Task<bool> NameExistsAsync(int floorId, string name)
        {
            return await _context.RoomCategories
            .AnyAsync(r => r.FloorId == floorId && r.Name == name);
        }


        public async Task<bool> HasRoomsAsync(int categoryId)
        {
            return await _context.Rooms.AnyAsync(r => r.CategoryId == categoryId);
        }

    }
}