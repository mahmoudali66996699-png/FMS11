using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Category
{
    public interface ICategoryRepository: IGenericRepository<RoomCategory>
    {
        Task<bool> FloorExistsAsync(int floorId);
        Task<bool> NameExistsAsync(int floorId, string name);
        Task<bool> HasRoomsAsync(int categoryId);







    }
}