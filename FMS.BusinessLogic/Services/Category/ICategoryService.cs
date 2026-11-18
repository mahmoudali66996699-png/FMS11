
using FMS.Common;
using FMS.DataAccess.Models;

using FMS.BusinessLogic.DTOs.Category;

namespace FMS.BusinessLogic.Services.Category
{
    public interface ICategoryService
    {
        Task<Result<RoomCategory>> CreateAsync(CreateCategoryDto dto);
        Task<Result<RoomCategory>> UpdateAsync(int id, UpdateCategoryDto dto);
        Task<Result<RoomCategory>> DeleteAsync(int id);
        Task<Result<RoomCategory>> GetByIdAsync(int id);


    }
}
